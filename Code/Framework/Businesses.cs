namespace Serious;

/// <summary>
/// A business a player can own. It has a whitelisted job for its staff, an account, stock on its shelves, and books the
/// police can look through. Register these with <see cref="Businesses.Add"/>.
///
/// With staff nearby it sells everything, at the owner's prices, from its own stock. With nobody in, an NPC sells the
/// <see cref="Basics"/> for more.
/// </summary>
public sealed class BusinessInfo
{
	public string Id { get; set; }
	public string Name { get; set; }

	/// <summary>The job its staff have. Its last rank is the owner's.</summary>
	public string JobId { get; set; }

	/// <summary>What the city charges for it, once staff have approved the owner.</summary>
	public int Price { get; set; } = 50000;

	/// <summary>The shop it sells from. Leave empty if it doesn't sell items.</summary>
	public string ShopId { get; set; }

	/// <summary>Set this for a dealership, to sell every vehicle that has a price.</summary>
	public bool SellsVehicles { get; set; }

	/// <summary>What the NPC sells when no staff are in: item ids, or vehicle ids for a dealership.</summary>
	public HashSet<string> Basics { get; set; } = new();

	/// <summary>How much more the NPC charges. 1.5 is half as much again.</summary>
	public float NpcMarkup { get; set; } = 1.5f;

	/// <summary>The owner's share of what the NPC sells.</summary>
	public float NpcShare { get; set; } = 0.2f;

	/// <summary>What restocking costs, as a share of the normal price.</summary>
	public float Wholesale { get; set; } = 0.5f;

	/// <summary>What staff earn on each sale and bill, as a share of it.</summary>
	public float Commission { get; set; } = 0.1f;

	/// <summary>Most of one thing it has room for.</summary>
	public int MaxStock { get; set; } = 60;

	/// <summary>What an NPC charges to patch up the car outside. 0 for no such thing.</summary>
	public int PatchUpPrice { get; set; }

	public JobInfo Job => Jobs.Get( JobId );
	public int OwnerRank => Math.Max( 0, (Job?.Ranks.Count ?? 1) - 1 );

	/// <summary>Everything it sells: item or vehicle id to the normal price.</summary>
	public Dictionary<string, int> Goods()
	{
		return SellsVehicles
			? VehicleModels.All.Where( x => x.Price > 0 ).OrderBy( x => x.Price ).ToDictionary( x => x.Id, x => x.Price )
			: Shops.Get( ShopId )?.Stock ?? new();
	}

	public string GoodName( string id ) => (SellsVehicles ? VehicleModels.Get( id )?.Name : Items.Get( id )?.Name) ?? id;
}

/// <summary>What a counter has for sale right now. The server works it out, and sends it to whoever opens the menu.</summary>
public sealed class Catalog
{
	public sealed class Row
	{
		public string Id { get; set; }
		public int Price { get; set; }

		/// <summary>How many are left, or -1 when it can't run out.</summary>
		public int Left { get; set; } = -1;
	}

	public string StationId { get; set; } = "";
	public string Note { get; set; } = "";

	/// <summary>There's a desk to ask about work at.</summary>
	public bool HasDesk { get; set; }
	public List<Row> Rows { get; set; } = new();
}

/// <summary>Every business, and the server's side of running them.</summary>
public static class Businesses
{
	/// <summary>Staff have to be this close to a counter to serve at it.</summary>
	public const float StaffRange = 1500;

	/// <summary>What the city adds to every delivery, and part of what the courier earns.</summary>
	public const int DeliveryFee = 60;

	/// <summary>The most marked money that can go through one business in an hour.</summary>
	public const int LaunderPerHour = 10000;

	static readonly Dictionary<string, BusinessInfo> All_ = new();

	public static IEnumerable<BusinessInfo> All => All_.Values;

	public static void Add( BusinessInfo business )
	{
		if ( business is null || string.IsNullOrWhiteSpace( business.Id ) || string.IsNullOrWhiteSpace( business.JobId ) )
		{
			Log.Warning( "[Serious] Skipped a business with no Id or JobId" );
			return;
		}

		business.Name ??= business.Id;
		All_[business.Id] = business;
	}

