namespace Serious;

/// <summary>What's where in the starter map. North is up the Y axis and east is up the X axis.</summary>
public sealed partial class Town
{
	sealed record Home( string Id, string Address, float X, int Price );

	static readonly Home[] Homes =
	{
		new( "home_1", "1 North Road", -3000, 18000 ),
		new( "home_2", "2 North Road", -2100, 15000 ),
		new( "home_3", "3 North Road", -1200, 15000 ),
		new( "home_4", "4 North Road", 1200, 16000 ),
		new( "home_5", "5 North Road", 2100, 16000 ),
		new( "home_6", "6 North Road", 3000, 22000 )
	};

	const float HomeY = 1990;
	const float HomeWidth = 420;
	const float HomeDepth = 380;

	/// <summary>Places a parked car can appear, and which way it points.</summary>
	static readonly (Vector3 Position, float Yaw)[] ParkingSpots =
	{
		(new Vector3( -2150, 150, 8 ), 180), (new Vector3( -1300, 150, 8 ), 180), (new Vector3( 1450, 150, 8 ), 180),
		(new Vector3( 2450, 150, 8 ), 180), (new Vector3( -2300, -150, 8 ), 0), (new Vector3( 1250, -150, 8 ), 0),
		(new Vector3( 2250, -150, 8 ), 0), (new Vector3( -150, 1300, 8 ), 270), (new Vector3( 150, -1500, 8 ), 90)
	};

	readonly List<Vehicle> _parked = new();

	void Build()
	{
		_root = new GameObject( GameObject, true, "Town" );
		_root.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
		_root.NetworkMode = NetworkMode.Never;

		BuildGround();
		BuildNorthSide();
		BuildSouthSide();
		BuildHomes();
		BuildOutskirts();
		BuildLobby();
	}

	void BuildGround()
	{
		Box( new Vector3( 0, 0, -32 ), new Vector3( 13000, 9000, 60 ), Grass, name: "Ground" );

		// Two main roads that cross in the middle, and a ring around the edge
		Road( new Vector2( 0, 0 ), new Vector2( 7600, 400 ) );
		Road( new Vector2( 0, 1500 ), new Vector2( 400, 2600 ) );
		Road( new Vector2( 0, -1500 ), new Vector2( 400, 2600 ) );
		Road( new Vector2( 0, 2600 ), new Vector2( 8000, 400 ) );
		Road( new Vector2( 0, -2600 ), new Vector2( 8000, 400 ) );
		Road( new Vector2( -3800, 0 ), new Vector2( 400, 5600 ) );
		Road( new Vector2( 3800, 0 ), new Vector2( 400, 5600 ) );

		// Pavement along the main street
		foreach ( var side in new[] { -1, 1 } )
		{
			Box( new Vector3( -1900, side * 260, 1 ), new Vector3( 3400, 120, 6 ), Pavement, name: "Pavement" );
			Box( new Vector3( 1900, side * 260, 1 ), new Vector3( 3400, 120, 6 ), Pavement, name: "Pavement" );
		}

		for ( var x = -3450; x <= 3450; x += 220 )
		{
			if ( Math.Abs( x ) < 260 ) continue;
			Box( new Vector3( x, 0, 1.2f ), new Vector3( 90, 8, 1 ), Paint, false, "Road marking" );
		}

		for ( var y = -2300; y <= 2300; y += 220 )
		{
			if ( Math.Abs( y ) < 260 ) continue;
			Box( new Vector3( 0, y, 1.3f ), new Vector3( 8, 90, 1 ), Paint, false, "Road marking" );
		}

		for ( var x = -3200; x <= 3200; x += 800 )
		{
			if ( x == 0 ) continue;
			StreetLight( new Vector3( x, 212, 4 ), -1 );
			StreetLight( new Vector3( x + 400, -212, 4 ), 1 );
		}

		// Walls at the edge of the world, so nobody drives off it
		Box( new Vector3( 0, 4490, 100 ), new Vector3( 13000, 20, 260 ), Concrete, name: "Edge" );
		Box( new Vector3( 0, -4490, 100 ), new Vector3( 13000, 20, 260 ), Concrete, name: "Edge" );
		Box( new Vector3( 6490, 0, 100 ), new Vector3( 20, 9000, 260 ), Concrete, name: "Edge" );
		Box( new Vector3( -6490, 0, 100 ), new Vector3( 20, 9000, 260 ), Concrete, name: "Edge" );
	}

