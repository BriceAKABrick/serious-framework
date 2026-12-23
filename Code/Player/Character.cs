namespace Serious;

/// <summary>
/// One person in the city. This is the main thing you'll use when adding content: give items, take money, check
/// permissions and send messages through it.
///
/// The server owns all the data. A player's own machine gets a copy of their private things in <see cref="Private"/>,
/// and everyone else only sees the few [Sync] values below. Names aren't among them, so a cheat can't read them.
/// </summary>
public sealed partial class Character : Component, Component.IPressable
{
	[Property] public PlayerController Controller { get; set; }
	[Property] public SkinnedModelRenderer Body { get; set; }

	/// <summary>The number above their head. Admins use it in commands.</summary>
	[Sync( SyncFlags.FromHost )] public int PublicId { get; set; }

	/// <summary>The character being played, or empty on the character screen.</summary>
	[Sync( SyncFlags.FromHost )] public string CharacterId { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public bool IsDummy { get; set; }
	[Sync( SyncFlags.FromHost )] public string JobId { get; set; } = "civilian";
	[Sync( SyncFlags.FromHost )] public bool OnDuty { get; set; }
	[Sync( SyncFlags.FromHost )] public float Health { get; set; } = 100;
	[Sync( SyncFlags.FromHost )] public bool IsDowned { get; set; }
	[Sync( SyncFlags.FromHost )] public bool IsCuffed { get; set; }
	[Sync( SyncFlags.FromHost )] public bool IsStunned { get; set; }
	[Sync( SyncFlags.FromHost )] public string EquippedId { get; set; } = "";

	/// <summary>Whoever is leading this person by the arm.</summary>
	[Sync( SyncFlags.FromHost )] public Character EscortedBy { get; set; }

	/// <summary>The saved character. Only the server has this; everywhere else it's null.</summary>
	public CharacterData Data { get; private set; }

	/// <summary>Server: the vehicle they're driving, or null.</summary>
	public Vehicle Driving
	{
		get
		{
			var vehicle = Vehicle.Containing( this );
			return vehicle.IsValid() && vehicle.Driver == this ? vehicle : null;
		}
	}

	public bool HasCharacter => !string.IsNullOrEmpty( CharacterId );
	public JobInfo Job => Jobs.Get( JobId );

	/// <summary>True on the machine of the person playing this character.</summary>
	public bool IsLocal => !IsDummy && Network.Active && Network.IsOwner;
	public bool IsSeated => Vehicle.Containing( this ).IsValid();
	public bool CanAct => HasCharacter && !IsDowned && !IsCuffed && !IsStunned;

	public static IEnumerable<Character> All => Game.ActiveScene?.GetAll<Character>() ?? Enumerable.Empty<Character>();

	static Character _local;

	/// <summary>The character of whoever is at this machine, or null.</summary>
	public static Character Local
	{
		get
		{
			if ( !_local.IsValid() )
				_local = All.FirstOrDefault( x => x.IsLocal );

			return _local;
		}
	}

	/// <summary>On duty in a job that has this permission. See <see cref="Perm"/>.</summary>
	public bool Can( string permission ) => HasCharacter && OnDuty && (Job?.Allows( permission, Rank ) ?? false);

	public bool IsAdmin
	{
		get
		{
			if ( IsDummy ) return false;
			if ( !Networking.IsHost ) return Private.IsAdmin;

			var owner = Network.Owner;
			if ( owner is null ) return false;

			return owner.IsHost || (GameManager.Current?.City?.Admins.Contains( owner.SteamId ) ?? false);
		}
	}

	// Creation ----------------------------------------------------------------------------------------------------

	/// <summary>Builds the player object. The caller still has to spawn it on the network.</summary>
	public static Character CreatePlayer( Vector3 position, string name )
	{
		var go = new GameObject( true, name );
		go.WorldPosition = position;
		go.Tags.Add( "player" );

		var body = new GameObject( go, true, "Body" );
		var renderer = body.AddComponent<SkinnedModelRenderer>();
		renderer.Model = Model.Load( "models/citizen_human/human.vmdl" );

		var dresser = go.AddComponent<Dresser>();
		dresser.Source = Dresser.ClothingSource.OwnerConnection;
		dresser.BodyTarget = renderer;

		var controller = go.AddComponent<PlayerController>();
		controller.Renderer = renderer;
		controller.WalkSpeed = 100;
		controller.RunSpeed = 230;
		controller.CameraOffset = new Vector3( 110, 28, 6 );
		controller.ThirdPerson = true;
		controller.UseInputControls = false;

		// After the controller, because a move mode adds a controller of its own if there isn't one yet
		go.AddComponent<Sandbox.Movement.SitMoveMode>();

		var voice = go.AddComponent<Voice>();
		voice.WorldspacePlayback = true;
		voice.Mode = Voice.ActivateMode.PushToTalk;
		voice.PushToTalkInput = "voice";
		voice.Distance = 900;

		var character = go.AddComponent<Character>();
		character.Controller = controller;
		character.Body = renderer;
		return character;
	}

	protected override void OnStart()
	{
		ApplyUniform();
	}

	protected override void OnDestroy()
	{
		DestroyHeldModel();

		if ( _local == this )
			_local = null;
	}

	protected override void OnUpdate()
	{
		if ( Scene.IsEditor ) return;

		UpdateLook();

		if ( IsLocal )
			UpdateLocal();

		if ( Networking.IsHost )
			UpdateServer();
	}

	void UpdateServer()
	{
		if ( Data is null ) return;

		UpdateJail();
		UpdateMedical();
		UpdateRobbery();
		UpdateProgress();
		UpdateEverySecond();
		if ( Data is null ) return;

		PushPrivate();
	}

	/// <summary>The local player's own controls: what they're allowed to do right now, and their hotkeys.</summary>
	void UpdateLocal()
	{
		// In handcuffs you can still walk, slowly, but not use anything
		Controller.UseInputControls = HasCharacter && !Ui.IsOpen && !SkillCheck.Active
			&& !IsDowned && !IsStunned && !EscortedBy.IsValid();
		Controller.EnablePressing = CanAct;
		Controller.WalkSpeed = IsCuffed ? 60 : 100;
		Controller.RunSpeed = IsCuffed ? 60 : 230;

		// The controller keeps its last speed when its input is turned off, so stop it by hand
		if ( !Controller.UseInputControls )
			Controller.WishVelocity = Vector3.Zero;

		Controller.JumpSpeed = IsCuffed ? 0 : 280;

		if ( !HasCharacter ) return;

		UpdateHotkeys();
		UpdateCombat();
	}

	void UpdateHotkeys()
	{
		if ( Input.EscapePressed && Ui.IsOpen && Ui.Screen != UiScreen.Characters )
		{
			Input.EscapePressed = false;
			Ui.Close();
			return;
		}

		if ( Input.Pressed( "Inventory" ) ) Ui.Toggle( UiScreen.Inventory );
		if ( Input.Pressed( "Phone" ) && CanAct ) Ui.Toggle( UiScreen.Phone );
		if ( Input.Pressed( "Help" ) ) Ui.Toggle( UiScreen.Help );
		if ( Input.Pressed( "Computer" ) && Can( Perm.Mdt ) ) Ui.Toggle( UiScreen.Computer );

		if ( Ui.IsOpen ) return;

		if ( Input.Pressed( "VehicleLock" ) && CanAct )
		{
			var vehicle = Vehicle.Nearest( WorldPosition, 400 );
			if ( vehicle.IsValid() )
				RequestVehicleLock( vehicle );
		}

		if ( Input.Pressed( "Respawn" ) && IsDowned )
			RequestHospital();
	}

	protected override void OnFixedUpdate()
	{
		if ( !IsLocal || !EscortedBy.IsValid() || IsSeated ) return;

		// Being led by the arm: stay beside whoever has hold of us
		var lead = EscortedBy;
		var side = lead.Controller.EyeAngles.WithPitch( 0 ).ToRotation();
		var target = lead.WorldPosition + side.Forward * 34 + side.Right * 14;

		WorldPosition = Vector3.Lerp( WorldPosition, target, Time.Delta * 12 );
		Controller.Body.Velocity = Vector3.Zero;
	}

	// Looks -------------------------------------------------------------------------------------------------------

	string _wearing;

	void UpdateLook()
	{
		if ( !Body.IsValid() || !Controller.IsValid() ) return;

		Body.Enabled = HasCharacter;

		var parameters = Body.Animation?.Parameters;
		var lying = IsDowned || IsStunned;

		// While down, hold a slumped pose. The controller would put us back on our feet every frame otherwise.
		Controller.UseAnimatorControls = !lying;
		if ( lying )
		{
			parameters?.TrySet( "sit", "sitting_ground_03" );
			parameters?.TrySet( "b_grounded", true );
		}

		UpdateHeldModel();

		var uniform = OnDuty ? JobId : "";
		if ( uniform != _wearing && HasCharacter )
			ApplyUniform();
	}

	/// <summary>Dresses the body in the player's own clothes, plus the job's uniform while on duty.</summary>
	void ApplyUniform()
	{
		if ( !Body.IsValid() || Application.IsDedicatedServer ) return;

		_wearing = OnDuty ? JobId : "";

		var dresser = GetComponent<Dresser>();
		if ( !dresser.IsValid() ) return;

		var owner = Network.Owner;
		var outfit = owner is null ? new ClothingContainer() : ClothingContainer.CreateFromConnection( owner );
		outfit ??= new ClothingContainer();

		if ( OnDuty && Job is not null )
		{
			foreach ( var path in Job.Uniform )
			{
				var clothing = ResourceLibrary.Get<Clothing>( path );
				if ( clothing is not null )
					outfit.Add( clothing );
			}
		}

		dresser.Apply( outfit );
	}

	// Pressing E on someone ---------------------------------------------------------------------------------------

	bool IPressable.CanPress( IPressable.Event e )
	{
		var who = e.Source?.GetComponent<Character>();
		return who.IsValid() && who != this && HasCharacter && who.CanAct && !who.IsSeated;
	}

	bool IPressable.Press( IPressable.Event e )
	{
		Ui.OpenPerson( this );
		return true;
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( !HasCharacter ) return null;

		var viewer = Local;
		var name = viewer.IsValid() ? viewer.NameFor( this ) : "Stranger";
		var status = IsDowned ? "Unconscious" : IsCuffed ? "In handcuffs" : "";
		return new IPressable.Tooltip( name, "person", status );
	}
}
