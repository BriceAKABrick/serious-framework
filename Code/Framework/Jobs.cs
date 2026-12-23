namespace Serious;

/// <summary>What a job lets you do. Use these, or make up your own strings and check them with Character.Can.</summary>
public static class Perm
{
	public const string Cuff = "cuff";
	public const string Search = "search";
	public const string Fine = "fine";
	public const string Jail = "jail";
	public const string Mdt = "mdt";
	public const string Dispatch = "dispatch";
	public const string Revive = "revive";
	public const string Mechanic = "mechanic";
	public const string Impound = "impound";
}

/// <summary>One job. Register these with <see cref="Jobs.Add"/>.</summary>
public sealed class JobInfo
{
	public string Id { get; set; }
	public string Name { get; set; }
	public string Description { get; set; } = "";
	public string Icon { get; set; } = "work";
	public Color Color { get; set; } = Color.White;

	/// <summary>Paid into the bank every pay cycle while on duty. Keep it low for jobs that earn from tasks.</summary>
	public int Salary { get; set; }

	/// <summary>Only characters an admin has hired can take it, unless serious.open_jobs is on.</summary>
	public bool Whitelisted { get; set; }

	/// <summary>See <see cref="Perm"/>. These only work while on duty.</summary>
	public HashSet<string> Permissions { get; set; } = new();

	/// <summary>Handed out when going on duty and taken back when going off.</summary>
	public Dictionary<string, int> DutyItems { get; set; } = new();

	/// <summary>Clothing resource paths worn on duty, over the player's own clothes.</summary>
	public List<string> Uniform { get; set; } = new();

	/// <summary>VehicleModel ids this job can take from a job garage.</summary>
	public List<string> Vehicles { get; set; } = new();
}

/// <summary>Every job in the game, by id.</summary>
public static class Jobs
{
	static readonly Dictionary<string, JobInfo> All_ = new();

	public static IEnumerable<JobInfo> All => All_.Values;

	public static void Add( JobInfo job )
	{
		if ( job is null || string.IsNullOrWhiteSpace( job.Id ) )
		{
			Log.Warning( "[Serious] Skipped a job with no Id" );
			return;
		}

		job.Name ??= job.Id;
		All_[job.Id] = job;
	}

	public static JobInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var job ) ? job : null;
	}

	public static void Clear() => All_.Clear();
}

/// <summary>A job made in the editor instead of in code: right click in the asset browser, New, Serious Job.</summary>
[AssetType( Name = "Serious Job", Extension = "sfjob", Category = "Serious" )]
public sealed class JobAsset : GameResource
{
	[Property] public string Id { get; set; }
	[Property] public string Name { get; set; }
	[Property] public string Description { get; set; } = "";
	[Property] public string Icon { get; set; } = "work";
	[Property] public Color Color { get; set; } = Color.White;
	[Property] public int Salary { get; set; }
	[Property] public bool Whitelisted { get; set; }
	[Property] public List<string> Permissions { get; set; } = new();
	[Property] public List<Clothing> Uniform { get; set; } = new();
	[Property] public List<string> Vehicles { get; set; } = new();

	public JobInfo ToJob() => new()
	{
		Id = string.IsNullOrWhiteSpace( Id ) ? ResourceName : Id,
		Name = Name,
		Description = Description,
		Icon = Icon,
		Color = Color,
		Salary = Salary,
		Whitelisted = Whitelisted,
		Permissions = (Permissions ?? new()).ToHashSet(),
		Uniform = (Uniform ?? new()).Where( x => x is not null ).Select( x => x.ResourcePath ).ToList(),
		Vehicles = Vehicles ?? new()
	};
}
