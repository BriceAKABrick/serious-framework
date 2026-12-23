namespace Serious;

/// <summary>
/// The businesses players can own, and the jobs in them. All of them hire: you apply at the counter, and whoever runs
/// the place decides.
/// </summary>
public sealed class DefaultBusinesses : SeriousContent
{
	public override int Order => 1;

	public override void Register()
	{
		Jobs.Add( new JobInfo
		{
			Id = "gunsmith",
			Name = "Ironside Arms",
			Description = "Sell firearms to people with a license, and keep an eye on who's asking.",
			Icon = "target",
			Color = new Color( 0.8f, 0.7f, 0.45f ),
			Whitelisted = true,
			Salary = 120,
			Permissions = new() { Perm.Bill },
			Ranks = Ladder( "Sales assistant", "Gunsmith", "Manager", "Owner" ),
			Uniform = new() { "models/clothing/vest/fishing_vest/fishing_vest.clothing" }
		} );

		Businesses.Add( new BusinessInfo
		{
			Id = "gun_shop",
			Name = "Ironside Arms",
			JobId = "gunsmith",
			ShopId = "guns",
			Price = 90000,
			Basics = new() { "pistol_ammo" },
			NpcMarkup = 2,
			MaxStock = 200
		} );

		Jobs.Add( new JobInfo
		{
			Id = "mechanic",
			Name = "Gearhead Garage",
			Description = "Repair people's cars properly and bill them for it, and rebuild parts between customers.",
			Icon = "build",
			Color = new Color( 0.9f, 0.45f, 0.3f ),
			Whitelisted = true,
			Salary = 120,
			Permissions = new() { Perm.Mechanic, Perm.Bill },
			Ranks = Ladder( "Apprentice", "Mechanic", "Manager", "Owner" ),
			DutyItems = new() { ["repair_kit"] = 2 },
			Uniform = new() { "models/clothing/community/work_suit/work_suit.clothing" }
		} );

		Businesses.Add( new BusinessInfo
		{
			Id = "garage",
			Name = "Gearhead Garage",
			JobId = "mechanic",
			Price = 60000,
			PatchUpPrice = 350
		} );

		Jobs.Add( new JobInfo
		{
			Id = "car_dealer",
			Name = "Marlow Motors",
			Description = "Show people round, talk them up a model, and earn on every sale.",
			Icon = "directions_car",
			Color = new Color( 0.45f, 0.65f, 0.95f ),
			Whitelisted = true,
			Salary = 120,
			Permissions = new() { Perm.Bill },
			Ranks = Ladder( "Trainee", "Salesperson", "Manager", "Owner" ),
			Uniform = new() { "models/clothing/jacket/suit_jacket/suit_jacket_blue.clothing" }
		} );

		Businesses.Add( new BusinessInfo
		{
			Id = "dealership",
			Name = "Marlow Motors",
			JobId = "car_dealer",
			SellsVehicles = true,
			Price = 150000,
			Basics = new() { "compact" },
			NpcMarkup = 1.3f,
			Wholesale = 0.7f,
			Commission = 0.05f
		} );

		Jobs.Add( new JobInfo
		{
			Id = "hardware_clerk",
			Name = "Hale's Hardware",
			Description = "Tools, parts and materials for everyone who makes things.",
			Icon = "hardware",
			Color = new Color( 0.9f, 0.7f, 0.3f ),
			Whitelisted = true,
			Salary = 120,
			Permissions = new() { Perm.Bill },
			Ranks = Ladder( "Shop assistant", "Supervisor", "Manager", "Owner" ),
			Uniform = new() { "models/clothing/jacket/puffer_gilet/puffer_gilet_brown.clothing" }
		} );

		Businesses.Add( new BusinessInfo
		{
			Id = "hardware",
			Name = "Hale's Hardware",
			JobId = "hardware_clerk",
			ShopId = "hardware",
			Price = 70000,
			Basics = new() { "scrap_metal", "crowbar" }
		} );
	}

	/// <summary>Four steps, where the third can hire and order stock.</summary>
	static List<JobRank> Ladder( string first, string second, string manager, string owner ) => new()
	{
		new JobRank { Name = first },
		new JobRank { Name = second, Salary = 160 },
		new JobRank { Name = manager, Salary = 210, Permissions = new() { Perm.Manage } },

		// The owner isn't paid a wage. They take money out of the account.
		new JobRank { Name = owner }
	};
}
