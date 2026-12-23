namespace Serious;

/// <summary>
/// The drug trade: somewhere to get the raw material, a table to turn it into something, and buyers who pay in marked
/// bills. In Harlow each drug has its own building. Everything runs out until it restocks, and each person only gets so
/// much, so nobody can stand in one place and get rich.
/// </summary>
public sealed class Underworld : SeriousContent
{
	/// <summary>What buyers want: item id to the most they'd pay for one.</summary>
	public static readonly Dictionary<string, int> StreetPrices = new() { ["weed"] = 75, ["cocaine"] = 135, ["meth"] = 190 };

	public override int Order => 1;

	public override void Register()
	{
		Skills.Add( new SkillInfo { Id = "foraging", Name = "Foraging", Icon = "potted_plant", Description = "Better chance of getting more from every plant and dig." } );
		Skills.Add( new SkillInfo { Id = "chemistry", Name = "Chemistry", Icon = "science", Description = "Work faster in a lab, and spoil less." } );
		Skills.Add( new SkillInfo { Id = "street", Name = "Street smarts", Icon = "visibility", Description = "Better prices from buyers, and fewer calls to the police." } );

		AddItems();
		AddRecipes();
		AddPlaces();
	}

	static void AddItems()
	{
		Contraband( "weed_leaf", "Fresh weed", "Needs drying and packing before it's worth anything.", "grass", 0.25f, 40 );
		Contraband( "coca_leaf", "Coca leaves", "A whole sack doesn't come to much.", "eco", 0.2f, 40 );
		Contraband( "chemicals", "Unlabelled chemicals", "The label's been scraped off. Don't open it.", "science", 0.6f, 20 );
		Contraband( "weed", "Bag of weed", "Somebody will want this.", "shopping_bag", 0.1f, 25 );
		Contraband( "cocaine", "Bag of cocaine", "Years in prison, in a very small bag.", "shopping_bag", 0.1f, 25 );
		Contraband( "meth", "Bag of meth", "The city would be better off without it.", "shopping_bag", 0.1f, 25 );
	}

	static void Contraband( string id, string name, string description, string icon, float weight, int stack )
	{
		Items.Add( new ItemInfo { Id = id, Name = name, Description = description, Icon = icon, Weight = weight, MaxStack = stack, Illegal = true } );
	}

	static void AddRecipes()
	{
		Cook( "weed", "weed_leaf", 3, 5 );
		Cook( "cocaine", "coca_leaf", 5, 8 );
		Cook( "meth", "chemicals", 3, 11 );
	}

	static void Cook( string makes, string from, int count, float seconds )
	{
		// Five bags at a time too, so there's less clicking
		foreach ( var batch in new[] { 1, 5 } )
		{
			Recipes.Add( new Recipe
			{
				Id = $"{makes}_{batch}",
				Name = batch == 1 ? null : $"{Items.Get( makes ).Name}, five at once",
				Bench = $"lab_{makes}",
				Needs = new() { [from] = count * batch },
				Makes = new() { [makes] = batch },
				Seconds = seconds * (batch == 1 ? 1 : 3.5f),
				OnMade = who => who.AddExperience( "chemistry", 6 * batch )
			} );
		}
	}

