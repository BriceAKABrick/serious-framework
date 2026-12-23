namespace Serious;

/// <summary>Something people get better at by doing it. It's saved with the character. Register with <see cref="Skills.Add"/>.</summary>
public sealed class SkillInfo
{
	public string Id { get; set; }
	public string Name { get; set; }
	public string Icon { get; set; } = "trending_up";

	/// <summary>What a higher level does for you, in a sentence.</summary>
	public string Description { get; set; } = "";
}

public static class Skills
{
	public const int MaxLevel = 20;

	static readonly Dictionary<string, SkillInfo> All_ = new();

	public static IEnumerable<SkillInfo> All => All_.Values;

	public static void Add( SkillInfo skill )
	{
		if ( skill is null || string.IsNullOrWhiteSpace( skill.Id ) ) return;
		skill.Name ??= skill.Id;
		All_[skill.Id] = skill;
	}

	public static SkillInfo Get( string id )
	{
		if ( string.IsNullOrEmpty( id ) ) return null;
		return All_.TryGetValue( id, out var skill ) ? skill : null;
	}

	public static void Clear() => All_.Clear();

	/// <summary>Experience to reach a level. Each one takes a bit longer than the last.</summary>
	public static int Needed( int level ) => 40 * level * level;
	public static int LevelAt( int experience ) => Math.Clamp( (int)MathF.Sqrt( experience / 40f ), 0, MaxLevel );
}

public sealed partial class Character
{
	/// <summary>From 0 to 20. Works on the server and on the player's own machine.</summary>
	public int GetSkill( string id ) => Skills.LevelAt( GetData( $"skill.{id}", 0 ) );

	/// <summary>Server: they did something that makes them better at it.</summary>
	public void AddExperience( string id, int amount )
	{
		if ( Data is null || amount <= 0 || Skills.Get( id ) is not { } skill ) return;

		var before = GetSkill( id );
		SetData( $"skill.{id}", Math.Min( GetData( $"skill.{id}", 0 ) + amount, Skills.Needed( Skills.MaxLevel ) ), show: true );

		var now = GetSkill( id );
		if ( now > before )
			Notify( $"{skill.Name} is now level {now}", "trending_up" );
	}

	/// <summary>Server: a list of what they're good at.</summary>
	public void OpenSkills()
	{
		ShowMenu( "Skills", Skills.All.Select( x =>
		{
			var level = GetSkill( x.Id );
			var experience = GetData( $"skill.{x.Id}", 0 );
			var next = level >= Skills.MaxLevel ? "As good as it gets." : $"{Skills.Needed( level + 1 ) - experience} to go.";
			return new MenuOption( $"{x.Name}, level {level}", null, $"{x.Description} {next}", x.Icon, true );
		} ) );
	}
}
