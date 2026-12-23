namespace Serious;

/// <summary>Honest work anyone can walk into: driving a cab, building, and searching for things people have lost.</summary>
public sealed class LegalWork : SeriousContent
{
	// After the businesses, because it adds to what the hardware store sells
	public override int Order => 2;

	public override void Register()
	{
		Skills.Add( new SkillInfo { Id = "driving", Name = "Driving", Icon = "local_taxi", Description = "Passengers tip more." } );
		Skills.Add( new SkillInfo { Id = "building", Name = "Building", Icon = "construction", Description = "Paid more for every task on site." } );

		// Cabs
		Jobs.Add( new JobInfo
		{
			Id = "taxi",
			Name = "Cab driver",
			Description = "Take a cab out, and fares come over the radio. Drive well and they tip.",
			Icon = "local_taxi",
			Color = new Color( 0.98f, 0.8f, 0.25f ),
			Permissions = new() { "taxi", Perm.Bill },
			Vehicles = new() { "cab" }
		} );

		VehicleModels.Add( new VehicleModel { Id = "cab", Name = "City Cab", Color = new Color( 0.92f, 0.68f, 0.08f ), TopSpeed = 86, Acceleration = 16, Health = 1100, Wheels = "wheel_steel", Plates = new Vector4( 93.1f, 20.4f, 93.2f, 26.6f ) } );
		Hooks.EverySecond.Add( TaxiRadio.Update );
		Hooks.DutyChanged.Add( TaxiRadio.Stop );
		Hooks.CharacterLeaving.Add( TaxiRadio.Stop );

		// The building site
		Jobs.Add( new JobInfo
		{
			Id = "builder",
			Name = "Construction worker",
			Description = "The foreman sends you round the site. Paid by the task, with a bonus for every ten.",
			Icon = "construction",
			Color = new Color( 0.95f, 0.55f, 0.2f ),
			Permissions = new() { "building" },
			Uniform = new() { "models/citizen_clothes/hat/Hard_Hat/hard_hat.clothing", "models/clothing/jacket/puffer_gilet/puffer_gilet_orange.clothing" }
		} );
		Hooks.DutyChanged.Add( who => { if ( who.JobId == "builder" && who.OnDuty ) SiteTaskStation.Next( who ); } );

		// Metal detecting
		AddFind( "old_coin", "Old coin", "Worn smooth. Somebody collects these.", "paid" );
		AddFind( "lost_ring", "Lost ring", "There's a name inside.", "diamond" );
		AddFind( "gold_watch", "Gold watch", "Still ticking.", "watch" );
		AddFind( "founders_medal", "Founder's medal", "From when the city was a village. There can't be many left.", "military_tech" );

		Items.Add( new ItemInfo
		{
			Id = "metal_detector",
			Name = "Metal detector",
			Description = "Use it outdoors and follow the signal.",
			Icon = "radar",
			Weight = 2,
			MaxStack = 1,
			UseLabel = "Search",
			OnUse = ( who, stack ) =>
			{
				Detecting.Use( who );
				return false;
			}
		} );

		if ( Shops.Get( "hardware" ) is { } hardware )
		{
			hardware.Stock["metal_detector"] = 260;
			hardware.Buys["old_coin"] = 45;
			hardware.Buys["lost_ring"] = 130;
			hardware.Buys["gold_watch"] = 380;
			hardware.Buys["founders_medal"] = 1500;
		}

		if ( Businesses.Get( "hardware" ) is { } business )
			business.Basics.Add( "metal_detector" );

		ChatCommands.Add( "skills", "See what you're good at", ( who, text ) => who.OpenSkills() );
		ChatCommands.Add( "movehidden", "Move or restock every hidden place now", ( who, text ) =>
		{
			HiddenPlaces.MoveAll();
			ListHidden( who );
		}, adminOnly: true );
		ChatCommands.Add( "hidden", "Go to a hidden place: /hidden lab", ( who, text ) =>
		{
			var place = HiddenPlaces.Active.FirstOrDefault( x => x.PlaceId == text );
			if ( place.IsValid() )
				who.TeleportTo( place.Permanent ? place.WorldPosition + Vector3.Up * 4 : place.WorldPosition + place.WorldRotation.Backward * 40 + place.WorldRotation.Right * 130 + Vector3.Up * 10 );
			else
				ListHidden( who );
		}, adminOnly: true );
	}

	static void ListHidden( Character who )
	{
		foreach ( var place in HiddenPlaces.Active )
			who.SendChat( "system", "", $"{place.PlaceId}: {place.Area}" );
	}

