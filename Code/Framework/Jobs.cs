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

	/// <summary>Hire, promote and fire people in the same job.</summary>
	public const string Manage = "manage";

	/// <summary>Send people a bill, for work in a business.</summary>
	public const string Bill = "bill";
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

	/// <summary>
	/// You have to apply for it at the workplace, and be hired by someone with <see cref="Perm.Manage"/> or an admin.
	/// Anyone can walk in and take a job without this.
	/// </summary>
	public bool Whitelisted { get; set; }

	/// <summary>What the application asks. Leave empty for three ordinary questions.</summary>
	public List<string> Questions { get; set; } = new();

	/// <summary>See <see cref="Perm"/>. These only work while on duty.</summary>
	public HashSet<string> Permissions { get; set; } = new();

	/// <summary>Lowest first. Leave empty for a job where everyone is the same.</summary>
	public List<JobRank> Ranks { get; set; } = new();

	/// <summary>Handed out when going on duty and taken back when going off.</summary>
	public Dictionary<string, int> DutyItems { get; set; } = new();

	/// <summary>Clothing resource paths worn on duty, over the player's own clothes.</summary>
	public List<string> Uniform { get; set; } = new();

	/// <summary>VehicleModel ids this job can take from a job garage.</summary>
	public List<string> Vehicles { get; set; } = new();

	public int ClampRank( int rank ) => Math.Clamp( rank, 0, Math.Max( 0, Ranks.Count - 1 ) );
	public string RankName( int rank ) => Ranks.Count == 0 ? Name : Ranks[ClampRank( rank )].Name;

	/// <summary>What a rank is paid. A rank without a salary of its own gets the job's.</summary>
	public int SalaryAt( int rank )
	{
		var own = Ranks.Count == 0 ? 0 : Ranks[ClampRank( rank )].Salary;
		return own > 0 ? own : Salary;
	}

	/// <summary>Whether someone at this rank may do something. Each rank can do everything the ones below it can.</summary>
	public bool Allows( string permission, int rank )
	{
		return Permissions.Contains( permission ) || Ranks.Take( rank + 1 ).Any( x => x.Permissions.Contains( permission ) );
	}
}

/// <summary>A step on the ladder in a job.</summary>
public sealed class JobRank
{
	[Property] public string Name { get; set; } = "";

	/// <summary>Paid each pay cycle. 0 uses the job's own salary.</summary>
	[Property] public int Salary { get; set; }

	/// <summary>Extra permissions, on top of the job's and the ranks below.</summary>
	[Property] public List<string> Permissions { get; set; } = new();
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
	[Property] public List<string> Questions { get; set; } = new();
	[Property] public List<string> Permissions { get; set; } = new();
	[Property] public List<JobRank> Ranks { get; set; } = new();

	/// <summary>Item id to how many are handed out at the start of a shift.</summary>
	[Property] public Dictionary<string, int> DutyItems { get; set; } = new();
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
		Questions = Questions ?? new(),
		Permissions = (Permissions ?? new()).ToHashSet(),
		Ranks = Ranks ?? new(),
		DutyItems = DutyItems ?? new(),
		Uniform = (Uniform ?? new()).Where( x => x is not null ).Select( x => x.ResourcePath ).ToList(),
		Vehicles = Vehicles ?? new()
	};
}
