using Sandbox.UI;

namespace Serious;

/// <summary>A person on a stage, for the character creator. Drag to turn them round, scroll to get closer.</summary>
public sealed class LookPreview : ScenePanel
{
	/// <summary>Who to show. Set it again, or call Redress, after changing something.</summary>
	public Appearance Look { get; set; }

	/// <summary>What to look at: "head", "body" or "feet".</summary>
	public string View { get; set; } = "body";

	readonly CameraComponent _camera;
	readonly GameObject _person;
	readonly Dresser _dresser;

	string _shown;
	float _yaw = 20;
	float _wantedYaw = 20;
	float _zoom = 1;
	float _height = 38;
	float _distance = 150;
	bool _dragging;
	float _lastX;

	public LookPreview()
	{
		AddClass( "look-preview" );

		var scene = RenderScene;
		using ( scene.Push() )
		{
			var eye = scene.CreateObject();
			_camera = eye.AddComponent<CameraComponent>();
			_camera.BackgroundColor = new Color( 0.075f, 0.09f, 0.11f );
			_camera.FieldOfView = 32;
			_camera.ZNear = 2;
			_camera.ZFar = 1000;

			AddLight( scene, new Vector3( 120, 70, 120 ), new Color( 9, 8.4f, 7.6f ), 420 );
			AddLight( scene, new Vector3( 90, -120, 70 ), new Color( 3.2f, 3.8f, 4.8f ), 420 );
			AddLight( scene, new Vector3( -110, 60, 130 ), new Color( 6, 6.6f, 8 ), 380 );
			scene.CreateObject().AddComponent<AmbientLight>().Color = new Color( 0.16f, 0.18f, 0.21f );

			_person = scene.CreateObject();
			var body = _person.AddComponent<SkinnedModelRenderer>();
			body.Model = Model.Load( "models/citizen_human/human.vmdl" );
			body.Set( "b_grounded", true );

			_dresser = _person.AddComponent<Dresser>();
			_dresser.Source = Dresser.ClothingSource.Manual;
			_dresser.BodyTarget = body;
		}
	}

	static void AddLight( Scene scene, Vector3 position, Color color, float radius )
	{
		var go = scene.CreateObject();
		go.WorldPosition = position;

		var light = go.AddComponent<PointLight>();
		light.LightColor = color;
		light.Radius = radius;
	}

	public override void Tick()
	{
		Redress();

		if ( _dragging )
		{
			_wantedYaw += (MousePosition.x - _lastX) * 0.5f;
			_lastX = MousePosition.x;
		}

		var (height, distance) = View switch
		{
			"head" => (64f, 58f),
			"feet" => (14f, 90f),
			_ => (37f, 165f)
		};

		var blend = (RealTime.Delta * 7).Clamp( 0, 1 );
		_yaw = MathX.Lerp( _yaw, _wantedYaw, blend );
		_height = MathX.Lerp( _height, height, blend );
		_distance = MathX.Lerp( _distance, distance * _zoom, blend );

		if ( _person.IsValid() )
			_person.WorldRotation = Rotation.FromYaw( _yaw );

		if ( _camera.IsValid() )
		{
			_camera.WorldPosition = new Vector3( _distance, 0, _height + 3 );
			_camera.WorldRotation = Rotation.LookAt( new Vector3( 0, 0, _height ) - _camera.WorldPosition );
		}

		base.Tick();
	}

	void Redress()
	{
		if ( Look is null || !_dresser.IsValid() ) return;

		var text = Look.ToText();
		if ( text == _shown ) return;
		_shown = text;

		using ( RenderScene.Push() )
			Look.Apply( _dresser );
	}

	protected override void OnMouseDown( MousePanelEvent e )
	{
		_dragging = true;
		_lastX = MousePosition.x;
		e.StopPropagation();
	}

	protected override void OnMouseUp( MousePanelEvent e ) => _dragging = false;

	public override void OnMouseWheel( Vector2 value )
	{
		_zoom = (_zoom + value.y * 0.08f).Clamp( 0.6f, 1.4f );
	}
}
