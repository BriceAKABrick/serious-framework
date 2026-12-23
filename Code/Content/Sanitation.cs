namespace Serious;

/// <summary>
/// Trash collection, a job anyone can walk in and take. It's all in this one file, so it's a good example of a complete
/// job: the job itself, its truck, its item, and the two kinds of station it needs.
/// </summary>
public sealed class Sanitation : SeriousContent
{
	public const int PayPerBag = 24;

	public override int Order => 1;

	public override void Register()
	{
		Jobs.Add( new JobInfo
		{
			Id = "sanitation",
			Name = "Trash collector",
			Description = "Empty the bins behind the shops, and dump it all at the depot. Paid by the bag.",
			Icon = "delete",
			Color = new Color( 0.55f, 0.75f, 0.4f ),
			Permissions = new() { "trash" },
			Uniform = new() { "models/clothing/jacket/puffer_gilet/puffer_gilet_orange.clothing" },
			Vehicles = new() { "garbage_truck" }
		} );

		VehicleModels.Add( new VehicleModel
		{
			Id = "garbage_truck",
			Name = "Garbage Truck",
			Color = new Color( 0.2f, 0.36f, 0.26f ),
			Size = new Vector3( 230, 88, 96 ),
			TopSpeed = 58,
			Acceleration = 9,
			Health = 1800,
			Van = true
		} );

		Items.Add( new ItemInfo
		{
			Id = "trash_bag",
			Name = "Trash bag",
			Description = "Take it to the sanitation depot.",
			Icon = "delete",
			Weight = 7,
			MaxStack = 1,
			Model = "models/citizen_props/trashbag02.vmdl"
		} );
	}
}

/// <summary>Bins to empty. Bags go in the truck if it's close, or else in your hands.</summary>
public sealed class TrashBinStation : Station
{
	[Property] public float RefillSeconds { get; set; } = 180;

	/// <summary>How many bags a truck holds.</summary>
	public const int TruckHolds = 12;

	TimeUntil _full = 0;

	static Vehicle TruckNear( Character who ) => Vehicle.Nearest( who.WorldPosition, 650, x => x.OwnerId == $"sanitation:{who.CharacterId}" );

	public override void OnUse( Character who )
	{
		if ( !who.Can( "trash" ) )
		{
			who.Notify( "It smells about right", "delete" );
			return;
		}

		if ( !_full )
		{
			who.Notify( "This one's empty. Try another.", "schedule" );
			return;
		}

		who.Progress( "Hauling out the trash", 4, () =>
		{
			if ( !_full || !who.Can( "trash" ) ) return;

			var truck = TruckNear( who );
			if ( truck.IsValid() && truck.Load < TruckHolds )
			{
				truck.Load++;
				who.Notify( $"In the truck: {truck.Load} of {TruckHolds}", "delete" );
			}
			else if ( who.GiveItem( "trash_bag", 1, Character.IssuedMeta ) )
			{
				who.Notify( "You've got the bag. Bring the truck closer to load it straight in.", "delete" );
			}
			else
			{
				who.Notify( "You can't carry another. Go and dump what you have.", "error" );
				return;
			}

			_full = RefillSeconds;
		}, near: this );
	}
}

/// <summary>Where the bags go, and where you get paid.</summary>
public sealed class TrashDumpStation : Station
{
	public override void OnUse( Character who )
	{
		var truck = Vehicle.Nearest( WorldPosition, 700, x => x.OwnerId == $"sanitation:{who.CharacterId}" );
		var bags = who.CountItem( "trash_bag" );
		var loaded = truck.IsValid() ? truck.Load : 0;

		if ( !who.Can( "trash" ) || bags + loaded == 0 )
		{
			who.Notify( who.Can( "trash" ) ? "You have nothing to dump" : "This is for sanitation workers on duty", "error" );
			return;
		}

		who.Progress( "Dumping the load", 3 + loaded * 0.4f, () =>
		{
			var count = who.CountItem( "trash_bag" );
			if ( count > 0 ) who.TakeItem( "trash_bag", count );

			if ( truck.IsValid() && truck.OwnerId == $"sanitation:{who.CharacterId}" )
			{
				count += truck.Load;
				truck.Load = 0;
			}

			if ( count == 0 ) return;
			who.AddCash( count * Sanitation.PayPerBag );
			who.Notify( $"{count} bags dumped. You were paid ${count * Sanitation.PayPerBag:n0}.", "payments" );
		}, near: this );
	}
}

/// <summary>
/// Puts the sanitation stations into the starter city, which was made before the job was. It does nothing in any other
/// map, or once you've placed a duty station for the job yourself.
/// </summary>
public static class HarlowSanitation
{
	static readonly Vector3[] Bins =
	{
		new( -3100, 1130, 34 ), new( -1850, 1110, 34 ), new( -760, 1060, 34 ), new( 1930, 1000, 34 ),
		new( 2900, 1000, 34 ), new( -2750, -970, 34 ), new( 820, -900, 34 ), new( 1800, -950, 34 )
	};

	public static void AddIfMissing()
	{
		var stations = Station.All.ToList();
		if ( stations.OfType<DutyStation>().Any( x => x.JobId == "sanitation" ) ) return;

		var depot = stations.FirstOrDefault( x => x.StationId == "courier_depot" );
		if ( depot is null || Vector3.DistanceBetween( depot.WorldPosition, new Vector3( -2950, -760, 30 ) ) > 100 ) return;

		// The white cabin and the big skip in the works yard, off the south road
		var duty = Town.AddStation<DutyStation>( Solid( "Sanitation depot", new Vector3( 3210, -1339, 54 ), new Vector3( 48, 10, 84 ) ), "duty_sanitation", "Sanitation depot", "delete", "Trash collection work" );
		duty.JobId = "sanitation";
		Town.AddStation<TrashDumpStation>( Solid( "Dump", new Vector3( 3300, -1420, 24 ), new Vector3( 78, 170, 44 ) ), "trash_dump", "Skip", "delete_sweep", "Dump your load" );

		var post = Solid( "Sanitation trucks", new Vector3( 3110, -1330, 30 ), new Vector3( 26, 26, 48 ) );
		var box = new GameObject( post, true, "Box" );
		box.LocalScale = new Vector3( 24, 24, 48 ) / 50f;
		var renderer = box.AddComponent<ModelRenderer>();
		renderer.Model = Model.Load( "models/dev/box.vmdl" );
		renderer.MaterialOverride = Material.Load( "materials/serious/metal_green.vmat" );

		var garage = Town.AddStation<GarageStation>( post, "garage_sanitation", "Sanitation trucks", "garage", "Staff vehicles" );
		garage.JobId = "sanitation";
		garage.SpawnPosition = new Vector3( 2860, -1300, 14 );
		garage.SpawnYaw = 180;

		for ( var i = 0; i < Bins.Length; i++ )
			Town.AddStation<TrashBinStation>( Solid( "Bins", Bins[i], new Vector3( 86, 56, 62 ) ), $"trash_{i + 1}", "Dumpster", "delete", "Empty it" );
	}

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
