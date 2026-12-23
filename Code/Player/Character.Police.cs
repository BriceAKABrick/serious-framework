namespace Serious;

/// <summary>Handcuffs, searches, fines, jail and the police computer.</summary>
public sealed partial class Character
{
	/// <summary>The last person searched. Only filled in for the officer who did it.</summary>
	public SearchResult LastSearch { get; private set; }

	/// <summary>What the police computer found. Only filled in for the officer who asked.</summary>
	public List<CitizenFile> ComputerResults { get; private set; } = new();
	public List<string> ComputerCalls { get; private set; } = new();

	public sealed class SearchResult
	{
		public string Name { get; set; }
		public int Cash { get; set; }
		public List<ItemStack> Items { get; set; } = new();
	}

	/// <summary>
	/// Everything one person can do to another by pressing E on them. The client asks for an action by name, and the
	/// server decides whether they're allowed.
	/// </summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestPersonAction( Character target, string action )
	{
		if ( !CanAct || !target.IsValid() || target == this || target.Data is null ) return;
		if ( !IsNear( target, 160 ) ) return;

		switch ( action )
		{
			case "introduce":
				target.Learn( Data.Id, Data.FullName() );
				Notify( "You introduced yourself", "handshake" );
				target.Notify( $"This is {Data.FullName()}", "handshake" );
				break;

			case "share_number":
				target.AddContact( Data.FullName(), Data.Phone );
				target.Learn( Data.Id, Data.FullName() );
				Notify( "You gave them your number", "contact_phone" );
				target.Notify( $"{Data.FullName()} gave you their number: {Data.Phone}", "contact_phone" );
				break;

			case "revive":
				TryRevive( target );
				break;

			case "treat":
				TryTreat( target );
				break;

			case "cuff" when Can( Perm.Cuff ):
				ToggleCuffs( target );
				break;

			case "escort" when Can( Perm.Cuff ) || Can( Perm.Revive ):
				if ( target.EscortedBy == this )
					target.EscortedBy = null;
				else if ( (target.IsCuffed || target.IsDowned) && !target.IsSeated )
					target.EscortedBy = this;
				else
					Notify( "They need to be in handcuffs or unconscious", "error" );
				break;

			case "vehicle" when Can( Perm.Cuff ) || Can( Perm.Revive ):
				PutInVehicle( target );
				break;

			case "search" when Can( Perm.Search ):
				if ( !target.IsCuffed && !target.IsDowned )
				{
					Notify( "Handcuff them first", "error" );
					break;
				}

				SendSearch( target );
				target.Notify( "You're being searched", "search" );
				break;

			case "seize" when Can( Perm.Search ) && (target.IsCuffed || target.IsDowned):
				Seize( target );
				SendSearch( target );
				break;
		}
	}

	void ToggleCuffs( Character target )
	{
		if ( target.IsCuffed )
		{
			target.IsCuffed = false;
			target.EscortedBy = null;
			target.Notify( "The handcuffs come off", "link_off" );
			return;
		}

		if ( target.IsSeated )
		{
			Notify( "Get them out of the vehicle first", "error" );
			return;
		}

		if ( !HasItem( "handcuffs" ) )
		{
			Notify( "You have no handcuffs", "error" );
			return;
		}

		target.IsCuffed = true;
		target.EquippedId = "";
		target.CancelRobbery();
		target.Notify( "You've been handcuffed", "link" );
	}

	void PutInVehicle( Character target )
	{
		var inside = Vehicle.Containing( target );
		if ( inside.IsValid() )
		{
			inside.EjectAny( target );
			return;
		}

		if ( !target.IsCuffed && !target.IsDowned )
		{
			Notify( "They need to be in handcuffs or unconscious", "error" );
			return;
		}

		var vehicle = Vehicle.Nearest( target.WorldPosition, 260 );
		if ( !vehicle.IsValid() || !vehicle.SeatPassenger( target ) )
		{
			Notify( "There's no vehicle with a free seat here", "error" );
			return;
		}

		target.EscortedBy = null;
	}