	void Road( Vector2 center, Vector2 size )
	{
		// Wide roads and tall roads sit a hair apart in height, so they don't flicker where they cross
		var lift = size.x > size.y ? 0f : 0.3f;
		Box( new Vector3( center.x, center.y, -1.5f + lift ), new Vector3( size.x, size.y, 4 ), Asphalt, name: "Road" );
	}

	void StreetLight( Vector3 position, int side )
	{
		Box( position + Vector3.Up * 90, new Vector3( 6, 6, 180 ), Steel, name: "Lamp post" );
		Box( position + new Vector3( 0, side * 30, 178 ), new Vector3( 6, 66, 5 ), Steel, false, "Lamp arm" );
		Box( position + new Vector3( 0, side * 58, 173 ), new Vector3( 12, 24, 5 ), new Color( 1.8f, 1.6f, 1.2f ), false, "Lamp head" );
	}

	void BuildNorthSide()
	{
		// Hospital
		Building( "HOSPITAL", new Vector2( -3000, 700 ), new Vector2( 900, 700 ), -1, new Color( 0.62f, 0.66f, 0.68f ), 130 );
		Counter<ClinicStation>( "clinic", "Hospital reception", "local_hospital", $"Treatment, ${ClinicStation.Price}", new Vector3( -3000, 760, 4 ), new Vector3( 220, 40, 42 ), new Color( 0.7f, 0.75f, 0.78f ) );
		Duty( "duty_paramedic", "paramedic", "Paramedic lockers", new Vector3( -3380, 900, 4 ) );
		Shop( "ems_supplies", "ems", "Medical supplies", new Vector3( -2620, 940, 4 ) );
		JobGarage( "garage_ems", "paramedic", "Ambulance bay", new Vector3( -2480, 330, 4 ), new Vector3( -2560, 130, 8 ), 180 );
		for ( var i = 0; i < 4; i++ )
			Bed( new Vector3( -3300 + i * 170, 1000, 4 ) );

		// City Hall
		Building( "CITY HALL", new Vector2( -1900, 680 ), new Vector2( 820, 660 ), -1, new Color( 0.58f, 0.52f, 0.42f ), 130 );
		Counter<JobCenterStation>( "job_center", "Job center", "badge", "Find work", new Vector3( -2040, 780, 4 ), new Vector3( 200, 40, 42 ), Wood );
		Shop( "licenses", "city_hall", "Licenses", new Vector3( -1760, 780, 4 ) );

		// Bank
		Building( "BANK", new Vector2( -900, 640 ), new Vector2( 640, 580 ), -1, new Color( 0.36f, 0.42f, 0.4f ), 110 );
		Counter<BankStation>( "bank_1", "Bank teller", "account_balance", "Deposit and withdraw", new Vector3( -900, 760, 4 ), new Vector3( 320, 40, 44 ), Wood );

		// Police station
		Building( "POLICE", new Vector2( 900, 760 ), new Vector2( 960, 820 ), -1, new Color( 0.24f, 0.31f, 0.42f ), 130 );
		Duty( "duty_police", "police", "Police lockers", new Vector3( 500, 560, 4 ) );
		Shop( "armory", "police_armory", "Armory", new Vector3( 1290, 560, 4 ) );
		JobGarage( "garage_police", "police", "Police garage", new Vector3( 1460, 330, 4 ), new Vector3( 1180, 130, 8 ), 180 );
		Box( new Vector3( 900, 780, 25 ), new Vector3( 260, 46, 42 ), Wood, name: "Front desk" );
		BuildCells();

		// Convenience store
		Building( "24/7 STORE", new Vector2( 1950, 620 ), new Vector2( 620, 540 ), -1, new Color( 0.5f, 0.27f, 0.2f ), 100 );
		Shop( "store_1", "convenience", "Store counter", new Vector3( 1850, 760, 4 ) );
		Register( "register_1", "the 24/7 store", new Vector3( 2010, 760, 4 ) );
		Shelf( new Vector3( 1800, 560, 4 ) );
		Shelf( new Vector3( 2100, 560, 4 ) );

		// Hardware store
		Building( "HARDWARE", new Vector2( 2900, 620 ), new Vector2( 680, 540 ), -1, new Color( 0.46f, 0.36f, 0.16f ), 100 );
		Shop( "hardware", "hardware", "Hardware counter", new Vector3( 2800, 760, 4 ) );
		Register( "register_2", "the hardware store", new Vector3( 2980, 760, 4 ) );
		Shelf( new Vector3( 2720, 560, 4 ) );
		Shelf( new Vector3( 3060, 560, 4 ) );
	}

