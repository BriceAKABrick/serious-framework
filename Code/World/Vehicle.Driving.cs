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
		UpdateSiren();
		UpdateEngineSound();
	}

	void BuildLooks()
	{
		_builtFor = ModelId;
		_visuals?.Destroy();
		_wheels.Clear();

		_visuals = new GameObject( GameObject, true, "Looks" );
		_visuals.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;

		var size = Model.Size;
		var length = size.x;
		var width = size.y;
		var dark = new Color( 0.05f, 0.06f, 0.07f );
		var trim = new Color( 0.12f, 0.12f, 0.13f );
		var glass = "materials/dev/dev_nonmetal_rough10.vmat";
		var floor = 13f;

		// Lower body, sills and bumpers
		Part( new Vector3( 0, 0, floor + size.z * 0.25f ), new Vector3( length, width, size.z * 0.42f ), Paint );
		Part( new Vector3( 0, 0, floor + 3 ), new Vector3( length * 0.98f, width * 1.01f, 6 ), trim );
		Part( new Vector3( length * 0.5f, 0, floor + 7 ), new Vector3( 5, width * 0.98f, 9 ), trim );
		Part( new Vector3( -length * 0.5f, 0, floor + 7 ), new Vector3( 5, width * 0.98f, 9 ), trim );

		if ( Model.Van )
		{
			Part( new Vector3( -length * 0.08f, 0, floor + size.z * 0.72f ), new Vector3( length * 0.84f, width * 0.96f, size.z * 0.56f ), Paint );
			Part( new Vector3( length * 0.3f, 0, floor + size.z * 0.74f ), new Vector3( length * 0.1f, width * 0.98f, size.z * 0.3f ), dark, glass );
		}
		else
		{
			// Cabin: dark glass with a painted roof on top
			Part( new Vector3( -length * 0.05f, 0, floor + size.z * 0.63f ), new Vector3( length * 0.52f, width * 0.86f, size.z * 0.36f ), dark, glass );
			Part( new Vector3( -length * 0.06f, 0, floor + size.z * 0.83f ), new Vector3( length * 0.42f, width * 0.84f, 4 ), Paint );
			Part( new Vector3( -length * 0.06f, 0, floor + size.z * 0.63f ), new Vector3( 5, width * 0.88f, size.z * 0.36f ), Paint );
		}

		foreach ( var side in new[] { -1f, 1f } )
		{
			Part( new Vector3( length * 0.5f + 0.5f, side * width * 0.36f, floor + size.z * 0.28f ), new Vector3( 2, width * 0.18f, 7 ), new Color( 1.6f, 1.55f, 1.3f ) );
			Part( new Vector3( -length * 0.5f - 0.5f, side * width * 0.38f, floor + size.z * 0.3f ), new Vector3( 2, width * 0.14f, 7 ), new Color( 0.9f, 0.05f, 0.04f ) );
			Part( new Vector3( length * 0.16f, side * (width * 0.5f + 4), floor + size.z * 0.5f ), new Vector3( 4, 8, 6 ), trim );
		}

		Part( new Vector3( -length * 0.5f - 1, 0, floor + size.z * 0.26f ), new Vector3( 1.5f, 22, 7 ), Color.White );

		var roof = floor + size.z * (Model.Van ? 1.02f : 0.88f) + 3;
		if ( Model.Siren )
		{
			_sirenRed = Part( new Vector3( -length * 0.02f, width * 0.2f, roof ), new Vector3( 9, width * 0.34f, 6 ), Color.Red );
			_sirenBlue = Part( new Vector3( -length * 0.02f, -width * 0.2f, roof ), new Vector3( 9, width * 0.34f, 6 ), Color.Blue );

			var lamp = new GameObject( _visuals, true, "Siren light" );
			lamp.LocalPosition = new Vector3( 0, 0, roof + 14 );
			_sirenLight = lamp.AddComponent<PointLight>();
			_sirenLight.Radius = 420;
			_sirenLight.Shadows = false;
			_sirenLight.Enabled = false;
		}

		for ( var i = 0; i < 4; i++ )
		{
			var hub = new GameObject( _visuals, true, $"Wheel {i}" );
			hub.LocalPosition = WheelAnchor( i );

			// The engine's sphere is 64 across. Squashed flat, it makes a decent tyre.
			var tyre = new GameObject( hub, true, "Tyre" );
			var renderer = tyre.AddComponent<ModelRenderer>();
			renderer.Model = Sandbox.Model.Load( "models/dev/sphere.vmdl" );
			renderer.MaterialOverride = Material.Load( "materials/default/white.vmat" );
			renderer.Tint = new Color( 0.03f, 0.03f, 0.03f );
			tyre.LocalScale = new Vector3( WheelRadius * 2 / 64f, 11 / 64f, WheelRadius * 2 / 64f );

			var rim = new GameObject( hub, true, "Rim" );
			var rimRenderer = rim.AddComponent<ModelRenderer>();
			rimRenderer.Model = Sandbox.Model.Load( "models/dev/box.vmdl" );
			rimRenderer.MaterialOverride = Material.Load( "materials/default/white.vmat" );
			rimRenderer.Tint = new Color( 0.55f, 0.56f, 0.58f );
			rim.LocalScale = new Vector3( 11 / 50f, 11.5f / 50f, 11 / 50f );

			_wheels.Add( hub );
		}
	}

	ModelRenderer Part( Vector3 position, Vector3 size, Color color, string material = "materials/default/white.vmat" )
	{
		var go = new GameObject( _visuals, true, "Part" );
		go.LocalPosition = position;
		go.LocalScale = size / 50f;

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = Sandbox.Model.Load( "models/dev/box.vmdl" );
		renderer.MaterialOverride = Material.Load( material );
		renderer.Tint = color;
		return renderer;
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
