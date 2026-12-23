namespace Serious;

public enum GreeneryKind { Oak, Lime, Plant }

/// <summary>
/// A tree or a pot plant. The model is made from code, so trees can be any height without needing a model file. Trees
/// with the same settings share one model.
/// </summary>
[Title( "Greenery" ), Category( "Serious" ), Icon( "park" )]
public sealed class Greenery : Component, Component.ExecuteInEditor
{
	[Property] public GreeneryKind Kind { get; set; }
	[Property, Range( 20, 600 )] public float Height { get; set; } = 280;

	/// <summary>Different numbers give different shapes.</summary>
	[Property, Range( 1, 6 )] public int Seed { get; set; } = 1;

	/// <summary>Can people and cars bump into the trunk?</summary>
	[Property] public bool Solid { get; set; } = true;

	static readonly Dictionary<(GreeneryKind, int), Model> Models = new();

	/// <summary>Every model is made this tall, then scaled to fit.</summary>
	const float ModelHeight = 300;

	GameObject _visual;

	protected override void OnEnabled()
	{
		if ( Application.IsDedicatedServer && !Solid ) return;

		_visual = new GameObject( GameObject, true, "Visual" );
		_visual.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		_visual.LocalScale = Height / ModelHeight;

		if ( !Application.IsDedicatedServer )
			_visual.AddComponent<ModelRenderer>().Model = GetModel( Kind, Seed );

		if ( Solid )
		{
			var trunk = _visual.AddComponent<BoxCollider>();
			trunk.Center = new Vector3( 0, 0, 60 );
			trunk.Scale = new Vector3( 15, 15, 120 );
			trunk.Static = true;
		}
	}

	protected override void OnDisabled()
	{
		_visual?.Destroy();
		_visual = null;
	}

	static Model GetModel( GreeneryKind kind, int seed )
	{
		if ( Models.TryGetValue( (kind, seed), out var model ) && model is not null )
			return model;

		return Models[(kind, seed)] = Build( kind, seed );
	}

	static Model Build( GreeneryKind kind, int seed )
	{
		var random = new Random( seed * 31 + (int)kind * 7 );
		var wood = new Shape();
		var leaves = new Shape();

		if ( kind == GreeneryKind.Plant )
		{
			// Long leaves that arch out of the pot
			for ( var i = 0; i < 26; i++ )
			{
				var yaw = i * 137.5f + random.Float( -15, 15 );
				var away = Rotation.FromYaw( yaw ).Forward;
				var reach = random.Float( 50, 125 );
				var top = random.Float( 120, 290 );
				leaves.Card( away * reach * 0.55f + Vector3.Up * top * 0.6f, away * reach * 0.5f + Vector3.Up * top * 0.42f, Rotation.FromYaw( yaw + 90 ).Forward * random.Float( 40, 62 ), away * 0.6f + Vector3.Up );
			}

			return Finish( null, leaves, "materials/serious/leaves_lime.vmat" );
		}

		var narrow = kind == GreeneryKind.Lime;
		var lean = new Vector3( random.Float( -12, 12 ), random.Float( -12, 12 ), 0 );
		var fork = lean * 0.6f + Vector3.Up * random.Float( 105, 125 );
		wood.Tube( Vector3.Zero, lean * 0.2f + Vector3.Up * 14, 13, 8.5f );
		wood.Tube( lean * 0.2f + Vector3.Up * 14, fork, 8.5f, 6.5f );
		wood.Tube( fork, lean + Vector3.Up * 235, 6.5f, 2 );

		// Branches reaching up and out, each holding a clump of leaves
		var clumps = new List<(Vector3 Center, float Size)> { (lean + Vector3.Up * 240, narrow ? 50 : 60) };
		var branches = narrow ? 9 : 10;

		for ( var i = 0; i < branches; i++ )
		{
			var along = i / (branches - 1f);
			var start = Vector3.Lerp( fork, lean + Vector3.Up * 205, along * 0.85f );
			var away = Rotation.FromYaw( i * 137.5f + random.Float( -20, 20 ) ).Forward;
			var reach = (narrow ? 48 : 82) * (1.05f - along * 0.5f) * random.Float( 0.85f, 1.15f );
			var end = start + away * reach + Vector3.Up * random.Float( 22, 52 );

			wood.Tube( start, end, 4 - along * 1.5f, 1.2f );
			clumps.Add( (end, (narrow ? 42 : 52) * random.Float( 0.85f, 1.2f )) );
		}

		var middle = lean + Vector3.Up * 185;

		foreach ( var clump in clumps )
		{
			for ( var i = 0; i < 9; i++ )
			{
				// Cards pointing every way, lit as if the whole crown were one round surface so it doesn't look like paper
				var turn = Rotation.From( random.Float( -80, 80 ), random.Float( 0, 360 ), random.Float( 0, 360 ) );
				var offset = turn.Forward * clump.Size * random.Float( 0.1f, 0.55f );
				var center = clump.Center + offset;
				var half = clump.Size * random.Float( 0.75f, 1.05f );
				leaves.Card( center, turn.Up * half, turn.Right * half, (center - middle).Normal + Vector3.Up * 0.5f );
			}
		}

		return Finish( wood, leaves, narrow ? "materials/serious/leaves_lime.vmat" : "materials/serious/leaves_oak.vmat" );
	}

