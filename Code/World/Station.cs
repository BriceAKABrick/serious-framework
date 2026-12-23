namespace Serious;

/// <summary>
/// A place you can press E at: a shop counter, a cash machine, a desk. To make a new kind, inherit from this and
/// override <see cref="OnUse"/>, which runs on the server, or <see cref="OpenMenu"/>, which runs on the player's
/// machine. Every machine has its own copy of each station, so they must exist everywhere with the same StationId.
/// Put them in your own map as ordinary components, or make them from code with Town.AddStation.
/// </summary>
public abstract class Station : Component, Component.IPressable
{
	/// <summary>Unique in the map. Requests to the server name the station with this.</summary>
	[Property] public string StationId { get; set; }
	[Property] public string Title { get; set; }
	[Property] public string Icon { get; set; } = "touch_app";
	[Property] public string Hint { get; set; } = "";

	public const float Reach = 220;

	public static IEnumerable<Station> All => Game.ActiveScene?.GetAll<Station>() ?? Enumerable.Empty<Station>();

	public static Station Find( string id ) => All.FirstOrDefault( x => x.StationId == id );

	/// <summary>The station with this id, if it's the right kind and this person is standing at it. Otherwise null.</summary>
	public static T For<T>( Character who, string id ) where T : Station
	{
		return Find( id ) is T station && who.IsNear( station, Reach ) ? station : null;
	}

	/// <summary>Runs on the player's machine. Return true if it opened something and the server isn't needed.</summary>
	public virtual bool OpenMenu( Character who ) => false;

	/// <summary>Runs on the server, after checking that they're close enough and able to act.</summary>
	public virtual void OnUse( Character who ) { }

	bool IPressable.CanPress( IPressable.Event e )
	{
		var who = e.Source?.GetComponent<Character>();
		return who.IsValid() && who.CanAct && !who.IsSeated;
	}

	bool IPressable.Press( IPressable.Event e )
	{
		var who = e.Source?.GetComponent<Character>();
		if ( !who.IsValid() || !who.IsLocal ) return false;

		if ( !OpenMenu( who ) )
			who.RequestUseStation( StationId );

		return true;
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => new IPressable.Tooltip( Title, Icon, Hint );
}

public sealed partial class Character
{
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestUseStation( string id )
	{
		if ( !CanAct || IsSeated ) return;
		if ( Station.For<Station>( this, id ) is not { } station ) return;
		if ( Hooks.UsingStation.Run( new StationEvent { Who = this, Station = station } ).Cancelled ) return;

		station.OnUse( this );
	}
}

public sealed class ShopStation : Station
{
	[Property] public string ShopId { get; set; }

	public override bool OpenMenu( Character who )
	{
		who.RequestCatalog( StationId );
		Ui.OpenStation( UiScreen.Shop, this );
		return true;
	}
}

public sealed class BankStation : Station
{
	public override bool OpenMenu( Character who )
	{
		Ui.OpenStation( UiScreen.Bank, this );
		return true;
	}
}

/// <summary>Tells people where every job is, and takes applications to own a business.</summary>
public sealed class JobCenterStation : Station
{
	public override void OnUse( Character who ) => who.OpenJobCenter( this );
}

/// <summary>A workplace: sign on or apply here, clock in and out, and run the place if you're in charge.</summary>
public sealed class DutyStation : Station
{
	[Property] public string JobId { get; set; }

	public override void OnUse( Character who ) => who.OpenDesk( this, JobId, quick: true );
}

public sealed class CourierDepotStation : Station
{
	public override void OnUse( Character who ) => who.StartDelivery( this );
}

public sealed class DeliveryStation : Station
{
	public override void OnUse( Character who ) => who.FinishDelivery( this );
}

public sealed class WorkshopStation : Station
{
	/// <summary>Paid work for mechanics, and every recipe made at a "workbench".</summary>
	public override void OnUse( Character who )
	{
		who.OpenBench( this, "workbench", new MenuOption( "Rebuild an engine part", () => who.StartWorkshop( this ), "Paid work for a mechanic on duty", "build", !who.Can( Perm.Mechanic ) ) );
	}
}

public sealed class RegisterStation : Station
{
	public override void OnUse( Character who ) => who.StartRobbery( this );
}

public sealed class ChopShopStation : Station
{
	public override void OnUse( Character who ) => who.ChopVehicle( this );
}

public sealed class FenceStation : Station
{
	public override void OnUse( Character who ) => who.OpenFence( this );
}

/// <summary>Pay to be patched up when there's no paramedic about.</summary>
public sealed class ClinicStation : Station
{
	public const int Price = 100;

	public override void OnUse( Character who )
	{
		if ( who.Health >= 100 )
		{
			who.Notify( "You're perfectly healthy", "healing" );
			return;
		}

		if ( !who.Charge( Price ) )
		{
			who.Notify( $"Treatment costs ${Price}", "error" );
			return;
		}

		who.Heal( 100 );
		who.Notify( $"All patched up for ${Price}", "healing" );
	}
}

public sealed class DealershipStation : Station
{
	public override bool OpenMenu( Character who )
	{
		who.RequestCatalog( StationId );
		Ui.OpenStation( UiScreen.Dealership, this );
		return true;
	}
}

/// <summary>Take out and put away your own cars, or a job's cars if <see cref="JobId"/> is set.</summary>
public sealed class GarageStation : Station
{
	[Property] public string JobId { get; set; }

	/// <summary>Where the car appears.</summary>
	[Property] public Vector3 SpawnPosition { get; set; }
	[Property] public float SpawnYaw { get; set; }

	public override bool OpenMenu( Character who )
	{
		Ui.OpenStation( UiScreen.Garage, this );
		return true;
	}
}

public sealed class StashStation : Station
{
	[Property] public string PropertyId { get; set; }

	public override bool OpenMenu( Character who )
	{
		Ui.OpenStation( UiScreen.Stash, this );
		who.RequestStash( StationId, -1, "", false );
		return true;
	}
}