	static void AddPlaces()
	{
		HiddenPlaces.Add( new HiddenPlaceInfo
		{
			Id = "weed_field",
			Name = "Weed farm",
			Rumour = "the weed farm",
			Count = 2,
			Supply = 90,
			PerPerson = 45,
			Build = place => Field( place, "weed_leaf", "Weed plant", GreeneryKind.Plant, 74 )
		} );

		HiddenPlaces.Add( new HiddenPlaceInfo
		{
			Id = "coca_field",
			Name = "Coca farm",
			Rumour = "the coca",
			Supply = 90,
			PerPerson = 50,
			Build = place => Field( place, "coca_leaf", "Coca bush", GreeneryKind.Lime, 120 )
		} );

		HiddenPlaces.Add( new HiddenPlaceInfo
		{
			Id = "chemical_drop",
			Name = "Chemical dump",
			Rumour = "the stolen chemicals",
			Supply = 40,
			PerPerson = 24,
			Build = place =>
			{
				for ( var i = 0; i < 5; i++ )
				{
					var at = Rotation.FromYaw( i * 72 ).Forward * 78;
					HiddenPlaces.Prop( place, "models/sbox/warehouse/oil_drums/oil_drum_a.vmdl", at, i * 40 );
					Harvest( place, $"{i}", "Chemical drum", "chemicals", at, new Vector3( 28, 28, 38 ), "Filling a can" );
				}

				HiddenPlaces.Prop( place, "models/sbox/warehouse/wooden_pallet/pallet.vmdl", Vector3.Zero, 20 );
			}
		} );

		HiddenPlaces.Add( new HiddenPlaceInfo
		{
			Id = "lab",
			Name = "Drug lab",
			Rumour = "the lab",
			Supply = 0,
			BustReward = 1500,
			Build = place =>
			{
				// A container to work behind, a long table, and everything it takes
				HiddenPlaces.Prop( place, "models/sbox/warehouse/shipping_container/shipping_container_03.vmdl", new Vector3( 0, 98, 0 ) );
				HiddenPlaces.Prop( place, "models/sbox/home/cafeteria_table/cafeteria_table.vmdl", new Vector3( 0, 14, 0 ), 90 );
				HiddenPlaces.Prop( place, "models/sbox/kitchen/cooking_pots_pans/pot_a.vmdl", new Vector3( -30, 14, 30 ), 30, false );
				HiddenPlaces.Prop( place, "models/sbox/office/desk_lamp/desk_lamp.vmdl", new Vector3( 44, 20, 30 ), 200, false );
				HiddenPlaces.Prop( place, "models/sbox/industrial/gas_cylinder_tall/gas_cylinder_tall.vmdl", new Vector3( -92, 24, 0 ) );
				HiddenPlaces.Prop( place, "models/sbox/industrial/gas_cylinder_tall/gas_cylinder_tall_02.vmdl", new Vector3( -92, 0, 0 ), 60 );
				HiddenPlaces.Prop( place, "models/sbox/warehouse/oil_drums/oil_drum_a.vmdl", new Vector3( 96, 18, 0 ), 25 );
				HiddenPlaces.Place<LabStation>( place, "table", "Lab table", "science", "Make something", new Vector3( 0, 14, 0 ), new Vector3( 132, 40, 34 ) );
			}
		} );

		HiddenPlaces.Add( new HiddenPlaceInfo
		{
			Id = "buyer",
			Name = "Drug dealer",
			Rumour = "somebody buying",
			Count = 3,
			Urban = true,
			Stay = 0.6f,
			Supply = 45,
			PerPerson = 25,
			Stock = place =>
			{
				// Each of them wants two of the three, so knowing who buys what is worth something
				foreach ( var id in StreetPrices.Keys.OrderBy( x => Random.Shared.Next() ).Take( 2 ) )
					place.Notes[id] = (int)(StreetPrices[id] * Random.Shared.Float( 0.8f, 1.15f ));
			},
			Build = place =>
			{
				HiddenPlaces.Person( place, Vector3.Zero, 0, "models/clothing/jacket/hoodie_and_jacket/hoodie_and_jacket.clothing", "models/clothing/hat/snapback/snapback_black.clothing" );
				HiddenPlaces.Place<BuyerStation>( place, "deal", "Somebody waiting", "visibility", "Talk to him", Vector3.Zero, new Vector3( 26, 26, 72 ) );
			}
		} );
	}

	static void Field( HiddenPlace place, string item, string title, GreeneryKind kind, float height )
	{
		for ( var i = 0; i < 8; i++ )
		{
			var at = new Vector3( (i % 4 - 1.5f) * 72 + Random.Shared.Float( -9, 9 ), (i / 4 - 0.5f) * 92 + Random.Shared.Float( -9, 9 ), 0 );
			var plant = new GameObject( place.GameObject, true, title );
			plant.LocalPosition = at;
			plant.LocalRotation = Rotation.FromYaw( Random.Shared.Next( 360 ) );

			var greenery = plant.AddComponent<Greenery>();
			greenery.Kind = kind;
			greenery.Height = height * Random.Shared.Float( 0.85f, 1.15f );
			greenery.Seed = Random.Shared.Next( 1, 7 );
			greenery.Solid = false;

			// The component made its model when it was added, before it knew any of that
			greenery.Enabled = false;
			greenery.Enabled = true;

			Harvest( place, $"{i}", title, item, at, new Vector3( 34, 34, 60 ), "Picking" );
		}
	}

