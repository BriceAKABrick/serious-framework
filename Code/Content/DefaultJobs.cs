namespace Serious;

/// <summary>The jobs, shops, vehicles and chat commands that come with the framework.</summary>
public sealed class DefaultJobs : SeriousContent
{
	public override int Order => 0;

	public override void Register()
	{
		RegisterJobs();
		RegisterShops();
		RegisterVehicles();
		RegisterCommands();
	}

	void RegisterJobs()
	{
		Jobs.Add( new JobInfo
		{
			Id = "civilian",
			Name = "Civilian",
			Description = "No boss and no shift. Live your life.",
			Icon = "person",
			Color = new Color( 0.75f, 0.78f, 0.82f )
		} );

		Jobs.Add( new JobInfo
		{
			Id = "courier",
			Name = "Courier",
			Description = "Pick up parcels at the depot and drive them to the address. Paid for each one, more for longer trips.",
			Icon = "local_shipping",
			Color = new Color( 0.95f, 0.62f, 0.25f ),
			Uniform = new()
			{
				"models/clothing/hat/snapback/snapback_orange.clothing",
				"models/clothing/jacket/puffer_gilet/puffer_gilet_orange.clothing"
			}
		} );

		Jobs.Add( new JobInfo
		{
			Id = "police",
			Name = "Police officer",
			Description = "Answer calls, investigate, and bring people in alive.",
			Icon = "local_police",
			Color = new Color( 0.35f, 0.58f, 1f ),
			Salary = 220,
			Whitelisted = true,
			Permissions = new() { Perm.Cuff, Perm.Search, Perm.Fine, Perm.Jail, Perm.Mdt, Perm.Dispatch, Perm.Impound },
			Ranks = new()
			{
				new JobRank { Name = "Officer" },
				new JobRank { Name = "Sergeant", Salary = 280 },
				new JobRank { Name = "Chief of police", Salary = 350, Permissions = new() { Perm.Manage } }
			},
			DutyItems = new() { ["handcuffs"] = 1, ["taser"] = 1 },
			Uniform = new()
			{
				"models/clothing/vest/police_vest/police_vest.clothing",
				"models/clothing/trousers/tactical_trousers/tactical_trousers.clothing"
			},
			Vehicles = new() { "police_car" }
		} );

		Jobs.Add( new JobInfo
		{
			Id = "paramedic",
			Name = "Paramedic",
			Description = "Get to people before their time runs out.",
			Icon = "medical_services",
			Color = new Color( 1f, 0.42f, 0.42f ),
			Salary = 220,
			Whitelisted = true,
			Permissions = new() { Perm.Revive, Perm.Dispatch },
			Ranks = new()
			{
				new JobRank { Name = "Paramedic" },
				new JobRank { Name = "Senior paramedic", Salary = 280 },
				new JobRank { Name = "Head of medicine", Salary = 350, Permissions = new() { Perm.Manage } }
			},
			DutyItems = new() { ["medkit"] = 3, ["bandage"] = 5 },
			Uniform = new()
			{
				"models/clothing/jacket/fleece_jacket/fleece_jacket_white.clothing",
				"models/clothing/gloves/scientist_gloves/scientist_gloves.clothing"
			},
			Vehicles = new() { "ambulance" }
		} );
	}

	void RegisterShops()
	{
		Shops.Add( new ShopInfo
		{
			Id = "convenience",
			Name = "24/7 Store",
			Stock = new() { ["water"] = 3, ["soda"] = 4, ["coffee"] = 5, ["chips"] = 4, ["sandwich"] = 8, ["bandage"] = 25 }
		} );

		Shops.Add( new ShopInfo
		{
			Id = "diner",
			Name = "Diner",
			Stock = new() { ["coffee"] = 4, ["hotdog"] = 9, ["sandwich"] = 10, ["soda"] = 4 }
		} );

		Shops.Add( new ShopInfo
		{
			Id = "hardware",
			Name = "Hardware",
			Stock = new() { ["repair_kit"] = 180, ["crowbar"] = 90, ["scrap_metal"] = 20 },
			Buys = new() { ["scrap_metal"] = 8 }
		} );

		Shops.Add( new ShopInfo
		{
			Id = "guns",
			Name = "Gun Shop",
			Stock = new() { ["pistol"] = 1200, ["pistol_ammo"] = 4 }
		} );

		Shops.Add( new ShopInfo
		{
			Id = "city_hall",
			Name = "Licenses",
			Stock = new() { ["weapon_license"] = 1000 }
		} );

		Shops.Add( new ShopInfo
		{
			Id = "black_market",
			Name = "Back room",
			Stock = new() { ["lockpick"] = 60 }
		} );

		// A price of 0 makes it job gear: free, but it goes back at the end of the shift
		Shops.Add( new ShopInfo
		{
			Id = "police_armory",
			Name = "Police armory",
			Job = "police",
			Stock = new() { ["pistol"] = 0, ["pistol_ammo"] = 0, ["taser"] = 0, ["handcuffs"] = 0, ["bandage"] = 0, ["repair_kit"] = 0 }
		} );

		Shops.Add( new ShopInfo
		{
			Id = "ems",
			Name = "Medical supplies",
			Job = "paramedic",
			Stock = new() { ["medkit"] = 0, ["bandage"] = 0, ["repair_kit"] = 0 }
		} );
	}