	public static BusinessInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var business ) ? business : null;
	}

	public static void Clear() => All_.Clear();

	public static BusinessInfo ForJob( string jobId ) => All.FirstOrDefault( x => x.JobId == jobId );

	/// <summary>The business a station belongs to, or null.</summary>
	public static BusinessInfo At( Station station ) => station switch
	{
		ShopStation shop => All.FirstOrDefault( x => !string.IsNullOrEmpty( x.ShopId ) && x.ShopId == shop.ShopId ),
		DealershipStation => All.FirstOrDefault( x => x.SellsVehicles ),
		DutyStation duty => ForJob( duty.JobId ),
		_ => null
	};

	/// <summary>Somewhere to go to work for a job: a duty station if there is one, or else the business's counter.</summary>
	public static Station Workplace( string jobId )
	{
		return Station.All.OfType<DutyStation>().FirstOrDefault( x => x.JobId == jobId )
			?? Station.All.FirstOrDefault( x => At( x )?.JobId == jobId );
	}

	/// <summary>Server: its account, stock and books.</summary>
	public static BusinessData Data( BusinessInfo business )
	{
		var all = GameManager.Current.City.Businesses;
		if ( !all.TryGetValue( business.Id, out var data ) )
		{
			data = new BusinessData();
			all[business.Id] = data;
		}

		return data;
	}

	/// <summary>Server: people on duty close enough to serve at a counter.</summary>
	public static IEnumerable<Character> Staff( BusinessInfo business, Station station )
	{
		return Character.All.Where( x => x.HasCharacter && x.OnDuty && x.JobId == business.JobId && !x.IsDowned && x.IsNear( station, StaffRange ) );
	}

	public static int CostOf( BusinessInfo business, string good )
	{
		return business.Goods().TryGetValue( good, out var price ) ? Math.Max( 1, (int)MathF.Ceiling( price * business.Wholesale ) ) : 0;
	}

	/// <summary>
	/// Server: what one costs at this counter right now, and how many are left (-1 for no limit). Returns false when it
	/// isn't for sale.
	/// </summary>
	public static bool Quote( BusinessInfo business, Station station, string good, out int price, out int left )
	{
		left = -1;
		if ( !business.Goods().TryGetValue( good, out price ) ) return false;

		if ( !Staff( business, station ).Any() )
		{
			price = (int)MathF.Ceiling( price * business.NpcMarkup );
			return business.Basics.Contains( good );
		}

		var data = Data( business );
		if ( !data.IsOwned ) return true;

		if ( data.Prices.TryGetValue( good, out var own ) ) price = own;
		left = data.Stock.TryGetValue( good, out var count ) ? count : 0;
		return true;
	}

	/// <summary>Server: puts a sale through the books: stock, the account, and the seller's commission.</summary>
	public static void Sold( BusinessInfo business, Station station, Character buyer, string good, int count, int total )
	{
		var data = Data( business );
		var staff = Staff( business, station ).ToList();
		var seller = staff.Where( x => x != buyer ).OrderBy( x => Vector3.DistanceBetween( x.WorldPosition, station.WorldPosition ) ).FirstOrDefault();

		if ( !data.IsOwned )
		{
			PayCommission( business, seller, total );
			return;
		}

		if ( staff.Count == 0 )
		{
			data.Account += (int)(total * business.NpcShare);
			return;
		}

		data.Stock[good] = Math.Max( 0, (data.Stock.TryGetValue( good, out var had ) ? had : 0) - count );
		data.Account += total - PayCommission( business, seller, total );
		data.Write( $"Sold {count}x {business.GoodName( good )} for ${total:n0}" );
	}

	/// <summary>Server: pays a member of staff their share, and says how much that was.</summary>
	public static int PayCommission( BusinessInfo business, Character seller, int total )
	{
		var share = (int)(total * business.Commission);
		if ( !seller.IsValid() || seller.IsDummy || share <= 0 ) return 0;

		seller.AddBank( share );
		seller.Notify( $"${share:n0} commission", "payments" );
		return share;
	}

	/// <summary>Server: what a counter shows someone.</summary>
	public static Catalog CatalogFor( Station station )
	{
		var catalog = new Catalog { StationId = station.StationId };
		var business = At( station );

		if ( business is null )
		{
			var stock = (station as ShopStation) is { } shop ? Shops.Get( shop.ShopId )?.Stock : null;
			catalog.Rows = (stock ?? new()).Select( x => new Catalog.Row { Id = x.Key, Price = x.Value } ).ToList();
			return catalog;
		}

		catalog.HasDesk = true;

		foreach ( var good in business.Goods().Keys )
		{
			if ( Quote( business, station, good, out var price, out var left ) )
				catalog.Rows.Add( new Catalog.Row { Id = good, Price = price, Left = left } );
		}

		if ( !Staff( business, station ).Any() )
			catalog.Note = "No staff are in, so it's only the basics, and they cost more.";

		return catalog;
	}

	// Ownership ---------------------------------------------------------------------------------------------------

	/// <summary>Server: makes someone the owner. Doesn't charge them.</summary>
	public static void SetOwner( BusinessInfo business, Character owner )
	{
		Release( business );

		var data = Data( business );
		data.OwnerId = owner.CharacterId;
		data.OwnerName = owner.Data.FullName();
		data.Write( $"Bought by {data.OwnerName}" );

		// Enough to open the doors with
		foreach ( var good in business.Goods().Keys )
			data.Stock[good] = business.SellsVehicles ? 1 : 10;

		owner.Hire( business.JobId );
		owner.Data.Ranks[business.JobId] = business.OwnerRank;
		owner.SetJob( business.JobId );
		Storage.SaveCity( GameManager.Current.City );
	}

	/// <summary>Server: takes a business back from its owner. The account goes with it.</summary>
	public static void Release( BusinessInfo business )
	{
		var all = GameManager.Current.City.Businesses;
		if ( !all.TryGetValue( business.Id, out var data ) || !data.IsOwned ) return;

		all[business.Id] = new BusinessData();
		Character.All.FirstOrDefault( x => x.CharacterId == data.OwnerId && x.Data is not null )?.Fire( business.JobId );
	}

	/// <summary>Server: someone has died or been deleted, so let go of everything they ran or applied for.</summary>
	public static void ReleaseAll( string characterId )
	{
		var city = GameManager.Current?.City;
		if ( city is null ) return;

		foreach ( var business in All.Where( x => city.Businesses.TryGetValue( x.Id, out var data ) && data.OwnerId == characterId ).ToList() )
			Release( business );

		city.Applications.RemoveAll( x => x.CharacterId == characterId );
		city.Letters.RemoveAll( x => x.CharacterId == characterId );
		Storage.SaveCity( city );
	}

	// Deliveries --------------------------------------------------------------------------------------------------

	/// <summary>Server: puts ordered goods on the shelf.</summary>
	public static void Receive( BusinessInfo business, StockOrder order )
	{
		var data = Data( business );
		if ( !data.Orders.Remove( order ) ) return;

		data.Stock[order.Good] = Math.Min( business.MaxStock, (data.Stock.TryGetValue( order.Good, out var had ) ? had : 0) + order.Count );
		data.Write( $"Delivery: {order.Count}x {business.GoodName( order.Good )}" );

		foreach ( var boss in Character.All.Where( x => x.JobId == business.JobId && x.Can( Perm.Manage ) ) )
			boss.Notify( $"Delivered: {order.Count}x {business.GoodName( order.Good )}", "inventory" );
	}

	/// <summary>Server: every minute. Orders that no courier took come by lorry in the end.</summary>
	public static void UpdateOrders()
	{
		foreach ( var business in All )
		{
			if ( !GameManager.Current.City.Businesses.TryGetValue( business.Id, out var data ) ) continue;

			foreach ( var order in data.Orders.Where( x => x.Courier.Length == 0 && DateTime.UtcNow >= x.Due ).ToList() )
				Receive( business, order );
		}
	}

	/// <summary>Server: the oldest order waiting for a courier.</summary>
	public static (BusinessInfo Business, StockOrder Order) NextOrder()
	{
		foreach ( var business in All.Where( x => !x.SellsVehicles ) )
		{
			if ( !GameManager.Current.City.Businesses.TryGetValue( business.Id, out var data ) ) continue;
			if ( Workplace( business.JobId ) is null ) continue;

			var order = data.Orders.FirstOrDefault( x => x.Courier.Length == 0 );
			if ( order is not null ) return (business, order);
		}

		return default;
	}
}
