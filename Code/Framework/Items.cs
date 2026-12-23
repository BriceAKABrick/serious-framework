namespace Serious;

/// <summary>One kind of item. Register these with <see cref="Items.Add"/>.</summary>
public sealed class ItemInfo
{
	/// <summary>Unique, lowercase, never change it: it's what gets saved. For example "water".</summary>
	public string Id { get; set; }
	public string Name { get; set; }
	public string Description { get; set; } = "";

	/// <summary>A Material Symbols icon name. Browse them at fonts.google.com/icons.</summary>
	public string Icon { get; set; } = "inventory_2";

	/// <summary>In kilograms.</summary>
	public float Weight { get; set; } = 0.1f;

	/// <summary>Extra kilograms someone can carry while they have one. Only one of each kind counts.</summary>
	public float CarryBonus { get; set; }

	/// <summary>How many fit in one stack. 1 means it doesn't stack.</summary>
	public int MaxStack { get; set; } = 10;

	/// <summary>Police see this flagged in a search, and it's lost when you respawn at the hospital.</summary>
	public bool Illegal { get; set; }

	/// <summary>World model when it's dropped. Leave empty for a plain box.</summary>
	public string Model { get; set; }

	/// <summary>The text on the inventory button. Only shown if the item can be used.</summary>
	public string UseLabel { get; set; } = "Use";

	/// <summary>
	/// What happens when someone uses it. Runs on the server only. Return true to use one up, false to keep it.
	/// </summary>
	public Func<Character, ItemStack, bool> OnUse { get; set; }

	/// <summary>Set this to make the item something you hold and fight with.</summary>
	public WeaponInfo Weapon { get; set; }

	public bool CanUse => OnUse is not null || Weapon is not null;
}

/// <summary>How a held weapon behaves.</summary>
public sealed class WeaponInfo
{
	public float Damage { get; set; } = 20;
	public float Range { get; set; } = 3000;

	/// <summary>Seconds between attacks.</summary>
	public float Cooldown { get; set; } = 0.25f;

	/// <summary>Keeps firing while the button is held.</summary>
	public bool Automatic { get; set; }

	/// <summary>Item id used up by each shot. Empty for melee.</summary>
	public string Ammo { get; set; }

	/// <summary>Stuns instead of hurting, for this many seconds.</summary>
	public float StunSeconds { get; set; }

	/// <summary>Buying it takes a weapon license, and police can seize it from anyone without one.</summary>
	public bool NeedsLicense { get; set; }

	/// <summary>Police get a "shots fired" call when it's used.</summary>
	public bool Loud { get; set; }

	/// <summary>How the body holds it: pistol, rifle, shotgun, melee_weapons, holditem.</summary>
	public string HoldType { get; set; } = "pistol";
	public string Sound { get; set; }
}

/// <summary>Some of one item, in someone's pockets.</summary>
public sealed class ItemStack
{
	public string Id { get; set; }
	public int Count { get; set; } = 1;

	/// <summary>Anything extra about this one stack: a serial number, a delivery address, "issued".</summary>
	public string Meta { get; set; }

	public ItemInfo Info() => Items.Get( Id );
	public float TotalWeight() => (Info()?.Weight ?? 0) * Count;
}

/// <summary>Give an item asset custom behaviour by inheriting from this and picking the class name on the asset.</summary>
public abstract class ItemBehavior
{
	/// <summary>Runs on the server. Return true to use one up.</summary>
	public abstract bool Use( Character who, ItemStack stack );
}

/// <summary>Every item in the game, by id.</summary>
public static class Items
{
	static readonly Dictionary<string, ItemInfo> All_ = new();

	public static IEnumerable<ItemInfo> All => All_.Values;

	/// <summary>Adds an item, replacing any other with the same id.</summary>
	public static void Add( ItemInfo item )
	{
		if ( item is null || string.IsNullOrWhiteSpace( item.Id ) )
		{
			Log.Warning( "[Serious] Skipped an item with no Id" );
			return;
		}

		item.Name ??= item.Id;
		All_[item.Id] = item;
	}

