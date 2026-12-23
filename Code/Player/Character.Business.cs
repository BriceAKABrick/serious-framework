namespace Serious;

/// <summary>Running a business: money, stock, prices, bills, and the side of it that isn't in the brochure.</summary>
public sealed partial class Character
{
	/// <summary>What the open counter has for sale. Only filled in for whoever opened it.</summary>
	public Catalog Catalog { get; private set; } = new();

	/// <summary>Owner: what's for sale here?</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestCatalog( string stationId )
	{
		if ( Data is not null && Station.For<Station>( this, stationId ) is { } station )
			SendCatalog( station );
	}

	void SendCatalog( Station station )
	{
		if ( !IsDummy )
			ReceiveCatalog( Json.Serialize( Businesses.CatalogFor( station ) ) );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveCatalog( string json )
	{
		Catalog = Json.Deserialize<Catalog>( json ) ?? new();
		Ui.Changed();
	}

	void AddBossRows( List<MenuOption> rows, Station station, BusinessInfo business )
	{
		var data = Businesses.Data( business );
		if ( !data.IsOwned )
		{
			rows.Add( new MenuOption( "The city runs this place", null, "It needs an owner before it has an account and stock of its own", "info", true ) );
			return;
		}

		if ( business.Goods().Count > 0 )
			rows.Add( new MenuOption( "Order stock", () => OpenOrders( business, station ), $"${data.Account:n0} in the account. {data.Orders.Count} on the way.", "inventory" ) );
		rows.Add( new MenuOption( "The books", () => ReadBooks( business, station ), "Sales, wages and deliveries", "menu_book" ) );
		if ( data.OwnerId != CharacterId ) return;

		if ( business.Goods().Count > 0 )
			rows.Add( new MenuOption( "Set prices", () => OpenPrices( business, station ), "", "sell" ) );
		rows.Add( new MenuOption( "Take money out", () => AskNumber( "Take money out", "Dollars", amount =>
		{
			if ( !Owns( business ) || amount > data.Account )
			{
				Notify( "There isn't that much in the account", "error" );
				return;
			}

			data.Account -= amount;
			data.Write( $"${amount:n0} taken out by the owner" );
			AddBank( amount );
			Notify( $"${amount:n0} moved to your bank", "payments" );
		}, station, $"${data.Account:n0} in the account" ), "", "account_balance" ) );

		rows.Add( new MenuOption( "Pay money in", () => AskNumber( "Pay money in", "Dollars", amount =>
		{
			if ( !Owns( business ) || amount > Data.Bank )
			{
				Notify( "You don't have that much in the bank", "error" );
				return;
			}

			Data.Bank -= amount;
			MarkDirty();
			data.Account += amount;
			data.Write( $"${amount:n0} paid in by the owner" );
			Notify( $"${amount:n0} paid in", "payments" );
		}, station, $"${Data.Bank:n0} in your bank" ), "", "savings" ) );

		if ( HasItem( "marked_bills" ) )
			rows.Add( new MenuOption( "Put marked bills through the till", () => Launder( business ), "90 cents on the dollar. It'll show if anyone looks closely.", "local_laundry_service" ) );
	}

	/// <summary>Still the owner, checked again when they answer.</summary>
	bool Owns( BusinessInfo business ) => Data is not null && Businesses.Data( business ).OwnerId == CharacterId;
	bool Manages( BusinessInfo business ) => Data is not null && business.Job is { } job && Allows( job, Perm.Manage ) && Businesses.Data( business ).IsOwned;

	void OpenOrders( BusinessInfo business, Station station )
	{
		if ( !Manages( business ) ) return;

		var data = Businesses.Data( business );
		var rows = business.Goods().Keys.Select( good =>
		{
			var have = data.Stock.TryGetValue( good, out var count ) ? count : 0;
			var coming = data.Orders.Where( x => x.Good == good ).Sum( x => x.Count );
			var room = (business.SellsVehicles ? 5 : business.MaxStock) - have - coming;
			var cost = Businesses.CostOf( business, good );

			return new MenuOption( business.GoodName( good ), () => AskNumber( $"Order {business.GoodName( good )}", "How many", amount =>
			{
				amount = Math.Min( amount, room );
				if ( !Manages( business ) || amount <= 0 ) return;

				var total = (long)cost * amount + Businesses.DeliveryFee;
				if ( total > data.Account )
				{
					Notify( $"That costs ${total:n0}, and there's ${data.Account:n0} in the account", "error" );
					return;
				}

				data.Account -= (int)total;
				data.Orders.Add( new StockOrder { Good = good, Count = amount, Due = DateTime.UtcNow.AddMinutes( 15 ) } );
				data.Write( $"{Data.FullName()} ordered {amount}x {business.GoodName( good )} for ${total:n0}" );
				Notify( business.SellsVehicles ? "Ordered. It comes by truck in about 15 minutes." : "Ordered. A courier can bring it, or it comes by truck in about 15 minutes.", "local_shipping" );

				if ( !business.SellsVehicles )
				{
					foreach ( var courier in All.Where( x => x.OnDuty && x.JobId == "courier" ) )
						courier.Notify( $"{business.Name} is waiting for stock. Pick it up at the depot.", "local_shipping" );
				}
			}, station, $"${cost:n0} each, and ${Businesses.DeliveryFee} for delivery. Room for {room}." ), $"{have} in stock, {coming} on the way. ${cost:n0} each.", "add_shopping_cart", room <= 0 );
		} );

		ShowMenu( "Order stock", rows, station, $"${data.Account:n0} in the account" );
	}

	void OpenPrices( BusinessInfo business, Station station )
	{
		if ( !Owns( business ) ) return;

		var data = Businesses.Data( business );
		var rows = business.Goods().Select( x =>
		{
			var low = Businesses.CostOf( business, x.Key );
			var high = Math.Max( low, x.Value * 3 );
			var now = data.Prices.TryGetValue( x.Key, out var own ) ? own : x.Value;

			return new MenuOption( business.GoodName( x.Key ), () => AskNumber( business.GoodName( x.Key ), "Price", price =>
			{
				if ( !Owns( business ) ) return;

				data.Prices[x.Key] = Math.Clamp( price, low, high );
				Notify( $"{business.GoodName( x.Key )} is now ${data.Prices[x.Key]:n0}", "sell" );
				OpenPrices( business, station );
			}, station, $"From ${low:n0} to ${high:n0}. Most people expect ${x.Value:n0}." ), $"${now:n0}", "sell" );
		} );

		ShowMenu( "Set prices", rows, station );
	}

	void ReadBooks( BusinessInfo business, Station station )
	{
		if ( Manages( business ) )
			ShowMenu( $"{business.Name}: the books", new[] { new MenuOption( "Close", () => { }, "", "close" ) }, station, BookText( business ) );
	}

	static string BookText( BusinessInfo business )
	{
		var data = Businesses.Data( business );
		return $"${data.Account:n0} in the account\n\n" + (data.Books.Count == 0 ? "Nothing in them yet." : string.Join( "\n", data.Books.Take( 14 ) ));
	}

	/// <summary>Server: an officer looks for money that doesn't add up. What to do about it is up to them.</summary>
	void InspectBooks( BusinessInfo business, Station station )
	{
		if ( !Can( Perm.Mdt ) ) return;

		var data = Businesses.Data( business );
		var found = data.Unexplained > 0 ? $"${data.Unexplained:n0} came in that no sale explains." : "Everything adds up.";
		data.Write( $"Inspected by {Data.FullName()}" );

		ShowMenu( $"{business.Name}: the books", new[] { new MenuOption( "Close", () => { }, "", "close" ) }, station, $"{(data.IsOwned ? $"Owned by {data.OwnerName}. " : "")}{found}\n\n{BookText( business )}" );
	}

	void Launder( BusinessInfo business )
	{
		if ( !Owns( business ) ) return;

		var data = Businesses.Data( business );
		if ( DateTime.UtcNow - data.LaunderHour > TimeSpan.FromHours( 1 ) )
		{
			data.LaunderHour = DateTime.UtcNow;
			data.LaunderedThisHour = 0;
		}

		var amount = Math.Min( CountItem( "marked_bills" ), Businesses.LaunderPerHour - data.LaunderedThisHour );
		if ( amount <= 0 )
		{
			Notify( "Any more this hour and it would be obvious", "error" );
			return;
		}

		Progress( "Cooking the books", 10, () =>
		{
			if ( !Owns( business ) || !TakeItem( "marked_bills", amount ) ) return;

			var clean = (int)(amount * 0.9f);
			data.LaunderedThisHour += amount;
			data.Unexplained += amount;
			data.Account += clean;
			Notify( $"${clean:n0} clean, in the business account", "payments" );
		} );
	}

	// Bills -------------------------------------------------------------------------------------------------------

	/// <summary>Server: asks someone to pay for work. They have to agree to it.</summary>
	public void SendBill( Character them )
	{
		if ( Businesses.ForJob( JobId ) is not { } business || !Can( Perm.Bill ) ) return;

		AskNumber( "Send a bill", "Dollars", amount => AskText( $"A bill for ${Math.Min( amount, 100000 ):n0}", "What for", reason =>
		{
			amount = Math.Min( amount, 100000 );
			if ( !Can( Perm.Bill ) || !them.IsValid() || them.Data is null || !IsNear( them, 280 ) ) return;

			Notify( "You handed them the bill", "receipt_long" );
			them.Confirm( $"A bill for ${amount:n0}", $"{business.Name}: {reason}", () =>
			{
				if ( !them.Charge( amount ) )
				{
					them.Notify( "You can't afford that", "error" );
					Notify( "They couldn't pay", "error" );
					return;
				}

				var data = Businesses.Data( business );
				var share = Businesses.PayCommission( business, this, amount );
				if ( data.IsOwned )
				{
					data.Account += amount - share;
					data.Write( $"${amount:n0} from {them.Data.FullName()}: {reason}" );
				}

				them.Notify( $"You paid ${amount:n0}", "payments" );
				Notify( $"They paid ${amount:n0}", "payments" );
			}, near: this );
		}, them ), them );
	}

	/// <summary>Server: what the garage does when there's no real mechanic in.</summary>
	void PatchUp( BusinessInfo business, Station station )
	{
		var vehicle = Vehicle.Nearest( station.WorldPosition, 700, x => !x.HasOccupants() && x.Health < x.Model.Health * 0.5f );
		if ( !vehicle.IsValid() )
		{
			Notify( "Park a badly damaged car close by first, and get out of it", "error" );
			return;
		}

		if ( !Charge( business.PatchUpPrice ) )
		{
			Notify( "You can't afford that", "error" );
			return;
		}

		var data = Businesses.Data( business );
		if ( data.IsOwned )
			data.Account += (int)(business.PatchUpPrice * business.NpcShare);

		vehicle.SetHealth( vehicle.Model.Health * 0.5f );
		Notify( "It'll run", "car_repair" );
	}

	// Bringing stock ----------------------------------------------------------------------------------------------

	StockOrder _order;
	BusinessInfo _orderBusiness;

	/// <summary>Server: gives a courier an order some business is waiting for. False when there are none.</summary>
	bool StartOrder( Station depot )
	{
		var (business, order) = Businesses.NextOrder();
		if ( order is null ) return false;

		var place = Businesses.Workplace( business.JobId );
		if ( !GiveItem( "parcel", 1, business.Name ) )
		{
			Notify( "You can't carry a parcel", "error" );
			return true;
		}

		order.Courier = CharacterId;
		_order = order;
		_orderBusiness = business;
		_deliveryId = "order:" + order.Id;
		_deliveryPay = 90 + (int)(Vector3.DistanceBetween( depot.WorldPosition, place.WorldPosition ) / 50);
		SetObjective( $"Bring stock to {business.Name}, and hand it over at the desk", place.WorldPosition );
		Notify( $"{business.Name} is waiting for this. It pays ${_deliveryPay}.", "local_shipping" );
		return true;
	}

	void FinishOrder( BusinessInfo business )
	{
		if ( _order is null || _orderBusiness != business || !OnDuty ) return;

		if ( !TakeItem( "parcel" ) )
		{
			Notify( "You don't have the parcel any more", "error" );
			ReleaseOrder();
			_deliveryId = null;
			SetObjective( "", default );
			return;
		}

		Businesses.Receive( business, _order );
		_order = null;
		_orderBusiness = null;
		_deliveryId = null;
		_nextTask = 5;
		AddCash( _deliveryPay );
		SetObjective( "", default );
		Notify( $"Delivered. You were paid ${_deliveryPay}.", "payments" );
	}

	/// <summary>Puts an order back for someone else to take.</summary>
	void ReleaseOrder()
	{
		if ( _order is not null )
			_order.Courier = "";

		_order = null;
		_orderBusiness = null;
	}
}
