namespace Serious;

/// <summary>
/// Starts the lobby, loads the content, gives everyone who joins a player, and runs the things that belong to the
/// city: pay, dispatch, parked cars and saving. There's one in the scene.
/// </summary>
public sealed class GameManager : Component, Component.INetworkListener
{
	public static GameManager Current { get; private set; }

	/// <summary>The saved city. Only the server has this.</summary>
	public CityData City { get; private set; }

	/// <summary>The last calls sent to dispatch, newest first. Only the server has this.</summary>
	public List<string> DispatchLog { get; } = new();

	readonly Dictionary<long, AccountData> _accounts = new();
	readonly Dictionary<string, float> _robbed = new();

	int _nextPublicId = 1;
	bool _worldSpawned;
	TimeUntil _nextSave = 60;
	TimeUntil _nextPay = 600;
	TimeUntil _nextAmbient = 5;
	TimeUntil _nextMinute = 60;

	protected override void OnAwake()
	{
		if ( Scene.IsEditor ) return;

		Current = this;
		SeriousContent.LoadAll();
	}

	protected override void OnDestroy()
	{
		if ( Current == this )
			Current = null;
	}

	protected override async Task OnLoad()
	{
		if ( Scene.IsEditor ) return;

		if ( !Networking.IsActive )
		{
			LoadingScreen.Title = "Opening the city";
			await Task.DelayRealtimeSeconds( 0.1f );
			Networking.CreateLobby( new() );
		}
	}

	protected override void OnStart()
	{
		if ( Scene.IsEditor ) return;

		if ( !Application.IsDedicatedServer )
			CreateInterface();
	}

	void CreateInterface()
	{
		var ui = new GameObject( true, "Interface" );
		ui.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
		ui.AddComponent<ScreenPanel>();
		ui.AddComponent<ChatBox>();
		ui.AddComponent<Menus>();
		ui.AddComponent<PhoneMenu>();
		ui.AddComponent<PoliceComputer>();
		ui.AddComponent<WardrobeScreen>();
		ui.AddComponent<CharacterSelect>();

		// Last, so it draws on top and messages can be read over an open menu
		ui.AddComponent<Hud>();
	}

	/// <summary>Loads the save and spawns doors. Safe to call more than once.</summary>
	void PrepareServer()
	{
		if ( _worldSpawned ) return;
		_worldSpawned = true;

		City = Storage.LoadCity();

		// Whoever was carrying these when the server stopped doesn't have them any more
		foreach ( var order in City.Businesses.Values.SelectMany( x => x.Orders ) )
			order.Courier = "";

		_nextPay = Config.PayMinutes * 60;
		Town.Current?.SpawnDoors( City );
		HiddenPlaces.Start();
		ContentCheck.Run();
		Hooks.ServerStarted.Run( this );
	}

	/// <summary>Someone finished joining. This runs on the server.</summary>
	void INetworkListener.OnActive( Connection channel )
	{
		PrepareServer();
		SpawnPlayer( channel );
	}

	/// <summary>Someone left. This runs on the server.</summary>
	void INetworkListener.OnDisconnected( Connection channel )
	{
		var character = Character.All.FirstOrDefault( x => x.Network.OwnerId == channel.Id );
		if ( character.IsValid() )
			character.LeaveCharacter();
	}

	void SpawnPlayer( Connection channel )
	{
		var character = Character.CreatePlayer( Town.LobbyPosition, $"Player - {channel.Name}" );
		character.PublicId = _nextPublicId++;

		character.GameObject.NetworkSpawn( new NetworkSpawnOptions
		{
			Owner = channel,
			OrphanedMode = NetworkOrphaned.Destroy,
			OwnerTransfer = OwnerTransfer.Fixed
		} );

		character.BeginSession( GetAccount( channel.SteamId ) );
	}

	/// <summary>A person with nobody playing them, so one admin can test arrests and first aid alone.</summary>
	public Character SpawnDummy( Vector3 position )
	{
		var character = Character.CreatePlayer( position, "Test Dummy" );
		character.PublicId = _nextPublicId++;
		character.IsDummy = true;

		// Nobody owns a dummy, so the engine treats the host as its player. Without this its controller takes over
		// the host's camera, and its voice component listens to their microphone.
		character.Controller.UseCameraControls = false;
		character.Controller.UseInputControls = false;
		character.Controller.EnablePressing = false;
		character.GetComponent<Voice>()?.Destroy();

		character.GameObject.NetworkSpawn( new NetworkSpawnOptions
		{
			OrphanedMode = NetworkOrphaned.Host,
			OwnerTransfer = OwnerTransfer.Fixed
		} );

		character.BeginDummy();
		return character;
	}

	public AccountData GetAccount( long steamId )
	{
		if ( !_accounts.TryGetValue( steamId, out var account ) )
		{
			account = Storage.LoadAccount( steamId );
			_accounts[steamId] = account;
		}

		return account;
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost || !_worldSpawned ) return;

		if ( _nextSave )
		{
			_nextSave = 60;
			SaveAll();
		}

