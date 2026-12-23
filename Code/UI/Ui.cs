namespace Serious;

public enum UiScreen
{
	None,
	Characters,
	Chat,
	Inventory,
	Phone,
	Help,
	Computer,
	Shop,
	Bank,
	JobCenter,
	Dealership,
	Garage,
	Stash,
	Person,
	Door,
	Menu
}

/// <summary>
/// What's on the local player's screen. Panels read from here, and gameplay code changes it. Nothing in here is
/// networked: every machine has its own.
/// </summary>
public static class Ui
{
	public sealed class NoticeLine
	{
		public string Text { get; set; }
		public string Icon { get; set; }
		public RealTimeSince Age { get; set; }
	}

	public sealed class ChatLine
	{
		public string Channel { get; set; }
		public string Name { get; set; }
		public string Text { get; set; }
		public RealTimeSince Age { get; set; }
	}

	public sealed class Marker
	{
		public string Text { get; set; }
		public Vector3 Position { get; set; }
		public RealTimeUntil Expires { get; set; }
	}

	public static UiScreen Screen { get; private set; } = UiScreen.None;

	/// <summary>The station whose menu is open.</summary>
	public static Station Station { get; private set; }

	/// <summary>The person whose menu is open.</summary>
	public static Character Person { get; private set; }

	/// <summary>The door whose menu is open.</summary>
	public static PropertyDoor Door { get; private set; }

	/// <summary>The menu the server sent, see Character.ShowMenu.</summary>
	public static ServerMenu Menu { get; private set; }

	/// <summary>The progress bar that's running, or empty.</summary>
	public static string ProgressTitle { get; private set; } = "";
	public static float ProgressSeconds { get; private set; }
	public static RealTimeSince ProgressAge { get; private set; }

	/// <summary>Goes up whenever something changed, so panels know to redraw.</summary>
	public static int Version { get; private set; }

	public static List<NoticeLine> Notices { get; } = new();
	public static List<ChatLine> ChatLines { get; } = new();
	public static List<Marker> Markers { get; } = new();

	public static bool IsOpen => Screen != UiScreen.None;

	public static void Changed() => Version++;

	public static void Open( UiScreen screen )
	{
		Screen = screen;
		Changed();
	}

	public static void Toggle( UiScreen screen )
	{
		if ( Screen == screen ) Close();
		else if ( !IsOpen ) Open( screen );
	}

	public static void OpenStation( UiScreen screen, Station station )
	{
		Station = station;
		Open( screen );
	}

	public static void OpenPerson( Character person )
	{
		Person = person;
		Open( UiScreen.Person );
	}

	public static void OpenDoor( PropertyDoor door )
	{
		Door = door;
		Open( UiScreen.Door );
	}

	public static void OpenMenu( ServerMenu menu )
	{
		if ( menu is null ) return;
		Menu = menu;
		Open( UiScreen.Menu );
	}

	/// <summary>Starts drawing a progress bar. The server decides when it's done. 0 seconds takes it away.</summary>
	public static void SetProgress( string title, float seconds )
	{
		ProgressTitle = seconds > 0 ? title : "";
		ProgressSeconds = seconds;
		ProgressAge = 0;
	}

	public static void Close()
	{
		Screen = UiScreen.None;
		Station = null;
		Person = null;
		Door = null;
		Menu = null;
		Changed();
	}

	/// <summary>A message in the corner. The server uses Character.Notify, which ends up here.</summary>
	public static void Notice( string text, string icon = "info" )
	{
		Notices.Insert( 0, new NoticeLine { Text = text, Icon = icon, Age = 0 } );
		if ( Notices.Count > 6 )
			Notices.RemoveAt( Notices.Count - 1 );

		Sound.Play( "sounds/serious/notice.sound" );
		Changed();
	}

	public static void AddChat( string channel, string name, string text )
	{
		ChatLines.Add( new ChatLine { Channel = channel, Name = name, Text = text, Age = 0 } );
		if ( ChatLines.Count > 60 )
			ChatLines.RemoveAt( 0 );

		Changed();
	}

	public static void AddMarker( string text, Vector3 position, float seconds )
	{
		Markers.Add( new Marker { Text = text, Position = position, Expires = seconds } );
		if ( Markers.Count > 5 )
			Markers.RemoveAt( 0 );
	}

	/// <summary>Forget everything from the last game. Statics outlive a restart in the editor.</summary>
	public static void Reset()
	{
		Notices.Clear();
		ChatLines.Clear();
		Markers.Clear();
		SetProgress( "", 0 );
		Close();
	}
}
