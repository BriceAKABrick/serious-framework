namespace Serious;

/// <summary>A row in the character creator: hair, shoes, hats.</summary>
public sealed class WardrobeSlot
{
	public string Id { get; set; }
	public string Name { get; set; }

	/// <summary>Which page it's on: "body", "hair", "clothes" or "extras".</summary>
	public string Group { get; set; } = "extras";

	/// <summary>There has to be something in it, so there's no "None".</summary>
	public bool Required { get; set; }
}

/// <summary>Something to pick in a row. The Id is the path of a .clothing file.</summary>
public sealed class WardrobeItem
{
	public string Id { get; set; }
	public string Slot { get; set; }
	public string Name { get; set; }

	/// <summary>For faces: this one is on a woman's body.</summary>
	public bool Female { get; set; }

	public Clothing Clothing => ResourceLibrary.Get<Clothing>( Id );

	/// <summary>Can its color be changed? Most hair can.</summary>
	public bool CanTint => Clothing is { AllowTintSelect: true };
}

/// <summary>What there is to wear. Register things from a content class.</summary>
public static class Wardrobe
{
	static readonly List<WardrobeSlot> Slots_ = new();
	static readonly Dictionary<string, WardrobeItem> Items_ = new();

	/// <summary>In the order they get put on.</summary>
	public static IReadOnlyList<WardrobeSlot> Slots => Slots_;

	public static void AddSlot( WardrobeSlot slot )
	{
		if ( slot is null || string.IsNullOrWhiteSpace( slot.Id ) ) return;
		Slots_.RemoveAll( x => x.Id == slot.Id );
		Slots_.Add( slot );
	}

	public static void Add( WardrobeItem item )
	{
		if ( item is null || string.IsNullOrWhiteSpace( item.Id ) ) return;
		Items_[item.Id] = item;
	}

	public static WardrobeItem Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return Items_.TryGetValue( id, out var item ) ? item : null;
	}

	public static List<WardrobeItem> In( string slot ) => Items_.Values.Where( x => x.Slot == slot ).ToList();

	public static void Clear()
	{
		Slots_.Clear();
		Items_.Clear();
	}
}

/// <summary>What somebody looks like. Saved with the character, and sent to everyone as text.</summary>
public sealed class Appearance
{
	public sealed class Worn
	{
		public string Id { get; set; }

		/// <summary>0 to 1 along the colors the item comes in.</summary>
		public float Tint { get; set; } = 0.5f;
	}

	/// <summary>0 to 1, across the range of skin tones.</summary>
	public float Skin { get; set; } = 0.5f;

	/// <summary>0 to 1, from young to old. It follows the character's age.</summary>
	public float Age { get; set; } = 0.12f;

	/// <summary>0 to 1, from dark brown to pale grey.</summary>
	public float Eyes { get; set; } = 0.1f;

	/// <summary>Slot id to what's in it.</summary>
	public Dictionary<string, Worn> Wearing { get; set; } = new();

	public WardrobeItem ItemIn( string slot ) => Wearing.TryGetValue( slot, out var worn ) ? Wardrobe.Get( worn?.Id ) : null;
	public float TintOf( string slot ) => Wearing.TryGetValue( slot, out var worn ) && worn is not null ? worn.Tint : 0.5f;

	public void Wear( string slot, WardrobeItem item )
	{
		if ( item is null )
		{
			Wearing.Remove( slot );
			return;
		}

		Wearing[slot] = new Worn { Id = item.Id, Tint = item.Clothing?.TintDefault ?? 0.5f };
	}

	public void SetTint( string slot, float tint )
	{
		if ( Wearing.TryGetValue( slot, out var worn ) && worn is not null )
			worn.Tint = tint;
	}

	public static float AgeFrom( int years ) => ((years - 18) / 62f).Clamp( 0, 1 );

	public string ToText() => Json.Serialize( this );