	void BuildSouthSide()
	{
		// Courier depot
		Building( "COURIER DEPOT", new Vector2( -2950, -640 ), new Vector2( 760, 580 ), 1, new Color( 0.4f, 0.32f, 0.22f ), 130 );
		Duty( "duty_courier", "courier", "Courier lockers", new Vector3( -3220, -560, 4 ) );
		Counter<CourierDepotStation>( "courier_depot", "Parcel desk", "package_2", "Collect a parcel", new Vector3( -2950, -760, 4 ), new Vector3( 220, 44, 42 ), Wood );
		Prop( "models/citizen_props/cardboardbox01.vmdl", new Vector3( -2720, -800, 4 ), 20 );
		Prop( "models/citizen_props/crate01.vmdl", new Vector3( -2660, -720, 4 ), 75 );

		// Dealership
		Building( "CAR DEALERSHIP", new Vector2( -1850, -660 ), new Vector2( 900, 620 ), 1, new Color( 0.52f, 0.54f, 0.56f ), 160 );
		Counter<DealershipStation>( "dealership", "Car sales", "directions_car", "Buy a vehicle", new Vector3( -1850, -760, 4 ), new Vector3( 220, 44, 42 ), Steel );

		// Mechanic
		Building( "MECHANIC", new Vector2( -800, -660 ), new Vector2( 760, 620 ), 1, new Color( 0.36f, 0.2f, 0.15f ), 240, -140, 120 );
		Duty( "duty_mechanic", "mechanic", "Mechanic lockers", new Vector3( -500, -520, 4 ) );
		Counter<WorkshopStation>( "workbench", "Workbench", "build", "Rebuild parts for pay", new Vector3( -640, -880, 4 ), new Vector3( 260, 50, 40 ), Steel );

		// Gun shop
		Building( "GUN SHOP", new Vector2( 720, -580 ), new Vector2( 520, 460 ), 1, new Color( 0.25f, 0.27f, 0.22f ), 96 );
		Shop( "gun_shop", "guns", "Gun counter", new Vector3( 720, -700, 4 ) );

		// Diner
		Building( "DINER", new Vector2( 1650, -620 ), new Vector2( 660, 540 ), 1, new Color( 0.55f, 0.18f, 0.18f ), 100 );
		Shop( "diner", "diner", "Diner counter", new Vector3( 1560, -760, 4 ) );
		Register( "register_3", "the diner", new Vector3( 1740, -760, 4 ) );
		Prop( "models/citizen_props/chair02.vmdl", new Vector3( 1450, -520, 4 ), 90 );
		Prop( "models/citizen_props/chair02.vmdl", new Vector3( 1840, -520, 4 ), 200 );

		// Public garage
		Building( "PUBLIC GARAGE", new Vector2( 2850, -660 ), new Vector2( 820, 620 ), 1, new Color( 0.38f, 0.39f, 0.42f ), 260, 0, 120 );
		var desk = Box( new Vector3( 2560, -300, 28 ), new Vector3( 40, 40, 48 ), new Color( 0.15f, 0.35f, 0.5f ), name: "Public garage" );
		var garage = AddStation<GarageStation>( desk, "garage_public", "Public garage", "garage", "Your vehicles" );
		garage.SpawnPosition = new Vector3( 2850, -130, 8 );
		garage.SpawnYaw = 0;

		// Cash machines on the street
		Atm( "atm_1", new Vector3( -1380, 300, 4 ) );
		Atm( "atm_2", new Vector3( 2360, 300, 4 ) );
		Atm( "atm_3", new Vector3( 1140, -300, 4 ) );
	}

