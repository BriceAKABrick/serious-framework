namespace Serious;

/// <summary>What they look like, and changing clothes.</summary>
public sealed partial class Character
{
	public const int ClothesPrice = 60;

	/// <summary>Their <see cref="Appearance"/> as text, so everyone sees the same person.</summary>
	[Sync( SyncFlags.FromHost )] public string LookText { get; set; } = "";

	/// <summary>Someone from before there was a character creator gets a face made up from their id.</summary>
	public static Appearance LookFor( CharacterData data )
	{
		var look = Appearance.Read( data.Look );
		if ( look is not null ) return look;

		look = Appearance.Random( Seed( data.Id ) );
		look.Age = Appearance.AgeFrom( data.Age );
		return look;
	}

	static int Seed( string id )
	{
		var seed = 17;
		foreach ( var letter in id ?? "" )
			seed = unchecked( seed * 31 + letter );

		return seed & 0x7fffffff;
	}

	/// <summary>Owner: change a character's look from the character screen. Only for those who've never picked one.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestFirstLook( string id, string lookText )
	{
		if ( _account is null || Data is not null ) return;

		var data = _account.Characters.FirstOrDefault( x => x.Id == id && !x.Dead );
		if ( data is null || !string.IsNullOrEmpty( data.Look ) ) return;

		if ( Appearance.Read( lookText ) is not { } look ) return;

		look.Age = Appearance.AgeFrom( data.Age );
		data.Look = look.ToText();
		Storage.SaveAccount( _account );
		SendRoster();
	}

	/// <summary>Owner: buy the outfit they've put together. Faces and skin stay as they are.</summary>
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestClothes( string stationId, string lookText )
	{
		if ( !CanAct || Data is null || Station.For<WardrobeStation>( this, stationId ) is not { } station ) return;
		if ( Appearance.Read( lookText ) is not { } wanted ) return;

		var now = LookFor( Data );
		wanted.Skin = now.Skin;
		wanted.Age = now.Age;
		wanted.Eyes = now.Eyes;
		wanted.Wear( "face", now.ItemIn( "face" ) );

		if ( wanted.ToText() == now.ToText() ) return;

		if ( !TakeCash( ClothesPrice ) )
		{
			Notify( $"New clothes are ${ClothesPrice:n0} in cash", "error" );
			return;
		}

		Data.Look = wanted.ToText();
		LookText = Data.Look;
		MarkDirty();
		Notify( "Looking good", "checkroom" );
	}
}

/// <summary>A clothes rail and a mirror. Anyone can change their hair and clothes here, for a little cash.</summary>
public sealed class WardrobeStation : Station
{
	public override bool OpenMenu( Character who )
	{
		Ui.OpenStation( UiScreen.Wardrobe, this );
		return true;
	}
}
