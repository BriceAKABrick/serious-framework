namespace Serious;

public sealed class ShopInfo
{
	public string Id { get; set; }
	public string Name { get; set; }

	/// <summary>Item id to price. A price of 0 is free, for job armouries.</summary>
	public Dictionary<string, int> Stock { get; set; } = new();

	/// <summary>Item id to what the shop pays for one. Empty for shops that only sell.</summary>
	public Dictionary<string, int> Buys { get; set; } = new();

	/// <summary>Only people on duty in this job can buy. Empty for everyone.</summary>
	public string Job { get; set; }
}

public static class Shops
{
	static readonly Dictionary<string, ShopInfo> All_ = new();

	public static IEnumerable<ShopInfo> All => All_.Values;

	public static void Add( ShopInfo shop )
	{
		if ( shop is null || string.IsNullOrWhiteSpace( shop.Id ) ) return;
		All_[shop.Id] = shop;
	}

	public static ShopInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var shop ) ? shop : null;
	}

	public static void Clear() => All_.Clear();
}

/// <summary>A shop made in the editor instead of in code: right click in the asset browser, New, Serious Shop.</summary>
[AssetType( Name = "Serious Shop", Extension = "sfshop", Category = "Serious" )]
public sealed class ShopAsset : GameResource
{
	[Property] public string Id { get; set; }
	[Property] public string Name { get; set; }

	/// <summary>Item id to price. 0 is free job gear.</summary>
	[Property] public Dictionary<string, int> Stock { get; set; } = new();

	/// <summary>Item id to what the shop pays for one.</summary>
	[Property] public Dictionary<string, int> Buys { get; set; } = new();

	/// <summary>Only for people on duty in this job. Optional.</summary>
	[Property] public string Job { get; set; }

	public ShopInfo ToShop() => new()
	{
		Id = string.IsNullOrWhiteSpace( Id ) ? ResourceName : Id,
		Name = string.IsNullOrWhiteSpace( Name ) ? ResourceName : Name,
		Stock = Stock ?? new(),
		Buys = Buys ?? new(),
		Job = Job
	};
}

public sealed class VehicleModel
{
	public string Id { get; set; }
	public string Name { get; set; }

	/// <summary>Dealership price. 0 keeps it out of the dealership.</summary>
	public int Price { get; set; }
	public Color Color { get; set; } = Color.White;

	/// <summary>Top speed in miles per hour.</summary>
	public float TopSpeed { get; set; } = 80;

	/// <summary>Miles per hour gained each second from a standstill.</summary>
	public float Acceleration { get; set; } = 18;
	public float Health { get; set; } = 1000;
	public bool Siren { get; set; }

	/// <summary>Body size without the wheels: length, width, height.</summary>
	public Vector3 Size { get; set; } = new Vector3( 186, 74, 47 );

	/// <summary>A body from Assets/vehicles, without the .car. Leave it empty to use the one named after Id.</summary>
	public string Body { get; set; }

	/// <summary>A wheel from Assets/vehicles: wheel_five, wheel_sport, wheel_steel or wheel_work.</summary>
	public string Wheels { get; set; } = "wheel_five";

	/// <summary>Use your own .vmdl instead of a body from Assets/vehicles.</summary>
	public string ModelPath { get; set; }

	/// <summary>Your own .vmdl wheel, 28 across, with its outside facing left (+Y).</summary>
	public string WheelPath { get; set; }

	/// <summary>Where the driver sits: how far forward, and how high their feet are.</summary>
	public Vector3 SeatAt { get; set; } = new Vector3( 6, 0, 8 );
	public bool BackSeats { get; set; } = true;

	/// <summary>Where the plate numbers go: front distance and height, then back distance and height. Zero for none.</summary>
	public Vector4 Plates { get; set; }

	/// <summary>The middle of the light bar, and how wide it is.</summary>
	public Vector3 SirenAt { get; set; } = new Vector3( -8, 0, 66.6f );
	public float SirenWidth { get; set; } = 46;

	/// <summary>Tall and boxy, so it gets a taller box to bump into. Used by the ambulance and the van.</summary>
	public bool Van { get; set; }

	/// <summary>Civilian cars like this are parked around town to be stolen.</summary>
	public bool Ambient { get; set; }
}

public static class VehicleModels
{
	static readonly Dictionary<string, VehicleModel> All_ = new();

	public static IEnumerable<VehicleModel> All => All_.Values;

	public static void Add( VehicleModel model )
	{
		if ( model is null || string.IsNullOrWhiteSpace( model.Id ) ) return;
		All_[model.Id] = model;
	}

	public static VehicleModel Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var model ) ? model : null;
	}

	public static void Clear() => All_.Clear();
}