	void BuildCells()
	{
		// Four closed cells across the back of the police station. The only way in or out is being sent.
		var wall = new Color( 0.3f, 0.32f, 0.34f );
		Box( new Vector3( 900, 985, 148 ), new Vector3( 936, 6, 8 ), Steel, name: "Bar rail" );
		Box( new Vector3( 900, 985, 6 ), new Vector3( 936, 6, 8 ), Steel, name: "Bar rail" );

		for ( var x = 440; x <= 1360; x += 18 )
			Box( new Vector3( x, 985, 77 ), new Vector3( 3, 3, 140 ), Steel, false, "Bar" );

		// One solid pane behind the bars is cheaper than fifty little colliders
		var block = Box( new Vector3( 900, 985, 75 ), new Vector3( 936, 6, 150 ), Color.White, name: "Bars" );
		block.GetComponent<ModelRenderer>().Enabled = false;

		foreach ( var x in new[] { 670, 890, 1110 } )
			Box( new Vector3( x, 1072, 75 ), new Vector3( 10, 170, 150 ), wall, name: "Cell wall" );

		foreach ( var cell in Cells )
			Box( new Vector3( cell.x - 60, 1130, 14 ), new Vector3( 80, 40, 20 ), Concrete, name: "Bunk" );
	}

	void BuildHomes()
	{
		var colors = new[]
		{
			new Color( 0.5f, 0.46f, 0.38f ), new Color( 0.36f, 0.42f, 0.46f ), new Color( 0.5f, 0.34f, 0.28f ),
			new Color( 0.4f, 0.45f, 0.34f ), new Color( 0.55f, 0.5f, 0.44f ), new Color( 0.32f, 0.33f, 0.4f )
		};

		for ( var i = 0; i < Homes.Length; i++ )
		{
			var home = Homes[i];
			Building( "", new Vector2( home.X, HomeY ), new Vector2( HomeWidth, HomeDepth ), 1, colors[i], 60, 0, 96 );
			Sign( home.Address, new Vector3( home.X, HomeY + HomeDepth * 0.5f + 14, 124 ), 14 );
			Bed( new Vector3( home.X - 130, HomeY - 110, 4 ) );

			var chest = Box( new Vector3( home.X + 130, HomeY - 130, 20 ), new Vector3( 70, 34, 32 ), Wood, name: "Stash" );
			AddStation<StashStation>( chest, $"stash_{home.Id}", "Stash", "inventory_2", "Your storage at home" ).PropertyId = home.Id;

			// The mailbox by the path is where parcels go
			var mailbox = Box( new Vector3( home.X + 90, HomeY + HomeDepth * 0.5f + 60, 24 ), new Vector3( 14, 22, 44 ), new Color( 0.12f, 0.2f, 0.45f ), name: "Mailbox" );
			AddStation<DeliveryStation>( mailbox, $"mail_{home.Id}", home.Address, "markunread_mailbox", "Deliver a parcel" );
			Box( new Vector3( home.X, HomeY + HomeDepth * 0.5f + 105, 0 ), new Vector3( 80, 210, 6 ), Pavement, name: "Path" );
		}

		// A few businesses take deliveries too
		Delivery( "mail_diner", "the diner", new Vector3( 1980, -330, 4 ) );
		Delivery( "mail_hospital", "the hospital", new Vector3( -3440, 330, 4 ) );
		Delivery( "mail_gun", "the gun shop", new Vector3( 1000, -330, 4 ) );
	}

