namespace Serious;

/// <summary>The part that makes it drive, and the part that makes it look and sound like a car.</summary>
public sealed partial class Vehicle
{
	const float WheelRadius = 14;
	const float SpringLength = 12;
	const float AnchorHeight = 24;
	const float RayLength = SpringLength + WheelRadius;

	GameObject _visuals;
	readonly List<GameObject> _wheels = new();
	readonly List<ModelRenderer> _headlights = new();
	readonly List<ModelRenderer> _taillights = new();
	readonly List<ModelRenderer> _paint = new();
	readonly float[] _wheelDrop = new float[4];
	ModelRenderer _sirenRed;
	ModelRenderer _sirenBlue;
	PointLight _sirenLight;
	SoundHandle _engineSound;
	SoundHandle _sirenSound;
	float _wheelSpin;
	string _builtFor;
	float _stillFor;

	Vector3 WheelAnchor( int index )
	{
		var size = Model.Size;
		return new Vector3(
			index < 2 ? size.x * 0.32f : -size.x * 0.32f,
			index % 2 == 0 ? size.y * 0.43f : -size.y * 0.43f,
			AnchorHeight );
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !Physics.IsValid() ) return;

		var driver = Driver;
		var driving = driver is { IsLocal: true } && !driver.IsDowned && !IsBroken;

		// An empty car that has settled doesn't need any work
		if ( !driver.IsValid() && Physics.Sleeping ) return;

		var delta = Time.Delta;
		var mass = Physics.Mass;
		if ( mass <= 0 || delta <= 0 ) return;

		// The springs would keep it awake forever, so put a parked car to sleep by hand
		var still = !driver.IsValid() && Physics.Velocity.Length < 3 && Physics.AngularVelocity.Length < 0.05f;
		_stillFor = still ? _stillFor + delta : 0;
		if ( _stillFor > 1.5f )
		{
			_stillFor = 0;
			Physics.Sleeping = true;
			return;
		}

		var up = WorldRotation.Up;
		var forwardSpeed = Vector3.Dot( Physics.Velocity, WorldRotation.Forward );
		var topSpeed = Model.TopSpeed * Config.Mph;

		var throttle = 0f;
		var turn = 0f;
		var handbrake = !driver.IsValid();

		if ( driving && !Ui.IsOpen )
		{
			throttle = Input.AnalogMove.x.Clamp( -1, 1 );
			turn = Input.AnalogMove.y.Clamp( -1, 1 );
			handbrake = Input.Down( "Jump" );
		}

		Braking = driving && (handbrake || (throttle < 0 && forwardSpeed > 20) || (throttle > 0 && forwardSpeed < -20));

		// Less steering the faster it goes, or it would be undrivable
		var speedFraction = (MathF.Abs( forwardSpeed ) / topSpeed).Clamp( 0, 1 );
		var maxSteer = MathX.Lerp( 34, 7, MathF.Sqrt( speedFraction ) );
		Steer = MathX.Lerp( Steer, turn * maxSteer, (delta * 7).Clamp( 0, 1 ) );

		// Strong enough that the car rests with the springs squeezed about 5 units
		var gravity = Scene.PhysicsWorld.Gravity.Length;
		var stiffness = mass * gravity / (4 * 5f);
		var damping = mass * 3.4f;