	void SendSearch( Character target )
	{
		ReceiveSearch( Json.Serialize( new SearchResult
		{
			Name = NameFor( target ),
			Cash = target.Data.Cash,
			Items = target.Data.Items
		} ) );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveSearch( string json )
	{
		LastSearch = Json.Deserialize<SearchResult>( json );
		Ui.Changed();
	}

	void Seize( Character target )
	{
		var taken = target.Data.Items
			.Where( x => (x.Info()?.Illegal ?? false) || (x.Info()?.Weapon is not null && !target.HasItem( "weapon_license" )) )
			.Where( x => x.Meta != IssuedMeta )
			.ToList();

		if ( taken.Count == 0 )
		{
			Notify( "They have nothing illegal on them", "search" );
			return;
		}

		var list = string.Join( ", ", taken.Select( x => $"{x.Count}x {x.Info()?.Name ?? x.Id}" ) );
		target.Data.Items.RemoveAll( x => taken.Contains( x ) );
		target.AfterRemoving();

		GameManager.Current.AddRecord( target.Data, Data.FullName(), $"Seized: {list}" );
		Notify( $"Seized {list}", "gavel" );
		target.Notify( $"The police took {list}", "gavel" );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestFine( Character target, int amount, string reason )
	{
		if ( !CanAct || !Can( Perm.Fine ) || !IsNear( target, 160 ) || target.Data is null || target == this ) return;

		amount = Math.Clamp( amount, 1, 25000 );
		reason = Trim( reason, 120 );
		if ( reason.Length < 3 )
		{
			Notify( "Write what the fine is for", "error" );
			return;
		}

		// Fines come out of the bank and can leave it empty, but never in debt
		var paid = Math.Min( amount, target.Data.Bank );
		target.Data.Bank -= paid;
		target.MarkDirty();

		GameManager.Current.AddRecord( target.Data, Data.FullName(), $"Fined ${amount:n0}: {reason}" + (paid < amount ? $" (paid ${paid:n0})" : "") );
		Notify( $"Fined them ${amount:n0}. ${paid:n0} was collected.", "receipt_long" );
		target.Notify( $"You were fined ${amount:n0} for {reason}", "receipt_long" );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestJail( Character target, int minutes, string reason )
	{
		if ( !CanAct || !Can( Perm.Jail ) || !IsNear( target, 200 ) || target.Data is null || target == this ) return;

		reason = Trim( reason, 120 );
		if ( reason.Length < 3 )
		{
			Notify( "Write what they're charged with", "error" );
			return;
		}

		if ( !target.IsCuffed )
		{
			Notify( "Handcuff them first", "error" );
			return;
		}

		if ( Vector3.DistanceBetween( WorldPosition, Town.PolicePosition ) > 900 )
		{
			Notify( "Take them to the police station first", "error" );
			return;
		}

		minutes = Math.Clamp( minutes, 1, Math.Max( 1, Config.MaxJailMinutes ) );
		target.SendToJail( minutes * 60 );

		var file = GameManager.Current.GetCitizen( target.Data );
		file.Warrant = "";
		GameManager.Current.AddRecord( target.Data, Data.FullName(), $"Jailed {minutes} min: {reason}" );
		Notify( $"Booked for {minutes} minutes", "gavel" );
		target.Notify( $"You've been jailed for {minutes} minutes: {reason}", "gavel" );
	}

	/// <summary>Server: puts them in a cell. The time only counts down while they're online.</summary>
	public void SendToJail( float seconds )
	{
		if ( Data is null ) return;

		if ( IsSeated )
			Vehicle.Containing( this )?.EjectAny( this );

		EndDuty();
		Data.JailSeconds = seconds;
		IsCuffed = false;
		EscortedBy = null;
		EquippedId = "";
		TeleportTo( Town.RandomCell() );
		MarkDirty();
	}

	TimeSince _sinceJailCheck;

	void UpdateJail()
	{
		if ( Data.JailSeconds <= 0 || _sinceJailCheck < 1 ) return;

		Data.JailSeconds -= MathF.Min( _sinceJailCheck, 2 );
		_sinceJailCheck = 0;
		MarkDirty();

		if ( Data.JailSeconds <= 0 )
		{
			Data.JailSeconds = 0;
			TeleportTo( Town.JailExit );
			Notify( "You've served your time", "lock_open" );
		}
		else if ( !Town.InsideCells( WorldPosition ) )
		{
			TeleportTo( Town.RandomCell() );
		}
	}

	// Police computer ---------------------------------------------------------------------------------------------

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestComputerSearch( string query )
	{
		if ( !Can( Perm.Mdt ) ) return;

		query = Trim( query, 40 );
		var city = GameManager.Current.City;

		// An empty search lists everyone who's wanted
		var found = city.Citizens.Values
			.Where( x => query.Length == 0
				? !string.IsNullOrEmpty( x.Warrant )
				: x.Name.Contains( query, StringComparison.OrdinalIgnoreCase ) || x.Phone == query )
			.Take( 12 )
			.ToList();

		ReceiveComputer( Json.Serialize( found ), Json.Serialize( GameManager.Current.DispatchLog ) );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestWarrant( string citizenId, string reason )
	{
		if ( !Can( Perm.Mdt ) || !GameManager.Current.City.Citizens.TryGetValue( citizenId, out var file ) ) return;

		reason = Trim( reason, 120 );
		file.Warrant = reason;
		file.Records.Insert( 0, new CriminalRecord
		{
			Date = DateTime.Now.ToString( "yyyy-MM-dd" ),
			Officer = Data.FullName(),
			Text = reason.Length > 0 ? $"Warrant issued: {reason}" : "Warrant cleared"
		} );

		ReceiveComputer( Json.Serialize( new List<CitizenFile> { file } ), Json.Serialize( GameManager.Current.DispatchLog ) );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveComputer( string results, string calls )
	{
		ComputerResults = Json.Deserialize<List<CitizenFile>>( results ) ?? new();
		ComputerCalls = Json.Deserialize<List<string>>( calls ) ?? new();
		Ui.Changed();
	}

	/// <summary>Server: an emergency call for this person, with a marker on their screen.</summary>
	public void SendDispatch( string text, Vector3 position )
	{
		if ( IsDummy ) return;
		ReceiveDispatch( text, position );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveDispatch( string text, Vector3 position )
	{
		Ui.Notice( text, "emergency" );
		Ui.AddMarker( text, position, 60 );
	}
}
