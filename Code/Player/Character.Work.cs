namespace Serious;

/// <summary>Jobs, tasks and timed actions like lockpicking.</summary>
public sealed partial class Character
{
	/// <summary>Marks gear lent out by a job.</summary>
	public const string IssuedMeta = "issued";

	/// <summary>Where the current task wants the player to go. Shown on their screen.</summary>
	public string Objective { get; private set; } = "";
	public Vector3 ObjectivePosition { get; private set; }

	// Server side of the current delivery
	string _deliveryId;
	int _deliveryPay;
	TimeUntil _nextTask = 0;

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestJob( string stationId, string jobId )
	{
		if ( !CanAct || Station.For<JobCenterStation>( this, stationId ) is null ) return;

		var job = Jobs.Get( jobId );
		if ( job is null || job.Id == JobId ) return;

		if ( job.Whitelisted && !Config.OpenJobs && !Data.HiredFor.Contains( job.Id ) )
		{
			Notify( $"You have to be hired to work as {job.Name}", "error" );
			return;
		}

		EndDuty();
		JobId = job.Id;
		Data.Job = job.Id;
		MarkDirty();
		Notify( $"You now work as {job.Name}. Clock in at your workplace.", "work" );
	}

	/// <summary>Server: clocks in or out of the current job.</summary>
	public void ToggleDuty()
	{
		if ( OnDuty )
		{
			EndDuty();
			Notify( "You clocked out", "logout" );
			return;
		}

		if ( Job is null || JobId == "civilian" )
		{
			Notify( "You need a job first. Try City Hall.", "error" );
			return;
		}

		OnDuty = true;
		foreach ( var (id, count) in Job.DutyItems )
			GiveItem( id, count, IssuedMeta, ignoreWeight: true );

		Notify( $"On duty as {Job.Name}", "login" );
	}

	/// <summary>Server: clocks out, and hands back whatever the job lent them.</summary>
	public void EndDuty()
	{
		SetObjective( "", default );
		_deliveryId = null;

		if ( !OnDuty ) return;
		OnDuty = false;
		RemoveIssuedItems();
	}

	void RemoveIssuedItems()
	{
		if ( Data is null ) return;
		Data.Items.RemoveAll( x => x.Meta == IssuedMeta || x.Id == "parcel" );
		AfterRemoving();
	}

