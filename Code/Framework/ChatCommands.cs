namespace Serious;

/// <summary>
/// Everything that starts with a slash. Add your own from a SeriousContent class:
/// ChatCommands.Add( "roll", "Roll a dice", ( who, text ) => who.Act( $"rolls a {Random.Shared.Next( 1, 7 )}" ) );
/// Commands always run on the server.
/// </summary>
public static class ChatCommands
{
	public sealed class Command
	{
		public string Name { get; set; }
		public string Help { get; set; }
		public bool AdminOnly { get; set; }
		public Action<Character, string> Run { get; set; }
	}

	static readonly Dictionary<string, Command> All_ = new();

	public static IEnumerable<Command> All => All_.Values;

	public static void Add( string name, string help, Action<Character, string> run, bool adminOnly = false )
	{
		name = name.ToLowerInvariant();
		All_[name] = new Command { Name = name, Help = help, Run = run, AdminOnly = adminOnly };
	}

	public static void Clear() => All_.Clear();

	/// <summary>Returns false if there's no such command, or they're not allowed to know there is.</summary>
	public static bool Run( Character who, string name, string text )
	{
		if ( !All_.TryGetValue( name, out var command ) ) return false;
		if ( command.AdminOnly && !who.IsAdmin ) return false;
		if ( who.Data is null ) return true;

		command.Run( who, text );
		return true;
	}

	/// <summary>The player an admin means by the number above their head. Tells the admin if there's nobody.</summary>
	public static Character FindTarget( Character admin, string text )
	{
		var first = Words( text ).FirstOrDefault() ?? "";
		if ( first == "me" ) return admin;

		if ( int.TryParse( first, out var id ) )
		{
			var target = Character.All.FirstOrDefault( x => x.PublicId == id && x.Data is not null );
			if ( target.IsValid() ) return target;
		}

		admin.SendChat( "system", "", "Nobody has that number. Use the number shown above their head, or \"me\"." );
		return null;
	}

	public static string[] Words( string text ) => text.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
}
