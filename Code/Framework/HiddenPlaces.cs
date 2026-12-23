namespace Serious;

/// <summary>
/// Something that isn't on any sign: a grow room, a lab, a dealer. Register these with <see cref="HiddenPlaces.Add"/>.
/// A map can give one a permanent home by having a Hidden Place object with its stations inside. Otherwise the server
/// puts it together on a Hidden Spot. It stays there, unless serious.moving_places is on.
/// </summary>
public sealed class HiddenPlaceInfo
{
	public string Id { get; set; }
	public string Name { get; set; }

	/// <summary>How it's put in a rumour: "the lab", "somebody buying".</summary>
	public string Rumour { get; set; } = "something";

	/// <summary>How many there are at the same time.</summary>
	public int Count { get; set; } = 1;

	/// <summary>True for alleys and yards in town, false for out of the way.</summary>
	public bool Urban { get; set; }

	/// <summary>How long until it restocks or moves, compared to serious.move_minutes. 0.5 is twice as often.</summary>
	public float Stay { get; set; } = 1;

	/// <summary>How much there is to take or sell here before it's used up. It comes back when it restocks.</summary>
	public int Supply { get; set; } = 40;

	/// <summary>The most one person gets out of it before it restocks.</summary>
	public int PerPerson { get; set; } = 15;

	/// <summary>What an officer earns for shutting it down. 0 if the police have no business there.</summary>
	public int BustReward { get; set; } = 750;

	/// <summary>Runs each time it restocks, to fill in Notes: what's for sale today, or what somebody pays.</summary>
	public Action<HiddenPlace> Stock { get; set; }

	/// <summary>
	/// Puts it together, on a map that has no permanent one. The object is already on the ground: add children with HiddenPlaces.Prop and HiddenPlaces.Place.
	/// </summary>
	public Action<HiddenPlace> Build { get; set; }
}

/// <summary>Somewhere a hidden place can turn up. Put at least five of each kind in your map, or let the game look.</summary>
[Title( "Hidden Spot" ), Category( "Serious" ), Icon( "visibility_off" )]
public sealed class HiddenSpot : Component
{
	/// <summary>In town, for dealers, or out of the way, for fields and labs.</summary>
	[Property] public bool Urban { get; set; }

	/// <summary>How a rumour describes it, like "in the park".</summary>
	[Property] public string Area { get; set; } = "";

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Magenta;
		Gizmo.Draw.LineBBox( Urban ? new BBox( new Vector3( -30, -30, 0 ), new Vector3( 30, 30, 72 ) ) : new BBox( new Vector3( -150, -150, 0 ), new Vector3( 150, 150, 100 ) ) );
	}
}

/// <summary>
/// A hidden place that's out there now. Put one in your map for a permanent one: give it the PlaceId, stand it where
/// somebody can stand, and put its stations inside it.
/// </summary>
[Title( "Hidden Place" ), Category( "Serious" ), Icon( "local_florist" )]
public sealed class HiddenPlace : Component
{
	[Property] public string PlaceId { get; set; } = "";

	/// <summary>What this one is called, if it isn't just the usual name.</summary>
	[Property] public string Title { get; set; } = "";

	/// <summary>Different every time it moves, so station ids never repeat.</summary>
	[Property] public string Key { get; set; } = "";

	public HiddenPlaceInfo Info => HiddenPlaces.Get( PlaceId );
	public string Name => string.IsNullOrWhiteSpace( Title ) ? Info?.Name ?? PlaceId : Title;

	/// <summary>How a tip describes where it is, like "under the diner".</summary>
	[Property] public string Area { get; set; } = "";

	/// <summary>Server only: it's part of the map, so it never moves.</summary>
	public bool Permanent { get; set; }

	/// <summary>Server only: nobody can use it until this runs out, because the police were here.</summary>
	public TimeUntil Opens { get; set; } = 0;
	public int Used { get; set; }

	/// <summary>Whatever this kind of place needs to remember, like what's in stock.</summary>
	public Dictionary<string, int> Notes { get; } = new();

	readonly Dictionary<string, int> _perPerson = new();

	public int Left => Math.Max( 0, (Info?.Supply ?? 0) - Used );

	/// <summary>Server: how much more this person can get here.</summary>
	public int LeftFor( Character who )
	{
		var had = _perPerson.TryGetValue( who.CharacterId, out var count ) ? count : 0;
		return Math.Min( Left, Math.Max( 0, (Info?.PerPerson ?? 0) - had ) );
	}

	public void Use( Character who, int amount )
	{
		Used += amount;
		_perPerson[who.CharacterId] = (_perPerson.TryGetValue( who.CharacterId, out var had ) ? had : 0) + amount;
	}

