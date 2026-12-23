namespace Serious;

/// <summary>
/// The timing game for lockpicking and repairs: a needle sweeps along a bar, and you press SPACE while it's in the
/// marked part. The HUD draws it and feeds it input.
/// </summary>
public static class SkillCheck
{
	public static bool Active { get; private set; }
	public static string Title { get; private set; } = "";
	public static int Rounds { get; private set; }
	public static int Done { get; private set; }

	/// <summary>Where the marked part starts and how wide it is, from 0 to 1.</summary>
	public static float ZoneStart { get; private set; }
	public static float ZoneSize { get; private set; }

	static float _speed;
	static RealTimeSince _sinceRound;
	static Action<bool> _finished;

	/// <summary>Where the needle is, from 0 to 1. It goes there and back.</summary>
	public static float Needle
	{
		get
		{
			var travelled = (float)_sinceRound * _speed % 2f;
			return travelled <= 1 ? travelled : 2 - travelled;
		}
	}

	public static void Start( string title, int rounds, float speed, Action<bool> finished )
	{
		Active = true;
		Title = title;
		Rounds = Math.Max( 1, rounds );
		Done = 0;
		_speed = speed;
		_finished = finished;
		NextRound();
	}

	static void NextRound()
	{
		// A little smaller each time
		ZoneSize = MathF.Max( 0.1f, 0.2f - Done * 0.02f );
		ZoneStart = Random.Shared.Float( 0.25f, 0.95f - ZoneSize );
		_sinceRound = 0;
	}

	/// <summary>Call every frame.</summary>
	public static void Tick()
	{
		if ( !Active ) return;

		if ( _sinceRound > 8 )
		{
			Finish( false );
			return;
		}

		if ( !Input.Pressed( "Jump" ) || _sinceRound < 0.15f ) return;

		var needle = Needle;
		if ( needle < ZoneStart || needle > ZoneStart + ZoneSize )
		{
			Finish( false );
			return;
		}

		Done++;
		if ( Done >= Rounds )
			Finish( true );
		else
			NextRound();
	}

	public static void Cancel()
	{
		if ( Active )
			Finish( false );
	}

	static void Finish( bool success )
	{
		Active = false;
		var finished = _finished;
		_finished = null;
		finished?.Invoke( success );
	}
}
