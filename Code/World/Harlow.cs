namespace Serious;

/// <summary>
/// Extras for the starter city. Its scene was made before some of the jobs were, so their stations are added here when
/// the game starts. Nothing in here happens in any other map, or for a job you've placed a duty station for yourself.
/// </summary>
public static class Harlow
{
	static readonly Vector3[] Bins =
	{
		new( -3100, 1130, 34 ), new( -1850, 1110, 34 ), new( -760, 1060, 34 ), new( 1930, 1000, 34 ),
		new( 2900, 1000, 34 ), new( -2750, -970, 34 ), new( 820, -900, 34 ), new( 1800, -950, 34 )
	};

	static readonly (Vector3 Position, string Title, string Doing, bool Fiddly)[] SiteTasks =
	{
		(new( 2320, -2015, 19 ), "Brick stack", "Laying bricks", false), (new( 2540, -2015, 19 ), "Rebar", "Tying rebar", false),
		(new( 2760, -2015, 19 ), "Loose beam", "Welding a beam", true), (new( 2320, -1785, 19 ), "Cement", "Pouring cement", false),
		(new( 2540, -1785, 19 ), "Junction box", "Wiring it up", true), (new( 2760, -1785, 19 ), "Timber", "Cutting timber", false)
	};

	/// <summary>Checked against the map: open ground that can be walked to.</summary>
	public static readonly List<HiddenPlaces.Spot> HiddenSpots = new()
	{
		new( new( -5747, 1764, 0 ), false, "in the trees past the west road" ),
		new( new( -5947, 837, 0 ), false, "in the trees past the west road" ),
		new( new( -4202, -946, 0 ), false, "just off the west road" ),
		new( new( 1029, 3203, 0 ), false, "in the woods up north" ),
		new( new( -2074, 3448, 0 ), false, "in the woods up north" ),
		new( new( -587, 3495, 0 ), false, "in the woods up north" ),
		new( new( -5483, 3792, 0 ), false, "out in the north west corner" ),
		new( new( -4487, 3685, 0 ), false, "out in the north west corner" ),
		new( new( 4588, 4150, 0 ), false, "in the north east woods" ),
		new( new( 5962, 2928, 0 ), false, "in the north east woods" ),
		new( new( 5604, 4157, 0 ), false, "in the north east woods" ),
		new( new( 4615, -1539, 0 ), false, "past the east road" ),
		new( new( 5266, 886, 0 ), false, "past the east road" ),
		new( new( 4760, -337, 0 ), false, "past the east road" ),
		new( new( -5446, -2623, 0 ), false, "in the south west woods" ),
		new( new( -4417, -3908, 0 ), false, "in the south west woods" ),
		new( new( -5600, -4224, 0 ), false, "in the south west woods" ),
		new( new( 1644, -3341, 0 ), false, "down by the south road" ),
		new( new( -1871, -3298, 0 ), false, "down by the south road" ),
		new( new( -68, -3107, 0 ), false, "down by the south road" ),
		new( new( 5464, -4019, 0 ), false, "out behind the scrapyard" ),
		new( new( 6030, -2883, 0 ), false, "out behind the scrapyard" ),

		new( new( -2430, 1130, 8 ), true, "behind City Hall" ),
		new( new( -1350, 1120, 8 ), true, "in the alley behind the bank" ),
		new( new( 2470, 1120, 8 ), true, "in the alley behind the 24/7" ),
		new( new( -2430, -1050, 8 ), true, "behind the dealership" ),
		new( new( 1150, -1050, 8 ), true, "in the alley behind the gun shop" ),
		new( new( 2350, -1050, 8 ), true, "in the alley by the city garage" ),
		new( new( -2050, -2240, 9 ), true, "at the south end of the park" ),
		new( new( -900, -1950, 9 ), true, "in the park" ),
		new( new( 700, -1700, 8 ), true, "between the containers in the works yard" ),
		new( new( 1450, -1750, 8 ), true, "between the sheds in the works yard" )
	};

	public static bool IsThisMap()
	{
		var depot = Station.Find( "courier_depot" );
		return depot.IsValid() && Vector3.DistanceBetween( depot.WorldPosition, new Vector3( -2950, -760, 30 ) ) < 100;
	}

	public static void AddMissing()
	{
		if ( !IsThisMap() ) return;

		if ( !HasJob( "sanitation" ) ) AddSanitation();
		if ( !HasJob( "taxi" ) ) AddTaxi();
		if ( !HasJob( "builder" ) ) AddSite();

		// Over the vault door that's painted on the back wall of the bank
		if ( !Station.All.OfType<VaultStation>().Any() )
			Town.AddStation<VaultStation>( Solid( "Vault", new Vector3( -900, 906, 66 ), new Vector3( 92, 12, 110 ) ), "vault_1", "Bank vault", "lock", "Locked, and very thick" );
	}

