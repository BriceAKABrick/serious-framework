namespace Serious;

/// <summary>
/// A car. The physics is four springs pushing down on the road plus tyre grip, run by whoever is driving, so it
/// feels instant for them. The server decides who that is, and owns the locks and the damage.
/// </summary>
public sealed partial class Vehicle : Component, Component.IPressable, Component.ICollisionListener
{
	[Property, Sync( SyncFlags.FromHost )] public string ModelId { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost )] public string Plate { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost )] public Color Paint { get; set; } = Color.White;
	[Property, Sync( SyncFlags.FromHost )] public bool IsLocked { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public bool IsStolen { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public float Health { get; set; } = 1000;
	[Property, Sync( SyncFlags.FromHost )] public bool SirenOn { get; set; }

	[Property] public Rigidbody Physics { get; set; }
	[Property] public List<VehicleSeat> Seats { get; set; } = new();

	/// <summary>Steering angle in degrees, sent by the driver so everyone sees the wheels turn.</summary>
	[Sync] public float Steer { get; set; }

	/// <summary>Sent by the driver so everyone sees the brake lights.</summary>
	[Sync] public bool Braking { get; set; }

	/// <summary>Server only: the character whose car this is, or empty.</summary>
	public string OwnerId { get; set; } = "";

	/// <summary>Server only: the job it belongs to, or empty. Anyone on duty in that job has a key.</summary>
	public string JobId { get; set; } = "";

	/// <summary>Server only: how much is in the back, for jobs that carry things.</summary>
	public int Load { get; set; }

	static readonly VehicleModel Fallback = new() { Id = "unknown", Name = "Car" };

	public VehicleModel Model => VehicleModels.Get( ModelId ) ?? Fallback;
	public VehicleSeat DriverSeat => Seats is { Count: > 0 } ? Seats[0] : null;
	public bool IsBroken => Health <= Model.Health * 0.1f;
	public float SpeedMph => Physics.IsValid() ? Physics.Velocity.Length / Config.Mph : 0;

	public static IEnumerable<Vehicle> All => Game.ActiveScene?.GetAll<Vehicle>() ?? Enumerable.Empty<Vehicle>();

	/// <summary>The vehicle someone is sitting in, or null.</summary>
	public static Vehicle Containing( Character who )
	{
		return who.IsValid() && who.GameObject.Parent.IsValid() ? who.GameObject.Parent.GetComponentInParent<Vehicle>() : null;
	}

	public static Vehicle Nearest( Vector3 position, float distance, Func<Vehicle, bool> filter = null )
	{
		return All
			.Where( x => filter is null || filter( x ) )
			.Where( x => Vector3.DistanceBetween( x.WorldPosition, position ) <= distance )
			.OrderBy( x => Vector3.DistanceBetween( x.WorldPosition, position ) )
			.FirstOrDefault();
	}

	/// <summary>Server: puts a new vehicle in the world.</summary>
	public static Vehicle Spawn( string modelId, Vector3 position, float yaw, string plate = null )
	{
		var model = VehicleModels.Get( modelId );
		if ( model is null )
		{
			Log.Warning( $"[Serious] There's no vehicle called '{modelId}'" );
			return null;
		}

		var go = new GameObject( true, model.Name );
		go.WorldPosition = position + Vector3.Up * 12;
		go.WorldRotation = Rotation.FromYaw( yaw );
		go.Tags.Add( "vehicle" );

		var size = model.Size;

		// The colliders sit on the root, so pressing E on any part of the car finds this component
		var hull = go.AddComponent<BoxCollider>();
		hull.Scale = new Vector3( size.x, size.y, size.z * 0.5f );
		hull.Center = new Vector3( 0, 0, 13 + size.z * 0.25f );

		var cabin = go.AddComponent<BoxCollider>();
		cabin.Scale = new Vector3( size.x * (model.Van ? 0.85f : 0.5f), size.y * 0.9f, size.z * 0.45f );
		cabin.Center = new Vector3( model.Van ? -size.x * 0.06f : -size.x * 0.05f, 0, 13 + size.z * 0.72f );

		var body = go.AddComponent<Rigidbody>();
		body.MassOverride = 1200;
		body.OverrideMassCenter = true;
		body.MassCenterOverride = new Vector3( 0, 0, 14 );
		body.AngularDamping = 1.2f;
		body.LinearDamping = 0.05f;

		var vehicle = go.AddComponent<Vehicle>();
		vehicle.ModelId = modelId;
		vehicle.Plate = plate ?? NewPlate();
		vehicle.Paint = model.Color;
		vehicle.Health = model.Health;
		vehicle.Physics = body;

		var front = model.SeatAt.x;
		var back = front - 32;
		var side = size.y * 0.235f;
		var height = model.SeatAt.z;
		vehicle.Seats.Add( AddSeat( go, "Driver", new Vector3( front, side, height ), size.y ) );
		vehicle.Seats.Add( AddSeat( go, "Passenger", new Vector3( front, -side, height ), size.y ) );

		if ( model.BackSeats )
		{
			vehicle.Seats.Add( AddSeat( go, "Back left", new Vector3( back, side, height ), size.y ) );
			vehicle.Seats.Add( AddSeat( go, "Back right", new Vector3( back, -side, height ), size.y ) );
		}

		go.NetworkSpawn( new NetworkSpawnOptions
		{
			OrphanedMode = NetworkOrphaned.Host,
			OwnerTransfer = OwnerTransfer.Fixed
		} );

		return vehicle;
	}

	static VehicleSeat AddSeat( GameObject car, string name, Vector3 position, float width )
	{
		var go = new GameObject( car, true, name );
		go.LocalPosition = position;

		var eyes = new GameObject( go, true, "Eyes" );
		eyes.LocalPosition = new Vector3( 4, 0, 44 );

		var exit = new GameObject( go, true, "Exit" );
		exit.LocalPosition = new Vector3( 0, MathF.Sign( position.y ) * (width * 0.5f + 14), 14 - position.z + 4 );

		var seat = go.AddComponent<VehicleSeat>();
		seat.SeatPosition = go;
		seat.EyePosition = eyes;
		seat.ExitPoints = new[] { exit };
		seat.TooltipTitle = "";
		seat.TooltipIcon = "";
		return seat;
	}

	static string NewPlate()
	{
		const string letters = "ABCDEFGHJKLMNPRSTUVWXYZ";
		var text = "";

		for ( var i = 0; i < 3; i++ )
			text += letters[Random.Shared.Next( letters.Length )];

		return $"{text} {Random.Shared.Next( 100, 1000 )}";
	}

	// Who's inside ------------------------------------------------------------------------------------------------

	public Character Driver => OccupantOf( DriverSeat );

	static Character OccupantOf( VehicleSeat seat )
	{
		return seat.IsValid() ? seat.GetOccupant<Character>() : null;
	}

	public bool HasOccupants() => Seats.Any( x => OccupantOf( x ).IsValid() );

	/// <summary>Server: puts someone in a passenger seat, whether they like it or not.</summary>
	public bool SeatPassenger( Character who )
	{
		foreach ( var seat in Seats.Skip( 1 ).Reverse() )
		{
			if ( OccupantOf( seat ).IsValid() ) continue;
			seat.Force( who );
			return true;
		}

		return false;
	}

	/// <summary>Server: takes someone out.</summary>
	public void EjectAny( Character who )
	{
		var seat = Seats.FirstOrDefault( x => OccupantOf( x ) == who );
		if ( seat.IsValid() )
			seat.Eject( who.Controller );
	}

	/// <summary>Server: removes the vehicle, and anyone left inside gets out first.</summary>
	public void Remove()
	{
		foreach ( var seat in Seats )
		{
			var who = OccupantOf( seat );
			if ( who.IsValid() )
				seat.Eject( who.Controller );
		}

		GameObject.Destroy();
	}

	/// <summary>Server: whether this person can lock, unlock and put away this car.</summary>
	public bool HasKey( Character who )
	{
		if ( !who.IsValid() || !who.HasCharacter ) return false;
		if ( !string.IsNullOrEmpty( OwnerId ) && OwnerId == who.CharacterId ) return true;
		return !string.IsNullOrEmpty( JobId ) && who.OnDuty && who.JobId == JobId;
	}

	public void SetHealth( float health )
	{
		Health = Math.Clamp( health, 0, Model.Health );
	}

	// Pressing E --------------------------------------------------------------------------------------------------

	bool IPressable.CanPress( IPressable.Event e )
	{
		// Nothing to press while sitting inside, which is what lets E mean "get out"
		var who = e.Source?.GetComponent<Character>();
		return who.IsValid() && who.CanAct && !who.IsSeated;
	}

	bool IPressable.Press( IPressable.Event e )
	{
		var who = Character.Local;
		if ( !who.IsValid() ) return false;

		if ( WorldRotation.Up.z < 0.4f )
		{
			who.RequestFlip( this );
			return true;
		}

		if ( IsLocked )
		{
			who.RequestOpenLockedCar( this );
			return true;
		}

		var seat = Seats.FirstOrDefault( x => !x.IsOccupied );
		return seat.IsValid() && seat.Press( e );
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( Containing( Character.Local ) == this ) return null;

		var status = WorldRotation.Up.z < 0.4f ? "Turn it over"
			: IsLocked ? "Locked"
			: IsBroken ? "Broken down"
			: Driver.IsValid() ? "Get in" : "Drive";

		return new IPressable.Tooltip( $"{Model.Name} ({Plate})", IsLocked ? "lock" : "directions_car", status );
	}

	// Every frame -------------------------------------------------------------------------------------------------

	protected override void OnUpdate()
	{
		UpdateLooks();

		if ( Networking.IsHost )
			UpdateDriverOwnership();

		if ( Driver is { IsLocal: true } && Model.Siren && !Ui.IsOpen && Input.Pressed( "Siren" ) )
			RequestSiren();
	}

	/// <summary>Whoever is driving runs the physics. An empty car goes back to the server.</summary>
	void UpdateDriverOwnership()
	{
		if ( !Network.Active ) return;

		var wanted = Driver?.Network.Owner ?? Connection.Local;
		if ( Network.OwnerId == wanted.Id ) return;

		// Nobody owns a car that has just been spawned, and the server already runs those
		if ( Network.OwnerId == Guid.Empty && wanted == Connection.Local && !Driver.IsValid() ) return;

		Network.AssignOwnership( wanted );
	}

	/// <summary>The driver owns the car, so only they can call this.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	void RequestSiren() => SirenOn = !SirenOn && Model.Siren;

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	void ReportCrash( float speed )
	{
		// Damage only ever goes up from here, so the worst a liar can do is break the car they're in
		if ( speed is > 0 and < 5000 )
			SetHealth( Health - speed * 0.35f );
	}

	TimeSince _sinceCrash = 10;

	void ICollisionListener.OnCollisionStart( Collision collision )
	{
		if ( IsProxy || _sinceCrash < 0.4f ) return;

		var speed = MathF.Abs( collision.Contact.NormalSpeed );
		if ( speed < 260 ) return;

		_sinceCrash = 0;
		ReportCrash( speed - 200 );
	}
}

/// <summary>A car seat. It's the engine's chair with locks and handcuffs added.</summary>
public sealed class VehicleSeat : BaseChair
{
	Vehicle Car => GetComponentInParent<Vehicle>();

	public override bool CanEnter( PlayerController player )
	{
		if ( !base.CanEnter( player ) ) return false;

		var who = player.GetComponent<Character>();
		var car = Car;
		return who.IsValid() && car.IsValid() && who.CanAct && !car.IsLocked && who.IsNear( car, 320 );
	}

	public override bool CanLeave( PlayerController player )
	{
		var who = player.GetComponent<Character>();
		return who.IsValid() && who.CanAct;
	}

	/// <summary>Server: seats someone who can't do it themselves.</summary>
	public void Force( Character who )
	{
		who.GameObject.SetParent( SeatPosition ?? GameObject, true );

		if ( who.IsDummy )
		{
			Sit( who.Controller );
			return;
		}

		var owner = who.Network.Owner;
		if ( owner is null ) return;

		using ( Rpc.FilterInclude( owner ) )
			Sit( who.Controller );
	}
}

public sealed partial class Character
{
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestFlip( Vehicle vehicle )
	{
		if ( !CanAct || !IsNear( vehicle, 260 ) || vehicle.HasOccupants() || vehicle.SpeedMph > 5 ) return;
		vehicle.TurnOver();
	}

	// Garage ------------------------------------------------------------------------------------------------------

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestBuyVehicle( string stationId, string modelId )
	{
		var station = Station.For<DealershipStation>( this, stationId );
		if ( !CanAct || station is null ) return;

		var model = VehicleModels.Get( modelId );
		if ( model is null || model.Price <= 0 ) return;

		var price = model.Price;
		var business = Businesses.At( station );

		if ( business is not null )
		{
			if ( !Businesses.Quote( business, station, model.Id, out price, out var left ) )
			{
				Notify( "You'd have to ask the staff for that one", "error" );
				return;
			}

			if ( left == 0 )
			{
				Notify( "They have none left", "error" );
				return;
			}
		}

		if ( Data.Vehicles.Count >= 10 )
		{
			Notify( "Your garage is full", "error" );
			return;
		}

		if ( !Charge( price ) )
		{
			Notify( "You can't afford that", "error" );
			return;
		}

		Data.Vehicles.Add( new OwnedVehicle
		{
			Plate = $"SF {Random.Shared.Next( 10000, 100000 )}",
			Model = model.Id,
			Health = model.Health
		} );

		MarkDirty();
		SaveNow();
		Notify( $"The {model.Name} is yours. Pick it up at the public garage.", "directions_car" );

		if ( business is not null )
			Businesses.Sold( business, station, this, model.Id, 1, price );

		SendCatalog( station );
	}

	/// <summary>Takes a car out. For job garages, <paramref name="plate"/> is the model id instead.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestTakeVehicle( string stationId, string plate )
	{
		var garage = Station.For<GarageStation>( this, stationId );
		if ( !CanAct || garage is null ) return;

		if ( Vehicle.Nearest( garage.SpawnPosition, 150 ).IsValid() )
		{
			Notify( "Something's parked in the way", "error" );
			return;
		}

		if ( !string.IsNullOrEmpty( garage.JobId ) )
		{
			if ( !OnDuty || JobId != garage.JobId || !(Job?.Vehicles.Contains( plate ) ?? false) )
			{
				Notify( "This is for staff on duty", "error" );
				return;
			}

			// One work car each, so the last one goes back
			var tag = $"{JobId}:{CharacterId}";
			foreach ( var old in Vehicle.All.Where( x => x.OwnerId == tag && !x.HasOccupants() ).ToList() )
				old.Remove();

			var work = Vehicle.Spawn( plate, garage.SpawnPosition, garage.SpawnYaw );
			if ( !work.IsValid() ) return;

			work.JobId = JobId;
			work.OwnerId = tag;
			return;
		}

		var owned = Data.Vehicles.FirstOrDefault( x => x.Plate == plate );
		if ( owned is null ) return;

		if ( Vehicle.All.Any( x => x.Plate == plate ) )
		{
			Notify( "That one's already out", "error" );
			return;
		}

		if ( owned.Impounded )
		{
			if ( !Charge( 250 ) )
			{
				Notify( "It's impounded. Getting it back costs $250.", "error" );
				return;
			}

			owned.Impounded = false;
			MarkDirty();
			Notify( "You paid $250 to get it out of the impound", "payments" );
		}

		var vehicle = Vehicle.Spawn( owned.Model, garage.SpawnPosition, garage.SpawnYaw, owned.Plate );
		if ( !vehicle.IsValid() ) return;

		vehicle.OwnerId = CharacterId;
		vehicle.SetHealth( MathF.Max( owned.Health, vehicle.Model.Health * 0.2f ) );
	}

	/// <summary>Puts away the car you own that's nearest to the garage.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestStoreVehicle( string stationId )
	{
		var garage = Station.For<GarageStation>( this, stationId );
		if ( !CanAct || garage is null ) return;

		var vehicle = Vehicle.Nearest( garage.SpawnPosition, 700, x => x.HasKey( this ) && !x.HasOccupants() );
		if ( !vehicle.IsValid() )
		{
			Notify( "Park it by the garage first", "error" );
			return;
		}

		var owned = Data.Vehicles.FirstOrDefault( x => x.Plate == vehicle.Plate );
		if ( owned is not null )
		{
			owned.Health = vehicle.Health;
			MarkDirty();
		}

		vehicle.Remove();
		Notify( "Put away", "garage" );
	}

	/// <summary>Police: tow the nearest empty car.</summary>
	public void ImpoundNearest()
	{
		if ( !Can( Perm.Impound ) )
		{
			Notify( "Only police on duty can do that", "error" );
			return;
		}

		var vehicle = Vehicle.Nearest( WorldPosition, 300, x => !x.HasOccupants() );
		if ( !vehicle.IsValid() )
		{
			Notify( "Stand next to an empty vehicle", "error" );
			return;
		}

		foreach ( var other in All )
		{
			var owned = other.Data?.Vehicles.FirstOrDefault( x => x.Plate == vehicle.Plate );
			if ( owned is null ) continue;

			owned.Impounded = true;
			owned.Health = vehicle.Health;
			other.MarkDirty();
			other.Notify( $"Your {vehicle.Model.Name} was impounded", "local_shipping" );
		}

		Notify( $"{vehicle.Plate} is on its way to the impound", "local_shipping" );
		vehicle.Remove();
	}
}
