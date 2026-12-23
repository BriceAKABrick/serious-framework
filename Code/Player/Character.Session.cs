namespace Serious;

/// <summary>Picking, making and leaving characters, and keeping the owner's private copy up to date.</summary>
public sealed partial class Character
{
	/// <summary>Things only the person playing this character may see. Sent to them by the server.</summary>
	public sealed class PrivateState
	{
		public bool IsAdmin { get; set; }
		public string Name { get; set; } = "";
		public int Cash { get; set; }
		public int Bank { get; set; }
		public string Phone { get; set; } = "";
		public float MaxWeight { get; set; } = 30;
		public float JailSeconds { get; set; }
		public List<string> HiredFor { get; set; } = new();
		public List<ItemStack> Items { get; set; } = new();
		public List<KnownPerson> Known { get; set; } = new();
		public List<PhoneContact> Contacts { get; set; } = new();
		public List<PhoneMessage> Messages { get; set; } = new();
		public List<OwnedVehicle> Vehicles { get; set; } = new();
		public Dictionary<string, float> Statuses { get; set; } = new();

		/// <summary>Add-on values the player is allowed to see. Read them with GetData.</summary>
		public DataBag Shown { get; set; } = new();

		public float Weight() => Items.Sum( x => x.TotalWeight() );
		public int Count( string id ) => Items.Where( x => x.Id == id ).Sum( x => x.Count );
	}

	/// <summary>A row on the character screen.</summary>
	public sealed class CharacterSummary
	{
		public string Id { get; set; }
		public string Name { get; set; }
		public int Age { get; set; }
		public string Job { get; set; }
		public int Money { get; set; }
		public bool Dead { get; set; }
		public string DeathReason { get; set; }

		/// <summary>False for a character from before there was a character creator.</summary>
		public bool HasLook { get; set; }
	}

	/// <summary>The owner's copy of their own data. Empty for everyone else.</summary>
	public PrivateState Private { get; private set; } = new();

	/// <summary>The characters to pick from. Only filled in for the owner.</summary>
	public List<CharacterSummary> Roster { get; private set; } = new();
	public int RosterSlots { get; private set; } = 3;
	public bool RosterReady { get; private set; }

	AccountData _account;
	bool _dirty;
	RealTimeSince _sincePush = 0;

	/// <summary>Server: the player object is ready, show them their characters.</summary>
	public void BeginSession( AccountData account )
	{
		_account = account;
		SendRoster();
	}

	/// <summary>Server: gives a test dummy a throwaway character.</summary>
	public void BeginDummy()
	{
		Data = new CharacterData
		{
			Id = "dummy-" + Guid.NewGuid().ToString( "N" ),
			FirstName = "Test",
			LastName = $"Dummy {PublicId}",
			Cash = 120,
			Bank = 1000,
			Phone = "555-0000",
			Items = new() { new ItemStack { Id = "lockpick", Count = 2 } }
		};

		CharacterId = Data.Id;
		JobId = "civilian";
		Health = 100;
		LookText = Appearance.Random( PublicId ).ToText();
	}

