namespace Serious;

/// <summary>
/// The starter map, built from boxes so the game runs without downloading anything. Every machine builds the same
/// town for itself; only doors, cars and people go over the network.
///
/// To use a real map, delete this component from the scene, load your map, and place Station components in it.
/// Set the positions at the top of this class to match.
/// </summary>
public sealed partial class Town : Component
{
	public static Town Current { get; private set; }

	/// <summary>Where players wait, under the map, while they pick a character.</summary>
	public static Vector3 LobbyPosition { get; set; } = new( 0, 0, -1990 );
	public static Vector3 HospitalPosition { get; set; } = new( -3000, 560, 8 );
	public static Vector3 PolicePosition { get; set; } = new( 900, 640, 8 );
	public static Vector3 JailExit { get; set; } = new( 900, 250, 12 );
	public static List<Vector3> SpawnPoints { get; set; } = new()
	{
		new( -1900, 240, 12 ), new( -1780, 240, 12 ), new( -2020, 240, 12 ), new( -1660, 240, 12 )
	};
	public static List<Vector3> Cells { get; set; } = new()
	{
		new( 560, 1070, 8 ), new( 780, 1070, 8 ), new( 1000, 1070, 8 ), new( 1220, 1070, 8 )
	};

	public static Vector3 RandomSpawn() => SpawnPoints[Random.Shared.Next( SpawnPoints.Count )];
	public static Vector3 RandomCell() => Cells[Random.Shared.Next( Cells.Count )];
	public static bool InsideCells( Vector3 position ) => Cells.Any( x => Vector3.DistanceBetween( x, position ) < 190 );

	GameObject _root;

	static readonly Color Asphalt = new( 0.07f, 0.075f, 0.08f );
	static readonly Color Pavement = new( 0.34f, 0.34f, 0.33f );
	static readonly Color Grass = new( 0.13f, 0.2f, 0.085f );
	static readonly Color Paint = new( 0.72f, 0.7f, 0.62f );
	static readonly Color Concrete = new( 0.42f, 0.41f, 0.39f );
	static readonly Color Wood = new( 0.3f, 0.18f, 0.1f );
	static readonly Color Steel = new( 0.3f, 0.32f, 0.35f );

	const string Flat = "materials/default/white.vmat";
	const float WallHeight = 150;
	const float WallThickness = 12;

	protected override void OnAwake()
	{
		if ( Scene.IsEditor ) return;

		Current = this;
		Build();
	}

	protected override void OnDestroy()
	{
		if ( Current == this )
			Current = null;
	}

	// Building blocks ---------------------------------------------------------------------------------------------

	static Color Dim( Color color, float amount ) => new( color.r * amount, color.g * amount, color.b * amount );

	/// <summary>A solid box, by the middle of it.</summary>
	GameObject Box( Vector3 center, Vector3 size, Color color, bool solid = true, string name = "Box" )
	{
		var go = new GameObject( _root, true, name );
		go.WorldPosition = center;
		go.WorldScale = size / 50f;

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = Model.Load( "models/dev/box.vmdl" );
		renderer.MaterialOverride = Material.Load( Flat );
		renderer.Tint = color;

		if ( solid )
		{
			var collider = go.AddComponent<BoxCollider>();
			collider.Scale = 50;
			collider.Static = true;
		}

		return go;
	}

	void Prop( string model, Vector3 position, float yaw = 0 )
	{
		var go = new GameObject( _root, true, "Prop" );
		go.WorldPosition = position;
		go.WorldRotation = Rotation.FromYaw( yaw );

		go.AddComponent<ModelRenderer>().Model = Model.Load( model );

		var collider = go.AddComponent<ModelCollider>();
		collider.Model = Model.Load( model );
		collider.Static = true;
	}

	void Sign( string text, Vector3 position, float size = 26 )
	{
		var go = new GameObject( _root, true, "Sign" );
		go.WorldPosition = position;

		var label = go.AddComponent<TextRenderer>();
		label.Text = text;
		label.FontSize = size;
		label.FontWeight = 700;
		label.Color = Color.White;
		label.Billboard = TextRenderer.BillboardMode.YOnly;
	}

	void Lamp( Vector3 position, float radius, Color color )
	{
		var go = new GameObject( _root, true, "Lamp" );
		go.WorldPosition = position;

		var light = go.AddComponent<PointLight>();
		light.Radius = radius;
		light.LightColor = color;
		light.Shadows = false;
	}