	/// <summary>Server: fills it up again.</summary>
	public void Restock()
	{
		Used = 0;
		_perPerson.Clear();
		Notes.Clear();
		Info?.Stock?.Invoke( this );
	}
}

/// <summary>A station in a hidden place. Police who find one can shut the whole place down.</summary>
public abstract class HiddenStation : Station
{
	public HiddenPlace Place => GetComponentInParent<HiddenPlace>();

	/// <summary>Runs on the server, for anyone who isn't there as the police.</summary>
	protected abstract void Open( Character who, HiddenPlace place );

	public override void OnUse( Character who )
	{
		var place = Place;
		if ( !place.IsValid() || place.Info is not { } info ) return;

		if ( !place.Opens )
		{
			who.Notify( $"There's police tape over it. Give it {MathF.Ceiling( (float)place.Opens / 60 ):n0} minutes.", "block" );
			return;
		}

		if ( !who.Can( Perm.Search ) )
		{
			Open( who, place );
			return;
		}

		if ( info.BustReward <= 0 ) return;

		who.Progress( "Shutting it down", 10, () =>
		{
			if ( !place.IsValid() || !place.Opens || !who.Can( Perm.Search ) ) return;

			who.AddBank( info.BustReward );
			who.Notify( $"Shut down. ${info.BustReward:n0} for good police work.", "gavel" );
			GameManager.Current.Dispatch( $"{place.Name} shut down {place.Area}", place.WorldPosition );
			HiddenPlaces.Shut( place );
		}, near: this );
	}
}

/// <summary>Keeps every hidden place stocked. All of it runs on the server.</summary>
public static class HiddenPlaces
{
	public readonly record struct Spot( Vector3 Position, bool Urban, string Area );

	sealed class Slot
	{
		public HiddenPlaceInfo Info { get; init; }
		public HiddenPlace Place { get; set; }
		public Vector3 LastPosition { get; set; }
		public bool HadPosition { get; set; }
		public bool Waited { get; set; }
		public RealTimeUntil Moves { get; set; }
	}

	static readonly Dictionary<string, HiddenPlaceInfo> All_ = new();
	static readonly List<Slot> Slots = new();
	static List<Spot> _spots;
	static RealTimeUntil _nextLook;

	public static IEnumerable<HiddenPlaceInfo> All => All_.Values;

	/// <summary>The ones that are out there now.</summary>
	public static IEnumerable<HiddenPlace> Active => Slots.Where( x => x.Place.IsValid() ).Select( x => x.Place );

	public static void Add( HiddenPlaceInfo place )
	{
		if ( place?.Build is null || string.IsNullOrWhiteSpace( place.Id ) )
		{
			Log.Warning( "[Serious] Skipped a hidden place with no Id or nothing to build" );
			return;
		}

		place.Name ??= place.Id;
		All_[place.Id] = place;
	}

