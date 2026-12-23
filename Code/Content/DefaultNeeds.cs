namespace Serious;

/// <summary>
/// Hunger and thirst. Turn them off with serious.needs, or delete this file: nothing else depends on it. It's also a
/// small example of an add-on that uses statuses and hooks.
/// </summary>
public sealed class DefaultNeeds : SeriousContent
{
	public override int Order => 0;

	public override void Register()
	{
		Statuses.Add( new StatusInfo
		{
			Id = "hunger",
			Name = "Hunger",
			Icon = "restaurant",
			Color = new Color( 0.93f, 0.62f, 0.28f ),
			PerMinute = -1.1f,
			Enabled = () => Config.Needs,
			OnSecond = Suffer
		} );

		Statuses.Add( new StatusInfo
		{
			Id = "thirst",
			Name = "Thirst",
			Icon = "water_drop",
			Color = new Color( 0.38f, 0.66f, 0.95f ),
			PerMinute = -1.5f,
			Enabled = () => Config.Needs,
			OnSecond = Suffer
		} );

		// Waking up in hospital or being revived on an empty stomach would only put them straight back in trouble
		Hooks.Revived.Add( who =>
		{
			who.SetStatus( "hunger", MathF.Max( 40, who.GetStatus( "hunger" ) ) );
			who.SetStatus( "thirst", MathF.Max( 40, who.GetStatus( "thirst" ) ) );
		} );
	}

	/// <summary>Running on empty wears you down, but never knocks you out by itself.</summary>
	static void Suffer( Character who, float value )
	{
		if ( value <= 0 && who.Health > 25 )
			who.Health = MathF.Max( 25, who.Health - 0.25f );
	}
}