	static void AddFind( string id, string name, string description, string icon )
	{
		Items.Add( new ItemInfo { Id = id, Name = name, Description = description, Icon = icon, Weight = 0.05f, MaxStack = 20 } );
	}
}

/// <summary>Fares for cab drivers. Runs once a second for each driver, on the server.</summary>
public static class TaxiRadio
{
	sealed class Fare
	{
		public DeliveryStation From { get; set; }
		public DeliveryStation To { get; set; }
		public GameObject Passenger { get; set; }
		public bool Riding { get; set; }
		public float HealthAtStart { get; set; }
		public TimeSince Started { get; set; }
		public TimeUntil Next { get; set; }
	}

	const float Reach = 480;

	static readonly Dictionary<string, Fare> Fares = new();

	public static void Stop( Character who )
	{
		if ( who.CharacterId is null || !Fares.Remove( who.CharacterId, out var fare ) ) return;

		fare.Passenger?.Destroy();
		who.SetObjective( "", default );
	}

	public static void Update( Character who )
	{
		if ( !who.Can( "taxi" ) ) return;

		if ( !Fares.TryGetValue( who.CharacterId, out var fare ) )
		{
			fare = new Fare { Next = 4 };
			Fares[who.CharacterId] = fare;
		}

		var cab = who.Driving;
		var inCab = cab.IsValid() && cab.OwnerId == $"taxi:{who.CharacterId}";

		if ( fare.From is null )
		{
			if ( inCab && fare.Next ) Find( who, fare );
			return;
		}

		if ( !inCab || cab.SpeedMph > 4 ) return;

		if ( !fare.Riding )
		{
			if ( !who.IsNear( fare.From, Reach ) ) return;

			fare.Passenger?.Destroy();
			fare.Passenger = null;
			fare.Riding = true;
			fare.Started = 0;
			fare.HealthAtStart = cab.Health;
			who.SetObjective( $"Take them to {fare.To.Title}", fare.To.WorldPosition );
			who.Notify( $"\"{fare.To.Title}, please.\"", "local_taxi" );
			return;
		}

		if ( !who.IsNear( fare.To, Reach ) ) return;

		var distance = Vector3.DistanceBetween( fare.From.WorldPosition, fare.To.WorldPosition );
		var pay = 30 + (int)(distance / 38);

		// Quick is about thirty miles an hour in a straight line. A bumpy ride costs you the tip.
		var quick = fare.Started < distance / (30 * Config.Mph) + 12;
		var smooth = cab.Health >= fare.HealthAtStart - 5;
		var tip = smooth ? (int)(pay * ((quick ? 0.35f : 0.1f) + who.GetSkill( "driving" ) * 0.02f)) : 0;

		who.AddCash( pay + tip );
		who.AddExperience( "driving", 8 );
		who.Notify( tip > 0 ? $"${pay} and a ${tip} tip" : $"${pay}, and no tip after that ride", "payments" );
		who.SetObjective( "", default );
		Fares[who.CharacterId] = new Fare { Next = Random.Shared.Next( 4, 12 ) };
	}

	static void Find( Character who, Fare fare )
	{
		var stops = Station.All.OfType<DeliveryStation>().OrderBy( x => Random.Shared.Next() ).ToList();
		var from = stops.FirstOrDefault( x => !who.IsNear( x, 700 ) );
		var to = stops.FirstOrDefault( x => x != from && from.IsValid() && Vector3.DistanceBetween( x.WorldPosition, from.WorldPosition ) > 1500 );
		if ( !from.IsValid() || !to.IsValid() ) return;

		fare.From = from;
		fare.To = to;

		var go = new GameObject( true, "Passenger" );
		go.WorldPosition = from.WorldPosition.WithZ( from.WorldPosition.z - 26 ) + Vector3.Right * 44;
		go.WorldRotation = Rotation.FromYaw( Random.Shared.Next( 360 ) );
		go.AddComponent<Clerk>().Seed = Random.Shared.Next( 1000 );
		go.NetworkSpawn( new NetworkSpawnOptions { OrphanedMode = NetworkOrphaned.Host, OwnerTransfer = OwnerTransfer.Fixed } );
		fare.Passenger = go;

		who.SetObjective( $"Pick up a fare at {from.Title}", from.WorldPosition );
		who.Notify( $"Fare waiting at {from.Title}", "local_taxi" );
	}
}

/// <summary>A task on the building site. The foreman sends each person to one at a time.</summary>
public sealed class SiteTaskStation : Station
{
	const int Pay = 34;

	[Property] public string Doing { get; set; } = "Working";

	/// <summary>Needs a steady hand, so it's the timing game. Pays a bit more.</summary>
	[Property] public bool Fiddly { get; set; }