	void SendRoster()
	{
		if ( _account is null || IsDummy ) return;

		var rows = _account.Characters.Select( x => new CharacterSummary
		{
			Id = x.Id,
			Name = x.FullName(),
			Age = x.Age,
			Job = Jobs.Get( x.Job )?.Name ?? "Civilian",
			Money = x.Cash + x.Bank,
			Dead = x.Dead,
			DeathReason = x.DeathReason,
			HasLook = !string.IsNullOrEmpty( x.Look )
		} ).ToList();

		ReceiveRoster( Json.Serialize( rows ), Config.CharacterSlots );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveRoster( string json, int slots )
	{
		Roster = Json.Deserialize<List<CharacterSummary>>( json ) ?? new();
		RosterSlots = slots;
		RosterReady = true;
	}

	/// <summary>Owner: ask for the list again, in case the first one arrived before we were ready.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestRoster()
	{
		if ( Data is null )
			SendRoster();
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestCreate( string first, string last, int age, string background, string lookText )
	{
		if ( _account is null || Data is not null ) return;

		first = CleanName( first );
		last = CleanName( last );

		if ( first.Length < 2 || last.Length < 2 )
		{
			Notify( "First and last name need at least 2 letters each", "error" );
			return;
		}

		if ( _account.Characters.Count( x => !x.Dead ) >= Config.CharacterSlots )
		{
			Notify( "All your character slots are used", "error" );
			return;
		}

		var full = $"{first} {last}";
		if ( GameManager.Current.City.Citizens.Values.Any( x => string.Equals( x.Name, full, StringComparison.OrdinalIgnoreCase ) ) )
		{
			Notify( "Someone in the city already has that name", "error" );
			return;
		}

		age = Math.Clamp( age, 18, 90 );
		var look = Appearance.Read( lookText );
		if ( look is not null )
			look.Age = Appearance.AgeFrom( age );

		var data = new CharacterData
		{
			Id = Guid.NewGuid().ToString( "N" ),
			FirstName = first,
			LastName = last,
			Age = age,
			Look = look?.ToText() ?? "",
			Background = Trim( background, 600 ),
			Cash = Config.StartingCash,
			Bank = Config.StartingBank,
			Phone = GameManager.Current.NewPhoneNumber(),
			Items = new()
			{
				new ItemStack { Id = "id_card", Count = 1, Meta = full },
				new ItemStack { Id = "water", Count = 2 },
				new ItemStack { Id = "sandwich", Count = 2 }
			}
		};

		Hooks.CharacterCreated.Run( data );
		_account.Characters.Add( data );
		GameManager.Current.GetCitizen( data );
		Storage.SaveAccount( _account );
		SendRoster();
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestDelete( string id )
	{
		if ( _account is null || Data is not null ) return;

		var data = _account.Characters.FirstOrDefault( x => x.Id == id );
		if ( data is null ) return;

		_account.Characters.Remove( data );

		PropertyDoor.ReleaseAll( id );
		Businesses.ReleaseAll( id );
		var city = GameManager.Current.City;

		// A deleted character's name is free again, unless they have a record
		if ( city.Citizens.TryGetValue( id, out var file ) && file.Records.Count == 0 )
			city.Citizens.Remove( id );

		Storage.SaveAccount( _account );
		SendRoster();
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestPlay( string id )
	{
		if ( _account is null || Data is not null ) return;

		var data = _account.Characters.FirstOrDefault( x => x.Id == id && !x.Dead );
		if ( data is null ) return;

		Data = data;
		LookText = LookFor( data ).ToText();
		CharacterId = data.Id;
		JobId = Jobs.Get( data.Job ) is not null ? data.Job : "civilian";
		Rank = Job?.ClampRank( data.Ranks.TryGetValue( JobId, out var rank ) ? rank : 0 ) ?? 0;
		OnDuty = false;
		Health = Math.Clamp( data.Health, 1, 100 );
		IsCuffed = false;
		IsStunned = false;
		EquippedId = "";
		EscortedBy = null;
		GameManager.Current.GetCitizen( data );

		RemoveIssuedItems();

		if ( data.JailSeconds > 0 )
			TeleportTo( Town.RandomCell() );
		else
			TeleportTo( data.HasPosition && HasRoomAt( data.Position ) ? data.Position + Vector3.Up * 4 : Town.RandomSpawn() );

		// Leaving while down doesn't get you out of it
		if ( data.Downed )
			GoDown( null );

		MarkDirty();
		Notify( $"Welcome, {data.FirstName}. Press F1 for help.", "waving_hand" );
		ReadLetters();
		Hooks.CharacterLoaded.Run( this );
	}

	/// <summary>Back to the character screen.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestLeave()
	{
		if ( Data is null ) return;

		if ( IsCuffed || IsDowned )
		{
			Notify( "You can't switch character right now", "error" );
			return;
		}

		LeaveCharacter();
		TeleportTo( Town.LobbyPosition );
		SendRoster();
	}

	/// <summary>Server: saves and puts the character away. Also called when the player disconnects.</summary>
	public void LeaveCharacter()
	{
		if ( Data is null || IsDummy ) return;

		// Disconnecting in handcuffs is combat logging, so it costs jail time
		if ( IsCuffed && Data.JailSeconds <= 0 )
		{
			Data.JailSeconds = 600;
			GameManager.Current?.AddRecord( Data, "System", "Fled custody (disconnected in handcuffs)" );
		}

		Hooks.CharacterLeaving.Run( this );
		EndDuty();
		CancelEverything();

		if ( IsSeated )
			Vehicle.Containing( this )?.EjectAny( this );

		SaveNow();
		Data = null;
		CharacterId = "";
		Rank = 0;
		Public.Clear();
		IsDowned = false;
		IsCuffed = false;
		EquippedId = "";
		EscortedBy = null;
	}

	/// <summary>Server: writes this character to disk.</summary>
	public void SaveNow()
	{
		if ( Data is null || IsDummy || _account is null ) return;

		Data.Health = Health;
		Data.Downed = IsDowned;
		Data.Position = WorldPosition;
		Data.HasPosition = Data.JailSeconds <= 0;
		Storage.SaveAccount( _account );
	}

	// Private data ------------------------------------------------------------------------------------------------

	/// <summary>Server: call after changing <see cref="Data"/>, so the player's screen updates.</summary>
	public void MarkDirty() => _dirty = true;

	void PushPrivate()
	{
		if ( !_dirty || IsDummy || _sincePush < 0.1f ) return;

		_dirty = false;
		_sincePush = 0;

		ReceivePrivate( Json.Serialize( new PrivateState
		{
			IsAdmin = IsAdmin,
			Name = Data.FullName(),
			Cash = Data.Cash,
			Bank = Data.Bank,
			Phone = Data.Phone,
			MaxWeight = CarryLimit(),
			JailSeconds = Data.JailSeconds,
			HiredFor = Data.HiredFor,
			Items = Data.Items,
			Known = Data.Known,
			Contacts = Data.Contacts,
			Messages = Data.Messages,
			Vehicles = Data.Vehicles,
			Statuses = Data.Statuses,
			Shown = Data.Shown
		} ) );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceivePrivate( string json )
	{
		Private = Json.Deserialize<PrivateState>( json ) ?? new();
		Ui.Changed();
	}

	/// <summary>
	/// Server: moves the player. Players own their own position, so the server has to ask their machine to do it.
	/// </summary>
	public void TeleportTo( Vector3 position )
	{
		if ( IsDummy )
		{
			WorldPosition = position;
			return;
		}

		ReceiveTeleport( position );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveTeleport( Vector3 position )
	{
		WorldPosition = position;
		Transform.ClearInterpolation();

		if ( Controller.IsValid() && Controller.Body.IsValid() )
			Controller.Body.Velocity = Vector3.Zero;
	}

	/// <summary>Server: shows a message in the corner of this player's screen. The icon is a Material Symbols name.</summary>
	public void Notify( string text, string icon = "info" )
	{
		if ( IsDummy ) return;
		ReceiveNotice( text, icon );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveNotice( string text, string icon ) => Ui.Notice( text, icon );

	static string CleanName( string name )
	{
		var letters = new string( (name ?? "").Where( x => char.IsLetter( x ) || x == '-' || x == '\'' ).Take( 20 ).ToArray() );
		return letters.Length == 0 ? "" : char.ToUpper( letters[0] ) + letters[1..];
	}

	static string Trim( string text, int max )
	{
		text = (text ?? "").Trim();
		return text.Length > max ? text[..max] : text;
	}

	/// <summary>Is there ground and space to stand here? The map may have changed since the character was saved.</summary>
	bool HasRoomAt( Vector3 position )
	{
		var from = position + Vector3.Up * 30;

		// Nothing underneath means the ground has been raised since, and they'd be under it
		if ( !Scene.Trace.Ray( from, position + Vector3.Down * 100 ).IgnoreGameObjectHierarchy( GameObject ).Run().Hit ) return false;

		return !Scene.Trace.Ray( from, from + Vector3.Up * 30 ).Radius( 12 ).IgnoreGameObjectHierarchy( GameObject ).Run().StartedSolid;
	}
}
