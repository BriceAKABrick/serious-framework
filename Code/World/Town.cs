namespace Serious;

/// <summary>
/// What the game needs to know about the map: where people appear, where the cells are, which homes are for sale.
/// It gets all of it from the <see cref="Marker"/>, <see cref="HomeMarker"/> and <see cref="Station"/> components
/// placed in the scene, so any map works if it has those. Move them in the editor, no code needed.
/// </summary>
public sealed class Town : Component
{
	public static Town Current { get; private set; }

	/// <summary>How many civilian cars to keep parked around the map.</summary>
	[Property, Range( 0, 30 )] public int ParkedCars { get; set; } = 7;

	/// <summary>Where players wait, out of sight, while they pick a character.</summary>
	public static Vector3 LobbyPosition => Place( MarkerKind.Lobby, new Vector3( 0, 0, -1990 ) );
	public static Vector3 HospitalPosition => Place( MarkerKind.Hospital, RandomSpawn() );
	public static Vector3 PolicePosition => Place( MarkerKind.PoliceStation, default );
	public static Vector3 JailExit => Place( MarkerKind.JailExit, RandomSpawn() );

	public static Vector3 RandomSpawn() => Pick( MarkerKind.Spawn, Vector3.Up * 20 );
	public static Vector3 RandomCell() => Pick( MarkerKind.Cell, PolicePosition );
	public static bool InsideCells( Vector3 position ) => Marker.Of( MarkerKind.Cell ).Any( x => Vector3.DistanceBetween( x.WorldPosition, position ) < 190 );

	readonly List<Vehicle> _parked = new();

	static Vector3 Place( MarkerKind kind, Vector3 otherwise )
	{
		var marker = Marker.Of( kind ).FirstOrDefault();
		return marker.IsValid() ? marker.WorldPosition : otherwise;
	}

	static Vector3 Pick( MarkerKind kind, Vector3 otherwise )
	{
		var markers = Marker.Of( kind ).ToList();
		return markers.Count > 0 ? markers[Random.Shared.Next( markers.Count )].WorldPosition : otherwise;
	}

	protected override void OnAwake()
	{
		if ( !Scene.IsEditor )
			Current = this;
	}

	protected override void OnStart()
	{
		if ( !Scene.IsEditor )
			HarlowSanitation.AddIfMissing();
	}

	protected override void OnDestroy()
	{
		if ( Current == this )
			Current = null;
	}

	/// <summary>Makes an existing object into a station, for maps that are built from code.</summary>
	public static T AddStation<T>( GameObject go, string id, string title, string icon, string hint ) where T : Station, new()
	{
		var station = go.AddComponent<T>();
		station.StationId = id;
		station.Title = title;
		station.Icon = icon;
		station.Hint = hint;
		return station;
	}

	/// <summary>Server: puts a front door on every home, with the owner from the save.</summary>
	public void SpawnDoors( CityData city )
	{
		foreach ( var home in Scene.GetAll<HomeMarker>().ToList() )
		{
			var go = new GameObject( true, home.Address );
			go.WorldPosition = home.WorldPosition;
			go.WorldRotation = home.WorldRotation;

			var size = new Vector3( home.DoorSize.x, 3, home.DoorSize.y );
			var leaf = new GameObject( go, true, "Leaf" );
			var panel = new GameObject( leaf, true, "Panel" );
			panel.LocalPosition = new Vector3( size.x * 0.5f, 0, size.z * 0.5f );
			panel.LocalScale = size / 50f;

			var renderer = panel.AddComponent<ModelRenderer>();
			renderer.Model = Model.Load( "models/dev/box.vmdl" );
			renderer.MaterialOverride = home.DoorMaterial ?? Material.Load( "materials/serious/door.vmat" );
			panel.AddComponent<BoxCollider>().Scale = 50;

			var door = go.AddComponent<PropertyDoor>();
			door.PropertyId = home.PropertyId;
			door.Address = home.Address;
			door.Price = home.Price;
			door.OwnerId = city.Properties.TryGetValue( home.PropertyId, out var owner ) ? owner : "";
			door.IsLocked = door.OwnerId.Length > 0;
			door.Leaf = leaf;

			go.NetworkSpawn( new NetworkSpawnOptions
			{
				OrphanedMode = NetworkOrphaned.Host,
				OwnerTransfer = OwnerTransfer.Fixed
			} );
		}
	}

	/// <summary>Server: keeps a few civilian cars parked around town to be stolen.</summary>
	public void RefillParkedCars()
	{
		// A car that has been stolen and driven off doesn't count, so its spot fills up again
		_parked.RemoveAll( x => !x.IsValid() || x.IsStolen );

		// Don't let abandoned stolen cars pile up
		foreach ( var old in Vehicle.All.Where( x => x.IsStolen && !x.HasOccupants() ).Skip( 6 ).ToList() )
			old.Remove();

		var models = VehicleModels.All.Where( x => x.Ambient ).ToList();
		if ( models.Count == 0 ) return;

		foreach ( var spot in Marker.Of( MarkerKind.ParkingSpot ).OrderBy( x => Random.Shared.Next() ).ToList() )
		{
			if ( _parked.Count >= ParkedCars ) return;

			var position = spot.WorldPosition;
			if ( Vehicle.Nearest( position, 260 ).IsValid() ) continue;

			// Not right in front of somebody
			if ( Character.All.Any( x => x.HasCharacter && Vector3.DistanceBetween( x.WorldPosition, position ) < 900 ) && _parked.Count > 2 ) continue;

			var car = Vehicle.Spawn( models[Random.Shared.Next( models.Count )].Id, position, spot.WorldRotation.Yaw() );
			if ( !car.IsValid() ) continue;

			car.IsLocked = true;
			car.Paint = new ColorHsv( Random.Shared.Next( 360 ), Random.Shared.Float( 0.05f, 0.6f ), Random.Shared.Float( 0.15f, 0.7f ) );
			_parked.Add( car );
		}
	}
}
