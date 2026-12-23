namespace Serious;

/// <summary>Things that take time, and questions the server asks: progress bars, the timing game, and pop-up menus.</summary>
public sealed partial class Character
{
	// Progress bars -----------------------------------------------------------------------------------------------

	Action _progressDone;
	Component _progressNear;
	bool _progressHasNear;
	Vector3 _progressFrom;
	TimeUntil _progressOver;

	/// <summary>Server: is a progress bar running?</summary>
	public bool IsBusy => _progressDone is not null;

	/// <summary>
	/// Server: shows a progress bar, then runs <paramref name="done"/>. Walking off, getting hurt or being handcuffed
	/// stops it, and then nothing runs. Check again in <paramref name="done"/> that they still have what they need.
	/// Returns false if they're already doing something.
	/// </summary>
	public bool Progress( string title, float seconds, Action done, Component near = null )
	{
		if ( Data is null || !CanAct || IsSeated || done is null ) return false;

		if ( IsBusy )
		{
			Notify( "Finish what you're doing first", "error" );
			return false;
		}

		_progressDone = done;
		_progressNear = near;
		_progressHasNear = near is not null;
		_progressFrom = WorldPosition;
		_progressOver = seconds;

		if ( !IsDummy )
			ReceiveProgress( title, seconds );

		return true;
	}

	/// <summary>Server: stops the progress bar.</summary>
	public void CancelProgress()
	{
		if ( !IsBusy ) return;

		_progressDone = null;
		_progressNear = null;

		if ( !IsDummy )
			ReceiveProgress( "", 0 );
	}

