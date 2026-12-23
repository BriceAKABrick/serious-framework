namespace Serious;

/// <summary>
/// The one class to know if you're adding content. Make a class that inherits from this anywhere in the
/// project, override <see cref="Register"/>, and add your items, jobs, shops and vehicles in it.
/// Every SeriousContent class is found and run automatically when the game starts, on the server and on every client.
/// </summary>
public abstract class SeriousContent
{
	/// <summary>Lower runs first. Give yours a higher number to replace something from the default content.</summary>
	public virtual int Order => 100;

	/// <summary>Add your content here: Items, Jobs, Shops, VehicleModels, Businesses, HiddenPlaces, Skills, Recipes, Statuses, PersonActions, ChatCommands and Hooks
	/// all have an Add.</summary>
	public abstract void Register();

	/// <summary>
	/// Clears every registry and fills it again from all SeriousContent classes, then from .sfitem, .sfjob and
	/// .sfshop assets. It runs again after a hotload, so what you change while the game is running shows up straight away.
	/// </summary>
	public static void LoadAll()
	{
		Items.Clear();
		Jobs.Clear();
		Shops.Clear();
		VehicleModels.Clear();
		Businesses.Clear();
		HiddenPlaces.Clear();
		Wardrobe.Clear();
		Skills.Clear();
		Recipes.Clear();
		Statuses.Clear();
		PersonActions.Clear();
		ChatCommands.Clear();
		Hooks.Clear();

		var found = new List<SeriousContent>();

		foreach ( var type in TypeLibrary.GetTypes<SeriousContent>() )
		{
			if ( type.IsAbstract ) continue;

			var content = type.Create<SeriousContent>();
			if ( content is not null )
				found.Add( content );
		}

		foreach ( var content in found.OrderBy( x => x.Order ) )
		{
			try
			{
				content.Register();
			}
			catch ( Exception e )
			{
				Log.Error( e, $"[Serious] {content.GetType().Name} failed to register its content" );
			}
		}

		foreach ( var asset in ResourceLibrary.GetAll<ItemAsset>() )
			Items.Add( asset.ToItem() );

		foreach ( var asset in ResourceLibrary.GetAll<JobAsset>() )
			Jobs.Add( asset.ToJob() );

		foreach ( var asset in ResourceLibrary.GetAll<ShopAsset>() )
			Shops.Add( asset.ToShop() );

		Log.Info( $"[Serious] Loaded {Items.All.Count()} items, {Jobs.All.Count()} jobs, {VehicleModels.All.Count()} vehicles" );
	}
}

static class ContentReload
{
	/// <summary>The engine runs this after code has been changed and compiled while the game is running.</summary>
	[Event( "hotloaded" )]
	static void AfterHotload()
	{
		if ( GameManager.Current.IsValid() )
			SeriousContent.LoadAll();
	}
}