	void RegisterVehicles()
	{
		VehicleModels.Add( new VehicleModel
		{
			Id = "compact",
			Name = "Pavo Compact",
			Price = 3500,
			Color = new Color( 0.55f, 0.62f, 0.3f ),
			Size = new Vector3( 156, 70, 49 ),
			SeatAt = new Vector3( 3, 0, 8 ),
			Plates = new Vector4( 78.4f, 24.2f, 78.2f, 27 ),
			TopSpeed = 74,
			Acceleration = 13,
			Health = 800,
			Ambient = true
		} );

		VehicleModels.Add( new VehicleModel
		{
			Id = "sedan",
			Name = "Marlow Sedan",
			Price = 7500,
			Color = new Color( 0.18f, 0.28f, 0.42f ),
			Plates = new Vector4( 93.1f, 20.4f, 93.2f, 26.6f ),
			TopSpeed = 88,
			Acceleration = 16,
			Ambient = true
		} );

		VehicleModels.Add( new VehicleModel
		{
			Id = "van",
			Name = "Hauler Van",
			Price = 9000,
			Color = new Color( 0.7f, 0.7f, 0.68f ),
			Size = new Vector3( 206, 80, 80 ),
			Wheels = "wheel_steel",
			SeatAt = new Vector3( 38, 0, 20 ),
			Plates = new Vector4( 103.2f, 23.6f, 103.4f, 27 ),
			TopSpeed = 72,
			Acceleration = 12,
			Health = 1400,
			Van = true
		} );

		VehicleModels.Add( new VehicleModel
		{
			Id = "sport",
			Name = "Vireo GT",
			Price = 28000,
			Color = new Color( 0.62f, 0.08f, 0.06f ),
			Size = new Vector3( 180, 78, 39 ),
			Wheels = "wheel_sport",
			SeatAt = new Vector3( -1, 0, 1.5f ),
			BackSeats = false,
			Plates = new Vector4( 89.8f, 16.4f, 89.8f, 25.6f ),
			TopSpeed = 124,
			Acceleration = 26,
			Health = 900
		} );

		VehicleModels.Add( new VehicleModel
		{
			Id = "police_car",
			Name = "Patrol Car",
			Color = new Color( 0.02f, 0.025f, 0.035f ),
			Wheels = "wheel_steel",
			Plates = new Vector4( 93.1f, 20.4f, 93.2f, 26.6f ),
			TopSpeed = 108,
			Acceleration = 21,
			Health = 1300,
			Siren = true
		} );

		VehicleModels.Add( new VehicleModel
		{
			Id = "ambulance",
			Name = "Ambulance",
			Color = new Color( 0.85f, 0.85f, 0.83f ),
			Size = new Vector3( 214, 84, 95 ),
			Wheels = "wheel_steel",
			SeatAt = new Vector3( 40, 0, 20 ),
			SirenAt = new Vector3( 40, 0, 95.4f ),
			SirenWidth = 56,
			Plates = new Vector4( 107.4f, 23.6f, 107.6f, 27 ),
			TopSpeed = 92,
			Acceleration = 16,
			Health = 1500,
			Siren = true,
			Van = true
		} );
	}