	void UpdateProgress()
	{
		if ( !IsBusy ) return;

		var moved = Vector3.DistanceBetween( WorldPosition, _progressFrom ) > 40;
		if ( moved || !CanAct || IsSeated || (_progressHasNear && !_progressNear.IsValid()) )
		{
			CancelProgress();
			return;
		}

		if ( !_progressOver ) return;

		var done = _progressDone;
		CancelProgress();
		done();
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveProgress( string title, float seconds )
	{
		if ( seconds > 0 )
			Ui.Close();

		Ui.SetProgress( title, seconds );
	}

	// The timing game ---------------------------------------------------------------------------------------------

	Action<bool> _checkFinished;
	Component _checkTarget;
	int _checkRounds;
	TimeSince _sinceCheck;

	/// <summary>
	/// Server: starts the timing game on the player's screen, then tells you whether they made it. The server keeps
	/// hold of what happens next, so a client can only say that it won or lost. A cheat can always win, so don't make
	/// it the only thing standing between a player and a lot of money.
	/// </summary>
	public void StartAction( Component target, string title, int rounds, float speed, Action<bool> finished )
	{
		if ( IsDummy || Data is null ) return;

		_checkFinished = finished;
		_checkTarget = target;
		_checkRounds = rounds;
		_sinceCheck = 0;
		ReceiveSkillCheck( title, rounds, speed );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveSkillCheck( string title, int rounds, float speed )
	{
		Ui.Close();
		SkillCheck.Start( title, rounds, speed, success => ReportAction( success ) );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	void ReportAction( bool success )
	{
		var finished = _checkFinished;
		var target = _checkTarget;
		_checkFinished = null;
		_checkTarget = null;

		if ( finished is null || !CanAct || !IsNear( target, 260 ) ) return;

		// Nobody can finish the rounds faster than this
		if ( success && _sinceCheck < _checkRounds * 0.25f ) return;

		finished( success );
	}

	// Pop-up menus ------------------------------------------------------------------------------------------------

	int _menuId;
	List<MenuOption> _menuOptions;
	Action<string> _menuAnswered;
	Component _menuNear;
	bool _menuHasNear;

	/// <summary>
	/// Server: shows a list to pick from. The code for each choice stays on the server, so this is all you need for a
	/// shopkeeper, a boss or a vending machine. Give <paramref name="near"/> to close it when they walk away from it.
	/// </summary>
	public void ShowMenu( string title, IEnumerable<MenuOption> options, Component near = null, string text = "" )
	{
		if ( IsDummy || Data is null ) return;

		_menuOptions = options.Where( x => x is not null ).ToList();
		_menuAnswered = null;
		SendMenu( title, text, near, _menuOptions, null, false );
	}

	/// <summary>Server: asks them to type something. The answer is trimmed, and never empty.</summary>
	public void AskText( string title, string placeholder, Action<string> answered, Component near = null, string text = "" )
	{
		if ( IsDummy || Data is null ) return;

		_menuOptions = null;
		_menuAnswered = answered;
		SendMenu( title, text, near, new(), placeholder, false );
	}

	/// <summary>Server: asks them for a whole number above zero.</summary>
	public void AskNumber( string title, string placeholder, Action<int> answered, Component near = null, string text = "" )
	{
		if ( IsDummy || Data is null ) return;

		_menuOptions = null;
		_menuAnswered = answer =>
		{
			if ( int.TryParse( answer, out var number ) && number > 0 )
				answered( number );
			else
				Notify( "That has to be a number", "error" );
		};
		SendMenu( title, text, near, new(), placeholder, true );
	}

	/// <summary>Server: asks yes or no. Nothing runs if they say no or close it.</summary>
	public void Confirm( string title, string text, Action yes, Component near = null )
	{
		ShowMenu( title, new[] { new MenuOption( "Yes", yes, icon: "check" ), new MenuOption( "No", () => { }, icon: "close" ) }, near, text );
	}

	void SendMenu( string title, string text, Component near, List<MenuOption> options, string placeholder, bool number )
	{
		_menuId++;
		_menuNear = near;
		_menuHasNear = near is not null;

		ReceiveMenu( Json.Serialize( new ServerMenu
		{
			Id = _menuId,
			Title = title,
			Text = text ?? "",
			Placeholder = placeholder,
			Number = number,
			Near = near?.WorldPosition,
			Rows = options.Select( x => new ServerMenu.Row { Label = x.Label, Hint = x.Hint, Icon = x.Icon, Disabled = x.Disabled } ).ToList()
		} ) );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveMenu( string json ) => Ui.OpenMenu( Json.Deserialize<ServerMenu>( json ) );

	/// <summary>Owner: picked a row, or answered a question.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestMenuChoice( int menuId, int index, string answer )
	{
		// The id keeps a late click on an old menu from picking something in a new one
		if ( menuId != _menuId || Data is null || !CanAct ) return;

		var options = _menuOptions;
		var answered = _menuAnswered;
		_menuOptions = null;
		_menuAnswered = null;

		if ( _menuHasNear && !IsNear( _menuNear, 280 ) ) return;

		if ( answered is not null )
		{
			answer = Trim( answer, 400 );
			if ( answer.Length > 0 )
				answered( answer );

			return;
		}

		if ( options is null || index < 0 || index >= options.Count || options[index].Disabled ) return;
		options[index].Run?.Invoke();
	}

	/// <summary>Server: forget anything that was still going on, because they're leaving.</summary>
	void CancelEverything()
	{
		CancelProgress();
		CancelRobbery();
		_checkFinished = null;
		_checkTarget = null;
		_menuOptions = null;
		_menuAnswered = null;
	}

	// Making things -----------------------------------------------------------------------------------------------

	/// <summary>Server: lists what can be made at a bench. Give <paramref name="extra"/> to add rows of your own on top.</summary>
	public void OpenBench( Station station, string bench, params MenuOption[] extra )
	{
		var rows = extra.ToList();

		foreach ( var recipe in Recipes.All.Where( x => (x.Bench == bench || x.Bench.StartsWith( bench + "_" )) && (x.CanMake?.Invoke( this ) ?? true) ) )
		{
			var allowed = string.IsNullOrEmpty( recipe.Permission ) || Can( recipe.Permission );
			var ready = allowed && recipe.Needs.All( x => HasItem( x.Key, x.Value ) );
			var hint = allowed ? $"Needs {Recipe.Describe( recipe.Needs )}" : "You need the right job, and to be on duty";
			rows.Add( new MenuOption( recipe.Title(), () => Craft( recipe, station ), hint, Items.Get( recipe.Makes.Keys.FirstOrDefault() )?.Icon ?? "handyman", !ready ) );
		}

		if ( rows.Count == 0 )
		{
			Notify( "There's nothing you can make here", "error" );
			return;
		}

		ShowMenu( station.Title, rows, station );
	}

	/// <summary>Server: makes something, if they have what it takes. The items are only used up when it's done.</summary>
	public void Craft( Recipe recipe, Component near = null )
	{
		if ( !CheckRecipe( recipe ) ) return;

		Progress( $"Making {recipe.Title().ToLowerInvariant()}", recipe.Seconds, () =>
		{
			if ( !CheckRecipe( recipe ) ) return;

			foreach ( var (id, count) in recipe.Needs )
				TakeItem( id, count );

			foreach ( var (id, count) in recipe.Makes )
				GiveItem( id, count, null, ignoreWeight: true );

			Notify( $"You made {Recipe.Describe( recipe.Makes )}", "handyman" );
			recipe.OnMade?.Invoke( this );
		}, near );
	}

	bool CheckRecipe( Recipe recipe )
	{
		if ( Data is null ) return false;

		if ( !string.IsNullOrEmpty( recipe.Permission ) && !Can( recipe.Permission ) )
		{
			Notify( "You need the right job, and to be on duty", "error" );
			return false;
		}

		if ( !recipe.Needs.All( x => HasItem( x.Key, x.Value ) ) )
		{
			Notify( $"You need {Recipe.Describe( recipe.Needs )}", "error" );
			return false;
		}

		static float Weigh( Dictionary<string, int> items ) => items.Sum( x => (Items.Get( x.Key )?.Weight ?? 0) * x.Value );

		if ( CarriedWeight() - Weigh( recipe.Needs ) + Weigh( recipe.Makes ) > CarryLimit() + 0.001f )
		{
			Notify( "You couldn't carry it", "error" );
			return false;
		}

		return true;
	}
}

/// <summary>One row in a menu made with <see cref="Character.ShowMenu"/>.</summary>
public sealed class MenuOption
{
	public string Label { get; set; }
	public string Hint { get; set; } = "";
	public string Icon { get; set; } = "";

	/// <summary>Shown greyed out. The server won't run it either.</summary>
	public bool Disabled { get; set; }

	/// <summary>Runs on the server. You can open another menu from here.</summary>
	public Action Run { get; set; }

	public MenuOption( string label, Action run, string hint = "", string icon = "", bool disabled = false )
	{
		Label = label;
		Run = run;
		Hint = hint;
		Icon = icon;
		Disabled = disabled;
	}
}

/// <summary>What the player's machine gets to know about a menu: the words, and not what they do.</summary>
public sealed class ServerMenu
{
	public sealed class Row
	{
		public string Label { get; set; }
		public string Hint { get; set; }
		public string Icon { get; set; }
		public bool Disabled { get; set; }
	}

	public int Id { get; set; }
	public string Title { get; set; }
	public string Text { get; set; }

	/// <summary>Set when it's a question to type an answer to.</summary>
	public string Placeholder { get; set; }
	public bool Number { get; set; }
	public Vector3? Near { get; set; }
	public List<Row> Rows { get; set; } = new();
}
