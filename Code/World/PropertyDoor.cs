namespace Serious;

/// <summary>The front door of a home that can be bought. The server spawns these.</summary>
public sealed class PropertyDoor : Component, Component.IPressable
{
	[Property, Sync( SyncFlags.FromHost )] public string PropertyId { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost )] public string Address { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost )] public int Price { get; set; } = 15000;

	/// <summary>The owner's character id, or empty when it's for sale.</summary>
	[Property, Sync( SyncFlags.FromHost )] public string OwnerId { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost )] public bool IsLocked { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public bool IsOpen { get; set; }

	/// <summary>The part that swings. Each machine turns its own.</summary>
	[Property] public GameObject Leaf { get; set; }

	bool _wasOpen;

	public static IEnumerable<PropertyDoor> All => Game.ActiveScene?.GetAll<PropertyDoor>() ?? Enumerable.Empty<PropertyDoor>();

	/// <summary>Server: saves the new owner. Pass empty to put it up for sale.</summary>
	public void SetOwner( string characterId )
	{
		var city = GameManager.Current.City;
		OwnerId = characterId ?? "";

		if ( OwnerId.Length == 0 )
		{
			city.Properties.Remove( PropertyId );
			city.Stashes.Remove( PropertyId );
			IsLocked = false;
		}
		else
		{
			city.Properties[PropertyId] = OwnerId;
		}

		Storage.SaveCity( city );
	}

	/// <summary>Server: takes a property off whoever has it.</summary>
	public static void Release( string propertyId )
	{
		var door = All.FirstOrDefault( x => x.PropertyId == propertyId );
		if ( door.IsValid() )
			door.SetOwner( "" );
		else
		{
			GameManager.Current?.City?.Properties.Remove( propertyId );
			GameManager.Current?.City?.Stashes.Remove( propertyId );
		}
	}

	/// <summary>Server: puts everything a character owned up for sale. What was in the stashes is gone.</summary>
	public static void ReleaseAll( string characterId )
	{
		var city = GameManager.Current?.City;
		if ( city is null ) return;

		foreach ( var property in city.Properties.Where( x => x.Value == characterId ).Select( x => x.Key ).ToList() )
			Release( property );

		Storage.SaveCity( city );
	}

	protected override void OnUpdate()
	{
		if ( !Leaf.IsValid() ) return;

		var target = Rotation.FromYaw( IsOpen ? 95 : 0 );
		Leaf.LocalRotation = Rotation.Slerp( Leaf.LocalRotation, target, Time.Delta * 6 );

		if ( _wasOpen != IsOpen )
		{
			_wasOpen = IsOpen;
			Sound.Play( IsOpen ? "sounds/sbox/doors/door-open-wood.sound" : "sounds/sbox/doors/door-wood-close-end.sound", WorldPosition );
		}
	}

	bool IPressable.CanPress( IPressable.Event e )
	{
		var who = e.Source?.GetComponent<Character>();
		return who.IsValid() && who.CanAct && !who.IsSeated;
	}

	bool IPressable.Press( IPressable.Event e )
	{
		var who = Character.Local;
		if ( !who.IsValid() ) return false;

		// For sale or yours: there's more than one thing to do, so show the choices
		if ( string.IsNullOrEmpty( OwnerId ) || OwnerId == who.CharacterId )
			Ui.OpenDoor( this );
		else
			who.RequestDoor( this, "open" );

		return true;
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		var status = string.IsNullOrEmpty( OwnerId ) ? $"For sale: ${Price:n0}"
			: OwnerId == Character.Local?.CharacterId ? (IsLocked ? "Your home, locked" : "Your home")
			: IsLocked ? "Locked" : "Occupied";

		return new IPressable.Tooltip( Address, "door_front", status );
	}
}
