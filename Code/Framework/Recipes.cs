namespace Serious;

/// <summary>Something that can be made at a bench. Register these with <see cref="Recipes.Add"/>.</summary>
public sealed class Recipe
{
	public string Id { get; set; }

	/// <summary>Leave empty to use the name of the first thing it makes.</summary>
	public string Name { get; set; }

	/// <summary>Which kind of bench it's made at. Matches the Bench on a CraftingStation.</summary>
	public string Bench { get; set; } = "";

	/// <summary>Item id to how many are used up.</summary>
	public Dictionary<string, int> Needs { get; set; } = new();

	/// <summary>Item id to how many you get.</summary>
	public Dictionary<string, int> Makes { get; set; } = new();

	public float Seconds { get; set; } = 5;

	/// <summary>A job permission they need, see <see cref="Perm"/>. Empty for everyone.</summary>
	public string Permission { get; set; }

	/// <summary>Any other rule, like a skill level. The recipe is hidden when this returns false. Server only.</summary>
	public Func<Character, bool> CanMake { get; set; }

	/// <summary>Runs on the server after it's made.</summary>
	public Action<Character> OnMade { get; set; }

	public string Title() => !string.IsNullOrEmpty( Name ) ? Name : Items.Get( Makes.Keys.FirstOrDefault() )?.Name ?? Id;

	/// <summary>"4x Scrap metal, 1x Water"</summary>
	public static string Describe( Dictionary<string, int> items ) => string.Join( ", ", items.Select( x => $"{x.Value}x {Items.Get( x.Key )?.Name ?? x.Key}" ) );
}

public static class Recipes
{
	static readonly Dictionary<string, Recipe> All_ = new();

	public static IEnumerable<Recipe> All => All_.Values;

	public static void Add( Recipe recipe )
	{
		if ( recipe is null || string.IsNullOrWhiteSpace( recipe.Id ) )
		{
			Log.Warning( "[Serious] Skipped a recipe with no Id" );
			return;
		}

		All_[recipe.Id] = recipe;
	}

	public static void Clear() => All_.Clear();
}