	/// <summary>Server: sends someone to a task they weren't just at.</summary>
	public static void Next( Character who, Station last = null )
	{
		var task = Station.All.OfType<SiteTaskStation>().Where( x => x != last ).OrderBy( x => Random.Shared.Next() ).FirstOrDefault();
		if ( !task.IsValid() ) return;

		who.SetData( "site.task", task.StationId );
		who.SetObjective( $"{task.Doing}: {task.Title}", task.WorldPosition );
	}

	public override void OnUse( Character who )
	{
		if ( !who.Can( "building" ) )
		{
			who.Notify( "Sign on with the foreman first", "construction" );
			return;
		}

		if ( who.GetData( "site.task", "" ) != StationId )
		{
			who.Notify( "That's not where he sent you", "error" );
			return;
		}

		if ( Fiddly )
			who.StartAction( this, Doing, 3, 1f, success => { if ( success ) Done( who ); else who.Notify( "Botched it. Do it again.", "error" ); } );
		else
			who.Progress( Doing, 9, () => Done( who ), near: this );
	}

	void Done( Character who )
	{
		if ( !who.Can( "building" ) || who.GetData( "site.task", "" ) != StationId ) return;

		var pay = (int)((Pay + (Fiddly ? 8 : 0)) * (1 + who.GetSkill( "building" ) * 0.03f));
		var done = who.GetData( "site.done", 0 ) + 1;
		who.SetData( "site.done", done );

		if ( done % 10 == 0 )
		{
			pay += 150;
			who.Notify( "Ten done. The foreman adds $150.", "military_tech" );
		}

		who.AddCash( pay );
		who.AddExperience( "building", 5 );
		who.Notify( $"${pay}", "payments" );
		Next( who, this );
	}
}

/// <summary>Metal detecting: there's something buried near you, and the signal says whether you're getting warmer.</summary>
public static class Detecting
{
	static readonly Dictionary<string, Vector3> Targets = new();

	public static void Use( Character who )
	{
		if ( who.IsBusy || who.IsSeated ) return;

		if ( !Targets.TryGetValue( who.CharacterId, out var target ) || Vector3.DistanceBetween( target, who.WorldPosition ) > 2600 )
		{
			if ( FindSpot( who ) is not { } spot )
			{
				who.Notify( "Nothing but static. Try somewhere more open.", "radar" );
				return;
			}

			Targets[who.CharacterId] = target = spot;
		}

		var distance = Vector3.DistanceBetween( target.WithZ( 0 ), who.WorldPosition.WithZ( 0 ) );
		if ( distance > 90 )
		{
			var away = target - who.WorldPosition;
			var way = MathF.Abs( away.x ) > MathF.Abs( away.y ) ? (away.x > 0 ? "east" : "west") : (away.y > 0 ? "north" : "south");
			var signal = distance > 900 ? "Faint" : distance > 400 ? "Clear" : distance > 200 ? "Strong" : "Very strong";
			who.Notify( $"{signal} signal, {(int)(distance / 39.37f)} m {way}", "radar" );
			return;
		}

		who.Progress( "Digging", 7, () =>
		{
			Targets.Remove( who.CharacterId );
			who.AddExperience( "foraging", 8 );

			var luck = Random.Shared.Next( 1000 ) + who.GetSkill( "foraging" ) * 6;
			var find = luck > 992 ? "founders_medal" : luck > 900 ? "gold_watch" : luck > 650 ? "lost_ring" : luck > 250 ? "old_coin" : "scrap_metal";
			var count = find is "old_coin" or "scrap_metal" ? Random.Shared.Next( 1, 4 ) : 1;

			if ( !who.GiveItem( find, count ) )
			{
				who.Notify( "You found something, but you can't carry it", "error" );
				return;
			}

			who.Notify( $"You dug up {count}x {Items.Get( find )?.Name}", "diamond" );
		} );
	}

	/// <summary>Open ground at about their height, so never on a roof or inside a building.</summary>
	static Vector3? FindSpot( Character who )
	{
		var here = who.WorldPosition;

		for ( var i = 0; i < 30; i++ )
		{
			var there = here + Rotation.FromYaw( Random.Shared.Float( 0, 360 ) ).Forward * Random.Shared.Float( 500, 1500 );
			var hit = Game.ActiveScene.Trace.Ray( there + Vector3.Up * 3000, there + Vector3.Down * 600 ).IgnoreGameObjectHierarchy( who.GameObject ).Run();

			if ( hit.Hit && MathF.Abs( hit.EndPosition.z - here.z ) < 130 && hit.Normal.z > 0.8f )
				return hit.EndPosition;
		}

		return null;
	}
}
