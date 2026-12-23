namespace Serious;

/// <summary>Breaking in, robbing and stealing.</summary>
public sealed partial class Character
{
	bool EnoughPolice()
	{
		if ( GameManager.Current.PoliceOnDuty() >= Config.MinPolice ) return true;

		Notify( "There aren't enough police around for this right now", "local_police" );
		return false;
	}

	// Cars --------------------------------------------------------------------------------------------------------

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestVehicleLock( Vehicle vehicle )
	{
		if ( !CanAct || !IsNear( vehicle, 450 ) ) return;

		if ( !vehicle.HasKey( this ) )
		{
			Notify( "You don't have the key", "key_off" );
			return;
		}

		vehicle.IsLocked = !vehicle.IsLocked;
		vehicle.PlayLockSound();
		Notify( vehicle.IsLocked ? "Locked" : "Unlocked", vehicle.IsLocked ? "lock" : "lock_open" );
	}

	/// <summary>Owner: pressed E on a locked car. Unlocks it with the key, or tries a lockpick.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestOpenLockedCar( Vehicle vehicle )
	{
		if ( !CanAct || !IsNear( vehicle, 260 ) || !vehicle.IsLocked ) return;

		if ( vehicle.HasKey( this ) )
		{
			vehicle.IsLocked = false;
			vehicle.PlayLockSound();
			return;
		}

		if ( !HasItem( "lockpick" ) )
		{
			Notify( "It's locked", "lock" );
			return;
		}

		if ( !EnoughPolice() ) return;
		StartAction( vehicle, "Picking the lock", 4, 1.25f, success => FinishCarLockpick( vehicle, success ) );
	}

	void FinishCarLockpick( Vehicle vehicle, bool success )
	{
		if ( !vehicle.IsLocked || !HasItem( "lockpick" ) ) return;

		if ( !success )
		{
			TakeItem( "lockpick" );
			Notify( "The lockpick snapped", "error" );
		}
		else
		{
			vehicle.IsLocked = false;
			vehicle.IsStolen = true;
			vehicle.PlayLockSound();
			Notify( "You're in", "lock_open" );
		}

		// A failed attempt sets off the alarm. A clean one is only noticed some of the time.
		if ( !success || Random.Shared.Next( 100 ) < 50 )
			GameManager.Current.Dispatch( $"Car being broken into, plate {vehicle.Plate}", vehicle.WorldPosition );
	}

	/// <summary>Server: sells the nearest stolen car for parts.</summary>
	public void ChopVehicle( Station shop )
	{
		var vehicle = Vehicle.Nearest( shop.WorldPosition, 420, x => x.IsStolen );
		if ( !vehicle.IsValid() )
		{
			Notify( "Bring me a car that isn't yours", "error" );
			return;
		}

		if ( vehicle.HasOccupants() )
		{
			Notify( "Get everyone out of it first", "error" );
			return;
		}

		var condition = Math.Clamp( vehicle.Health / vehicle.Model.Health, 0.2f, 1f );
		var pay = (int)(Random.Shared.Next( 350, 650 ) * condition);

		vehicle.Remove();
		GiveItem( "marked_bills", pay, null, ignoreWeight: true );
		GiveItem( "scrap_metal", Random.Shared.Next( 2, 6 ) );
		Notify( $"The car's gone. You got ${pay:n0} in marked bills.", "payments" );
	}

	/// <summary>Server: swaps marked bills for clean cash, for a cut.</summary>
	public void LaunderBills()
	{
		var bills = CountItem( "marked_bills" );
		if ( bills <= 0 )
		{
			Notify( "Come back when you've got something for me", "error" );
			return;
		}

		TakeItem( "marked_bills", bills );
		var clean = (int)(bills * 0.75f);
		AddCash( clean );
		Notify( $"${bills:n0} in marked bills became ${clean:n0} clean", "payments" );
	}

	// Stores ------------------------------------------------------------------------------------------------------

	Station _robbing;
	TimeUntil _robberyDone;