	void BuildOutskirts()
	{
		// The places that aren't on any sign
		Building( "", new Vector2( 5000, -3300 ), new Vector2( 760, 620 ), 1, new Color( 0.2f, 0.17f, 0.15f ), 260, 0, 120 );
		Counter<ChopShopStation>( "chop_shop", "Scrapper", "car_crash", "He doesn't ask questions", new Vector3( 5260, -3460, 4 ), new Vector3( 120, 40, 42 ), Steel );
		Road( new Vector2( 4500, -2600 ), new Vector2( 1100, 300 ) );
		Road( new Vector2( 5000, -2760 ), new Vector2( 300, 620 ) );

		Building( "", new Vector2( -5000, 3300 ), new Vector2( 420, 380 ), -1, new Color( 0.18f, 0.18f, 0.2f ), 80 );
		Counter<FenceStation>( "fence", "Man in a coat", "payments", "Buys marked bills at 75%", new Vector3( -5000, 3380, 4 ), new Vector3( 140, 40, 42 ), Wood );
		Shop( "back_room", "black_market", "Back room", new Vector3( -5130, 3380, 4 ), 60 );
		Road( new Vector2( -4500, 2600 ), new Vector2( 1100, 300 ) );

		// Trees, to break up the grass
		var random = new Random( 7 );
		for ( var i = 0; i < 70; i++ )
		{
			var x = random.Next( -6300, 6300 );
			var y = random.Next( -4300, 4300 );

			// Only outside the ring road, and not on top of the two places above
			if ( Math.Abs( x ) < 4150 && Math.Abs( y ) < 2950 ) continue;
			if ( (x > 4000 && y < -2300) || (x < -4000 && y > 2300) ) continue;

			var height = random.Next( 150, 260 );
			Box( new Vector3( x, y, height * 0.25f ), new Vector3( 16, 16, height * 0.5f ), Wood, name: "Trunk" );
			Box( new Vector3( x, y, height * 0.62f ), new Vector3( 110, 110, height * 0.45f ), new Color( 0.08f, 0.17f, 0.06f ), false, "Leaves" );
			Box( new Vector3( x, y, height * 0.92f ), new Vector3( 70, 70, height * 0.28f ), new Color( 0.1f, 0.21f, 0.07f ), false, "Leaves" );
		}
	}

	/// <summary>A floor far below the map for people on the character screen to stand on.</summary>
	void BuildLobby()
	{
		Box( new Vector3( 0, 0, -2020 ), new Vector3( 800, 800, 40 ), Concrete, name: "Lobby" );
	}

	// Furniture ---------------------------------------------------------------------------------------------------

	void Shop( string id, string shopId, string title, Vector3 position, float width = 130 )
	{
		var free = !string.IsNullOrEmpty( Shops.Get( shopId )?.Job );
		Counter<ShopStation>( id, title, "storefront", free ? "Staff only" : "Buy things", position, new Vector3( width, 40, 42 ), Wood ).ShopId = shopId;
	}

	void Duty( string id, string jobId, string title, Vector3 position )
	{
		var locker = Box( position + Vector3.Up * 40, new Vector3( 90, 30, 80 ), Steel, name: title );
		AddStation<DutyStation>( locker, id, title, "checkroom", "Clock in or out" ).JobId = jobId;
	}

	void Register( string id, string title, Vector3 position )
	{
		var till = Box( position + Vector3.Up * 26, new Vector3( 46, 40, 52 ), new Color( 0.15f, 0.15f, 0.16f ), name: "Register" );
		AddStation<RegisterStation>( till, id, title, "point_of_sale", "Rob the register" );
	}

	void JobGarage( string id, string jobId, string title, Vector3 position, Vector3 spawn, float yaw )
	{
		var post = Box( position + Vector3.Up * 24, new Vector3( 34, 34, 48 ), new Color( 0.15f, 0.35f, 0.5f ), name: title );
		var garage = AddStation<GarageStation>( post, id, title, "garage", "Staff vehicles" );
		garage.JobId = jobId;
		garage.SpawnPosition = spawn;
		garage.SpawnYaw = yaw;
	}