	public static HiddenPlaceInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var place ) ? place : null;
	}

	public static void Clear() => All_.Clear();

	/// <summary>
	/// Server: finds the permanent ones, and puts the rest somewhere. A map with permanent ones is left as it was made:
	/// nothing else turns up in it unless serious.moving_places is on.
	/// </summary>
	public static void Start()
	{
		Slots.Clear();
		_spots = null;

		foreach ( var place in Game.ActiveScene.GetAll<HiddenPlace>().Where( x => x.Info is not null ).ToList() )
		{
			place.Permanent = true;
			place.Key = "map";
			place.Restock();
			Slots.Add( new Slot { Info = place.Info, Place = place, Moves = NextTime( place.Info ) } );
		}

		var permanent = Slots.Select( x => x.Info.Id ).ToHashSet();
		if ( permanent.Count > 0 && !Config.MovingPlaces ) return;

		foreach ( var info in All.Where( x => !permanent.Contains( x.Id ) ) )
		{
			for ( var i = 0; i < info.Count; i++ )
			{
				var slot = new Slot { Info = info };
				Slots.Add( slot );
				Relocate( slot );
			}
		}
	}

	/// <summary>Server: called every frame.</summary>
	public static void Update()
	{
		if ( !_nextLook ) return;
		_nextLook = 5;

		foreach ( var slot in Slots.ToList() )
		{
			if ( !slot.Moves ) continue;

			if ( slot.Place.IsValid() && (slot.Place.Permanent || !Config.MovingPlaces) )
			{
				slot.Moves = NextTime( slot.Info );
				slot.Place.Restock();
				Tell( $"Word is there's more at {slot.Info.Rumour}, {slot.Place.Area}." );
				continue;
			}

			// Don't pull it out from under someone who just found it, but don't wait forever either
			if ( !slot.Waited && slot.Place.IsValid() && Character.All.Any( x => x.HasCharacter && x.IsNear( slot.Place, 500 ) ) )
			{
				slot.Waited = true;
				slot.Moves = 180;
				continue;
			}

			Relocate( slot );
		}
	}

	/// <summary>Server: the police were here. It moves on, or stays shut for a while if it can't.</summary>
	public static void Shut( HiddenPlace place )
	{
		if ( !place.Permanent && Config.MovingPlaces )
		{
			Move( place );
			return;
		}

		place.Opens = Config.ShutMinutes * 60;
	}

	/// <summary>Server: moves one right now, or restocks and reopens it if it's part of the map.</summary>
	public static void Move( HiddenPlace place )
	{
		if ( Slots.FirstOrDefault( x => x.Place == place ) is { } slot )
			Renew( slot );
	}

	static void Renew( Slot slot )
	{
		if ( slot.Place.IsValid() && slot.Place.Permanent )
		{
			slot.Place.Opens = 0;
			slot.Place.Restock();
			slot.Moves = NextTime( slot.Info );
			return;
		}

		Relocate( slot );
	}

	/// <summary>Never the same minute twice, so nobody can set a watch by it.</summary>
	static float NextTime( HiddenPlaceInfo info ) => MathF.Max( 2, Config.MoveMinutes ) * 60 * info.Stay * Random.Shared.Float( 0.75f, 1.3f );

	/// <summary>Word gets round, to people who paid to hear it.</summary>
	static void Tell( string text )
	{
		foreach ( var who in Character.All.Where( x => x.Data is not null && x.HasItem( "burner_phone" ) ) )
			who.ReceiveText( "Unknown", text );
	}

	public static void MoveAll()
	{
		foreach ( var slot in Slots.ToList() )
			Renew( slot );
	}

	static void Relocate( Slot slot )
	{
		var first = !slot.HadPosition;

		if ( slot.Place.IsValid() )
			slot.Place.GameObject.Destroy();

		slot.Place = null;
		slot.Waited = false;

		slot.Moves = NextTime( slot.Info );

		var taken = Active.Select( x => x.WorldPosition ).ToList();
		var free = Spots().Where( x => taken.All( y => Vector3.DistanceBetween( x.Position, y ) > 500 ) )
			.Where( x => !slot.HadPosition || Vector3.DistanceBetween( x.Position, slot.LastPosition ) > 200 )
			.OrderBy( x => Random.Shared.Next() )
			.ToList();

		var pick = free.Where( x => x.Urban == slot.Info.Urban ).Concat( free ).Select( x => (Spot?)x ).FirstOrDefault( x => Fits( x.Value.Position ) );
		if ( pick is not { } spot ) return;

		slot.LastPosition = spot.Position;
		slot.HadPosition = true;

		var go = new GameObject( true, slot.Info.Name );
		go.WorldPosition = OnGround( spot.Position );
		go.WorldRotation = Rotation.FromYaw( Random.Shared.Next( 4 ) * 90 );

		var place = go.AddComponent<HiddenPlace>();
		place.PlaceId = slot.Info.Id;
		place.Key = Guid.NewGuid().ToString( "N" )[..8];
		place.Area = spot.Area;
		slot.Place = place;
		place.Restock();

		try
		{
			slot.Info.Build( place );
		}
		catch ( Exception e )
		{
			Log.Error( e, $"[Serious] {slot.Info.Id} couldn't be put together" );
		}

		go.NetworkSpawn( new NetworkSpawnOptions { OrphanedMode = NetworkOrphaned.Host, OwnerTransfer = OwnerTransfer.Fixed } );

		if ( !first )
			Tell( $"Word is {slot.Info.Rumour} has moved. Try {spot.Area}." );
	}

	// Where things can go -----------------------------------------------------------------------------------------

	/// <summary>
	/// The markers in the map if there are any, then the ones made for the starter city, and otherwise wherever there's
	/// open ground. So it works in a map nobody has prepared.
	/// </summary>
	public static List<Spot> Spots()
	{
		if ( _spots is not null ) return _spots;

		var markers = Game.ActiveScene?.GetAll<HiddenSpot>().Select( x => new Spot( x.WorldPosition, x.Urban, string.IsNullOrWhiteSpace( x.Area ) ? Describe( x.WorldPosition ) : x.Area ) ).ToList() ?? new();
		_spots = markers.Count >= 5 ? markers : Harlow.IsThisMap() ? markers.Concat( Harlow.HiddenSpots ).ToList() : markers.Concat( Search() ).ToList();
		return _spots;
	}

	static List<Spot> Search()
	{
		var found = new List<Spot>();
		var stations = Station.All.Where( x => x.GetComponentInParent<HiddenPlace>() is null ).ToList();
		if ( stations.Count == 0 ) return found;

		var low = stations.Min( x => x.WorldPosition.z ) - 120;
		var high = stations.Min( x => x.WorldPosition.z ) + 160;
		var box = BBox.FromPoints( stations.Select( x => x.WorldPosition ) );
		var random = new Random( 5 );

		// The seed is fixed, so a map always has the same spots and players can get to know them
		for ( var i = 0; i < 3000 && found.Count < 30; i++ )
		{
			var x = random.Float( box.Mins.x - 1500, box.Maxs.x + 1500 );
			var y = random.Float( box.Mins.y - 1500, box.Maxs.y + 1500 );
			var hit = Game.ActiveScene.Trace.Ray( new Vector3( x, y, high + 3000 ), new Vector3( x, y, low ) ).Run();

			// Coming down from the sky, so a roof is hit first and turned away for being too high up
			if ( !hit.Hit || hit.EndPosition.z > high || hit.Normal.z < 0.9f || !Fits( hit.EndPosition ) ) continue;
			if ( found.Any( z => Vector3.DistanceBetween( z.Position, hit.EndPosition ) < 600 ) ) continue;

			var nearest = stations.Min( z => Vector3.DistanceBetween( z.WorldPosition, hit.EndPosition ) );
			if ( nearest < 250 ) continue;

			found.Add( new Spot( hit.EndPosition, nearest < 900, Describe( hit.EndPosition ) ) );
		}

		return found;
	}

	static string Describe( Vector3 position )
	{
		var near = Station.All.Where( x => x.GetComponentInParent<HiddenPlace>() is null ).OrderBy( x => Vector3.DistanceBetween( x.WorldPosition, position ) ).FirstOrDefault();
		if ( !near.IsValid() ) return "somewhere quiet";

		var away = position - near.WorldPosition;
		var way = MathF.Abs( away.x ) > MathF.Abs( away.y ) ? (away.x > 0 ? "east" : "west") : (away.y > 0 ? "north" : "south");
		return $"{way} of {near.Title}";
	}

	static bool Fits( Vector3 position )
	{
		var from = position + Vector3.Up * 46;
		return !Game.ActiveScene.Trace.Ray( from, from + Vector3.Up * 20 ).Radius( 30 ).Run().StartedSolid;
	}

	static Vector3 OnGround( Vector3 position )
	{
		var hit = Game.ActiveScene.Trace.Ray( position + Vector3.Up * 60, position + Vector3.Down * 200 ).Run();
		return hit.Hit ? hit.EndPosition : position;
	}

	// For building them -------------------------------------------------------------------------------------------

	/// <summary>Puts a model in a hidden place. Positions are from its middle, on the ground.</summary>
	public static GameObject Prop( HiddenPlace place, string model, Vector3 position, float yaw = 0, bool solid = true )
	{
		var go = new GameObject( place.GameObject, true, "Prop" );
		go.LocalPosition = position;
		go.LocalRotation = Rotation.FromYaw( yaw );
		go.AddComponent<ModelRenderer>().Model = Model.Load( model );

		if ( solid )
		{
			var collider = go.AddComponent<ModelCollider>();
			collider.Model = Model.Load( model );
			collider.Static = true;
		}

		return go;
	}

	/// <summary>Puts a station in a hidden place: a box of this size that can be pressed.</summary>
	public static T Place<T>( HiddenPlace place, string name, string title, string icon, string hint, Vector3 position, Vector3 size ) where T : Station, new()
	{
		var go = new GameObject( place.GameObject, true, title );
		go.LocalPosition = position + Vector3.Up * size.z * 0.5f;

		var collider = go.AddComponent<BoxCollider>();
		collider.Scale = size;
		collider.Static = true;
		return Town.AddStation<T>( go, $"{place.PlaceId}_{place.Key}_{name}", title, icon, hint );
	}

	/// <summary>Somebody standing around. Only for looks: put a station in front of them, or around them.</summary>
	public static void Person( HiddenPlace place, Vector3 position, float yaw, params string[] outfit )
	{
		var go = new GameObject( place.GameObject, true, "Person" );
		go.LocalPosition = position;
		go.LocalRotation = Rotation.FromYaw( yaw );

		var clerk = go.AddComponent<Clerk>();
		clerk.Seed = Random.Shared.Next( 1000 );
		clerk.Outfit = outfit.ToList();
	}
}
