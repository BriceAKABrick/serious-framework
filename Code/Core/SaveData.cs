namespace Serious;

/// <summary>Everything saved for one player account.</summary>
public sealed class AccountData
{
	public int Version { get; set; } = 1;
	public long SteamId { get; set; }
	public List<CharacterData> Characters { get; set; } = new();
}

/// <summary>Everything saved for one character. Only the server has this.</summary>
public sealed class CharacterData
{
	public string Id { get; set; }
	public string FirstName { get; set; }
	public string LastName { get; set; }
	public int Age { get; set; } = 25;
	public string Background { get; set; } = "";

	/// <summary>Their Appearance, as text. Empty if they've never picked one.</summary>
	public string Look { get; set; } = "";

	/// <summary>Killed for good. Kept on file so the name stays in the records, but can't be played.</summary>
	public bool Dead { get; set; }
	public string DeathReason { get; set; }

	public int Cash { get; set; }
	public int Bank { get; set; }
	public string Phone { get; set; }
	public string Job { get; set; } = "civilian";

	/// <summary>Whitelisted job ids an admin has hired this character into.</summary>
	public List<string> HiredFor { get; set; } = new();
	public List<ItemStack> Items { get; set; } = new();
	public float Health { get; set; } = 100;
	public bool Downed { get; set; }
	public float JailSeconds { get; set; }
	public bool HasPosition { get; set; }
	public Vector3 Position { get; set; }

	/// <summary>People this character has been introduced to.</summary>
	public List<KnownPerson> Known { get; set; } = new();
	public List<PhoneContact> Contacts { get; set; } = new();
	public List<PhoneMessage> Messages { get; set; } = new();
	public List<OwnedVehicle> Vehicles { get; set; } = new();

	/// <summary>Job id to the rank they have in it.</summary>
	public Dictionary<string, int> Ranks { get; set; } = new();
	public Dictionary<string, float> Statuses { get; set; } = new();

	/// <summary>Add-on values only the server knows. Use Character.SetData.</summary>
	public DataBag Custom { get; set; } = new();

	/// <summary>Add-on values the player's own machine gets to see too.</summary>
	public DataBag Shown { get; set; } = new();

	public string FullName() => $"{FirstName} {LastName}";
}

public sealed class KnownPerson
{
	public string Id { get; set; }
	public string Name { get; set; }
}

public sealed class PhoneContact
{
	public string Name { get; set; }
	public string Number { get; set; }
}

public sealed class PhoneMessage
{
	/// <summary>The other person's number.</summary>
	public string Number { get; set; }
	public string Text { get; set; }
	public bool Mine { get; set; }
}

public sealed class OwnedVehicle
{
	public string Plate { get; set; }
	public string Model { get; set; }
	public float Health { get; set; } = 1000;
	public bool Impounded { get; set; }
}

public sealed class CriminalRecord
{
	public string Date { get; set; }
	public string Officer { get; set; }
	public string Text { get; set; }
}

/// <summary>What the city knows about one person. This is what the police computer searches.</summary>
public sealed class CitizenFile
{
	public string Id { get; set; }
	public string Name { get; set; }
	public int Age { get; set; }
	public string Phone { get; set; }

	/// <summary>The reason they're wanted, or empty.</summary>
	public string Warrant { get; set; } = "";
	public List<CriminalRecord> Records { get; set; } = new();
}

/// <summary>A business as it is now: who owns it, what's in the till and what's on the shelves.</summary>
public sealed class BusinessData
{
	/// <summary>The owner's character id, or empty while the city runs it.</summary>
	public string OwnerId { get; set; } = "";
	public string OwnerName { get; set; } = "";
	public int Account { get; set; }
	public Dictionary<string, int> Stock { get; set; } = new();

	/// <summary>Only the prices the owner has changed.</summary>
	public Dictionary<string, int> Prices { get; set; } = new();
	public List<StockOrder> Orders { get; set; } = new();

	/// <summary>The books, newest first. Staff in charge can read them, and so can the police.</summary>
	public List<string> Books { get; set; } = new();

	/// <summary>Marked money that went through. It shows up when the police go over the books.</summary>
	public int Unexplained { get; set; }
	public DateTime LaunderHour { get; set; }
	public int LaunderedThisHour { get; set; }

	public bool IsOwned => !string.IsNullOrEmpty( OwnerId );