	public static ItemInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var item ) ? item : null;
	}

	public static void Clear() => All_.Clear();
}

/// <summary>
/// An item made in the editor instead of in code: right click in the asset browser, New, Serious Item.
/// </summary>
[AssetType( Name = "Serious Item", Extension = "sfitem", Category = "Serious" )]
public sealed class ItemAsset : GameResource
{
	[Property] public string Id { get; set; }
	[Property] public string Name { get; set; }
	[Property] public string Description { get; set; } = "";
	[Property] public string Icon { get; set; } = "inventory_2";
	[Property] public float Weight { get; set; } = 0.1f;
	[Property] public int MaxStack { get; set; } = 10;
	[Property] public bool Illegal { get; set; }
	[Property] public Model Model { get; set; }
	[Property] public string UseLabel { get; set; } = "Use";

	/// <summary>Health given back when used. 0 does nothing.</summary>
	[Property] public float Heals { get; set; }

	/// <summary>Turns it into something you hold and fight with.</summary>
	[Property, Group( "Weapon" )] public bool IsWeapon { get; set; }
	[Property, Group( "Weapon" )] public float Damage { get; set; } = 20;
	[Property, Group( "Weapon" )] public float Range { get; set; } = 3000;
	[Property, Group( "Weapon" )] public float Cooldown { get; set; } = 0.25f;
	[Property, Group( "Weapon" )] public float StunSeconds { get; set; }

	/// <summary>Item id used up by each shot. Empty for melee.</summary>
	[Property, Group( "Weapon" )] public string Ammo { get; set; }
	[Property, Group( "Weapon" )] public bool NeedsLicense { get; set; }

	/// <summary>Police get a call when it's fired.</summary>
	[Property, Group( "Weapon" )] public bool Loud { get; set; }

	/// <summary>pistol, rifle, shotgun, melee_weapons or holditem.</summary>
	[Property, Group( "Weapon" )] public string HoldType { get; set; } = "pistol";
	[Property, Group( "Weapon" )] public SoundEvent AttackSound { get; set; }

	/// <summary>The class name of an ItemBehavior to run when it's used. Optional.</summary>
	[Property] public string Behavior { get; set; }

	public ItemInfo ToItem()
	{
		var item = new ItemInfo
		{
			Id = string.IsNullOrWhiteSpace( Id ) ? ResourceName : Id,
			Name = Name,
			Description = Description,
			Icon = Icon,
			Weight = Weight,
			MaxStack = MaxStack,
			Illegal = Illegal,
			Model = Model?.ResourcePath,
			UseLabel = UseLabel
		};

		if ( IsWeapon )
		{
			item.Weapon = new WeaponInfo
			{
				Damage = Damage,
				Range = Range,
				Cooldown = Cooldown,
				StunSeconds = StunSeconds,
				Ammo = Ammo,
				NeedsLicense = NeedsLicense,
				Loud = Loud,
				HoldType = HoldType,
				Sound = AttackSound?.ResourcePath
			};

			return item;
		}

		var behavior = FindBehavior();
		var heals = Heals;

		if ( behavior is not null )
		{
			item.OnUse = behavior.Use;
		}
		else if ( heals > 0 )
		{
			item.OnUse = ( who, stack ) =>
			{
				who.Heal( heals );
				return true;
			};
		}

		return item;
	}

	ItemBehavior FindBehavior()
	{
		if ( string.IsNullOrWhiteSpace( Behavior ) ) return null;

		var type = TypeLibrary.GetTypes<ItemBehavior>().FirstOrDefault( x => !x.IsAbstract && x.Name == Behavior );
		if ( type is null )
		{
			Log.Warning( $"[Serious] {ResourceName} wants the behaviour '{Behavior}', but there's no class with that name" );
			return null;
		}

		return type.Create<ItemBehavior>();
	}
}