	static void Harvest( HiddenPlace place, string name, string title, string item, Vector3 at, Vector3 size, string doing )
	{
		var station = HiddenPlaces.Place<HarvestStation>( place, name, title, "back_hand", "Take some", at, size );
		station.ItemId = item;
		station.Doing = doing;
	}
}

/// <summary>Plants, sacks or a drum in a hidden place.</summary>
public sealed class HarvestStation : HiddenStation
{
	[Property] public string ItemId { get; set; } = "";
	[Property] public string Doing { get; set; } = "Picking";

	TimeUntil _grown = 0;

	protected override void Open( Character who, HiddenPlace place )
	{
		if ( !_grown )
		{
			who.Notify( "This one's been picked clean. Try another.", "schedule" );
			return;
		}

		if ( place.LeftFor( who ) <= 0 )
		{
			who.Notify( place.Left <= 0 ? "There's nothing left here" : "You've taken all you dare from here", "error" );
			return;
		}

		who.Progress( Doing, 4, () =>
		{
			if ( !_grown || !place.IsValid() ) return;

			var count = Math.Min( place.LeftFor( who ), 1 + (Random.Shared.Next( 100 ) < 35 + who.GetSkill( "foraging" ) * 3 ? 1 : 0) );
			if ( count <= 0 ) return;

			if ( !who.GiveItem( ItemId, count ) )
			{
				who.Notify( "You can't carry any more", "error" );
				return;
			}

			_grown = 25;
			place.Use( who, count );
			who.AddExperience( "foraging", 3 );
			who.Notify( $"{count}x {Items.Get( ItemId )?.Name}", "add_circle" );
		}, near: this );
	}
}

/// <summary>The table where drugs get made. Now and then somebody notices the smell.</summary>
public sealed class LabStation : HiddenStation
{
	/// <summary>"lab" makes everything. "lab_weed", "lab_cocaine" and "lab_meth" only make the one.</summary>
	[Property] public string Bench { get; set; } = "lab";

	protected override void Open( Character who, HiddenPlace place )
	{
		if ( Random.Shared.Next( 100 ) < 6 )
			GameManager.Current.Dispatch( $"Strange chemical smell reported {place.Area}", place.WorldPosition );

		who.OpenBench( this, Bench );
	}
}

/// <summary>
/// Somebody who buys drugs. They pay less the more they've already had, they run out of money until they restock, and
/// sometimes a neighbour calls the police.
/// </summary>
public sealed class BuyerStation : HiddenStation
{
	static int PriceNow( Character who, HiddenPlace place, string id )
	{
		var full = place.Notes.TryGetValue( id, out var price ) ? price : 0;
		var supply = Math.Max( 1, place.Info?.Supply ?? 1 );
		return (int)(full * (1 - 0.45f * place.Used / supply) * (1 + who.GetSkill( "street" ) * 0.01f));
	}

	protected override void Open( Character who, HiddenPlace place )
	{
		var rows = new List<MenuOption>();

		foreach ( var id in place.Notes.Keys )
		{
			var have = who.CountItem( id );
			var most = Math.Min( have, place.LeftFor( who ) );
			var name = Items.Get( id )?.Name ?? id;
			var hint = have == 0 ? "You don't have any" : most == 0 ? "He's had enough from you" : $"${PriceNow( who, place, id ):n0} each, in marked bills. He'll take {most}.";

			rows.Add( new MenuOption( $"Sell one {name.ToLowerInvariant()}", () => Sell( who, place, id, 1 ), hint, "sell", most == 0 ) );
			if ( most > 1 )
				rows.Add( new MenuOption( $"Sell {most}", () => Sell( who, place, id, most ), "It takes longer to count", "sell" ) );
		}

		who.ShowMenu( "Somebody waiting", rows, this, place.Left <= 0 ? "\"I'm all out of money. Come find me another day.\"" : "\"You got something for me?\"" );
	}

