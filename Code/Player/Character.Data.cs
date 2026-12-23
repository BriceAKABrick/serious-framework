namespace Serious;

/// <summary>Values that add-ons keep on a character, and statuses like hunger.</summary>
public sealed partial class Character
{
	/// <summary>
	/// Values that everyone can see, on every machine. They aren't saved: set them again in Hooks.CharacterLoaded.
	/// Change them with <see cref="SetPublic"/>.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public NetDictionary<string, string> Public { get; set; } = new();

	/// <summary>
	/// Server: saves a value with this character. Only the server knows it, unless <paramref name="show"/> is true, and
	/// then the player's own machine can read it too. Start the key with your add-on's name, like "fishing.level".
	/// </summary>
	public void SetData<T>( string key, T value, bool show = false )
	{
		if ( Data is null ) return;

		var changed = show || Data.Shown.Has( key );
		(show ? Data.Custom : Data.Shown).Remove( key );
		(show ? Data.Shown : Data.Custom).Set( key, value );

		if ( changed )
			MarkDirty();
	}

	/// <summary>A value saved with <see cref="SetData"/>. The player's own machine only finds the ones it's shown.</summary>
	public T GetData<T>( string key, T otherwise = default )
	{
		if ( Data is null ) return Private.Shown.Get( key, otherwise );
		return Data.Custom.Has( key ) ? Data.Custom.Get( key, otherwise ) : Data.Shown.Get( key, otherwise );
	}

	public void RemoveData( string key )
	{
		if ( Data is null ) return;

		Data.Custom.Remove( key );
		Data.Shown.Remove( key );
		MarkDirty();
	}

	/// <summary>Server: a value everyone can see, such as a gang name. Null takes it away.</summary>
	public void SetPublic( string key, string value )
	{
		if ( !Networking.IsHost ) return;

		if ( value is null )
			Public.Remove( key );
		else
			Public[key] = value;
	}

	public string GetPublic( string key, string otherwise = "" ) => Public.TryGetValue( key, out var value ) ? value : otherwise;

	// Statuses ----------------------------------------------------------------------------------------------------

	TimeSince _sinceSecond;

	/// <summary>From 0 to 100. Works on the server and on the player's own machine.</summary>
	public float GetStatus( string id )
	{
		var values = Data?.Statuses ?? Private.Statuses;
		return values.TryGetValue( id, out var value ) ? value : Statuses.Get( id )?.Start ?? 0;
	}

	/// <summary>Server: moves a status up, or down with a negative amount.</summary>
	public void AddStatus( string id, float amount ) => SetStatus( id, GetStatus( id ) + amount );

	public void SetStatus( string id, float value )
	{
		if ( Data is null || Statuses.Get( id ) is null ) return;

		var before = GetStatus( id );
		Data.Statuses[id] = Math.Clamp( value, 0, 100 );

		// The bar is only so wide, so tiny changes can wait
		if ( (int)before != (int)Data.Statuses[id] )
			MarkDirty();
	}

	void UpdateEverySecond()
	{
		if ( _sinceSecond < 1 || IsDummy ) return;
		_sinceSecond = 0;

		// Fell out of the world
		var spawn = Town.RandomSpawn();
		if ( !IsSeated && WorldPosition.z < spawn.z - 900 )
			TeleportTo( spawn );

		// Nobody gets hungry while they can't do anything about it
		if ( !IsDowned && Data.JailSeconds <= 0 )
		{
			foreach ( var status in Statuses.All )
			{
				if ( !status.IsEnabled ) continue;

				if ( status.PerMinute != 0 )
					AddStatus( status.Id, status.PerMinute / 60f );

				status.OnSecond?.Invoke( this, GetStatus( status.Id ) );
				if ( Data is null ) return;
			}
		}

		Hooks.EverySecond.Run( this );
	}
}