	public void Write( string text )
	{
		Books.Insert( 0, $"{DateTime.Now:MMM d, HH:mm}  {text}" );
		if ( Books.Count > 40 )
			Books.RemoveAt( Books.Count - 1 );
	}
}

public sealed class StockOrder
{
	public string Id { get; set; } = Guid.NewGuid().ToString( "N" );
	public string Good { get; set; }
	public int Count { get; set; }

	/// <summary>When it turns up by itself, if no courier takes it.</summary>
	public DateTime Due { get; set; }

	/// <summary>The character bringing it, or empty.</summary>
	public string Courier { get; set; } = "";
}

/// <summary>A letter asking for a job, or to own a business.</summary>
public sealed class JobApplication
{
	public string Id { get; set; } = Guid.NewGuid().ToString( "N" );
	public string CharacterId { get; set; }
	public string Name { get; set; }
	public string Phone { get; set; }
	public string Date { get; set; }
	public string JobId { get; set; } = "";

	/// <summary>Set when it's about owning a business and not about working somewhere.</summary>
	public string BusinessId { get; set; } = "";
	public bool Approved { get; set; }
	public List<string> Questions { get; set; } = new();
	public List<string> Answers { get; set; } = new();
}

/// <summary>News waiting for a character who wasn't playing when it was sent.</summary>
public sealed class Letter
{
	public string CharacterId { get; set; }
	public string Text { get; set; }

	/// <summary>A job they've been given. Optional.</summary>
	public string HiredFor { get; set; } = "";
}

/// <summary>Saved things that belong to the city and not to one player.</summary>
public sealed class CityData
{
	public int Version { get; set; } = 1;
	public List<long> Admins { get; set; } = new();
	public Dictionary<string, CitizenFile> Citizens { get; set; } = new();

	/// <summary>Property id to the owner's character id.</summary>
	public Dictionary<string, string> Properties { get; set; } = new();
	public Dictionary<string, List<ItemStack>> Stashes { get; set; } = new();

	public Dictionary<string, BusinessData> Businesses { get; set; } = new();
	public List<JobApplication> Applications { get; set; } = new();
	public List<Letter> Letters { get; set; } = new();

	/// <summary>Add-on values that belong to the city, like who runs which gang.</summary>
	public DataBag Custom { get; set; } = new();
}

/// <summary>
/// Reads and writes the saves, as JSON in the game's data folder. A backup is written first, so a crash half way
/// through a write can't lose a character. To use a database instead, this is the only class to replace.
/// </summary>
public static class Storage
{
	const string AccountFolder = "serious/accounts";
	const string CityPath = "serious/city.json";

	public static AccountData LoadAccount( long steamId )
	{
		var account = Read<AccountData>( $"{AccountFolder}/{steamId}.json" ) ?? new AccountData();
		account.SteamId = steamId;
		account.Characters ??= new();
		return account;
	}

	public static void SaveAccount( AccountData account )
	{
		if ( account is null ) return;
		Write( $"{AccountFolder}/{account.SteamId}.json", account );
	}

	public static CityData LoadCity() => Read<CityData>( CityPath ) ?? new CityData();

	public static void SaveCity( CityData city )
	{
		if ( city is null ) return;
		Write( CityPath, city );
	}

	static string BackupPath( string path ) => path.Replace( ".json", ".bak.json" );

	static T Read<T>( string path ) where T : class
	{
		return TryRead<T>( path ) ?? TryRead<T>( BackupPath( path ) );
	}

	static T TryRead<T>( string path ) where T : class
	{
		try
		{
			if ( !FileSystem.Data.FileExists( path ) ) return null;
			return Json.Deserialize<T>( FileSystem.Data.ReadAllText( path ) );
		}
		catch ( Exception e )
		{
			Log.Warning( e, $"[Serious] Couldn't read {path}" );
			return null;
		}
	}

	static void Write( string path, object data )
	{
		try
		{
			FileSystem.Data.CreateDirectory( AccountFolder );
			var json = Json.Serialize( data );
			FileSystem.Data.WriteAllText( BackupPath( path ), json );
			FileSystem.Data.WriteAllText( path, json );
		}
		catch ( Exception e )
		{
			Log.Error( e, $"[Serious] Couldn't save {path}" );
		}
	}
}
