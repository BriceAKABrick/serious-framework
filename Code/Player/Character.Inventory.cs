namespace Serious;

/// <summary>Pockets and money.</summary>
public sealed partial class Character
{
	/// <summary>Server: how much they can carry, with whatever helps them do it.</summary>
	public float CarryLimit() => Config.MaxWeight + (Data?.Items.Select( x => x.Id ).Distinct().Sum( x => Items.Get( x )?.CarryBonus ?? 0 ) ?? 0);

	public float CarriedWeight() => Data?.Items.Sum( x => x.TotalWeight() ) ?? 0;

	/// <summary>How many of an item they're carrying. Works on the server and on the player's own machine.</summary>
	public int CountItem( string id ) => (Data?.Items ?? Private.Items).Where( x => x.Id == id ).Sum( x => x.Count );
	public bool HasItem( string id, int count = 1 ) => CountItem( id ) >= count;

	/// <summary>Server: whether that many would fit.</summary>
	public bool CanCarry( string id, int count = 1 )
	{
		var item = Items.Get( id );
		return item is not null && Data is not null && CarriedWeight() + item.Weight * count <= CarryLimit() + 0.001f;
	}

	/// <summary>
	/// Server: gives an item. Returns false, and gives nothing, if it's too heavy or doesn't exist.
	/// </summary>
	public bool GiveItem( string id, int count = 1, string meta = null, bool ignoreWeight = false )
	{
		var item = Items.Get( id );
		if ( item is null || Data is null || count <= 0 ) return false;
		if ( !ignoreWeight && !CanCarry( id, count ) ) return false;

		AddToList( Data.Items, item, count, meta );
		MarkDirty();
		return true;
	}

	/// <summary>Adds to a list of stacks, filling up the ones that are already there first.</summary>
	public static void AddToList( List<ItemStack> list, ItemInfo item, int count, string meta )
	{
		var max = Math.Max( 1, item.MaxStack );

		foreach ( var stack in list.Where( x => x.Id == item.Id && x.Meta == meta && x.Count < max ) )
		{
			var moved = Math.Min( count, max - stack.Count );
			stack.Count += moved;
			count -= moved;
			if ( count <= 0 ) return;
		}

		while ( count > 0 )
		{
			var size = Math.Min( count, max );
			list.Add( new ItemStack { Id = item.Id, Count = size, Meta = meta } );
			count -= size;
		}
	}

	/// <summary>Server: takes items away. Returns false, and takes nothing, if they don't have enough.</summary>
	public bool TakeItem( string id, int count = 1 )
	{
		if ( Data is null || count <= 0 || !HasItem( id, count ) ) return false;

		foreach ( var stack in Data.Items.Where( x => x.Id == id ).ToList() )
		{
			var taken = Math.Min( count, stack.Count );
			stack.Count -= taken;
			count -= taken;
			if ( count <= 0 ) break;
		}

		AfterRemoving();
		return true;
	}

	void AfterRemoving()
	{
		Data.Items.RemoveAll( x => x.Count <= 0 );

		if ( !string.IsNullOrEmpty( EquippedId ) && !HasItem( EquippedId ) )
			EquippedId = "";

		MarkDirty();
	}