	static bool HasJob( string job ) => Station.All.OfType<DutyStation>().Any( x => x.JobId == job );

	static void AddSanitation()
	{
		// The white cabin and the big skip in the works yard, off the south road
		Duty( Solid( "Sanitation depot", new Vector3( 3210, -1339, 54 ), new Vector3( 48, 10, 84 ) ), "sanitation", "Sanitation depot", "delete" );
		Town.AddStation<TrashDumpStation>( Solid( "Dump", new Vector3( 3300, -1420, 24 ), new Vector3( 78, 170, 44 ) ), "trash_dump", "Skip", "delete_sweep", "Dump your load" );
		Garage( Post( new Vector3( 3110, -1330, 6 ), "metal_green" ), "sanitation", "Sanitation trucks", new Vector3( 2860, -1300, 14 ), 180 );

		for ( var i = 0; i < Bins.Length; i++ )
			Town.AddStation<TrashBinStation>( Solid( "Bins", Bins[i], new Vector3( 86, 56, 62 ) ), $"trash_{i + 1}", "Dumpster", "delete", "Empty it" );
	}

	static void AddTaxi()
	{
		// Beside the public garage
		Duty( Post( new Vector3( 3050, -322, 6 ), "orange" ), "taxi", "Harlow Cabs", "local_taxi" );
		Garage( Post( new Vector3( 3100, -322, 6 ), "metal_dark" ), "taxi", "Cab rank", new Vector3( 2850, -130, 8 ), 0 );
	}

	static void AddSite()
	{
		Duty( Post( new Vector3( 2620, -1530, 7 ), "orange" ), "builder", "Site foreman's board", "construction" );

		for ( var i = 0; i < SiteTasks.Length; i++ )
		{
			var task = SiteTasks[i];
			var go = Solid( task.Title, task.Position + Vector3.Up * 14, new Vector3( 70, 78, 28 ) );
			Look( go, "models/sbox/warehouse/wooden_pallet/pallet.vmdl", Vector3.Down * 14 );
			Look( go, i % 2 == 0 ? "models/sbox/warehouse/cardboard_carton_01/cardboard_carton_01.vmdl" : "models/sbox/industrial/gas_cylinder_tall/gas_cylinder_tall.vmdl", i % 2 == 0 ? Vector3.Up * 6 : Vector3.Down * 5 );

			var station = Town.AddStation<SiteTaskStation>( go, $"site_{i + 1}", task.Title, "construction", task.Doing );
			station.Doing = task.Doing;
			station.Fiddly = task.Fiddly;
		}
	}

	static void Duty( GameObject go, string job, string title, string icon )
	{
		Town.AddStation<DutyStation>( go, $"duty_{job}", title, icon, "Work here" ).JobId = job;
	}

	static void Garage( GameObject go, string job, string title, Vector3 spawn, float yaw )
	{
		var garage = Town.AddStation<GarageStation>( go, $"garage_{job}", title, "garage", "Staff vehicles" );
		garage.JobId = job;
		garage.SpawnPosition = spawn;
		garage.SpawnYaw = yaw;
	}

	/// <summary>A waist-high box to press E at.</summary>
	static GameObject Post( Vector3 ground, string material )
	{
		var size = new Vector3( 26, 26, 48 );
		var go = Solid( "Post", ground + Vector3.Up * 24, size );

		var box = Child( go );
		box.LocalScale = size / 50f;
		var renderer = box.AddComponent<ModelRenderer>();
		renderer.Model = Model.Load( "models/dev/box.vmdl" );
		renderer.MaterialOverride = Material.Load( $"materials/serious/{material}.vmat" );
		return go;
	}

	static void Look( GameObject parent, string model, Vector3 position )
	{
		var go = Child( parent );
		go.LocalPosition = position;
		go.AddComponent<ModelRenderer>().Model = Model.Load( model );
	}

	static GameObject Child( GameObject parent )
	{
		var go = new GameObject( parent, true, "Look" );
		go.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
		return go;
	}

	/// <summary>Every machine makes its own, so none of these go over the network.</summary>
	static GameObject Solid( string name, Vector3 position, Vector3 size )
	{
		var go = new GameObject( true, name );
		go.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
		go.NetworkMode = NetworkMode.Never;
		go.WorldPosition = position;

		var collider = go.AddComponent<BoxCollider>();
		collider.Scale = size;
		collider.Static = true;
		return go;
	}
}
