namespace Serious;

/// <summary>
/// The black market. It's hidden, it only takes marked bills, and it has a different handful of things each time it restocks. What it
/// sells is worth it: this is where a bank job starts.
/// </summary>
public sealed class BlackMarket : SeriousContent
{
	/// <summary>Everything it might have: item id to the price in marked bills. Add your own from any content class.</summary>
	public static readonly Dictionary<string, int> Goods = new();

	public override int Order => 1;

	public override void Register()
	{
		Goods.Clear();
		AddGoods();

		HiddenPlaces.Add( new HiddenPlaceInfo
		{
			Id = "black_market",
			Name = "Black market",
			Rumour = "the black market",
			Stay = 1.2f,
			Supply = 14,
			PerPerson = 5,
			BustReward = 2500,
			Stock = place =>
			{
				foreach ( var id in Goods.Keys.OrderBy( x => Random.Shared.Next() ).Take( 7 ) )
					place.Notes[id] = Random.Shared.Next( 1, 4 );
			},
			Build = place =>
			{
				HiddenPlaces.Prop( place, "models/sbox/warehouse/shipping_container/shipping_container_05.vmdl", new Vector3( 0, 110, 0 ) );
				HiddenPlaces.Prop( place, "models/sbox/home/cafeteria_table/cafeteria_table.vmdl", Vector3.Zero, 90 );
				HiddenPlaces.Prop( place, "models/citizen_props/crate01.vmdl", new Vector3( -100, 20, 0 ), 15 );
				HiddenPlaces.Prop( place, "models/citizen_props/crate01.vmdl", new Vector3( 104, 24, 0 ), 70 );
				HiddenPlaces.Person( place, new Vector3( 0, 42, 0 ), -90, "models/clothing/vest/tactical_armour/tactical_armour.clothing", "models/clothing/trousers/tactical_trousers/tactical_trousers.clothing", "models/clothing/glasses/sunglasses/sunglasses_black.clothing" );
				HiddenPlaces.Place<BlackMarketStation>( place, "table", "Black market", "storefront", "Marked bills only", Vector3.Zero, new Vector3( 132, 40, 34 ) );
			}
		} );

		// What some of it does -------------------------------------------------------------------------------------

		Statuses.Add( new StatusInfo { Id = "armor", Name = "Armor", Icon = "shield", Color = new Color( 0.62f, 0.7f, 0.8f ), Start = 0, ShowAbove = 0 } );

		Hooks.Damage.Add( hit =>
		{
			var armor = hit.Victim.GetStatus( "armor" );
			if ( armor <= 0 || !hit.Attacker.IsValid() ) return;

			// The vest takes most of it until it's shot through
			var stopped = MathF.Min( armor, hit.Amount * 0.7f );
			hit.Victim.SetStatus( "armor", armor - stopped );
			hit.Amount -= stopped;
		} );

		Hooks.Downed.Add( down => down.Victim.SetStatus( "armor", 0 ) );

		Hooks.Dispatch.Add( call =>
		{
			if ( !call.Medical && Jammer.IsOn && Vector3.DistanceBetween( call.Position, Jammer.Position ) < Jammer.Range )
				call.Cancel();
		} );

		PersonActions.Add( new PersonAction
		{
			Id = "adrenaline",
			Label = "Adrenaline shot",
			Icon = "vaccines",
			Order = 22,
			Show = ( who, them ) => them.IsDowned && who.HasItem( "adrenaline" ),
			Run = ( who, them ) => who.Progress( "Giving them the shot", 5, () =>
			{
				if ( them.IsValid() && them.IsDowned && who.TakeItem( "adrenaline" ) )
					them.Revive( 35 );
			}, them )
		} );
	}