	/// <summary>Server: starts emptying a register. The robber has to stay next to it until it's done.</summary>
	public void StartRobbery( Station register )
	{
		if ( _robbing.IsValid() ) return;

		if ( Items.Get( EquippedId )?.Weapon is null )
		{
			Notify( "The clerk laughs at you. You'd need a weapon in your hand.", "error" );
			return;
		}

		if ( !GameManager.Current.CanRob( register.StationId ) )
		{
			Notify( "The register is empty", "error" );
			return;
		}

		if ( !EnoughPolice() ) return;

		_robbing = register;
		_robberyDone = 30;
		GameManager.Current.MarkRobbed( register.StationId, 600 );
		GameManager.Current.Dispatch( $"Armed robbery at {register.Title}", register.WorldPosition );
		Notify( "Stay by the register for 30 seconds. The alarm is going off.", "warning" );
	}

	void CancelRobbery() => _robbing = null;

	void UpdateRobbery()
	{
		if ( _robbing is null ) return;

		if ( !_robbing.IsValid() || !CanAct || !IsNear( _robbing, 220 ) )
		{
			_robbing = null;
			Notify( "You left the register", "error" );
			return;
		}

		if ( !_robberyDone ) return;

		var robbed = _robbing;
		_robbing = null;
		var haul = Random.Shared.Next( 300, 800 );

		// In a shop somebody owns, it's their money
		var register = robbed.WorldPosition;
		var shop = Station.All.OfType<ShopStation>().Where( x => Vector3.DistanceBetween( x.WorldPosition, register ) < 400 )
			.OrderBy( x => Vector3.DistanceBetween( x.WorldPosition, register ) ).FirstOrDefault();

		if ( shop.IsValid() && Businesses.At( shop ) is { } business && Businesses.Data( business ) is { IsOwned: true } books )
		{
			haul = Math.Min( haul, books.Account );
			books.Account -= haul;
			books.Write( $"Robbed of ${haul:n0}" );
		}

		if ( haul <= 0 )
		{
			Notify( "The till's empty", "error" );
			return;
		}

		GiveItem( "marked_bills", haul, null, ignoreWeight: true );
		Notify( $"You got ${haul:n0} in marked bills. Get out of here.", "payments" );
	}

	// Homes -------------------------------------------------------------------------------------------------------

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestDoor( PropertyDoor door, string action )
	{
		if ( !CanAct || !IsNear( door, 220 ) ) return;

		var mine = door.OwnerId == CharacterId;

		switch ( action )
		{
			case "open":
				if ( door.IsLocked && !door.IsOpen )
				{
					if ( mine )
					{
						door.IsLocked = false;
						door.IsOpen = true;
					}
					else if ( HasItem( "lockpick" ) )
					{
						StartAction( door, "Picking the lock", 5, 1.4f, success => FinishDoorLockpick( door, success ) );
					}
					else
					{
						Notify( "It's locked", "lock" );
					}

					return;
				}

				door.IsOpen = !door.IsOpen;
				break;

			case "buy" when string.IsNullOrEmpty( door.OwnerId ):
				if ( !Charge( door.Price ) )
				{
					Notify( $"{door.Address} costs ${door.Price:n0}", "error" );
					return;
				}

				door.SetOwner( CharacterId );
				Notify( $"{door.Address} is yours", "home" );
				break;

			case "sell" when mine && GameManager.Current.City.Stashes.TryGetValue( door.PropertyId, out var stash ) && stash.Count > 0:
				Notify( "Empty your stash first", "error" );
				return;

			case "sell" when mine:
				door.SetOwner( "" );
				AddBank( door.Price / 2 );
				Notify( $"You sold {door.Address} for ${door.Price / 2:n0}", "home" );
				break;

			case "lock" when mine:
				door.IsLocked = !door.IsLocked;
				if ( door.IsLocked ) door.IsOpen = false;
				Notify( door.IsLocked ? "Locked" : "Unlocked", door.IsLocked ? "lock" : "lock_open" );
				break;
		}
	}

	void FinishDoorLockpick( PropertyDoor door, bool success )
	{
		if ( !success )
		{
			TakeItem( "lockpick" );
			Notify( "The lockpick snapped", "error" );
			GameManager.Current.Dispatch( $"Break-in reported at {door.Address}", door.WorldPosition );
			return;
		}

		door.IsLocked = false;
		door.IsOpen = true;

		if ( Random.Shared.Next( 100 ) < 40 )
			GameManager.Current.Dispatch( $"Suspicious person at {door.Address}", door.WorldPosition );
	}
}
