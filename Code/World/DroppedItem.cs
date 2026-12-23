namespace Serious;

/// <summary>Something lying on the ground.</summary>
public sealed class DroppedItem : Component, Component.IPressable
{
	[Property, Sync( SyncFlags.FromHost )] public string ItemId { get; set; } = "";
	[Property, Sync( SyncFlags.FromHost )] public int Count { get; set; } = 1;

	/// <summary>Only the server knows this.</summary>
	public string Meta { get; set; }

	TimeUntil _expires = 900;

	/// <summary>Server: drops something in the world. It disappears after 15 minutes.</summary>
	public static void Spawn( string id, int count, string meta, Vector3 position )
	{
		var item = Items.Get( id );
		if ( item is null ) return;

		var go = new GameObject( true, $"Dropped {item.Name}" );
		go.WorldPosition = position;

		var renderer = go.AddComponent<ModelRenderer>();
		var collider = go.AddComponent<BoxCollider>();

		if ( string.IsNullOrEmpty( item.Model ) )
		{
			renderer.Model = Model.Load( "models/dev/box.vmdl" );
			renderer.Tint = new Color( 0.62f, 0.47f, 0.3f );
			go.WorldScale = 0.2f;
			collider.Scale = 50;
		}
		else
		{
			renderer.Model = Model.Load( item.Model );
			var bounds = renderer.Model.Bounds;
			collider.Center = bounds.Center;
			collider.Scale = Vector3.Max( bounds.Size, new Vector3( 6 ) );
		}

		go.AddComponent<Rigidbody>();

		var dropped = go.AddComponent<DroppedItem>();
		dropped.ItemId = id;
		dropped.Count = count;
		dropped.Meta = meta;

		go.NetworkSpawn( new NetworkSpawnOptions
		{
			OrphanedMode = NetworkOrphaned.Host,
			OwnerTransfer = OwnerTransfer.Fixed
		} );
	}

	protected override void OnUpdate()
	{
		if ( Networking.IsHost && _expires )
			GameObject.Destroy();
	}

	bool IPressable.CanPress( IPressable.Event e )
	{
		var who = e.Source?.GetComponent<Character>();
		return who.IsValid() && who.CanAct && !who.IsSeated;
	}

	bool IPressable.Press( IPressable.Event e )
	{
		Character.Local?.RequestPickup( this );
		return true;
	}

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		return new IPressable.Tooltip( Items.Get( ItemId )?.Name ?? "Something", "back_hand", Count > 1 ? $"{Count} of them" : "Pick up" );
	}
}

public sealed partial class Character
{
	[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]
	public void RequestPickup( DroppedItem item )
	{
		if ( !CanAct || !IsNear( item, 180 ) || item.Count <= 0 ) return;

		if ( !GiveItem( item.ItemId, item.Count, item.Meta ) )
		{
			Notify( "You can't carry that", "error" );
			return;
		}

		// Zero it first, so two people grabbing it in the same moment can't both get it
		item.Count = 0;
		item.GameObject.Destroy();
	}
}
