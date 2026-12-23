namespace Serious;

/// <summary>
/// The bank vault. Bring a drill from the black market and people to watch the door: it's loud, it takes minutes, and
/// every officer in the city knows from the first second.
/// </summary>
public sealed class VaultStation : Station
{
	[Property] public float CooldownMinutes { get; set; } = 60;

	/// <summary>How many times it has to be drilled, and how long each one takes.</summary>
	[Property] public int Stages { get; set; } = 3;
	[Property] public float StageSeconds { get; set; } = 35;
	[Property] public int Trays { get; set; } = 14;

	int _drilled;
	int _trays;
	bool _isOpen;
	TimeUntil _closes;
	TimeUntil _ready = 0;

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost || !_isOpen || !_closes ) return;

		_isOpen = false;
		_drilled = 0;
		_ready = CooldownMinutes * 60;
	}

	public override void OnUse( Character who )
	{
		if ( _isOpen )
		{
			Grab( who );
			return;
		}

		if ( !_ready )
		{
			who.Notify( "It's been emptied, and there's a new lock on it", "lock" );
			return;
		}

		if ( !who.HasItem( "vault_drill" ) )
		{
			who.Notify( "A foot of steel. You'd need a very special drill.", "lock" );
			return;
		}

		if ( GameManager.Current.PoliceOnDuty() < Config.HeistPolice )
		{
			who.Notify( "There aren't enough police around for this right now", "local_police" );
			return;
		}

		if ( who.IsBusy ) return;

		GameManager.Current.Dispatch( _drilled == 0 ? $"BANK ALARM: somebody is at the vault. {Title}" : "The bank vault is still being drilled", WorldPosition );
		who.Progress( $"Drilling the vault, {Math.Min( _drilled + 1, Stages )} of {Stages}", StageSeconds, () =>
		{
			if ( _isOpen || !who.HasItem( "vault_drill" ) ) return;

			_drilled++;
			if ( _drilled < Stages )
			{
				who.Notify( "It's getting there. Keep going.", "construction" );
				return;
			}

			who.StartAction( this, "Cracking the last bolt", 4, 1.2f, success =>
			{
				if ( _isOpen ) return;

				if ( !success )
				{
					_drilled = Stages - 1;
					who.Notify( "The bit slipped. That stage again.", "error" );
					return;
				}

				who.TakeItem( "vault_drill" );
				_isOpen = true;
				_trays = Trays;
				_closes = 150;
				who.Act( "gets the vault open." );
				who.Notify( "It's open. You have two and a half minutes.", "lock_open" );
			} );
		}, near: this );
	}

	void Grab( Character who )
	{
		if ( _trays <= 0 )
		{
			who.Notify( "It's empty. Go.", "directions_run" );
			return;
		}

		who.Progress( "Grabbing cash", 4, () =>
		{
			if ( !_isOpen || _trays <= 0 ) return;

			_trays--;
			var haul = Random.Shared.Next( 1400, 2300 );
			who.GiveItem( "marked_bills", haul, null, ignoreWeight: true );
			who.Notify( $"${haul:n0} in marked bills. {_trays} trays left.", "payments" );
		}, near: this );
	}
}
