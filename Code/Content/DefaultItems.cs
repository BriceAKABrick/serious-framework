namespace Serious;

/// <summary>The items that come with the framework. Copy this file's shape to add your own.</summary>
public sealed class DefaultItems : SeriousContent
{
	public override int Order => 0;

	public override void Register()
	{
		// Food and drink
		Items.Add( Food( "water", "Water", "water_bottle", 0.5f, 5, 0, 40 ) );
		Items.Add( Food( "coffee", "Coffee", "local_cafe", 0.3f, 8, 0, 25, "models/citizen_props/coffeemug01.vmdl" ) );
		Items.Add( Food( "soda", "Soda", "local_drink", 0.35f, 5, 4, 28, "models/citizen_props/sodacan01.vmdl" ) );
		Items.Add( Food( "sandwich", "Sandwich", "lunch_dining", 0.3f, 12, 40, 0 ) );
		Items.Add( Food( "hotdog", "Hot dog", "fastfood", 0.3f, 15, 45, 0, "models/citizen_props/hotdog01.vmdl" ) );
		Items.Add( Food( "chips", "Chips", "cookie", 0.1f, 5, 15, 0, "models/citizen_props/chippacket01.vmdl" ) );

		// Medical
		Items.Add( new ItemInfo
		{
			Id = "bandage",
			Name = "Bandage",
			Description = "Stops the bleeding. Use it on yourself, or press E on someone to patch them up.",
			Icon = "healing",
			Weight = 0.1f,
			OnUse = ( who, stack ) =>
			{
				if ( who.Health >= 100 )
				{
					who.Notify( "You're not hurt", "healing" );
					return false;
				}

				who.Heal( 25 );
				who.Act( "wraps a bandage around their wound." );
				return true;
			}
		} );

		Items.Add( new ItemInfo
		{
			Id = "medkit",
			Name = "Medkit",
			Description = "What a paramedic needs to bring someone round.",
			Icon = "medical_services",
			Weight = 1.5f,
			MaxStack = 5
		} );

		// Tools
		Items.Add( new ItemInfo
		{
			Id = "repair_kit",
			Name = "Repair kit",
			Description = "Fixes a broken-down car. A mechanic does a much better job with it.",
			Icon = "build",
			Weight = 3,
			MaxStack = 5,
			UseLabel = "Repair",
			OnUse = ( who, stack ) =>
			{
				// The kit is only used up when the repair is finished, so keep it for now
				who.StartRepair();
				return false;
			}
		} );

		Items.Add( new ItemInfo
		{
			Id = "lockpick",
			Name = "Lockpick",
			Description = "Press E on a locked car or front door to try it. Snaps if you slip.",
			Icon = "key_vertical",
			Weight = 0.1f,
			Illegal = true
		} );

		Items.Add( new ItemInfo
		{
			Id = "handcuffs",
			Name = "Handcuffs",
			Description = "Police use these by pressing E on someone.",
			Icon = "link",
			Weight = 0.4f,
			MaxStack = 1
		} );

		// Weapons
		Items.Add( new ItemInfo
		{
			Id = "pistol",
			Name = "Pistol",
			Description = "Needs pistol rounds, and a license if you want to carry it legally.",
			Icon = "swords",
			Weight = 1.2f,
			MaxStack = 1,
			Model = "weapons/usp/w_usp.vmdl",
			UseLabel = "Hold",
			Weapon = new WeaponInfo
			{
				Damage = 24,
				Cooldown = 0.22f,
				Ammo = "pistol_ammo",
				Loud = true,
				NeedsLicense = true,
				Sound = "weapons/usp/sounds/glock_shoot.sound"
			}
		} );

		Items.Add( new ItemInfo
		{
			Id = "pistol_ammo",
			Name = "Pistol rounds",
			Icon = "more_horiz",
			Weight = 0.012f,
			MaxStack = 60
		} );

		Items.Add( new ItemInfo
		{
			Id = "crowbar",
			Name = "Crowbar",
			Description = "Heavy, quiet, and convincing.",
			Icon = "hardware",
			Weight = 2,
			MaxStack = 1,
			Model = "weapons/crowbar/w_crowbar.vmdl",
			UseLabel = "Hold",
			Weapon = new WeaponInfo
			{
				Damage = 18,
				Range = 95,
				Cooldown = 0.6f,
				HoldType = "melee_weapons",
				Sound = "weapons/crowbar/sounds/crowbar.swing.sound"
			}
		} );

		Items.Add( new ItemInfo
		{
			Id = "taser",
			Name = "Taser",
			Description = "Drops someone for a few seconds, long enough to handcuff them.",
			Icon = "bolt",
			Weight = 0.5f,
			MaxStack = 1,
			Model = "weapons/usp/w_usp.vmdl",
			UseLabel = "Hold",
			Weapon = new WeaponInfo
			{
				Damage = 0,
				Range = 420,
				Cooldown = 3,
				StunSeconds = 7,
				Sound = "weapons/physgun/sounds/gravgun.shoot.dry.sound"
			}
		} );

		// Papers
		Items.Add( new ItemInfo
		{
			Id = "id_card",
			Name = "ID card",
			Description = "Show it to the people around you.",
			Icon = "badge",
			Weight = 0,
			MaxStack = 1,
			UseLabel = "Show",
			OnUse = ( who, stack ) =>
			{
				who.Describe( $"The ID card reads: {stack.Meta}" );

				foreach ( var other in Character.All )
				{
					if ( other != who && other.IsNear( who, 200 ) && stack.Meta == who.Data.FullName() )
						other.Learn( who.CharacterId, stack.Meta );
				}

				return false;
			}
		} );

		Items.Add( new ItemInfo
		{
			Id = "weapon_license",
			Name = "Weapon license",
			Description = "Lets you buy and carry a gun legally.",
			Icon = "workspace_premium",
			Weight = 0,
			MaxStack = 1,
			UseLabel = "Show",
			OnUse = ( who, stack ) =>
			{
				who.Describe( $"The weapon license is made out to {stack.Meta}" );
				return false;
			}
		} );

		// Work and crime
		Items.Add( new ItemInfo
		{
			Id = "scrap_metal",
			Name = "Scrap metal",
			Description = "Good for making things at a workbench.",
			Icon = "recycling",
			Weight = 0.8f,
			MaxStack = 20
		} );

		Items.Add( new ItemInfo
		{
			Id = "parcel",
			Name = "Parcel",
			Description = "The address is on the label.",
			Icon = "package_2",
			Weight = 6,
			MaxStack = 1,
			Model = "models/citizen_props/cardboardbox01.vmdl"
		} );

		Items.Add( new ItemInfo
		{
			Id = "marked_bills",
			Name = "Marked bills",
			Description = "No shop will take these. Somebody out past North Road will.",
			Icon = "payments",
			Weight = 0,
			MaxStack = 1000000,
			Illegal = true
		} );
	}

	/// <summary>Food fills you up and gives back a little health.</summary>
	static ItemInfo Food( string id, string name, string icon, float weight, float heals, float food, float drink, string model = null ) => new()
	{
		Id = id,
		Name = name,
		Description = drink > food ? "Quenches your thirst." : food >= 30 ? "A proper meal." : "A snack.",
		Icon = icon,
		Weight = weight,
		Model = model,
		UseLabel = "Consume",
		OnUse = ( who, stack ) =>
		{
			who.Heal( heals );
			who.AddStatus( "hunger", food );
			who.AddStatus( "thirst", drink );
			who.Act( $"has some {name.ToLowerInvariant()}." );
			return true;
		}
	};
}
