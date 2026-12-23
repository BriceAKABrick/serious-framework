namespace Serious;

/// <summary>
/// Looks for mistakes that would otherwise only show up when a player runs into them: a shop selling an item that
/// doesn't exist, two stations with the same id, a map with no jail cell. Runs when the server starts, and whenever you
/// type serious_check in the console.
/// </summary>
public static class ContentCheck
{
	[ConCmd( "serious_check", Help = "Look for mistakes in the content and the map" )]
	public static void Run()
	{
		var problems = Find();

		foreach ( var problem in problems )
			Log.Warning( $"[Serious] {problem}" );

		Log.Info( problems.Count == 0 ? "[Serious] Checked the content and the map: no problems" : $"[Serious] Checked the content and the map: {problems.Count} to look at" );
	}

	public static List<string> Find()
	{
		var problems = new List<string>();
		CheckContent( problems );
		CheckMap( problems );
		return problems;
	}

	static void CheckContent( List<string> problems )
	{
		void Item( string id, string user )
		{
			if ( Items.Get( id ) is null )
				problems.Add( $"{user} uses the item \"{id}\", which doesn't exist" );
		}

		foreach ( var item in Items.All )
		{
			if ( !string.IsNullOrEmpty( item.Weapon?.Ammo ) )
				Item( item.Weapon.Ammo, $"The weapon \"{item.Id}\"" );
		}

		foreach ( var shop in Shops.All )
		{
			foreach ( var id in shop.Stock.Keys.Concat( shop.Buys.Keys ) )
				Item( id, $"The shop \"{shop.Id}\"" );

			foreach ( var (id, price) in shop.Buys )
			{
				if ( shop.Stock.TryGetValue( id, out var cost ) && price > cost )
					problems.Add( $"The shop \"{shop.Id}\" buys \"{id}\" for more than it sells it for, so players can make endless money" );
			}

			if ( !string.IsNullOrEmpty( shop.Job ) && Jobs.Get( shop.Job ) is null )
				problems.Add( $"The shop \"{shop.Id}\" is for the job \"{shop.Job}\", which doesn't exist" );
		}

		foreach ( var job in Jobs.All )
		{
			foreach ( var id in job.DutyItems.Keys )
				Item( id, $"The job \"{job.Id}\"" );

			foreach ( var id in job.Vehicles.Where( x => VehicleModels.Get( x ) is null ) )
				problems.Add( $"The job \"{job.Id}\" uses the vehicle \"{id}\", which doesn't exist" );

			foreach ( var path in job.Uniform.Where( x => ResourceLibrary.Get<Clothing>( x ) is null ) )
				problems.Add( $"The job \"{job.Id}\" wears \"{path}\", which can't be found" );
		}

		foreach ( var recipe in Recipes.All )
		{
			foreach ( var id in recipe.Needs.Keys.Concat( recipe.Makes.Keys ) )
				Item( id, $"The recipe \"{recipe.Id}\"" );
		}

		foreach ( var business in Businesses.All )
		{
			if ( business.Job is null )
				problems.Add( $"The business \"{business.Id}\" has the job \"{business.JobId}\", which doesn't exist" );
			else if ( business.Job.Ranks.Count < 2 )
				problems.Add( $"The job \"{business.JobId}\" needs at least two ranks, because the last one is for the owner of \"{business.Id}\"" );

			if ( !string.IsNullOrEmpty( business.ShopId ) && Shops.Get( business.ShopId ) is null )
				problems.Add( $"The business \"{business.Id}\" sells from the shop \"{business.ShopId}\", which doesn't exist" );

			var goods = business.Goods();
			foreach ( var id in business.Basics.Where( x => !goods.ContainsKey( x ) ) )
				problems.Add( $"The business \"{business.Id}\" has \"{id}\" as a basic, but doesn't sell it" );
		}

		if ( Config.OpenJobs )
			problems.Add( "serious.open_jobs is on, so anyone can take a whitelisted job without applying" );

		if ( Jobs.Get( "civilian" ) is null )
			problems.Add( "There has to be a job with the id \"civilian\"" );
	}

	static void CheckMap( List<string> problems )
	{
		var stations = Station.All.ToList();
		var homes = Game.ActiveScene?.GetAll<HomeMarker>().ToList() ?? new();

		// Nothing loaded yet, so there's nothing to say about the map
		if ( stations.Count == 0 && homes.Count == 0 ) return;

		foreach ( var station in stations.Where( x => string.IsNullOrWhiteSpace( x.StationId ) ) )
			problems.Add( $"The station \"{station.GameObject.Name}\" has no StationId, so it can't be used" );

		foreach ( var group in stations.Where( x => !string.IsNullOrWhiteSpace( x.StationId ) ).GroupBy( x => x.StationId ).Where( x => x.Count() > 1 ) )
			problems.Add( $"{group.Count()} stations have the StationId \"{group.Key}\". Only one of them will work." );

		foreach ( var station in stations )
		{
			var problem = station switch
			{
				ShopStation shop when Shops.Get( shop.ShopId ) is null => $"sells from the shop \"{shop.ShopId}\", which doesn't exist",
				DutyStation duty when Jobs.Get( duty.JobId ) is null => $"is for the job \"{duty.JobId}\", which doesn't exist",
				GarageStation garage when !string.IsNullOrEmpty( garage.JobId ) && Jobs.Get( garage.JobId ) is null => $"is for the job \"{garage.JobId}\", which doesn't exist",
				StashStation stash when homes.All( x => x.PropertyId != stash.PropertyId ) => $"belongs to the home \"{stash.PropertyId}\", which isn't in the map",
				CraftingStation bench when Recipes.All.All( x => x.Bench != bench.Bench ) => $"is a \"{bench.Bench}\" bench, and no recipe uses that",
				GatherStation gather when Items.Get( gather.ItemId ) is null => $"gives the item \"{gather.ItemId}\", which doesn't exist",
				GatherStation gather when !string.IsNullOrEmpty( gather.ToolId ) && Items.Get( gather.ToolId ) is null => $"needs the tool \"{gather.ToolId}\", which doesn't exist",
				_ => null
			};

			if ( problem is not null )
				problems.Add( $"The station \"{station.StationId}\" {problem}" );
		}

		if ( Networking.IsHost && Config.MovingPlaces && HiddenPlaces.All.Any() && HiddenPlaces.Spots() is { } spots )
		{
			if ( spots.Count( x => x.Urban ) < 5 || spots.Count( x => !x.Urban ) < 5 )
				problems.Add( $"There are only {spots.Count( x => x.Urban )} hidden spots in town and {spots.Count( x => !x.Urban )} out of the way. Add Hidden Spot components until there are at least five of each." );
		}

		foreach ( var job in Jobs.All.Where( x => x.Id != "civilian" && Businesses.Workplace( x.Id ) is null ) )
			problems.Add( $"The job \"{job.Id}\" has no duty station in the map, so nobody can sign on" );

		foreach ( var group in homes.GroupBy( x => x.PropertyId ).Where( x => x.Count() > 1 || string.IsNullOrWhiteSpace( x.Key ) ) )
			problems.Add( string.IsNullOrWhiteSpace( group.Key ) ? "A home for sale has no PropertyId" : $"{group.Count()} homes have the PropertyId \"{group.Key}\"" );

		foreach ( var kind in new[] { MarkerKind.Spawn, MarkerKind.Lobby, MarkerKind.Hospital, MarkerKind.PoliceStation, MarkerKind.JailExit, MarkerKind.Cell } )
		{
			if ( !Marker.Of( kind ).Any() )
				problems.Add( $"The map has no {kind} marker" );
		}
	}
}