	void RegisterCommands()
	{
		ChatCommands.Add( "help", "Show every command", ( who, text ) =>
		{
			foreach ( var command in ChatCommands.All.Where( x => !x.AdminOnly || who.IsAdmin ) )
				who.SendChat( "system", "", $"/{command.Name}: {command.Help}" );
		} );

		// Roleplay
		ChatCommands.Add( "me", "Describe what you're doing: /me sits down", ( who, text ) => { if ( text.Length > 0 ) who.Act( text ); } );
		ChatCommands.Add( "do", "Describe the scene: /do The door is broken", ( who, text ) => { if ( text.Length > 0 ) who.Describe( text ); } );
		ChatCommands.Add( "w", "Whisper to people right next to you", ( who, text ) => { if ( text.Length > 0 ) who.Whisper( text ); } );
		ChatCommands.Add( "y", "Yell so the whole street hears", ( who, text ) => { if ( text.Length > 0 ) who.Yell( text ); } );
		ChatCommands.Add( "looc", "Out of character, to people nearby", ( who, text ) => { if ( text.Length > 0 ) who.SayOutOfCharacter( text ); } );

		ChatCommands.Add( "ooc", "Out of character, to everyone", ( who, text ) =>
		{
			if ( text.Length == 0 ) return;

			foreach ( var other in Character.All )
				other.SendChat( "ooc", $"Player {who.PublicId}", text );
		} );

		ChatCommands.Add( "roll", "Roll a number from 1 to 100 to settle something fairly",
			( who, text ) => who.Act( $"rolls {Random.Shared.Next( 1, 101 )} out of 100." ) );

		ChatCommands.Add( "impound", "Police: tow the empty vehicle next to you", ( who, text ) => who.ImpoundNearest() );

		ChatCommands.Add( "quitjob", "Leave the job you have. If they hire, you'd have to apply again.", ( who, text ) =>
		{
			if ( who.JobId == "civilian" ) return;

			if ( Businesses.ForJob( who.JobId ) is { } business && Businesses.Data( business ).OwnerId == who.CharacterId )
			{
				who.Notify( "You own the place. Sell it at City Hall first.", "error" );
				return;
			}

			who.Fire( who.JobId );
		} );

		ChatCommands.Add( "report", "Ask the admins for help", ( who, text ) =>
		{
			if ( text.Length == 0 ) return;

			foreach ( var admin in Character.All.Where( x => x.IsAdmin ) )
				admin.SendChat( "admin", $"Report from {who.PublicId}, {who.Data.FullName()}", text );

			who.SendChat( "system", "", "The admins have your report." );
		} );

		// Admin
		Admin( "goto", "Go to a player: /goto 3", ( who, target, text ) => who.TeleportTo( target.WorldPosition + Vector3.Up * 4 + Vector3.Forward * 50 ) );
		Admin( "bring", "Bring a player to you: /bring 3", ( who, target, text ) => target.TeleportTo( who.WorldPosition + Vector3.Up * 4 + Vector3.Forward * 50 ) );
		Admin( "revive", "Wake someone up: /revive 3", ( who, target, text ) => { target.Revive( 100 ); target.Heal( 100 ); } );
		Admin( "down", "Knock someone out: /down 3", ( who, target, text ) => target.Hurt( 1000 ) );
		Admin( "uncuff", "Take handcuffs off: /uncuff 3", ( who, target, text ) => { target.IsCuffed = false; target.EscortedBy = null; } );

		Admin( "money", "Give cash: /money 3 500", ( who, target, text ) =>
		{
			if ( !int.TryParse( text, out var amount ) || amount <= 0 ) return;
			target.AddCash( amount );
			who.SendChat( "system", "", $"Gave ${amount:n0} to {target.Data.FullName()}" );
		} );

		Admin( "item", "Give an item: /item 3 lockpick 2", ( who, target, text ) =>
		{
			var words = ChatCommands.Words( text );
			var count = words.Length > 1 && int.TryParse( words[1], out var parsed ) ? Math.Clamp( parsed, 1, 1000 ) : 1;

			if ( words.Length == 0 || !target.GiveItem( words[0], count, null, ignoreWeight: true ) )
				who.SendChat( "system", "", "Items: " + string.Join( ", ", Items.All.Select( x => x.Id ) ) );
		} );

		Admin( "hire", "Let someone take a whitelisted job: /hire 3 police", ( who, target, text ) =>
		{
			if ( Jobs.Get( text ) is not { } job )
			{
				who.SendChat( "system", "", "Jobs: " + string.Join( ", ", Jobs.All.Select( x => x.Id ) ) );
				return;
			}

			target.Hire( job.Id );
			target.Notify( $"You've been hired as {job.Name}. Clock in at the workplace.", "work" );
			who.SendChat( "system", "", $"Hired {target.Data.FullName()} as {job.Name}" );
		} );

		Admin( "fire", "Undo a hire: /fire 3 police", ( who, target, text ) =>
		{
			if ( Jobs.Get( text ) is null || text == "civilian" ) return;

			target.Fire( text );
			who.SendChat( "system", "", $"{target.Data.FullName()} no longer works as {text}" );
		} );

		Admin( "rank", "Set someone's rank in their job, from 1: /rank 3 2", ( who, target, text ) =>
		{
			var ranks = target.Job?.Ranks ?? new();
			if ( ranks.Count == 0 )
			{
				who.SendChat( "system", "", $"{target.Job?.Name} has no ranks" );
				return;
			}

			if ( !int.TryParse( text, out var rank ) || rank < 1 || rank > ranks.Count )
			{
				who.SendChat( "system", "", "Ranks: " + string.Join( ", ", ranks.Select( ( x, i ) => $"{i + 1} {x.Name}" ) ) );
				return;
			}

			target.SetRank( rank - 1 );
		} );

		Admin( "status", "Set hunger or thirst: /status 3 hunger 50", ( who, target, text ) =>
		{
			var words = ChatCommands.Words( text );
			if ( words.Length < 2 || Statuses.Get( words[0] ) is null || !float.TryParse( words[1], out var value ) )
			{
				who.SendChat( "system", "", "Statuses: " + string.Join( ", ", Statuses.All.Select( x => x.Id ) ) );
				return;
			}

			target.SetStatus( words[0], value );
		} );

		Admin( "jail", "Jail someone, in minutes: /jail 3 10", ( who, target, text ) =>
		{
			if ( int.TryParse( text, out var minutes ) )
				target.SendToJail( Math.Clamp( minutes, 1, 600 ) * 60 );
		} );

		Admin( "unjail", "Let someone out: /unjail 3", ( who, target, text ) =>
		{
			if ( target.Data.JailSeconds > 0 )
				target.Data.JailSeconds = 0.1f;
		} );

		Admin( "ck", "Kill a character for good: /ck 3 reason. This can't be undone.", ( who, target, text ) =>
		{
			if ( text.Length < 5 )
			{
				who.SendChat( "system", "", "Write the reason too. The character can't be played again after this." );
				return;
			}

			var name = target.Data.FullName();
			target.KillForever( text );
			who.SendChat( "system", "", $"{name} is dead" );
		} );

		Admin( "owner", "Make someone own a business, for free: /owner 3 gun_shop", ( who, target, text ) =>
		{
			if ( Businesses.Get( text ) is not { } business )
			{
				who.SendChat( "system", "", "Businesses: " + string.Join( ", ", Businesses.All.Select( x => x.Id ) ) );
				return;
			}

			Businesses.SetOwner( business, target );
			target.Notify( $"You now own {business.Name}", "storefront" );
			who.SendChat( "system", "", $"{target.Data.FullName()} owns {business.Name}" );
		} );

		ChatCommands.Add( "closebusiness", "Take a business off its owner. The account goes too: /closebusiness gun_shop", ( who, text ) =>
		{
			if ( Businesses.Get( text ) is not { } business )
			{
				who.SendChat( "system", "", "Businesses: " + string.Join( ", ", Businesses.All.Select( x => x.Id ) ) );
				return;
			}

			Businesses.Release( business );
			who.SendChat( "system", "", $"{business.Name} is looking for an owner" );
		}, adminOnly: true );

		ChatCommands.Add( "applications", "Read who wants to own a business or work somewhere", ( who, text ) => who.OpenAllApplications(), adminOnly: true );

		ChatCommands.Add( "dummy", "Make a test person to practise arrests and first aid on", ( who, text ) =>
			GameManager.Current.SpawnDummy( who.WorldPosition + who.Controller.EyeAngles.WithPitch( 0 ).Forward * 90 + Vector3.Up * 4 ), adminOnly: true );

		ChatCommands.Add( "cleardummies", "Remove every test person", ( who, text ) =>
		{
			foreach ( var dummy in Character.All.Where( x => x.IsDummy ).ToList() )
				dummy.GameObject.Destroy();
		}, adminOnly: true );

		ChatCommands.Add( "car", "Make a vehicle: /car sedan", ( who, text ) =>
		{
			if ( VehicleModels.Get( text ) is null )
			{
				who.SendChat( "system", "", "Vehicles: " + string.Join( ", ", VehicleModels.All.Select( x => x.Id ) ) );
				return;
			}

			var yaw = who.Controller.EyeAngles.yaw;
			var vehicle = Vehicle.Spawn( text, who.WorldPosition + Rotation.FromYaw( yaw ).Forward * 170, yaw + 90 );
			if ( vehicle.IsValid() )
				vehicle.OwnerId = who.CharacterId;
		}, adminOnly: true );
	}

	/// <summary>An admin command whose first word is a player number.</summary>
	static void Admin( string name, string help, Action<Character, Character, string> run )
	{
		ChatCommands.Add( name, help, ( who, text ) =>
		{
			var target = ChatCommands.FindTarget( who, text );
			if ( !target.IsValid() ) return;

			var space = text.IndexOf( ' ' );
			run( who, target, space < 0 ? "" : text[(space + 1)..].Trim() );
		}, adminOnly: true );
	}
}