	void Atm( string id, Vector3 position )
	{
		var machine = Box( position + Vector3.Up * 34, new Vector3( 36, 24, 68 ), new Color( 0.1f, 0.3f, 0.22f ), name: "ATM" );
		Sign( "ATM", position + Vector3.Up * 80, 14 );
		AddStation<BankStation>( machine, id, "Cash machine", "atm", "Deposit and withdraw" );
	}

	void Delivery( string id, string title, Vector3 position )
	{
		var box = Box( position + Vector3.Up * 24, new Vector3( 26, 26, 48 ), new Color( 0.12f, 0.2f, 0.45f ), name: "Delivery box" );
		AddStation<DeliveryStation>( box, id, title, "markunread_mailbox", "Deliver a parcel" );
	}

	void Bed( Vector3 position )
	{
		Box( position + Vector3.Up * 12, new Vector3( 46, 86, 16 ), Steel, name: "Bed" );
		Box( position + Vector3.Up * 23, new Vector3( 44, 84, 8 ), new Color( 0.75f, 0.76f, 0.78f ), name: "Mattress" );
	}

	void Shelf( Vector3 position )
	{
		Box( position + Vector3.Up * 36, new Vector3( 120, 26, 72 ), new Color( 0.45f, 0.44f, 0.4f ), name: "Shelf" );

		for ( var i = 0; i < 6; i++ )
		{
			var color = new ColorHsv( i * 57 % 360, 0.55f, 0.55f );
			Box( position + new Vector3( -48 + i * 19, -15, 52 ), new Vector3( 14, 8, 16 ), color, false, "Goods" );
			Box( position + new Vector3( -48 + i * 19, -15, 28 ), new Vector3( 14, 8, 16 ), color, false, "Goods" );
		}
	}

	// Things the server puts in the world -------------------------------------------------------------------------

	/// <summary>Server: puts a front door on every home, with the owner from the save.</summary>
	public void SpawnDoors( CityData city )
	{
		foreach ( var home in Homes )
		{
			var go = new GameObject( true, home.Address );
			go.WorldPosition = new Vector3( home.X - 29, HomeY + HomeDepth * 0.5f - WallThickness * 0.5f, 4 );

			var leaf = new GameObject( go, true, "Leaf" );
			var panel = new GameObject( leaf, true, "Panel" );
			panel.LocalPosition = new Vector3( 29, 0, 46 );
			panel.LocalScale = new Vector3( 58, 5, 92 ) / 50f;

			var renderer = panel.AddComponent<ModelRenderer>();
			renderer.Model = Model.Load( "models/dev/box.vmdl" );
			renderer.MaterialOverride = Material.Load( Flat );
			renderer.Tint = new Color( 0.35f, 0.2f, 0.12f );
			panel.AddComponent<BoxCollider>().Scale = 50;

			var door = go.AddComponent<PropertyDoor>();
			door.PropertyId = home.Id;
			door.Address = home.Address;
			door.Price = home.Price;
			door.OwnerId = city.Properties.TryGetValue( home.Id, out var owner ) ? owner : "";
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

		foreach ( var spot in ParkingSpots.OrderBy( x => Random.Shared.Next() ) )
		{
			if ( _parked.Count >= 6 ) return;
			if ( Vehicle.Nearest( spot.Position, 260 ).IsValid() ) continue;

			// Not right in front of somebody
			if ( Character.All.Any( x => x.HasCharacter && Vector3.DistanceBetween( x.WorldPosition, spot.Position ) < 900 ) && _parked.Count > 2 ) continue;

			var car = Vehicle.Spawn( models[Random.Shared.Next( models.Count )].Id, spot.Position, spot.Yaw );
			if ( !car.IsValid() ) continue;

			car.IsLocked = true;
			car.Paint = new ColorHsv( Random.Shared.Next( 360 ), Random.Shared.Float( 0.05f, 0.6f ), Random.Shared.Float( 0.15f, 0.7f ) );
			_parked.Add( car );
		}
	}
}