	/// <summary>Reads one back. Anything that isn't in the wardrobe is left out, so a cheat can't wear whatever they like.</summary>
	public static Appearance Read( string text )
	{
		Appearance look = null;

		try
		{
			look = string.IsNullOrWhiteSpace( text ) ? null : Json.Deserialize<Appearance>( text );
		}
		catch ( Exception )
		{
			// Bad text from a client isn't worth more than an empty look
		}

		if ( look is null ) return null;

		look.Skin = Fraction( look.Skin );
		look.Age = Fraction( look.Age );
		look.Eyes = Fraction( look.Eyes );

		var clean = new Dictionary<string, Worn>();
		foreach ( var slot in Wardrobe.Slots )
		{
			var item = look.Wearing is null ? null : look.ItemIn( slot.Id );
			if ( item is not null && item.Slot == slot.Id )
				clean[slot.Id] = new Worn { Id = item.Id, Tint = Fraction( look.TintOf( slot.Id ) ) };
			else if ( slot.Required && Wardrobe.In( slot.Id ).FirstOrDefault() is { } first )
				clean[slot.Id] = new Worn { Id = first.Id };
		}

		look.Wearing = clean;
		return look;
	}

	static float Fraction( float value ) => float.IsFinite( value ) ? value.Clamp( 0, 1 ) : 0.5f;

	/// <summary>Somebody new. The same seed always gives the same person.</summary>
	public static Appearance Random( int seed )
	{
		var random = new Random( seed );
		var look = new Appearance { Skin = random.Float( 0, 1 ), Eyes = random.Float( 0, 1 ), Age = random.Float( 0.05f, 0.45f ) };

		foreach ( var slot in Wardrobe.Slots )
		{
			var female = look.ItemIn( "face" )?.Female ?? false;
			var chance = slot.Required || slot.Id == "shoes" ? 100 : slot.Id switch { "hair" => 96, "beard" => female ? 0 : 45, "jacket" => 45, _ => 14 };
			if ( random.Next( 100 ) >= chance ) continue;

			var choices = Wardrobe.In( slot.Id );
			if ( choices.Count == 0 ) continue;

			look.Wear( slot.Id, choices[random.Next( choices.Count )] );
			look.SetTint( slot.Id, random.Float( 0, 1 ) );
		}

		// Nobody's beard is a different color from their hair
		look.SetTint( "beard", look.TintOf( "hair" ) );
		return look;
	}

	/// <summary>Turns it into something the engine's Dresser can put on.</summary>
	public ClothingContainer ToOutfit()
	{
		var outfit = new ClothingContainer { Age = Age, Tint = Skin, EyeColor = Eyes };

		// Always something underneath. Anything that covers the same part takes its place.
		PutOn( outfit, "models/citizen_clothes/underwear/boxers/black_boxers.clothing" );
		if ( ItemIn( "face" )?.Female ?? false )
			PutOn( outfit, "models/citizen_clothes/underwear/bra/bra_black.clothing" );

		foreach ( var slot in Wardrobe.Slots )
		{
			if ( ItemIn( slot.Id ) is { } item )
				PutOn( outfit, item.Id, TintOf( slot.Id ) );
		}

		return outfit;
	}

	static void PutOn( ClothingContainer outfit, string path, float? tint = null )
	{
		var clothing = ResourceLibrary.Get<Clothing>( path );
		if ( clothing is null ) return;

		var entry = outfit.Add( clothing );
		if ( clothing.AllowTintSelect )
			entry.Tint = tint;
	}

	/// <summary>Dresses a body like this, with a uniform on top if there is one.</summary>
	public void Apply( Dresser dresser, IEnumerable<string> uniform = null )
	{
		if ( !dresser.IsValid() ) return;

		var outfit = ToOutfit();
		foreach ( var path in uniform ?? Enumerable.Empty<string>() )
			PutOn( outfit, path );

		dresser.UpdateAppearance( outfit );
		dresser.Apply( outfit );
	}
}
