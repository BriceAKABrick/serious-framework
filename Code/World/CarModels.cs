namespace Serious;

/// <summary>
/// Loads the car bodies in Assets/vehicles. They're made by tools/cars, so new ones don't need a modelling program.
/// To use a normal model instead, set VehicleModel.ModelPath.
/// </summary>
public static class CarModels
{
	static readonly Dictionary<string, List<(string Part, Model Model)>> Loaded = new();

	static string MaterialFor( string part ) => part switch
	{
		"paint" => "materials/serious/car_paint.vmat",
		"glass" => "materials/serious/car_glass.vmat",
		"headlight" or "taillight" => "materials/serious/car_light.vmat",
		_ => "materials/serious/car.vmat"
	};

	/// <summary>Adds a body or a wheel under an object. Gives back its parts, so they can be tinted.</summary>
	public static List<(string Part, ModelRenderer Renderer)> Build( GameObject parent, string name, Color paint )
	{
		var parts = new List<(string, ModelRenderer)>();

		foreach ( var (part, model) in Load( name ) )
		{
			var go = new GameObject( parent, true, part );
			var renderer = go.AddComponent<ModelRenderer>();
			renderer.Model = model;
			renderer.Tint = part switch
			{
				"paint" => paint,
				"headlight" => HeadlightOff,
				"taillight" => TaillightOff,
				_ => Color.White
			};

			// Light has to get in through the windows
			if ( part == "glass" )
				renderer.RenderType = ModelRenderer.ShadowRenderType.Off;

			parts.Add( (part, renderer) );
		}

		return parts;
	}

	public static readonly Color HeadlightOff = new( 0.7f, 0.74f, 0.78f );
	public static readonly Color HeadlightOn = new( 3.2f, 3.1f, 2.7f );
	public static readonly Color TaillightOff = new( 0.4f, 0.01f, 0.01f );
	public static readonly Color TaillightOn = new( 1.1f, 0.03f, 0.02f );
	public static readonly Color BrakeLight = new( 4f, 0.1f, 0.06f );

	public static bool Exists( string name ) => FileSystem.Mounted.FileExists( $"vehicles/{name}.car" );

	static List<(string Part, Model Model)> Load( string name )
	{
		if ( Loaded.TryGetValue( name, out var parts ) )
			return parts;

		parts = new();
		Loaded[name] = parts;

		var path = $"vehicles/{name}.car";
		if ( !FileSystem.Mounted.FileExists( path ) )
		{
			Log.Warning( $"[Serious] There's no car body called '{path}'" );
			return parts;
		}

		var data = FileSystem.Mounted.ReadAllBytes( path ).ToArray();
		if ( data.Length < 8 || data[0] != 'S' || data[1] != 'C' || data[2] != 'A' || data[3] != 'R' )
		{
			Log.Warning( $"[Serious] {path} isn't a car body" );
			return parts;
		}

		var at = 4;

		int NextInt()
		{
			at += 4;
			return BitConverter.ToInt32( data, at - 4 );
		}

		var count = NextInt();

		for ( var i = 0; i < count; i++ )
		{
			var part = "";
			var letters = NextInt();

			for ( var c = 0; c < letters; c++ )
				part += (char)data[at++];

			var corners = NextInt();
			var indices = NextInt();
			var vertices = new List<SimpleVertex>( corners );
			var bounds = new BBox();

			for ( var v = 0; v < corners; v++, at += 10 )
			{
				var position = new Vector3( BitConverter.ToInt16( data, at ), BitConverter.ToInt16( data, at + 2 ), BitConverter.ToInt16( data, at + 4 ) ) / 64f;
				var normal = new Vector3( (sbyte)data[at + 6], (sbyte)data[at + 7], (sbyte)data[at + 8] ).Normal;
				var tangent = Vector3.Cross( MathF.Abs( normal.z ) > 0.9f ? Vector3.Forward : Vector3.Up, normal ).Normal;

				// The last byte picks a square of the shared colour picture
				var square = data[at + 9];
				var uv = new Vector2( (square % 8 + 0.5f) / 8f, (square / 8 + 0.5f) / 8f );

				vertices.Add( new SimpleVertex( position, normal, tangent, uv ) );
				bounds = v == 0 ? new BBox( position, position ) : bounds.AddPoint( position );
			}

			var order = new List<int>( indices );
			for ( var n = 0; n < indices; n++, at += 2 )
				order.Add( BitConverter.ToUInt16( data, at ) );

			var mesh = new Mesh( Material.Load( MaterialFor( part ) ) );
			mesh.CreateVertexBuffer( vertices.Count, vertices );
			mesh.CreateIndexBuffer( order.Count, order );
			mesh.Bounds = bounds;
			parts.Add( (part, Sandbox.Model.Builder.AddMesh( mesh ).Create()) );
		}

		return parts;
	}

	[Event( "hotloaded" )]
	static void Forget() => Loaded.Clear();
}

/// <summary>A car that's only there to look at: in a showroom, up on a lift, or rusting in the scrapyard.</summary>
[Title( "Scenery Car" ), Category( "Serious" ), Icon( "directions_car" )]
public sealed class SceneryCar : Component, Component.ExecuteInEditor
{
	/// <summary>A file name from Assets/vehicles: sedan, compact, sport, van...</summary>
	[Property] public string Body { get; set; } = "sedan";
	[Property] public string Wheels { get; set; } = "wheel_five";
	[Property] public Color Paint { get; set; } = Color.White;

	/// <summary>How long and wide it is. Decides where the wheels go.</summary>
	[Property] public Vector3 Size { get; set; } = new( 186, 74, 47 );

	/// <summary>No wheels, no glass, sat on the ground.</summary>
	[Property] public bool Wrecked { get; set; }

	GameObject _visual;

	protected override void OnEnabled()
	{
		_visual = new GameObject( GameObject, true, "Visual" );
		_visual.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;

		// The body files have the road at 3
		_visual.LocalPosition = Vector3.Down * (Wrecked ? 11 : 3);

		var collider = _visual.AddComponent<BoxCollider>();
		collider.Center = new Vector3( 0, 0, 13 + Size.z * 0.4f );
		collider.Scale = Size.WithZ( Size.z * 0.8f );
		collider.Static = true;

		if ( Application.IsDedicatedServer ) return;

		foreach ( var (part, renderer) in CarModels.Build( _visual, Body, Paint ) )
		{
			if ( Wrecked && (part == "glass" || part == "headlight") )
				renderer.Enabled = false;
		}

		if ( Wrecked ) return;

		for ( var i = 0; i < 4; i++ )
		{
			var hub = new GameObject( _visual, true, "Wheel" );
			hub.LocalPosition = new Vector3( Size.x * (i < 2 ? 0.32f : -0.32f), Size.y * (i % 2 == 0 ? 0.43f : -0.43f), 17 );
			hub.LocalRotation = Rotation.FromYaw( i % 2 == 0 ? 0 : 180 );
			CarModels.Build( hub, Wheels, Color.White );
		}
	}

	protected override void OnDisabled()
	{
		_visual?.Destroy();
		_visual = null;
	}
}