	/// <summary>
	/// A room with four walls, a roof and a gap for a door in the front. <paramref name="facing"/> is -1 when the
	/// front faces south (down the Y axis) and 1 when it faces north.
	/// </summary>
	void Building( string sign, Vector2 center, Vector2 size, int facing, Color color, float doorWidth = 90, float doorOffset = 0, float doorHeight = 100 )
	{
		var x = center.x;
		var y = center.y;
		var w = size.x;
		var d = size.y;
		var t = WallThickness;
		var h = WallHeight;
		var front = y + facing * (d * 0.5f - t * 0.5f);
		var back = y - facing * (d * 0.5f - t * 0.5f);

		Box( new Vector3( x, y, 1 ), new Vector3( w, d, 6 ), new Color( 0.24f, 0.22f, 0.2f ), name: "Floor" );
		Box( new Vector3( x, y, h + 6 ), new Vector3( w + 20, d + 20, 12 ), Dim( color, 0.55f ), name: "Roof" );
		Box( new Vector3( x, back, h * 0.5f ), new Vector3( w, t, h ), color, name: "Back wall" );
		Box( new Vector3( x - w * 0.5f + t * 0.5f, y, h * 0.5f ), new Vector3( t, d, h ), color, name: "Side wall" );
		Box( new Vector3( x + w * 0.5f - t * 0.5f, y, h * 0.5f ), new Vector3( t, d, h ), color, name: "Side wall" );

		// The front is two pieces with the door between them, and a lintel over it
		var doorLeft = x + doorOffset - doorWidth * 0.5f;
		var doorRight = x + doorOffset + doorWidth * 0.5f;
		var wallLeft = x - w * 0.5f;
		var wallRight = x + w * 0.5f;

		FrontWall( wallLeft, doorLeft, front, facing, color );
		FrontWall( doorRight, wallRight, front, facing, color );
		Box( new Vector3( x + doorOffset, front, (h + doorHeight) * 0.5f ), new Vector3( doorWidth, t, h - doorHeight ), color, name: "Lintel" );

		if ( !string.IsNullOrEmpty( sign ) )
		{
			Box( new Vector3( x, front + facing * 9, h - 18 ), new Vector3( MathF.Min( w * 0.8f, 380 ), 6, 34 ), new Color( 0.08f, 0.09f, 0.1f ), false, "Sign board" );
			Sign( sign, new Vector3( x, front + facing * 22, h - 18 ) );
		}

		Lamp( new Vector3( x - w * 0.22f, y, h - 16 ), 520, new Color( 1.5f, 1.38f, 1.15f ) );
		Lamp( new Vector3( x + w * 0.22f, y, h - 16 ), 520, new Color( 1.5f, 1.38f, 1.15f ) );
	}

	/// <summary>A stretch of front wall, with a window in it if there's room.</summary>
	void FrontWall( float from, float to, float y, int facing, Color color )
	{
		var width = to - from;
		if ( width <= 1 ) return;

		var x = (from + to) * 0.5f;
		if ( width < 150 )
		{
			Box( new Vector3( x, y, WallHeight * 0.5f ), new Vector3( width, WallThickness, WallHeight ), color, name: "Front wall" );
			return;
		}

		var glass = width - 60;
		Box( new Vector3( x, y, 22 ), new Vector3( width, WallThickness, 44 ), color, name: "Front wall" );
		Box( new Vector3( x, y, 130 ), new Vector3( width, WallThickness, 40 ), color, name: "Front wall" );
		Box( new Vector3( from + 15, y, 77 ), new Vector3( 30, WallThickness, 66 ), color, name: "Front wall" );
		Box( new Vector3( to - 15, y, 77 ), new Vector3( 30, WallThickness, 66 ), color, name: "Front wall" );

		// Glass you can see through, but not walk through
		var pane = Box( new Vector3( x, y, 77 ), new Vector3( glass, 3, 66 ), Color.White, name: "Window" );
		pane.GetComponent<ModelRenderer>().Enabled = false;

		for ( var bar = 1; bar < (int)(glass / 90); bar++ )
			Box( new Vector3( x - glass * 0.5f + bar * 90, y, 77 ), new Vector3( 4, 6, 66 ), Steel, false, "Window bar" );
	}

	/// <summary>A counter you can press E at.</summary>
	T Counter<T>( string id, string title, string icon, string hint, Vector3 position, Vector3 size, Color color ) where T : Station, new()
	{
		var go = Box( position + Vector3.Up * size.z * 0.5f, size, color, name: title );
		Box( position + Vector3.Up * (size.z + 2), new Vector3( size.x + 6, size.y + 6, 4 ), Dim( color, 0.6f ), name: "Counter top" );
		return AddStation<T>( go, id, title, icon, hint );
	}

	/// <summary>Makes an existing object into a station.</summary>
	public static T AddStation<T>( GameObject go, string id, string title, string icon, string hint ) where T : Station, new()
	{
		var station = go.AddComponent<T>();
		station.StationId = id;
		station.Title = title;
		station.Icon = icon;
		station.Hint = hint;
		return station;
	}
}
