namespace Serious;

/// <summary>
/// Something other code can listen to. Add your handler in <see cref="SeriousContent.Register"/>:
/// Hooks.CharacterLoaded.Add( who => who.Notify( "Welcome back" ) );
/// To let others listen to something of yours, make a public static readonly Hook and call <see cref="Run"/>.
/// </summary>
public sealed class Hook<T>
{
	readonly List<Action<T>> _handlers = new();

	public Hook() => Hooks.Track( _handlers.Clear );

	public void Add( Action<T> handler )
	{
		if ( handler is not null )
			_handlers.Add( handler );
	}

	/// <summary>
	/// Calls every handler in the order they were added, and gives back what they were given. A handler that throws is
	/// logged and skipped, so one broken add-on can't stop the others. Stops early if one of them cancels.
	/// </summary>
	public T Run( T args )
	{
		foreach ( var handler in _handlers.ToArray() )
		{
			try
			{
				handler( args );
			}
			catch ( Exception e )
			{
				Log.Error( e, $"[Serious] A hook for {typeof( T ).Name} failed" );
			}

			if ( args is CancellableEvent { Cancelled: true } ) break;
		}

		return args;
	}
}

/// <summary>An event that a handler can stop. Tell the player why yourself, with Notify.</summary>
public abstract class CancellableEvent
{
	public bool Cancelled { get; private set; }
	public void Cancel() => Cancelled = true;
}

public sealed class DamageEvent : CancellableEvent
{
	public Character Victim { get; init; }

	/// <summary>Null when nobody did it, like a car crash.</summary>
	public Character Attacker { get; init; }

	/// <summary>Change this to hurt them more or less.</summary>
	public float Amount { get; set; }
}

public sealed class DownedEvent
{
	public Character Victim { get; init; }
	public Character Attacker { get; init; }
}

public sealed class ItemEvent : CancellableEvent
{
	public Character Who { get; init; }
	public ItemInfo Item { get; init; }
	public ItemStack Stack { get; init; }
}

public sealed class TradeEvent : CancellableEvent
{
	public Character Who { get; init; }
	public ShopInfo Shop { get; init; }
	public ItemInfo Item { get; init; }
	public int Count { get; init; }

	/// <summary>True when the player is selling to the shop.</summary>
	public bool Selling { get; init; }

	/// <summary>For one of them. Change it for discounts and taxes.</summary>
	public int Price { get; set; }
}

public sealed class StationEvent : CancellableEvent
{
	public Character Who { get; init; }
	public Station Station { get; init; }
}

public sealed class ChatEvent : CancellableEvent
{
	public Character Who { get; init; }

	/// <summary>What they typed, without commands. Change it to rewrite the message.</summary>
	public string Text { get; set; }
}

public sealed class PaydayEvent : CancellableEvent
{
	public Character Who { get; init; }
	public int Amount { get; set; }
}

/// <summary>A call is about to go out to everyone on duty. Cancel it to keep it quiet.</summary>
public sealed class DispatchEvent : CancellableEvent
{
	public string Text { get; set; }
	public Vector3 Position { get; init; }
	public bool Medical { get; init; }
}

public sealed class JailEvent
{
	public Character Who { get; init; }

	/// <summary>Null when an admin did it.</summary>
	public Character Officer { get; init; }
	public float Seconds { get; init; }
	public string Reason { get; init; }
}

/// <summary>
/// Everything you can listen to. All of these run on the server. They're emptied and filled again whenever the content
/// reloads, so only add to them from <see cref="SeriousContent.Register"/>.
/// </summary>
public static class Hooks
{
	// Has to be the first field: the hooks below use it as they're made
	static readonly List<Action> Clearers = new();

	/// <summary>The save is loaded and the doors are in place.</summary>
	public static readonly Hook<GameManager> ServerStarted = new();
	public static readonly Hook<GameManager> EveryMinute = new();

	/// <summary>Someone made a new character. Change what they start with here.</summary>
	public static readonly Hook<CharacterData> CharacterCreated = new();

	/// <summary>Someone started playing a character. Their Data is ready to use.</summary>
	public static readonly Hook<Character> CharacterLoaded = new();

	/// <summary>Someone is leaving their character or the server. Their Data is about to be saved.</summary>
	public static readonly Hook<Character> CharacterLeaving = new();

	/// <summary>Once a second, for each character being played.</summary>
	public static readonly Hook<Character> EverySecond = new();

	/// <summary>Someone's job or rank changed.</summary>
	public static readonly Hook<Character> JobChanged = new();

	/// <summary>Someone clocked in or out. Look at who.OnDuty.</summary>
	public static readonly Hook<Character> DutyChanged = new();

	public static readonly Hook<DamageEvent> Damage = new();
	public static readonly Hook<DownedEvent> Downed = new();
	public static readonly Hook<Character> Revived = new();
	public static readonly Hook<JailEvent> Jailed = new();
	public static readonly Hook<DispatchEvent> Dispatch = new();

	/// <summary>Someone is about to use an item.</summary>
	public static readonly Hook<ItemEvent> UsingItem = new();

	/// <summary>Someone is about to buy from or sell to a shop.</summary>
	public static readonly Hook<TradeEvent> Trading = new();

	/// <summary>
	/// Someone is about to use a station. Shops, banks and garages open their menu without asking the server, so they
	/// don't come through here.
	/// </summary>
	public static readonly Hook<StationEvent> UsingStation = new();
	public static readonly Hook<PaydayEvent> Payday = new();

	/// <summary>Someone is about to say something out loud.</summary>
	public static readonly Hook<ChatEvent> Chat = new();

	internal static void Track( Action clear ) => Clearers.Add( clear );

	/// <summary>Forgets every handler, just before the content adds them again.</summary>
	public static void Clear()
	{
		foreach ( var clear in Clearers )
			clear();
	}
}