		if ( _nextPay )
		{
			_nextPay = MathF.Max( 1, Config.PayMinutes ) * 60;
			PayEveryone();
		}

		if ( _nextAmbient )
		{
			_nextAmbient = 20;
			Town.Current?.RefillParkedCars();
		}

		HiddenPlaces.Update();
		Jammer.Update();

		if ( _nextMinute )
		{
			_nextMinute = 60;
			Businesses.UpdateOrders();
			Hooks.EveryMinute.Run( this );
		}
	}

	void PayEveryone()
	{
		foreach ( var character in Character.All )
		{
			if ( !character.HasCharacter || character.IsDummy || !character.OnDuty ) continue;

			var pay = Hooks.Payday.Run( new PaydayEvent { Who = character, Amount = character.Job?.SalaryAt( character.Rank ) ?? 0 } );
			if ( pay.Cancelled || pay.Amount <= 0 ) continue;

			// An owned business pays its own staff, and the owner takes money out instead
			if ( Businesses.ForJob( character.JobId ) is { } business && Businesses.Data( business ) is { IsOwned: true } books )
			{
				if ( books.OwnerId == character.CharacterId ) continue;

				if ( books.Account < pay.Amount )
				{
					character.Notify( $"{business.Name} couldn't pay you", "error" );
					books.Write( $"Couldn't pay {character.Data.FullName()}" );
					continue;
				}

				books.Account -= pay.Amount;
				books.Write( $"Paid {character.Data.FullName()} ${pay.Amount:n0}" );
			}

			character.AddBank( pay.Amount );
			character.Notify( $"Payday: ${pay.Amount:n0} from {character.Job.Name}", "payments" );
		}
	}

	public void SaveAll()
	{
		foreach ( var character in Character.All )
			character.SaveNow();

		Storage.SaveCity( City );
	}

	// Dispatch ----------------------------------------------------------------------------------------------------

	/// <summary>
	/// Sends a call to everyone on duty who gets dispatch calls, and marks it on their screen.
	/// <paramref name="medical"/> also sends it to paramedics; other calls only go to people with a police computer.
	/// </summary>
	public void Dispatch( string text, Vector3 position, bool medical = false )
	{
		var call = Hooks.Dispatch.Run( new DispatchEvent { Text = text, Position = position, Medical = medical } );
		if ( call.Cancelled ) return;

		text = call.Text;
		DispatchLog.Insert( 0, $"{DateTime.Now:HH:mm}  {text}" );
		if ( DispatchLog.Count > 30 )
			DispatchLog.RemoveAt( DispatchLog.Count - 1 );

		foreach ( var character in Character.All )
		{
			if ( !character.Can( Perm.Dispatch ) ) continue;
			if ( !medical && !character.Can( Perm.Mdt ) ) continue;

			character.SendDispatch( text, position );
		}
	}

	public int PoliceOnDuty() => Character.All.Count( x => x.Can( Perm.Jail ) );

	/// <summary>Whether a register can be robbed yet, by station id.</summary>
	public bool CanRob( string stationId ) => !_robbed.TryGetValue( stationId, out var until ) || Time.Now > until;
	public void MarkRobbed( string stationId, float seconds ) => _robbed[stationId] = Time.Now + seconds;

	// Citizens ----------------------------------------------------------------------------------------------------

	/// <summary>The city's file on a character, made the first time it's needed.</summary>
	public CitizenFile GetCitizen( CharacterData data )
	{
		if ( !City.Citizens.TryGetValue( data.Id, out var file ) )
		{
			file = new CitizenFile { Id = data.Id };
			City.Citizens[data.Id] = file;
		}

		file.Name = data.FullName();
		file.Age = data.Age;
		file.Phone = data.Phone;
		return file;
	}

	public void AddRecord( CharacterData data, string officer, string text )
	{
		GetCitizen( data ).Records.Insert( 0, new CriminalRecord
		{
			Date = DateTime.Now.ToString( "yyyy-MM-dd" ),
			Officer = officer,
			Text = text
		} );
	}

	public string NewPhoneNumber()
	{
		for ( var i = 0; i < 1000; i++ )
		{
			var number = $"555-{Random.Shared.Next( 1000, 10000 )}";
			if ( City.Citizens.Values.All( x => x.Phone != number ) )
				return number;
		}

		return $"556-{Random.Shared.Next( 1000, 10000 )}";
	}

	/// <summary>Makes a Steam account a server admin. Run it in the server console.</summary>
	[ConCmd( "serious_admin", ConVarFlags.Server | ConVarFlags.Admin, Help = "Make someone an admin: serious_admin <steamid64>" )]
	public static void AddAdminCommand( string steamId )
	{
		if ( !Current.IsValid() || Current.City is null || !long.TryParse( steamId, out var id ) )
		{
			Log.Warning( "Usage: serious_admin <steamid64>, once the server has started" );
			return;
		}

		if ( !Current.City.Admins.Contains( id ) )
			Current.City.Admins.Add( id );

		Storage.SaveCity( Current.City );
		Log.Info( $"{id} is now an admin" );
	}
}