	void Sell( Character who, HiddenPlace place, string id, int count )
	{
		who.Progress( "Making the deal", 2 + count * 0.5f, () =>
		{
			if ( !place.IsValid() ) return;

			count = Math.Min( count, Math.Min( who.CountItem( id ), place.LeftFor( who ) ) );
			var price = PriceNow( who, place, id );
			if ( count <= 0 || price <= 0 || !who.TakeItem( id, count ) ) return;

			place.Use( who, count );
			who.GiveItem( "marked_bills", price * count, null, ignoreWeight: true );
			who.AddExperience( "street", 3 * count );
			who.Notify( $"${price * count:n0} in marked bills", "payments" );

			if ( Random.Shared.Next( 100 ) < Math.Max( 6, 22 - who.GetSkill( "street" ) ) )
				GameManager.Current.Dispatch( $"Drug deal reported {place.Area}", place.WorldPosition );
		}, near: this );
	}
}

public sealed partial class Character
{
	const int FencePerHour = 3000;

	/// <summary>
	/// Server: the man in the coat. He never moves, but he only washes a little at a time and keeps a quarter. More than
	/// that takes a business. He also knows where things are, for a price.
	/// </summary>
	public void OpenFence( Station station )
	{
		var rows = new List<MenuOption>
		{
			new( "Clean marked bills", () => LaunderBills(), $"75 cents on the dollar, up to ${FencePerHour:n0} an hour", "local_laundry_service", !HasItem( "marked_bills" ) ),
			new( "Buy a burner phone, $400", () =>
			{
				if ( HasItem( "burner_phone" ) || !CanCarry( "burner_phone" ) || !TakeCash( 400 ) )
				{
					Notify( "Cash only, and one each", "error" );
					return;
				}

				GiveItem( "burner_phone" );
				Notify( "It'll text you when there's news", "sms" );
			}, "You hear about it when something restocks or moves", "phone_iphone", HasItem( "burner_phone" ) )
		};

		foreach ( var place in HiddenPlaces.All.Where( x => HiddenPlaces.Active.Any( y => y.PlaceId == x.Id ) ) )
		{
			rows.Add( new MenuOption( $"Ask about {place.Rumour}", () =>
			{
				var found = HiddenPlaces.Active.Where( x => x.PlaceId == place.Id ).OrderBy( x => Random.Shared.Next() ).FirstOrDefault();
				if ( !found.IsValid() )
				{
					Notify( "\"Haven't heard a thing.\"", "visibility_off" );
					return;
				}

				if ( !TakeItem( "marked_bills", 350 ) )
				{
					Notify( "He wants $350 in marked bills", "error" );
					return;
				}

				ReceiveText( "Unknown", $"{found.Name}: {found.Area}. You didn't hear it from me." );
			}, "$350 in marked bills", "hearing" ) );
		}

		ShowMenu( station.Title, rows, station, "\"Keep your voice down.\"" );
	}

	void LaunderBills()
	{
		var hour = DateTime.UtcNow.ToString( "yyyyMMddHH" );
		var used = GetData( "fence.hour", "" ) == hour ? GetData( "fence.used", 0 ) : 0;
		var bills = Math.Min( CountItem( "marked_bills" ), FencePerHour - used );

		if ( bills <= 0 )
		{
			Notify( "\"That's all I can move this hour. You need somebody with a business.\"", "error" );
			return;
		}

		Progress( "Counting it out", 6, () =>
		{
			if ( !TakeItem( "marked_bills", bills ) ) return;

			SetData( "fence.hour", hour );
			SetData( "fence.used", used + bills );
			AddCash( (int)(bills * 0.75f) );
			Notify( $"${bills:n0} in marked bills became ${(int)(bills * 0.75f):n0} clean", "payments" );
		} );
	}
}
