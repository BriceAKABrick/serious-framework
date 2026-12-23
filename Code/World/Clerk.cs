namespace Serious;

/// <summary>
/// Somebody standing behind a counter. They're only there to be seen: the counter in front of them is the station.
/// Every machine makes its own, so they cost nothing on the network.
/// </summary>
[Title( "Clerk" ), Category( "Serious" ), Icon( "person" )]
public sealed class Clerk : Component
{
	/// <summary>Different numbers give different faces and hair.</summary>
	[Property] public int Seed { get; set; }

	/// <summary>Clothing files to wear, on top of plain trousers and shoes.</summary>
	[Property] public List<string> Outfit { get; set; } = new();

	static readonly string[] Hair =
	{
		"models/citizen_clothes/hair/hair_shortscruffy/hair_shortscruffy_brown.clothing",
		"models/citizen_clothes/hair/hair_bobcut/hair_bobcut.clothing",
		"models/citizen_clothes/hair/hair_slickedback/hair_slickedback.clothing",
		"models/clothing/hair/short_fuzzy_hair/short_fuzzy_hair.clothing",
		"models/citizen_clothes/hair/hair_longbob/hair_longbob.clothing",
		"models/citizen_clothes/hair/hair_balding/hair_baldingbrown.clothing"
	};

	GameObject _body;

	protected override void OnStart()
	{
		if ( Application.IsDedicatedServer ) return;

		_body = new GameObject( GameObject, true, "Body" );
		_body.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;

		var renderer = _body.AddComponent<SkinnedModelRenderer>();
		renderer.Model = Model.Load( "models/citizen_human/human.vmdl" );
		renderer.Set( "b_grounded", true );

		var dresser = _body.AddComponent<Dresser>();
		dresser.Source = Dresser.ClothingSource.Manual;
		dresser.BodyTarget = renderer;

		var random = new Random( Seed );
		dresser.ManualTint = random.Float( 0.1f, 0.9f );
		dresser.ManualAge = random.Float( 0.2f, 0.8f );

		// Trousers and shoes first, so anything in the outfit that covers the same part takes their place
		var outfit = new ClothingContainer();
		Wear( outfit, "models/citizen_clothes/trousers/Jeans/jeans_black.clothing" );
		Wear( outfit, "models/citizen_clothes/shoes/Boots/black_boots.clothing" );
		Wear( outfit, Hair[Seed % Hair.Length] );

		foreach ( var path in Outfit )
			Wear( outfit, path );

		dresser.Apply( outfit );
	}

	static void Wear( ClothingContainer outfit, string path )
	{
		var clothing = ResourceLibrary.Get<Clothing>( path );
		if ( clothing is not null )
			outfit.Add( clothing );
	}
}
