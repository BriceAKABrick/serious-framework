namespace Serious;

/// <summary>Every face, haircut and piece of clothing players can pick from. Add your own from any content class.</summary>
public sealed class DefaultWardrobe : SeriousContent
{
	public override void Register()
	{
		Wardrobe.AddSlot( new WardrobeSlot { Id = "face", Name = "Face", Group = "body", Required = true } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "hair", Name = "Hair", Group = "hair" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "beard", Name = "Facial hair", Group = "hair" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "bottoms", Name = "Legs", Group = "clothes", Required = true } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "top", Name = "Top", Group = "clothes", Required = true } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "jacket", Name = "Jacket", Group = "clothes" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "shoes", Name = "Shoes", Group = "clothes" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "hat", Name = "Hat", Group = "extras" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "glasses", Name = "Glasses", Group = "extras" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "neck", Name = "Necklace", Group = "extras" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "wrist", Name = "Wrist", Group = "extras" } );
		Wardrobe.AddSlot( new WardrobeSlot { Id = "gloves", Name = "Gloves", Group = "extras" } );

		Add( "face", "Face 1", "body/human01" );
		Add( "face", "Face 2", "body/human03" );
		Add( "face", "Face 3", "body/human05" );
		Add( "face", "Face 4", "body/human06" );
		Add( "face", "Face 5", "body/human07" );
		Add( "face", "Face 6", "body/human08" );
		Add( "face", "Face 7", "body/human11" );
		Add( "face", "Face 8", "body/human02", female: true );
		Add( "face", "Face 9", "body/human04", female: true );
		Add( "face", "Face 10", "body/human09", female: true );
		Add( "face", "Face 11", "body/human10", female: true );

		Add( "hair", "Scruffy", "hair/hair_shortscruffy/hair_shortscruffy_brown" );
		Add( "hair", "Slicked back", "hair/hair_slickedback/hair_slickedback" );
		Add( "hair", "Thinning", "hair/hair_thinning_short/thinning_short" );
		Add( "hair", "Balding", "hair/hair_balding/hair_baldingbrown" );
		Add( "hair", "Balding, slicked back", "hair/hair_slicked_back_balding/hair_slicked_back_balding" );
		Add( "hair", "Short dreadlocks", "hair/hair_short_dreadlocks/short_dreadlocks" );
		Add( "hair", "Short braids", "hair/hair_short_braids/hair_short_braids" );
		Add( "hair", "Loose", "hair/hair_looseblonde/hair.loose.grey" );
		Add( "hair", "Bob", "hair/hair_bobcut/hair_bobcut" );
		Add( "hair", "Long bob", "hair/hair_longbob/hair_longbob" );
		Add( "hair", "Long", "hair/hair_longbrown/Models/hair_longbrown" );
		Add( "hair", "Long curls", "hair/hair_longcurly/hair_longcurly_brown" );
		Add( "hair", "Long with bangs", "hair/hair_long_bangs/hair_long_bangs" );
		Add( "hair", "Long dreadlocks", "hair/hair_long_dreadlocks/hair_long_dreadlocks" );
		Add( "hair", "Tied dreads", "hair/hair_tied_dreads/hair_tied_dreads" );
		Add( "hair", "Tied braids", "hair/hair_tied_braids/hair_tied_braids" );
		Add( "hair", "Pigtails", "hair/hair_pigtails/hair_pigtails" );
		Add( "hair", "Messy bun", "hair/hair_messy_bun/hair_messy_bun" );
		Add( "hair", "Tight ponytail", "hair/hair_tight_ponytail/hair_tight_ponytail_brown" );

		Add( "beard", "Patchy", "hair/patchy_beard/patchy_beard" );
		Add( "beard", "Medium", "hair/medium_beard/medium_beard" );
		Add( "beard", "Goatee", "hair/goatee/goatee" );
		Add( "beard", "Mutton chops", "hair/mutton_chops/mutton_chops" );
		Add( "beard", "Moustache", "hair/moustache/moustache" );
		Add( "beard", "Handlebar moustache", "hair/handlebar_moustache/handlebar_moustache" );
		Add( "beard", "Long braided", "hair/braided_long_beard/braided_long_beard" );
		Add( "beard", "Beaded", "hair/decorated_beard/decorated_beard" );

		Add( "top", "T-shirt", "shirt/Tshirt/tshirt" );
		Add( "top", "Loose shirt", "shirt/Loose_Shirt/loose_shirt" );
		Add( "top", "Tank top", "shirt/Tanktop/tanktop" );
		Add( "top", "White polo", "shirt/Polo_Shirt/polo_shirt_white" );
		Add( "top", "Polo", "shirt/Polo_Shirt/polo_shirt" );
		Add( "top", "Football shirt", "shirt/Tshirt/football_tshirt" );
		Add( "top", "Flannel shirt", "shirt/Flannel_Shirt/flannel_shirt" );
		Add( "top", "Blue shirt", "shirt/Flannel_Shirt/Variations/Blue_Shirt/blue_shirt" );
		Add( "top", "Shirt and waistcoat", "shirt/Waistcoat_and_Shirt/waistcoat_and_shirt" );
		Add( "top", "Hawaiian shirt", "shirt/Hawaiian_Shirt/Hawaiian Shirt" );
		Add( "top", "Army shirt", "shirt/Army_Shirt/army_shirt" );
		Add( "top", "Crop top", "shirt/Loose_Crop_Top/loose_crop_top" );
		Add( "top", "Purple crop top", "shirt/Loose_Crop_Top/loose_crop_top_purple" );
		Add( "top", "Patterned crop top", "shirt/Loose_Crop_Top/loose_crop_top_pattern" );
		Add( "top", "Loose jumper", "jumper/loose_jumper/loose_jumper" );
		Add( "top", "Woolly jumper", "jumper/loose_jumper/loose_jumper_wooly" );
		Add( "top", "Sleeveless jumper", "jumper/sleeveless_jumper/sleeveless_jumper" );
		Add( "top", "Grey sleeveless jumper", "jumper/sleeveless_jumper/sleeveless_jumper_grey" );
		Add( "top", "Red sleeveless jumper", "jumper/sleeveless_jumper/sleeveless_jumper_red" );
		Add( "top", "Black dress", "dress/simple_dress/simple_dress_black" );
		Add( "top", "Blue dress", "dress/simple_dress/simple_dress_blue" );
		Add( "top", "Plain dress", "dress/simple_dress/simple_dress" );
		Add( "top", "Dotted dress", "dress/dotted_dress/dotted_dress" );
		Add( "top", "Blue overalls", "shirt/Jumpsuit/blue_jumpsuit" );

		Add( "jacket", "Hoodie", "jacket/Hoodie/hoodie" );
		Add( "jacket", "Black hoodie", "jacket/Hoodie/hoodie_black" );
		Add( "jacket", "Brown leather jacket", "jacket/Brown_Leather_Jacket/brown_leather_jacket" );
		Add( "jacket", "Black leather jacket", "jacket/Brown_Leather_Jacket/black_leather_jacket" );
		Add( "jacket", "Biker jacket", "jacket/Biker_Jacket/biker_jacket" );
		Add( "jacket", "Bomber jacket", "jacket/Bomber_Jacket/bomber_jacket" );
		Add( "jacket", "Puffer jacket", "jacket/Puffer_Jacket/puffer_jacket" );
		Add( "jacket", "Blue puffer jacket", "jacket/Puffer_Jacket/puffer_jacket_blue" );
		Add( "jacket", "Orange puffer jacket", "jacket/Puffer_Jacket/puffer_jacket_orange" );
		Add( "jacket", "Sleeveless jacket", "jacket/Sleeveless_Jacket/sleeveless_jacket" );
		Add( "jacket", "Wind breaker", "jacket/Wind_Breaker/wind_breaker" );
		Add( "jacket", "Winter coat", "jacket/Winter_Coat/winter_coat" );
		Add( "jacket", "Raincoat", "jacket/Raincoat/raincoat" );
		Add( "jacket", "Cardigan", "jumper/cardigan/cardigan" );
		Add( "jacket", "Dark cardigan", "jumper/cardigan/cardigan_dark" );
		Add( "jacket", "Colorful cardigan", "jumper/cardigan/cardigan_colored" );

		Add( "bottoms", "Jeans", "trousers/Jeans/jeans" );
		Add( "bottoms", "Black jeans", "trousers/Jeans/jeans_black" );
		Add( "bottoms", "Loose jeans", "trousers/LooseJeans/loose_jeans" );
		Add( "bottoms", "Smart trousers", "trousers/SmartTrousers/trousers.smart" );
		Add( "bottoms", "Loose trousers", "trousers/LooseTrousers/loose_trousers" );
		Add( "bottoms", "Brown cargo pants", "trousers/CargoPants/brown_cargo_pants" );
		Add( "bottoms", "Army cargo pants", "trousers/CargoPants/cargo_pants_army" );
		Add( "bottoms", "Work trousers", "trousers/CargoPants/binman_trousers" );
		Add( "bottoms", "Track pants", "trousers/TrackieBottoms/trackie_bottoms" );
		Add( "bottoms", "Black track pants", "trousers/TrackieBottoms/trackie_bottoms_black" );
		Add( "bottoms", "Shorts", "shorts/shorts/shorts" );
		Add( "bottoms", "Summer shorts", "shorts/summer_shorts/Summer Shorts" );
		Add( "bottoms", "Football shorts", "shorts/football_shorts/football_shorts" );
		Add( "bottoms", "Skirt", "dress/standard_skirt/standard_skirt" );
		Add( "bottoms", "Black denim skirt", "dress/denim_skirt/denim_skirt_black" );
		Add( "bottoms", "Blue denim skirt", "dress/denim_skirt/denim_skirt_blue" );
		Add( "bottoms", "Green denim skirt", "dress/denim_skirt/denim_skirt_green" );

		Add( "shoes", "Sneakers", "shoes/Sneakers/sneakers" );
		Add( "shoes", "Blue sneakers", "shoes/Sneakers/blue_sneakers" );
		Add( "shoes", "Trainers", "shoes/Trainers/trainers" );
		Add( "shoes", "Flat shoes", "shoes/FlatShoes/Textures/flat_shoes" );
		Add( "shoes", "Black boots", "shoes/Boots/black_boots" );
		Add( "shoes", "Army boots", "shoes/Boots/army_boots" );
		Add( "shoes", "Black heeled boots", "shoes/Boot_Heels/boot_heels_black" );
		Add( "shoes", "Brown heeled boots", "shoes/Boot_Heels/boot_heels_brown" );
		Add( "shoes", "Red heeled boots", "shoes/Boot_Heels/boot_heels_red" );
		Add( "shoes", "Clogs and socks", "shoes/Crocs_and_Socks/clogs_and_socks" );
		Add( "shoes", "Slippers", "shoes/Slippers/slippers" );

		Add( "gloves", "Fingerless gloves", "gloves/fingerless_gloves/fingerless_gloves" );
		Add( "gloves", "Black rubber gloves", "gloves/rubber_gloves/rubber_gloves_black" );
		Add( "gloves", "Blue rubber gloves", "gloves/rubber_gloves/rubber_gloves" );

		Add( "hat", "Beanie", "hat/Beanie/beanie" );
		Add( "hat", "Red beanie", "hat/Beanie/beanie_red" );
		Add( "hat", "Green beanie", "hat/Beanie/beanie_green" );
		Add( "hat", "Baseball cap", "hat/Baseball_Cap/baseball_cap" );
		Add( "hat", "Black baseball cap", "hat/Baseball_Cap/baseball_cap_black" );
		Add( "hat", "Blue and white cap", "hat/Baseball_Cap/baseball_cap_blue_white" );
		Add( "hat", "Brown baseball cap", "hat/Baseball_Cap/baseball_cap_brown" );
		Add( "hat", "Bucket hat", "hat/Bucket_Hat/bucket_hat" );
		Add( "hat", "Black bucket hat", "hat/Bucket_Hat/bucket_hat_black" );
		Add( "hat", "Flat cap", "hat/Flatcap/flatcap" );
		Add( "hat", "Fedora", "hat/Fedora/fedora" );
		Add( "hat", "Brown fedora", "hat/Fedora/fedora_brown" );
		Add( "hat", "Trapper hat", "hat/Trapper_Hat/trapper_hat" );
		Add( "hat", "Cloth trapper hat", "hat/Trapper_Hat/trapper_hat_cloth" );
		Add( "hat", "Balaclava", "hat/Balaclava/balaclava" );
		Add( "hat", "Headphones", "hat/Headphones/Models/headphones" );

		Add( "glasses", "Reading glasses", "glasses/Nerdy_Glasses/nerdy_glasses" );
		Add( "glasses", "Party glasses", "glasses/Party_Glasses/party_glasses" );

		Add( "neck", "Pearl necklace", "necklace/pearl_necklace/pearl_necklace" );
		Add( "neck", "Vintage necklace", "necklace/vintage_necklace/vintage_necklace" );

		Add( "wrist", "Watch", "watch/modern_watch/modern_watch" );
	}

	static void Add( string slot, string name, string file, bool female = false )
	{
		Wardrobe.Add( new WardrobeItem { Id = $"models/citizen_clothes/{file}.clothing", Slot = slot, Name = name, Female = female } );
	}
}
