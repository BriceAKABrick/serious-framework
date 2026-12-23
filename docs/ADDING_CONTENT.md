# Adding content

Make a class that inherits from `SeriousContent`, anywhere in `Code/`. The game finds it by itself. The files in
`Code/Content/` are the default content and work the same way, so copy from them.

s&box doesn't load code from Workshop addons at the moment, so your code has to live in your copy of this project.

## An item

```csharp
Items.Add( new ItemInfo
{
	Id = "energy_drink",       // saved, so never change it
	Name = "Energy drink",
	Description = "Tastes like batteries.",
	Icon = "bolt",             // from fonts.google.com/icons
	Weight = 0.35f,
	MaxStack = 6,
	OnUse = ( who, stack ) =>
	{
		who.Heal( 15 );
		who.Act( "downs an energy drink." );
		return true;           // true uses one up
	}
} );
```

`OnUse` always runs on the server, so it's safe to give money and items in it.

**Without code:** right click in the asset browser and choose New, Serious Item. For something the asset can't do,
write a class that inherits from `ItemBehavior` and put its name in the Behavior box. The first time you open the
project, restart the editor once so it learns the new file type.

## A job

```csharp
Jobs.Add( new JobInfo
{
	Id = "journalist",
	Name = "Journalist",
	Description = "Find the story.",
	Icon = "newspaper",
	Color = Color.Cyan,
	Salary = 150,
	Permissions = new() { "press_pass" },
	DutyItems = new() { ["water"] = 1 }
} );
```

Check a permission with `who.Can( "press_pass" )`. It's only true while they're on duty. The built-in ones are in
`Perm`. The job shows up at City Hall by itself, and needs a `DutyStation` somewhere to clock in at.

## A shop

```csharp
Shops.Add( new ShopInfo
{
	Id = "pawn_shop",
	Name = "Pawn Shop",
	Stock = new() { ["crowbar"] = 60 }
} );
```

Then put a `ShopStation` in the map with the same `ShopId`.

## A vehicle

```csharp
VehicleModels.Add( new VehicleModel
{
	Id = "taxi",
	Name = "City Cab",
	Price = 6000,
	Color = new Color( 0.9f, 0.7f, 0.1f ),
	TopSpeed = 85,             // mph
	Acceleration = 15
} );
```

## A chat command

```csharp
ChatCommands.Add( "coin", "Flip a coin", ( who, text ) =>
	who.Act( Random.Shared.Next( 2 ) == 0 ? "flips heads." : "flips tails." ) );
```

## A place to press E

```csharp
public sealed class FountainStation : Station
{
	// Runs on the server, after it has checked they're close enough
	public override void OnUse( Character who )
	{
		if ( who.TakeCash( 1 ) )
			who.Act( "tosses a coin into the fountain." );
	}
}
```

Put it on an object with a collider in the scene, and give it a `StationId` nothing else uses.

## Changing the city

Open `Assets/scenes/city.scene`. Everything in it is ordinary: buildings are meshes you can edit with the mapping tools,
furniture is props, and the parts the game uses are components you can move, copy and delete.

| Component | What it's for |
|---|---|
| `Map Marker` | Where people spawn, wake up in hospital, get jailed and let out, and where parked cars appear |
| `Home For Sale` | A front door that can be bought. Give it an unused `PropertyId`, and put a `StashStation` with the same one inside |
| Any `Station` | A counter, cash machine, locker or mailbox |
| `Clerk` | Somebody standing behind a counter. Only for looks |
| `Greenery` | A tree or a pot plant, any height |

The city was laid out by the Python scripts in `tools/city`. You don't need them. If you do run `city.py`, it writes the
whole scene again, so anything you changed by hand is lost.

## Using your own map

1. Make a new scene, and copy the `Game`, `Camera`, `Sun` and `Sky` objects into it from `city.scene`.
2. Add your map.
3. Place `Map Marker` components: at least one each of `Spawn`, `Lobby`, `Hospital`, `PoliceStation`, `JailExit` and `Cell`.
4. Place stations and homes, then set your scene as the startup scene in the project settings.

## Things a Character can do

| | |
|---|---|
| Items | `GiveItem`, `TakeItem`, `HasItem`, `CountItem`, `CanCarry` |
| Money | `AddCash`, `TakeCash`, `AddBank`, `Charge` |
| Health | `Heal`, `Hurt`, `Revive`, `Stun` |
| Screen | `Notify`, `SetObjective`, `StartAction` for the timing game |
| Talking | `Say`, `Act`, `Describe`, `NameFor`, `Learn` |
| Checks | `Can`, `IsAdmin`, `IsNear`, `CanAct`, `OnDuty`, `Job` |

If you change `who.Data` yourself, call `who.MarkDirty()` afterwards so their screen updates.

## Keeping it safe

Everything a player's machine asks for goes through a method marked
`[Rpc.Host( NetFlags.OwnerOnly | NetFlags.Reliable )]`. Owner only means nobody can send it for someone else. Inside,
check these before doing anything:

1. `CanAct`, so nobody does it while unconscious or in handcuffs.
2. `IsNear`, or `Station.For` for stations.
3. Whether they can afford it, own it, or have permission.

Never take a price, a reward or an amount of damage from the client.