	static void AddGoods()
	{
		Gun( "smg", "Submachine gun", "Empties itself in a couple of seconds.", 14000, "weapons/mp5/w_mp5.vmdl", "weapons/mp5/sounds/mp5_shoot.sound", 15, 0.085f, 2.6f, "rifle", automatic: true );
		Gun( "rifle", "Assault rifle", "Nobody needs one of these. That's why it costs so much.", 26000, "weapons/m4a1/w_m4a1.vmdl", "weapons/m4a1/sounds/m4a1_shoot.sound", 23, 0.11f, 3.4f, "rifle", automatic: true );
		Gun( "shotgun", "Shotgun", "Very persuasive, up close.", 11000, "weapons/shotgun/w_spaghellim4.vmdl", "weapons/shotgun/sounds/shotgun_shoot.sound", 62, 0.9f, 3.6f, "shotgun", range: 700 );
		Gun( "quiet_pistol", "Quiet pistol", "Nobody hears it, so nobody calls it in.", 9000, "weapons/usp/w_usp.vmdl", "weapons/physgun/sounds/gravgun.shoot.dry.sound", 22, 0.25f, 1.4f, "pistol", loud: false );

		Sell( 2200, new ItemInfo
		{
			Id = "body_armor",
			Name = "Body armor",
			Description = "Soaks up most of a bullet until it's shot through.",
			Icon = "shield",
			Weight = 4,
			MaxStack = 1,
			Illegal = true,
			UseLabel = "Put on",
			OnUse = ( who, stack ) =>
			{
				if ( who.GetStatus( "armor" ) >= 100 )
				{
					who.Notify( "You're already wearing one", "shield" );
					return false;
				}

				// Used up when it's on, so keep it for now
				who.Progress( "Strapping on a vest", 5, () => { if ( who.TakeItem( "body_armor" ) ) who.SetStatus( "armor", 100 ); } );
				return false;
			}
		} );

		Sell( 5000, new ItemInfo { Id = "pro_lockpick", Name = "Locksmith's picks", Description = "Easier to use, and they don't snap.", Icon = "key_vertical", Weight = 0.2f, MaxStack = 1, Illegal = true } );
		Sell( 1800, new ItemInfo { Id = "adrenaline", Name = "Adrenaline shot", Description = "Press E on somebody who's down. Gets them up without a paramedic.", Icon = "vaccines", Weight = 0.1f, MaxStack = 3, Illegal = true } );
		Sell( 9000, new ItemInfo { Id = "vault_drill", Name = "Vault drill", Description = "It only fits one kind of door.", Icon = "construction", Weight = 9, MaxStack = 1, Illegal = true } );

		Sell( 6000, new ItemInfo
		{
			Id = "jammer",
			Name = "Signal jammer",
			Description = "No calls to the police get out from around you for four minutes.",
			Icon = "wifi_off",
			Weight = 1.5f,
			MaxStack = 1,
			Illegal = true,
			UseLabel = "Switch on",
			OnUse = ( who, stack ) =>
			{
				Jammer.Start( who.WorldPosition );
				who.Notify( "Nothing gets out for the next four minutes", "wifi_off" );
				return true;
			}
		} );

		Sell( 7500, new ItemInfo
		{
			Id = "forged_license",
			Name = "Forged weapon license",
			Description = "Put your own name on it. Nobody can tell.",
			Icon = "workspace_premium",
			Weight = 0,
			MaxStack = 1,
			Illegal = true,
			UseLabel = "Fill in",
			OnUse = ( who, stack ) =>
			{
				if ( who.HasItem( "weapon_license" ) )
				{
					who.Notify( "You already have a license", "error" );
					return false;
				}

				who.GiveItem( "weapon_license", 1, who.Data.FullName(), ignoreWeight: true );
				return true;
			}
		} );

		Sell( 4000, new ItemInfo { Id = "smuggler_bag", Name = "Smuggler's bag", Description = "Carry 25 kg more while you have it.", Icon = "backpack", Weight = 1, MaxStack = 1, CarryBonus = 25, Illegal = true } );

		// Not from here: the man in the coat sells these
		Items.Add( new ItemInfo { Id = "burner_phone", Name = "Burner phone", Description = "It texts you when something hidden moves.", Icon = "phone_iphone", Weight = 0.2f, MaxStack = 1, Illegal = true } );
	}

	static void Sell( int price, ItemInfo item )
	{
		Items.Add( item );
		Goods[item.Id] = price;
	}

	static void Gun( string id, string name, string description, int price, string model, string sound, float damage, float cooldown, float weight, string hold, float range = 3000, bool automatic = false, bool loud = true )
	{
		Sell( price, new ItemInfo
		{
			Id = id,
			Name = name,
			Description = description,
			Icon = "swords",
			Weight = weight,
			MaxStack = 1,
			Model = model,
			UseLabel = "Hold",
			Illegal = true,
			Weapon = new WeaponInfo { Damage = damage, Cooldown = cooldown, Range = range, Automatic = automatic, Loud = loud, Ammo = "pistol_ammo", HoldType = hold, Sound = sound, NeedsLicense = true }
		} );
	}
}

/// <summary>There's one jammer running at a time. Turning on another moves it.</summary>
public static class Jammer
{
	public const float Range = 2200;

	static RealTimeUntil _off;

	public static Vector3 Position { get; private set; }
	public static bool IsOn { get; private set; }

	public static void Start( Vector3 position )
	{
		Position = position;
		IsOn = true;
		_off = 240;
	}

	public static void Update()
	{
		if ( IsOn && _off )
			IsOn = false;
	}
}

public sealed class BlackMarketStation : HiddenStation
{
	protected override void Open( Character who, HiddenPlace place )
	{
		var rows = place.Notes.Where( x => BlackMarket.Goods.ContainsKey( x.Key ) && Items.Get( x.Key ) is not null ).OrderBy( x => BlackMarket.Goods[x.Key] ).Select( x =>
		{
			var item = Items.Get( x.Key );
			var price = BlackMarket.Goods[x.Key];
			var gone = x.Value <= 0;
			return new MenuOption( $"{item.Name}, ${price:n0}", () => Buy( who, place, item, price ), gone ? "Sold out" : $"{x.Value} left. {item.Description}", item.Icon, gone || who.CountItem( "marked_bills" ) < price );
		} ).ToList();

		who.ShowMenu( "Black market", rows, this, $"You have ${who.CountItem( "marked_bills" ):n0} in marked bills. \"I don't take anything else.\"" );
	}

	void Buy( Character who, HiddenPlace place, ItemInfo item, int price )
	{
		if ( !place.IsValid() || !place.Notes.TryGetValue( item.Id, out var left ) || left <= 0 ) return;

		if ( place.LeftFor( who ) <= 0 )
		{
			who.Notify( "\"That's enough for you. People will talk.\"", "error" );
			return;
		}

		if ( !who.CanCarry( item.Id ) )
		{
			who.Notify( "You can't carry that", "error" );
			return;
		}

		if ( !who.TakeItem( "marked_bills", price ) )
		{
			who.Notify( $"You need ${price:n0} in marked bills", "error" );
			return;
		}

		place.Notes[item.Id] = left - 1;
		place.Use( who, 1 );
		who.GiveItem( item.Id );
		who.Notify( $"{item.Name} is yours", "shopping_bag" );
		Open( who, place );
	}
}
