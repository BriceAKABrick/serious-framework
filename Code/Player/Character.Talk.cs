namespace Serious;

/// <summary>Chat, names, the phone and admin commands.</summary>
public sealed partial class Character
{
	const float SayRange = 500;
	const float WhisperRange = 120;
	const float YellRange = 1400;

	// Names -------------------------------------------------------------------------------------------------------

	/// <summary>
	/// What this character knows someone as. Works on the server, and on the owner's machine.
	/// </summary>
	public string NameFor( Character other )
	{
		if ( !other.IsValid() ) return "Someone";

		if ( other == this )
			return Data?.FullName() ?? Private.Name;

		var known = Data?.Known ?? Private.Known;
		return known.FirstOrDefault( x => x.Id == other.CharacterId )?.Name ?? $"Stranger ({other.PublicId})";
	}

	/// <summary>Server: remember someone's name from now on.</summary>
	public void Learn( string id, string name )
	{
		if ( Data is null || Data.Known.Any( x => x.Id == id ) ) return;
		Data.Known.Add( new KnownPerson { Id = id, Name = name } );
		MarkDirty();
	}

	/// <summary>Server: saves a number in their phone.</summary>
	public void AddContact( string name, string number )
	{
		if ( Data is null || Data.Contacts.Any( x => x.Number == number ) ) return;
		Data.Contacts.Add( new PhoneContact { Name = name, Number = number } );
		MarkDirty();
	}

	// Chat --------------------------------------------------------------------------------------------------------

	TimeSince _sinceChat = 10;

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestChat( string text )
	{
		text = Trim( text, 250 );
		if ( text.Length == 0 || _sinceChat < 0.3f ) return;
		_sinceChat = 0;

		if ( text[0] != '/' )
		{
			if ( !HasCharacter ) return;

			var chat = Hooks.Chat.Run( new ChatEvent { Who = this, Text = text } );
			if ( !chat.Cancelled && !string.IsNullOrWhiteSpace( chat.Text ) )
				Say( "say", chat.Text, SayRange );

			return;
		}

		var space = text.IndexOf( ' ' );
		var command = (space < 0 ? text[1..] : text[1..space]).ToLowerInvariant();
		var rest = space < 0 ? "" : text[(space + 1)..].Trim();

		if ( ChatCommands.Run( this, command, rest ) ) return;

		SendChat( "system", "", $"There's no command called /{command}. Type /help." );
	}

	/// <summary>Server: everyone within range hears it, each under the name they know the speaker by.</summary>
	public void Say( string channel, string text, float range )
	{
		if ( !HasCharacter ) return;

		if ( IsDowned && channel is "say" or "yell" )
			channel = "whisper";

		if ( IsDowned )
			range = MathF.Min( range, WhisperRange );

		foreach ( var other in All )
		{
			if ( !other.HasCharacter || other.IsDummy ) continue;
			if ( Vector3.DistanceBetween( WorldPosition, other.WorldPosition ) > range ) continue;

			other.SendChat( channel, other.NameFor( this ), text );
		}
	}

	public void Whisper( string text ) => Say( "whisper", text, WhisperRange );
	public void Yell( string text ) => Say( "yell", text, YellRange );
	public void Act( string text ) => Say( "me", text, SayRange );
	public void Describe( string text ) => Say( "do", text, SayRange );
	public void SayOutOfCharacter( string text ) => Say( "looc", text, SayRange );

	/// <summary>Server: puts a line in this player's chat box.</summary>
	public void SendChat( string channel, string name, string text )
	{
		if ( IsDummy ) return;
		ReceiveChat( channel, name, text );
	}

	[Rpc.Owner( NetFlags.HostOnly | NetFlags.Reliable )]
	void ReceiveChat( string channel, string name, string text ) => Ui.AddChat( channel, name, text );

	// Phone -------------------------------------------------------------------------------------------------------

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestText( string number, string text )
	{
		text = Trim( text, 250 );
		if ( !CanAct || text.Length == 0 || _sinceChat < 0.3f ) return;
		_sinceChat = 0;

		var other = FindByPhone( number );
		if ( other is null )
		{
			Notify( "That number can't be reached right now", "phone_disabled" );
			return;
		}

		AddMessage( number, text, mine: true );
		other.AddMessage( Data.Phone, text, mine: false );
		other.Notify( $"Text from {other.ContactName( Data.Phone )}", "sms" );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestTransfer( string number, int amount )
	{
		if ( !CanAct || amount <= 0 ) return;

		var other = FindByPhone( number );
		if ( other is null || other == this )
		{
			Notify( "That account can't be reached right now", "error" );
			return;
		}

		if ( Data.Bank < amount )
		{
			Notify( "You don't have that much in the bank", "error" );
			return;
		}

		Data.Bank -= amount;
		MarkDirty();
		other.AddBank( amount );
		Notify( $"Sent ${amount:n0} to {ContactName( number )}", "payments" );
		other.Notify( $"{other.ContactName( Data.Phone )} sent you ${amount:n0}", "payments" );
	}

	TimeSince _sinceEmergency = 100;

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestEmergency( string text, bool medical )
	{
		text = Trim( text, 150 );
		if ( !HasCharacter || IsCuffed || text.Length < 3 ) return;

		if ( _sinceEmergency < 15 )
		{
			Notify( "The line is busy. Try again in a moment.", "call" );
			return;
		}

		_sinceEmergency = 0;
		GameManager.Current.Dispatch( $"911: {text}", WorldPosition, medical );
		Notify( "Help has been told where you are", "call" );
	}

	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestAddContact( string name, string number )
	{
		name = Trim( name, 30 );
		number = Trim( number, 12 );
		if ( Data is null || name.Length == 0 || number.Length < 3 || Data.Contacts.Count >= 60 ) return;

		Data.Contacts.RemoveAll( x => x.Number == number );
		AddContact( name, number );
	}

	/// <summary>Server: a text on their phone from somebody who isn't a player.</summary>
	public void ReceiveText( string from, string text )
	{
		AddMessage( from, text, mine: false );
		Notify( $"{from}: {text}", "sms" );
	}

	void AddMessage( string number, string text, bool mine )
	{
		if ( Data is null ) return;

		Data.Messages.Add( new PhoneMessage { Number = number, Text = text, Mine = mine } );
		if ( Data.Messages.Count > 80 )
			Data.Messages.RemoveAt( 0 );

		MarkDirty();
	}

	/// <summary>The saved name for a number, or the number itself.</summary>
	public string ContactName( string number )
	{
		var contacts = Data?.Contacts ?? Private.Contacts;
		return contacts.FirstOrDefault( x => x.Number == number )?.Name ?? number;
	}

	static Character FindByPhone( string number )
	{
		return All.FirstOrDefault( x => !x.IsDummy && x.Data is not null && x.Data.Phone == number );
	}
}
