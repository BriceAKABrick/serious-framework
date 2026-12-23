namespace Serious;

/// <summary>Holding and using weapons. The owner aims, and the server decides what was hit.</summary>
public sealed partial class Character
{
	GameObject _heldModel;
	string _heldId = "";
	TimeSince _sinceShot = 10;
	TimeSince _sinceLocalShot = 10;

	void UpdateCombat()
	{
		var weapon = Items.Get( EquippedId )?.Weapon;
		if ( weapon is null || !CanAct || IsSeated || Ui.IsOpen || SkillCheck.Active ) return;
		if ( !(weapon.Automatic ? Input.Down( "attack1" ) : Input.Pressed( "attack1" )) || _sinceLocalShot < weapon.Cooldown ) return;

		_sinceLocalShot = 0;

		// The camera sits behind the shoulder, so find what it's pointing at and send that
		var camera = Scene.Camera;
		if ( !camera.IsValid() ) return;

		var start = camera.WorldPosition;
		var trace = Scene.Trace.Ray( start, start + camera.WorldRotation.Forward * 5000 )
			.IgnoreGameObjectHierarchy( GameObject )
			.Run();

		RequestAttack( trace.EndPosition );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	void RequestAttack( Vector3 aim )
	{
		var item = Items.Get( EquippedId );
		var weapon = item?.Weapon;

		// A little slack on the cooldown, because messages don't arrive perfectly evenly
		if ( weapon is null || !CanAct || IsSeated || _sinceShot < weapon.Cooldown * 0.8f ) return;
		_sinceShot = 0;

		if ( !string.IsNullOrEmpty( weapon.Ammo ) && !TakeItem( weapon.Ammo ) )
		{
			Notify( "Out of ammo", "error" );
			return;
		}

		var eye = WorldPosition + Vector3.Up * 62;
		var direction = (aim - eye).Normal;
		var trace = Scene.Trace.Ray( eye, eye + direction * weapon.Range )
			.IgnoreGameObjectHierarchy( GameObject )
			.Radius( string.IsNullOrEmpty( weapon.Ammo ) && weapon.Range < 200 ? 6 : 1 )
			.Run();

		ShowAttack( EquippedId, trace.EndPosition );

		if ( weapon.Loud && Random.Shared.Next( 100 ) < 60 )
			GameManager.Current.Dispatch( "Shots fired", WorldPosition );

		if ( !trace.Hit || !trace.GameObject.IsValid() ) return;

		var victim = trace.GameObject.GetComponentInParent<Character>();
		if ( victim.IsValid() )
		{
			if ( weapon.StunSeconds > 0 )
				victim.Stun( weapon.StunSeconds );
			else
				victim.Hurt( weapon.Damage, this );

			return;
		}

		var vehicle = trace.GameObject.GetComponentInParent<Vehicle>();
		if ( vehicle.IsValid() && weapon.StunSeconds <= 0 )
			vehicle.SetHealth( vehicle.Health - weapon.Damage );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowAttack( string itemId, Vector3 hit )
	{
		var sound = Items.Get( itemId )?.Weapon?.Sound;
		if ( !string.IsNullOrEmpty( sound ) )
			Sound.Play( sound, WorldPosition + Vector3.Up * 50 );

		Body?.Animation?.Parameters?.TryTrigger( "b_attack" );
	}

	/// <summary>Shows the held item in the hand. Every machine does this for itself.</summary>
	void UpdateHeldModel()
	{
		if ( Application.IsDedicatedServer ) return;

		var item = Items.Get( EquippedId );
		var hold = item?.Weapon?.HoldType ?? "none";
		Body.Animation?.Parameters?.TrySet( "holdtype", hold );

		if ( _heldId != (EquippedId ?? "") )
		{
			DestroyHeldModel();
			_heldId = EquippedId ?? "";

			if ( item is not null && !string.IsNullOrEmpty( item.Model ) )
			{
				_heldModel = new GameObject( true, "Held item" );
				_heldModel.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
				_heldModel.AddComponent<ModelRenderer>().Model = Model.Load( item.Model );
			}
		}

		if ( !_heldModel.IsValid() ) return;

		_heldModel.Enabled = HasCharacter && !IsSeated;
		if ( Body.TryGetBoneTransform( "hold_r", out var hand ) )
			_heldModel.WorldTransform = hand.WithScale( 1 );
	}

	void DestroyHeldModel()
	{
		_heldModel?.Destroy();
		_heldModel = null;
	}
}