		for ( var i = 0; i < 4; i++ )
		{
			var anchor = WorldTransform.PointToWorld( WheelAnchor( i ) );
			var trace = Scene.Trace.Ray( anchor, anchor - up * RayLength )
				.IgnoreGameObjectHierarchy( GameObject )
				.Run();

			_wheelDrop[i] = trace.Hit ? trace.Distance - WheelRadius : SpringLength;
			if ( !trace.Hit ) continue;

			// Spring
			var squeeze = (RayLength - trace.Distance).Clamp( 0, SpringLength + 6 );
			var pointVelocity = Physics.GetVelocityAtPoint( anchor );
			var springSpeed = Vector3.Dot( pointVelocity, up );
			var push = MathF.Max( 0, (stiffness * squeeze - damping * springSpeed) * delta );
			Physics.ApplyImpulseAt( anchor, up * push );

			// Tyre
			var isFront = i < 2;
			var wheel = isFront ? WorldRotation * Rotation.FromYaw( Steer ) : WorldRotation;
			var forward = Vector3.VectorPlaneProject( wheel.Forward, trace.Normal ).Normal;
			var right = Vector3.VectorPlaneProject( wheel.Right, trace.Normal ).Normal;

			var share = mass * 0.25f;
			var slide = Vector3.Dot( pointVelocity, right );
			var roll = Vector3.Dot( pointVelocity, forward );

			var grip = !isFront && handbrake && driving ? 0.12f : 0.55f;
			var sideways = -slide * share * grip;

			var along = 0f;
			if ( handbrake )
			{
				if ( !isFront || !driving )
					along = -roll * share * 0.25f;
			}
			else if ( throttle != 0 )
			{
				var braking = MathF.Abs( roll ) > 30 && MathF.Sign( throttle ) != MathF.Sign( roll );
				if ( braking )
				{
					along = -MathF.Sign( roll ) * MathF.Min( MathF.Abs( roll ) * share, 900 * share * delta );
				}
				else
				{
					// Pull fades out towards top speed. Reverse tops out at a quarter of it.
					var limit = throttle > 0 ? topSpeed : topSpeed * 0.25f;
					var pull = (1 - MathF.Abs( roll ) / limit).Clamp( 0, 1 );
					along = throttle * Model.Acceleration * Config.Mph * 1.5f * pull * share * delta;
				}
			}
			else
			{
				along = -roll * share * 0.35f * delta;
			}

			// A tyre can only do so much before it slides
			var limitImpulse = push * 1.7f;
			var tyre = right * sideways + forward * along;
			if ( tyre.Length > limitImpulse )
				tyre = tyre.Normal * limitImpulse;

			// Pushing a little above the road keeps it from rolling over in every corner
			Physics.ApplyImpulseAt( trace.HitPosition + up * 11, tyre );
		}
	}

	/// <summary>Server: puts a car that's on its roof back on its wheels.</summary>
	public void TurnOver()
	{
		WorldPosition += Vector3.Up * 40;
		WorldRotation = Rotation.FromYaw( WorldRotation.Yaw() );
		Physics.Velocity = Vector3.Zero;
		Physics.AngularVelocity = Vector3.Zero;
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	public void PlayLockSound() => Sound.Play( "sounds/serious/lock.sound", WorldPosition + Vector3.Up * 40 );

	// Looks and sound. Each machine builds its own copy, so none of this goes over the network --------------------

	void UpdateLooks()
	{
		if ( Application.IsDedicatedServer ) return;

		if ( _builtFor != ModelId && !string.IsNullOrEmpty( ModelId ) )
			BuildLooks();

		if ( !_visuals.IsValid() ) return;

		UpdateWheels();
		UpdateLights();
		UpdateSiren();
		UpdateEngineSound();
	}

	void BuildLooks()
	{
		_builtFor = ModelId;
		_visuals?.Destroy();
		_wheels.Clear();
		_headlights.Clear();
		_taillights.Clear();
		_paint.Clear();

		_visuals = new GameObject( GameObject, true, "Looks" );
		_visuals.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;

		if ( !string.IsNullOrEmpty( Model.ModelPath ) )
		{
			// Somebody's own model. It only needs its middle on the ground and its nose along X.
			var shell = new GameObject( _visuals, true, "Body" );
			shell.LocalPosition = Vector3.Up * 3;
			var body = shell.AddComponent<ModelRenderer>();
			body.Model = Sandbox.Model.Load( Model.ModelPath );
			_paint.Add( body );
		}
		else
		{
			// A new vehicle with no body of its own borrows one
			var name = Model.Body ?? Model.Id;
			if ( !CarModels.Exists( name ) )
				name = Model.Van ? "van" : "sedan";

			foreach ( var (part, renderer) in CarModels.Build( _visuals, name, Paint ) )
			{
				if ( part == "paint" ) _paint.Add( renderer );
				else if ( part == "headlight" ) _headlights.Add( renderer );
				else if ( part == "taillight" ) _taillights.Add( renderer );
			}
		}

		if ( Model.Plates != default )
		{
			PlateText( new Vector3( Model.Plates.x + 0.3f, 0, Model.Plates.y ), 180 );
			PlateText( new Vector3( -Model.Plates.z - 0.3f, 0, Model.Plates.w ), 0 );
		}

		if ( Model.Siren )
		{
			_sirenRed = Lamp( Model.SirenAt + Vector3.Left * Model.SirenWidth * 0.29f );
			_sirenBlue = Lamp( Model.SirenAt + Vector3.Right * Model.SirenWidth * 0.29f );

			var lamp = new GameObject( _visuals, true, "Siren light" );
			lamp.LocalPosition = Model.SirenAt + Vector3.Up * 12;
			_sirenLight = lamp.AddComponent<PointLight>();
			_sirenLight.Radius = 420;
			_sirenLight.Shadows = false;
			_sirenLight.Enabled = false;
		}

		for ( var i = 0; i < 4; i++ )
		{
			var hub = new GameObject( _visuals, true, $"Wheel {i}" );
			hub.LocalPosition = WheelAnchor( i );

			// The outside of the wheel faces left, so the right ones turn round
			var face = new GameObject( hub, true, "Face" );
			face.LocalRotation = Rotation.FromYaw( i % 2 == 0 ? 0 : 180 );

			if ( string.IsNullOrEmpty( Model.WheelPath ) )
				CarModels.Build( face, Model.Wheels, Color.White );
			else
				face.AddComponent<ModelRenderer>().Model = Sandbox.Model.Load( Model.WheelPath );

			_wheels.Add( hub );
		}
	}

	ModelRenderer Lamp( Vector3 position )
	{
		var go = new GameObject( _visuals, true, "Siren" );
		go.LocalPosition = position;
		go.LocalScale = new Vector3( 9, Model.SirenWidth * 0.36f, 4.4f ) / 50f;

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = Sandbox.Model.Load( "models/dev/box.vmdl" );
		renderer.MaterialOverride = Material.Load( "materials/serious/car_light.vmat" );
		return renderer;
	}

	void PlateText( Vector3 position, float yaw )
	{
		var go = new GameObject( _visuals, true, "Plate" );
		go.LocalPosition = position;
		go.LocalRotation = Rotation.FromYaw( yaw );

		var text = go.AddComponent<TextRenderer>();
		text.Text = Plate;
		text.FontSize = 64;
		text.FontWeight = 700;
		text.Scale = 0.04f;
		text.Color = new Color( 0.05f, 0.08f, 0.2f );
	}

	void UpdateLights()
	{
		var on = Driver.IsValid() && !IsBroken;

		foreach ( var light in _headlights )
			light.Tint = on ? CarModels.HeadlightOn : CarModels.HeadlightOff;

		foreach ( var light in _taillights )
			light.Tint = on && Braking ? CarModels.BrakeLight : on ? CarModels.TaillightOn : CarModels.TaillightOff;

		// A respray shows straight away
		foreach ( var part in _paint )
			part.Tint = Paint;
	}

	void UpdateWheels()
	{
		var speed = Physics.IsValid() ? Vector3.Dot( Physics.Velocity, WorldRotation.Forward ) : 0;
		_wheelSpin = (_wheelSpin + speed / WheelRadius * Time.Delta * 57.2958f) % 360;

		for ( var i = 0; i < _wheels.Count; i++ )
		{
			if ( !_wheels[i].IsValid() ) continue;

			// Someone else is driving, so we don't have their springs. Resting height looks right.
			var drop = IsProxy || (Physics.IsValid() && Physics.Sleeping) ? SpringLength - 5 : _wheelDrop[i];
			_wheels[i].LocalPosition = WheelAnchor( i ) + Vector3.Down * drop;
			_wheels[i].LocalRotation = Rotation.FromYaw( i < 2 ? Steer : 0 ) * Rotation.FromPitch( _wheelSpin );
		}
	}

	void UpdateSiren()
	{
		if ( !_sirenRed.IsValid() || !_sirenBlue.IsValid() || !_sirenLight.IsValid() ) return;

		var red = SirenOn && Time.Now * 5 % 2 < 1;
		var blue = SirenOn && !red;
		_sirenRed.Tint = red ? new Color( 4, 0.1f, 0.1f ) : new Color( 0.35f, 0.02f, 0.02f );
		_sirenBlue.Tint = blue ? new Color( 0.1f, 0.3f, 4 ) : new Color( 0.02f, 0.04f, 0.35f );
		_sirenLight.Enabled = SirenOn;
		_sirenLight.LightColor = red ? new Color( 5, 0.2f, 0.2f ) : new Color( 0.2f, 0.4f, 6 );

		if ( SirenOn && (_sirenSound is null || !_sirenSound.IsPlaying) )
			_sirenSound = Sound.Play( "sounds/serious/siren.sound", WorldPosition );

		if ( _sirenSound is null ) return;

		if ( SirenOn )
		{
			_sirenSound.Position = WorldPosition;
			return;
		}

		_sirenSound.Stop( 0.1f );
		_sirenSound = null;
	}

	void UpdateEngineSound()
	{
		var running = Driver.IsValid() && !IsBroken;

		if ( running && (_engineSound is null || !_engineSound.IsPlaying) )
			_engineSound = Sound.Play( "sounds/serious/engine.sound", WorldPosition );

		if ( _engineSound is null ) return;

		if ( !running )
		{
			_engineSound.Stop( 0.3f );
			_engineSound = null;
			return;
		}

		// Pretend to change gear, so the note doesn't just climb forever
		var gear = SpeedMph / 22f;
		var revs = gear < 4 ? gear % 1 : (gear - 3).Clamp( 0, 1.4f );
		_engineSound.Position = WorldPosition;
		_engineSound.Pitch = 0.75f + revs * 0.75f;
		_engineSound.Volume = 0.5f + (SpeedMph / 90f).Clamp( 0, 0.5f );
	}

	protected override void OnDestroy()
	{
		_engineSound?.Stop( 0.2f );
		_sirenSound?.Stop( 0.1f );
	}
}