	/// <summary>
	/// The stack a request is about. The client sends the id it saw too, so a list that changed on the way here
	/// can't make someone drop the wrong thing.
	/// </summary>
	ItemStack StackAt( int index, string id )
	{
		if ( Data is null || index < 0 || index >= Data.Items.Count ) return null;

		var stack = Data.Items[index];
		return stack.Id == id ? stack : null;
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestUse( int index, string id )
	{
		if ( !CanAct ) return;

		var stack = StackAt( index, id );
		var item = stack?.Info();
		if ( item is null ) return;

		if ( Hooks.UsingItem.Run( new ItemEvent { Who = this, Item = item, Stack = stack } ).Cancelled ) return;

		// A handler may have moved or taken it
		if ( Data is null || !Data.Items.Contains( stack ) ) return;

		if ( item.Weapon is not null )
		{
			EquippedId = EquippedId == item.Id ? "" : item.Id;
			return;
		}

		if ( item.OnUse is null || !item.OnUse( this, stack ) ) return;

		// The item's own code may have changed the inventory, so only take it if it's still there
		if ( Data is not null && Data.Items.Contains( stack ) )
		{
			stack.Count--;
			AfterRemoving();
		}
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestDrop( int index, string id, int count )
	{
		if ( !CanAct || IsSeated ) return;

		var stack = StackAt( index, id );
		if ( stack is null ) return;

		if ( stack.Meta == IssuedMeta )
		{
			Notify( "That belongs to your employer", "error" );
			return;
		}

		count = Math.Clamp( count, 1, stack.Count );
		stack.Count -= count;

		DroppedItem.Spawn( stack.Id, count, stack.Meta, WorldPosition + Controller.EyeAngles.WithPitch( 0 ).Forward * 40 + Vector3.Up * 20 );
		AfterRemoving();
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestGiveItem( Character target, int index, string id, int count )
	{
		if ( !CanAct || !IsNear( target, 120 ) || target.Data is null ) return;

		var stack = StackAt( index, id );
		if ( stack is null || stack.Meta == IssuedMeta ) return;

		count = Math.Clamp( count, 1, stack.Count );
		if ( !target.GiveItem( stack.Id, count, stack.Meta ) )
		{
			Notify( "They can't carry that", "error" );
			return;
		}

		var name = stack.Info()?.Name ?? stack.Id;
		stack.Count -= count;
		AfterRemoving();

		Notify( $"You gave {count}x {name}", "volunteer_activism" );
		target.Notify( $"{target.NameFor( this )} gave you {count}x {name}", "volunteer_activism" );
	}

	/// <summary>Server: close enough to touch, by the server's own idea of where everyone is.</summary>
	public bool IsNear( Component other, float distance )
	{
		return other.IsValid() && Vector3.DistanceBetween( WorldPosition, other.WorldPosition ) <= distance;
	}

	// Money -------------------------------------------------------------------------------------------------------

	/// <summary>Server: pays them in cash.</summary>
	public void AddCash( int amount )
	{
		if ( Data is null || amount <= 0 ) return;
		Data.Cash += amount;
		MarkDirty();
	}

	/// <summary>Server: takes cash. Returns false, and takes nothing, if they don't have enough.</summary>
	public bool TakeCash( int amount )
	{
		if ( Data is null || amount < 0 || Data.Cash < amount ) return false;
		Data.Cash -= amount;
		MarkDirty();
		return true;
	}

	/// <summary>Server: pays into their bank account.</summary>
	public void AddBank( int amount )
	{
		if ( Data is null || amount <= 0 ) return;
		Data.Bank += amount;
		MarkDirty();
	}

	/// <summary>Server: charges cash first and then the bank. Returns false if both together aren't enough.</summary>
	public bool Charge( int amount )
	{
		if ( Data is null || amount < 0 || (long)Data.Cash + Data.Bank < amount ) return false;

		var cash = Math.Min( Data.Cash, amount );
		Data.Cash -= cash;
		Data.Bank -= amount - cash;
		MarkDirty();
		return true;
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestGiveCash( Character target, int amount )
	{
		if ( !CanAct || !IsNear( target, 120 ) || target.Data is null || amount <= 0 ) return;

		if ( !TakeCash( amount ) )
		{
			Notify( "You don't have that much cash", "error" );
			return;
		}

		target.AddCash( amount );
		Notify( $"You handed over ${amount:n0}", "payments" );
		target.Notify( $"{target.NameFor( this )} handed you ${amount:n0}", "payments" );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestBank( string stationId, int amount, bool deposit )
	{
		if ( !CanAct || amount <= 0 || Station.For<BankStation>( this, stationId ) is null ) return;

		var from = deposit ? Data.Cash : Data.Bank;
		if ( from < amount )
		{
			Notify( "You don't have that much", "error" );
			return;
		}

		Data.Cash += deposit ? -amount : amount;
		Data.Bank += deposit ? amount : -amount;
		MarkDirty();
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestBuy( string stationId, string itemId, int count )
	{
		if ( !CanAct ) return;

		var station = Station.For<ShopStation>( this, stationId );
		var shop = Shops.Get( station?.ShopId );
		if ( shop is null || !shop.Stock.TryGetValue( itemId, out var price ) ) return;

		if ( !string.IsNullOrEmpty( shop.Job ) && !(OnDuty && JobId == shop.Job) )
		{
			Notify( "This is for staff on duty", "error" );
			return;
		}

		count = Math.Clamp( count, 1, 20 );

		var item = Items.Get( itemId );
		if ( item is null ) return;

		// Job gear stays job gear, whatever happens to the price further down
		var issued = price <= 0;
		var business = Businesses.At( station );

		if ( business is not null )
		{
			if ( !Businesses.Quote( business, station, itemId, out price, out var left ) )
			{
				Notify( "You'd have to ask the staff for that", "error" );
				return;
			}

			if ( left == 0 )
			{
				Notify( "They're out of it", "error" );
				return;
			}

			if ( left > 0 ) count = Math.Min( count, left );
		}

		if ( item.Weapon is { NeedsLicense: true } && price > 0 && !HasItem( "weapon_license" ) )
		{
			Notify( "You need a weapon license from City Hall", "error" );
			return;
		}

		var trade = Hooks.Trading.Run( new TradeEvent { Who = this, Shop = shop, Item = item, Count = count, Price = price } );
		if ( trade.Cancelled ) return;

		price = Math.Max( 0, trade.Price );

		if ( !CanCarry( itemId, count ) )
		{
			Notify( "You can't carry that much", "error" );
			return;
		}

		if ( !Charge( price * count ) )
		{
			Notify( "You can't afford that", "error" );
			return;
		}

		// Free gear belongs to the job, so it goes back when the shift ends
		GiveItem( itemId, count, issued ? IssuedMeta : itemId == "weapon_license" ? Data.FullName() : null );
		Notify( $"{count}x {item.Name}" + (price > 0 ? $" for ${price * count:n0}" : ""), "shopping_bag" );

		if ( business is not null )
			Businesses.Sold( business, station, this, itemId, count, price * count );

		SendCatalog( station );
	}

	/// <summary>Sells things to a shop that buys them. Gear lent by a job can't be sold.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestSell( string stationId, string itemId, int count )
	{
		if ( !CanAct ) return;

		var shop = Shops.Get( Station.For<ShopStation>( this, stationId )?.ShopId );
		var item = Items.Get( itemId );
		if ( shop is null || item is null || !shop.Buys.TryGetValue( itemId, out var price ) ) return;

		if ( !string.IsNullOrEmpty( shop.Job ) && !(OnDuty && JobId == shop.Job) )
		{
			Notify( "This is for staff on duty", "error" );
			return;
		}

		var stacks = Data.Items.Where( x => x.Id == itemId && x.Meta != IssuedMeta ).ToList();
		count = Math.Min( count, stacks.Sum( x => x.Count ) );
		if ( count <= 0 )
		{
			Notify( "You have none to sell", "error" );
			return;
		}

		var trade = Hooks.Trading.Run( new TradeEvent { Who = this, Shop = shop, Item = item, Count = count, Price = price, Selling = true } );
		if ( trade.Cancelled ) return;

		var left = count;
		foreach ( var stack in stacks )
		{
			var taken = Math.Min( left, stack.Count );
			stack.Count -= taken;
			left -= taken;
			if ( left <= 0 ) break;
		}

		AfterRemoving();

		// Whatever a handler did to the inventory meanwhile, only pay for what was really handed over
		var pay = (int)Math.Min( int.MaxValue / 2, (long)Math.Max( 0, trade.Price ) * (count - left) );
		AddCash( pay );
		Notify( $"Sold {count - left}x {item.Name} for ${pay:n0}", "payments" );
	}

	// Stash at home -----------------------------------------------------------------------------------------------

	/// <summary>What's in the open stash. Only filled in for the owner while they're using it.</summary>
	public List<ItemStack> Stash { get; private set; } = new();

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestStash( string stationId, int index, string id, bool deposit )
	{
		var station = Station.For<StashStation>( this, stationId );
		if ( !CanAct || station is null ) return;

		var city = GameManager.Current.City;
		if ( !city.Properties.TryGetValue( station.PropertyId, out var owner ) || owner != CharacterId )
		{
			Notify( "This isn't your home", "error" );
			return;
		}

		if ( !city.Stashes.TryGetValue( station.PropertyId, out var stash ) )
		{
			stash = new();
			city.Stashes[station.PropertyId] = stash;
		}

		if ( deposit )
		{
			var stack = StackAt( index, id );
			if ( stack is not null && stack.Meta != IssuedMeta && stash.Count < 40 && stack.Info() is { } item )
			{
				AddToList( stash, item, stack.Count, stack.Meta );
				stack.Count = 0;
				AfterRemoving();
			}
		}
		else if ( index >= 0 && index < stash.Count && stash[index].Id == id )
		{
			var stack = stash[index];
			if ( GiveItem( stack.Id, stack.Count, stack.Meta ) )
				stash.RemoveAt( index );
			else
				Notify( "You can't carry that much", "error" );
		}

		ReceiveStash( Json.Serialize( stash ) );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveStash( string json )
	{
		Stash = Json.Deserialize<List<ItemStack>>( json ) ?? new();
		Ui.Changed();
	}
}
