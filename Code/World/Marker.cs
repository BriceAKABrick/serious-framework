namespace Serious;

public enum MarkerKind
{
	/// <summary>Where new characters appear. Place a few.</summary>
	Spawn,
	/// <summary>Inside a jail cell. Place one per cell.</summary>
	Cell,
	/// <summary>Where people wake up after dying.</summary>
	Hospital,
	/// <summary>Officers have to be near this to jail someone.</summary>
	PoliceStation,
	/// <summary>Where people are let out.</summary>
	JailExit,
	/// <summary>Where players stand while they pick a character. Somewhere out of sight.</summary>
	Lobby,
	/// <summary>A civilian car may be parked here, pointing the way the marker points.</summary>
	ParkingSpot
}

/// <summary>A spot on the map that the game needs to know about.</summary>
[Title( "Map Marker" ), Category( "Serious" ), Icon( "place" )]
public sealed class Marker : Component
{
	[Property] public MarkerKind Kind { get; set; }

	public static IEnumerable<Marker> Of( MarkerKind kind ) => (Game.ActiveScene?.GetAll<Marker>() ?? Enumerable.Empty<Marker>()).Where( x => x.Kind == kind );

	protected override void DrawGizmos()
	{
		var car = Kind == MarkerKind.ParkingSpot;
		Gizmo.Draw.Color = car ? Color.Cyan : Kind == MarkerKind.Cell ? Color.Red : Color.Green;
		Gizmo.Draw.LineBBox( car ? new BBox( new Vector3( -92, -38, 0 ), new Vector3( 92, 38, 54 ) ) : new BBox( new Vector3( -16, -16, 0 ), new Vector3( 16, 16, 72 ) ) );
		Gizmo.Draw.Line( Vector3.Up * 36, Vector3.Up * 36 + Vector3.Forward * (car ? 130 : 40) );
	}
}

/// <summary>
/// A home that can be bought. Place it on the floor at the hinge side of the doorway; the door extends along the red
/// axis. The server puts the door there when the game starts.
/// </summary>
[Title( "Home For Sale" ), Category( "Serious" ), Icon( "home" )]
public sealed class HomeMarker : Component
{
	/// <summary>Unique in the map. Saved games remember the owner by this, and a stash with the same id belongs to them.</summary>
	[Property] public string PropertyId { get; set; } = "";
	[Property] public string Address { get; set; } = "";
	[Property] public int Price { get; set; } = 15000;

	/// <summary>Width and height of the doorway.</summary>
	[Property] public Vector2 DoorSize { get; set; } = new( 58, 97 );
	[Property] public Material DoorMaterial { get; set; }

	protected override void DrawGizmos()
	{
		Gizmo.Draw.Color = Color.Orange;
		Gizmo.Draw.LineBBox( new BBox( new Vector3( 0, -2, 0 ), new Vector3( DoorSize.x, 2, DoorSize.y ) ) );
	}
}
