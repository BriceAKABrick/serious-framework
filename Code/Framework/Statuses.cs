namespace Serious;

/// <summary>
/// Something about a person that goes up and down between 0 and 100, like hunger or stress. It's saved, and shown as a
/// bar on their screen. Register these with <see cref="Statuses.Add"/>, and change them with who.AddStatus.
/// </summary>
public sealed class StatusInfo
{
	/// <summary>Unique, and saved, so never change it.</summary>
	public string Id { get; set; }
	public string Name { get; set; }
	public string Icon { get; set; } = "monitoring";
	public Color Color { get; set; } = Color.White;

	/// <summary>What a new character has.</summary>
	public float Start { get; set; } = 100;

	/// <summary>How much it moves by itself each minute. Negative goes down.</summary>
	public float PerMinute { get; set; }

	/// <summary>The bar only shows while the value is between these. The defaults always show it.</summary>
	public float ShowBelow { get; set; } = 101;
	public float ShowAbove { get; set; } = -1;

	/// <summary>Runs on the server each second with the value it has now. For what happens when it runs out.</summary>
	public Action<Character, float> OnSecond { get; set; }

	/// <summary>Return false to switch it off, for example from a server setting. Runs on both sides.</summary>
	public Func<bool> Enabled { get; set; }

	public bool IsEnabled => Enabled?.Invoke() ?? true;
}

public static class Statuses
{
	static readonly Dictionary<string, StatusInfo> All_ = new();

	public static IEnumerable<StatusInfo> All => All_.Values;

	public static void Add( StatusInfo status )
	{
		if ( status is null || string.IsNullOrWhiteSpace( status.Id ) )
		{
			Log.Warning( "[Serious] Skipped a status with no Id" );
			return;
		}

		status.Name ??= status.Id;
		All_[status.Id] = status;
	}

	public static StatusInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var status ) ? status : null;
	}

	public static void Clear() => All_.Clear();
}