	/// <summary>Server: puts a task and a marker on the player's screen. Pass empty text to clear it.</summary>
	public void SetObjective( string text, Vector3 position )
	{
		if ( IsDummy ) return;
		ReceiveObjective( text, position );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveObjective( string text, Vector3 position )
	{
		Objective = text;
		ObjectivePosition = position;
	}

	// Courier -----------------------------------------------------------------------------------------------------

	/// <summary>Server: hands over a parcel and picks a door to take it to.</summary>
	public void StartDelivery( Station depot )
	{
		if ( JobId != "courier" || !OnDuty )
		{
			Notify( "Clock in as a courier first", "error" );
			return;
		}

		if ( _deliveryId is not null )
		{
			Notify( "Deliver the parcel you have first", "error" );
			return;
		}

		if ( !_nextTask )
		{
			Notify( "The next parcel isn't ready yet", "schedule" );
			return;
		}

		var stops = Station.All.OfType<DeliveryStation>().ToList();
		if ( stops.Count == 0 ) return;

		var stop = stops[Random.Shared.Next( stops.Count )];
		if ( !GiveItem( "parcel", 1, stop.Title ) )
		{
			Notify( "You can't carry a parcel", "error" );
			return;
		}

		_deliveryId = stop.StationId;
		_deliveryPay = 45 + (int)(Vector3.DistanceBetween( depot.WorldPosition, stop.WorldPosition ) / 60);
		SetObjective( $"Deliver the parcel to {stop.Title}", stop.WorldPosition );
		Notify( $"Take this to {stop.Title}. It pays ${_deliveryPay}.", "local_shipping" );
	}

	/// <summary>Server: the player is at a delivery door.</summary>
	public void FinishDelivery( Station stop )
	{
		if ( _deliveryId is null || _deliveryId != stop.StationId )
		{
			Notify( "Nobody here is waiting for a parcel", "error" );
			return;
		}

		if ( !TakeItem( "parcel" ) )
		{
			Notify( "You don't have the parcel any more", "error" );
			_deliveryId = null;
			SetObjective( "", default );
			return;
		}

		AddCash( _deliveryPay );
		Notify( $"Delivered. You were paid ${_deliveryPay}.", "payments" );
		_deliveryId = null;
		_nextTask = 5;
		SetObjective( "", default );
	}

	// Timed actions with a skill check ----------------------------------------------------------------------------

	string _action;
	Component _actionTarget;
	int _actionRounds;
	TimeSince _sinceAction;

	/// <summary>
	/// Server: starts a skill check on the player's screen. When they finish, <see cref="FinishAction"/> decides
	/// what happens. The server remembers what was started, so a client can't claim to have done something else.
	/// </summary>
	public void StartAction( string action, Component target, string title, int rounds, float speed )
	{
		_action = action;
		_actionTarget = target;
		_actionRounds = rounds;
		_sinceAction = 0;
		ReceiveSkillCheck( title, rounds, speed );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveSkillCheck( string title, int rounds, float speed )
	{
		Ui.Close();
		SkillCheck.Start( title, rounds, speed, success => ReportAction( success ) );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	void ReportAction( bool success )
	{
		var action = _action;
		var target = _actionTarget;
		_action = null;
		_actionTarget = null;

		if ( action is null || !CanAct || !IsNear( target, 260 ) ) return;

		// Nobody can finish the rounds faster than this
		if ( _sinceAction < _actionRounds * 0.25f ) return;

		FinishAction( action, target, success );
	}

	void FinishAction( string action, Component target, bool success )
	{
		switch ( action )
		{
			case "lockpick_car" when target is Vehicle vehicle:
				FinishCarLockpick( vehicle, success );
				break;

			case "lockpick_door" when target is PropertyDoor door:
				FinishDoorLockpick( door, success );
				break;

			case "repair_car" when target is Vehicle vehicle:
				FinishRepair( vehicle, success );
				break;

			case "workshop":
				FinishWorkshop( success );
				break;
		}
	}

	// Mechanic ----------------------------------------------------------------------------------------------------

	/// <summary>Server: use a repair kit on the nearest car.</summary>
	public void StartRepair()
	{
		var vehicle = Vehicle.Nearest( WorldPosition, 200 );
		if ( !vehicle.IsValid() || IsSeated )
		{
			Notify( "Stand next to a vehicle", "error" );
			return;
		}

		if ( vehicle.Health >= vehicle.Model.Health - 1 )
		{
			Notify( "There's nothing to fix", "build" );
			return;
		}

		StartAction( "repair_car", vehicle, "Repairing", Can( Perm.Mechanic ) ? 3 : 5, Can( Perm.Mechanic ) ? 0.8f : 1.3f );
	}

	void FinishRepair( Vehicle vehicle, bool success )
	{
		if ( !TakeItem( "repair_kit" ) ) return;

		if ( !success )
		{
			Notify( "You ruined the repair kit", "error" );
			return;
		}

		// Anyone can get a car moving again, but only a mechanic makes it like new
		vehicle.SetHealth( Can( Perm.Mechanic ) ? vehicle.Model.Health : MathF.Max( vehicle.Health, vehicle.Model.Health * 0.5f ) );
		Notify( Can( Perm.Mechanic ) ? "Good as new" : "It'll run, but a mechanic should look at it", "build" );
	}

	/// <summary>Server: a job at the garage's workbench, so a mechanic can earn when nobody has crashed.</summary>
	public void StartWorkshop( Station bench )
	{
		if ( !Can( Perm.Mechanic ) )
		{
			Notify( "Clock in as a mechanic first", "error" );
			return;
		}

		if ( !_nextTask )
		{
			Notify( $"The next job comes in {(int)MathF.Ceiling( _nextTask )} seconds", "schedule" );
			return;
		}

		StartAction( "workshop", bench, "Rebuilding an engine part", 4, 1f );
	}

	void FinishWorkshop( bool success )
	{
		_nextTask = 20;

		if ( !success )
		{
			Notify( "The part cracked. No pay for that one.", "error" );
			return;
		}

		AddCash( 85 );
		Notify( "The part's done. You were paid $85.", "payments" );

		if ( Random.Shared.Next( 4 ) == 0 && GiveItem( "repair_kit" ) )
			Notify( "You had enough left over for a repair kit", "build" );
	}
}
