namespace Serious;

/// <summary>
/// A button in the menu you get by pressing E on someone. Register these with <see cref="PersonActions.Add"/>. The
/// built-in ones are in Content/DefaultActions.cs.
/// </summary>
public sealed class PersonAction
{
	public string Id { get; set; }
	public string Label { get; set; }
	public string Icon { get; set; } = "touch_app";

	/// <summary>Lower comes first.</summary>
	public int Order { get; set; } = 100;

	/// <summary>How close they have to be.</summary>
	public float Range { get; set; } = 160;

	/// <summary>Leave the menu open afterwards.</summary>
	public bool KeepOpen { get; set; }

	/// <summary>Use this in place of Label when the words depend on the situation. Runs on the player's machine.</summary>
	public Func<Character, Character, string> LabelFor { get; set; }

	/// <summary>
	/// Whether the button is there. The first person is the one pressing it. This runs on the player's machine to draw
	/// the menu, and again on the server before <see cref="Run"/>. So only look at things both sides know, like Can,
	/// HasItem on the first person, IsCuffed and IsDowned, and not at Data.
	/// </summary>
	public Func<Character, Character, bool> Show { get; set; }

	/// <summary>What it does. Runs on the server.</summary>
	public Action<Character, Character> Run { get; set; }

	public bool IsShown( Character who, Character target ) => Show?.Invoke( who, target ) ?? true;
	public string Text( Character who, Character target ) => LabelFor?.Invoke( who, target ) ?? Label;
}

public static class PersonActions
{
	static readonly Dictionary<string, PersonAction> All_ = new();

	public static IEnumerable<PersonAction> All => All_.Values.OrderBy( x => x.Order );

	/// <summary>Adds a button, replacing any other with the same id.</summary>
	public static void Add( PersonAction action )
	{
		if ( action?.Run is null || string.IsNullOrWhiteSpace( action.Id ) )
		{
			Log.Warning( "[Serious] Skipped a person action with no Id or nothing to run" );
			return;
		}

		action.Label ??= action.Id;
		All_[action.Id] = action;
	}

	public static void Remove( string id ) => All_.Remove( id );

	public static PersonAction Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var action ) ? action : null;
	}

	public static void Clear() => All_.Clear();
}