	static Model Finish( Shape wood, Shape leaves, string leafMaterial )
	{
		var builder = Model.Builder;
		if ( wood is not null )
			builder = builder.AddMesh( wood.ToMesh( "materials/serious/bark.vmat" ) );

		return builder.AddMesh( leaves.ToMesh( leafMaterial ) ).Create();
	}

	/// <summary>A pile of triangles on its way to becoming a mesh.</summary>
	sealed class Shape
	{
		readonly List<SimpleVertex> _vertices = new();
		readonly List<int> _indices = new();
		BBox _bounds = new( Vector3.Zero, Vector3.Zero );

		void Add( Vector3 position, Vector3 normal, Vector3 tangent, Vector2 uv )
		{
			_vertices.Add( new SimpleVertex( position, normal, tangent, uv ) );
			_bounds = _bounds.AddPoint( position );
		}

		/// <summary>A flat picture. The material shows both sides of it.</summary>
		public void Card( Vector3 center, Vector3 up, Vector3 right, Vector3 normal )
		{
			var first = _vertices.Count;
			normal = normal.Normal;
			var tangent = right.Normal;

			Add( center - right + up, normal, tangent, new Vector2( 0, 0 ) );
			Add( center + right + up, normal, tangent, new Vector2( 1, 0 ) );
			Add( center + right - up, normal, tangent, new Vector2( 1, 1 ) );
			Add( center - right - up, normal, tangent, new Vector2( 0, 1 ) );
			_indices.AddRange( new[] { first, first + 1, first + 2, first, first + 2, first + 3 } );
		}

		public void Tube( Vector3 from, Vector3 to, float fromRadius, float toRadius )
		{
			const int sides = 8;
			var first = _vertices.Count;
			var direction = (to - from).Normal;
			var a = Vector3.Cross( direction, MathF.Abs( direction.z ) > 0.9f ? Vector3.Forward : Vector3.Up ).Normal;
			var b = Vector3.Cross( direction, a );
			var length = Vector3.DistanceBetween( from, to ) / 90f;

			for ( var i = 0; i <= sides; i++ )
			{
				var angle = i / (float)sides * MathF.PI * 2;
				var side = a * MathF.Cos( angle ) + b * MathF.Sin( angle );
				Add( from + side * fromRadius, side, direction, new Vector2( i / (float)sides, from.z / 90f ) );
				Add( to + side * toRadius, side, direction, new Vector2( i / (float)sides, from.z / 90f + length ) );
			}

			for ( var i = 0; i < sides; i++ )
			{
				var q = first + i * 2;
				_indices.AddRange( new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 } );
			}
		}

		public Mesh ToMesh( string material )
		{
			var mesh = new Mesh( Material.Load( material ) );
			mesh.CreateVertexBuffer( _vertices.Count, _vertices );
			mesh.CreateIndexBuffer( _indices.Count, _indices );
			mesh.Bounds = _bounds;
			return mesh;
		}
	}
}
