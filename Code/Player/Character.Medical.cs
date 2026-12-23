namespace Serious;

/// <summary>Getting hurt, going down, first aid and the hospital.</summary>
public sealed partial class Character
{
	/// <summary>Seconds until a downed player may respawn at the hospital. Everyone can see it.</summary>
	[Sync( SyncFlags.FromHost )] public float BleedoutLeft { get; set; }

	TimeSince _sinceBleedTick;
	TimeUntil _stunOver;

	/// <summary>Server: hurts them. At zero health they go down instead of dying.</summary>
	public void Hurt( float damage, Character attacker = null )
	{
		if ( Data is null || IsDowned || damage <= 0 || Data.JailSeconds > 0 ) return;

		var hit = Hooks.Damage.Run( new DamageEvent { Victim = this, Attacker = attacker, Amount = damage } );
		if ( hit.Cancelled || hit.Amount <= 0 ) return;

		Health = MathF.Max( 0, Health - hit.Amount );
		CancelProgress();

		if ( Health <= 0 )
			GoDown( attacker );
	}

	/// <summary>Server: gives health back. Doesn't wake anyone up; that's <see cref="Revive"/>.</summary>
	public void Heal( float amount )
	{
		if ( Data is null || IsDowned ) return;
		Health = MathF.Min( 100, Health + amount );
	}

	/// <summary>Server: knocks them out until a paramedic comes or the timer runs out.</summary>
	public void GoDown( Character attacker )
	{
		if ( Data is null || IsDowned ) return;

		IsDowned = true;
		Health = 0;
		EquippedId = "";
		BleedoutLeft = Config.BleedoutSeconds;
		_sinceBleedTick = 0;
		CancelEverything();

		Notify( "You're badly hurt. Wait for a paramedic.", "personal_injury" );
		GameManager.Current?.Dispatch( "Person down, needs medical help", WorldPosition, medical: true );
		Hooks.Downed.Run( new DownedEvent { Victim = this, Attacker = attacker } );
	}

	/// <summary>Server: brings them round.</summary>
	public void Revive( float health = 40 )
	{
		if ( Data is null || !IsDowned ) return;

		IsDowned = false;
		EscortedBy = null;
		Health = Math.Clamp( health, 1, 100 );
		Notify( "You come round", "healing" );
		Hooks.Revived.Run( this );
	}

	/// <summary>Server: they can't do anything for a few seconds.</summary>
	public void Stun( float seconds )
	{
		if ( Data is null || IsDowned ) return;

		IsStunned = true;
		EquippedId = "";
		_stunOver = seconds;
	}

	void UpdateMedical()
	{
		if ( IsStunned && _stunOver )
			IsStunned = false;

		if ( !IsDowned || BleedoutLeft <= 0 || _sinceBleedTick < 1 ) return;

		_sinceBleedTick = 0;
		BleedoutLeft = MathF.Max( 0, BleedoutLeft - 1 );
	}

	/// <summary>Owner: give up waiting for a paramedic.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestHospital()
	{
		if ( Data is null || !IsDowned || BleedoutLeft > 0 ) return;

		if ( IsSeated )
			Vehicle.Containing( this )?.EjectAny( this );

		var bill = Math.Min( Config.HospitalBill, Data.Bank );
		Data.Bank -= bill;
		Data.Items.RemoveAll( x => x.Info()?.Illegal ?? false );

		// This wakes them up but leaves any handcuffs on
		Revive( 60 );
		AfterRemoving();
		TeleportTo( Town.HospitalPosition );
		Notify( $"You woke up in hospital. The bill was ${bill:n0}. You don't remember what led up to this.", "local_hospital" );
	}

	/// <summary>Server: uses a medkit to bring someone round.</summary>
	public void TryRevive( Character target )
	{
		if ( !target.IsDowned )
		{
			Notify( "They're awake", "healing" );
			return;
		}

		if ( !Can( Perm.Revive ) )
		{
			Notify( "Only a paramedic can do that. Call 911 on your phone.", "error" );
			return;
		}

		if ( !TakeItem( "medkit" ) )
		{
			Notify( "You need a medkit", "error" );
			return;
		}

		target.Revive( 50 );
		Notify( "They're breathing", "healing" );
	}

	/// <summary>Server: uses a bandage on someone.</summary>
	public void TryTreat( Character target )
	{
		if ( target.IsDowned || target.Health >= 100 )
		{
			Notify( target.IsDowned ? "A bandage won't be enough" : "They're not hurt", "healing" );
			return;
		}

		if ( !TakeItem( "bandage" ) )
		{
			Notify( "You need a bandage", "error" );
			return;
		}

		target.Heal( Can( Perm.Revive ) ? 60 : 25 );
		Notify( "You patched them up", "healing" );
		target.Notify( "Someone patched you up", "healing" );
	}

	/// <summary>Server: kills the character for good. Admins only, through /ck.</summary>
	public void KillForever( string reason )
	{
		if ( Data is null || IsDummy ) return;

		Data.Dead = true;
		Data.DeathReason = reason;
		GameManager.Current.AddRecord( Data, "City", $"Deceased: {reason}" );
		GameManager.Current.GetCitizen( Data ).Warrant = "";

		// What they owned goes back on the market
		PropertyDoor.ReleaseAll( Data.Id );
		Businesses.ReleaseAll( Data.Id );

		IsCuffed = false;
		LeaveCharacter();
		TeleportTo( Town.LobbyPosition );
		SendRoster();
		Notify( $"Your character has died: {reason}", "skull" );
	}
}
