namespace Serious;

/// <summary>A bench where people make things. It lists every <see cref="Recipe"/> with the same Bench.</summary>
public sealed class CraftingStation : Station
{
	[Property] public string Bench { get; set; } = "workbench";

	public override void OnUse( Character who ) => who.OpenBench( this, Bench );
}

/// <summary>
/// Somewhere to get raw materials: a tree, a rock, a pile of scrap. Each person has to wait a while before they can use
/// the same one again.
/// </summary>
public sealed class GatherStation : Station
{
	[Property] public string ItemId { get; set; } = "";
	[Property] public int Count { get; set; } = 1;
	[Property] public float Seconds { get; set; } = 6;
	[Property] public float CooldownSeconds { get; set; } = 20;

	/// <summary>An item they need to be carrying, like a pickaxe. Optional.</summary>
	[Property] public string ToolId { get; set; } = "";

	/// <summary>A job permission they need. Optional.</summary>
	[Property] public string Permission { get; set; } = "";

	/// <summary>Shown over the progress bar.</summary>
	[Property] public string Doing { get; set; } = "Gathering";

	readonly Dictionary<string, TimeUntil> _ready = new();

	public override void OnUse( Character who )
	{
		if ( !string.IsNullOrEmpty( Permission ) && !who.Can( Permission ) )
		{
			who.Notify( "That isn't part of your job", "error" );
			return;
		}

		if ( !string.IsNullOrEmpty( ToolId ) && !who.HasItem( ToolId ) )
		{
			who.Notify( $"You need this first: {Items.Get( ToolId )?.Name ?? ToolId}", "error" );
			return;
		}

		if ( _ready.TryGetValue( who.CharacterId, out var ready ) && !ready )
		{
			who.Notify( "There's nothing left here for now. Come back in a bit.", "schedule" );
			return;
		}

		if ( !who.CanCarry( ItemId, Count ) )
		{
			who.Notify( "You can't carry any more", "error" );
			return;
		}

		who.Progress( Doing, Seconds, () =>
		{
			if ( !who.GiveItem( ItemId, Count ) )
			{
				who.Notify( "You can't carry any more", "error" );
				return;
			}

			_ready[who.CharacterId] = CooldownSeconds;
			who.Notify( $"{Count}x {Items.Get( ItemId )?.Name}", "add_circle" );
		}, near: this );
	}
}
