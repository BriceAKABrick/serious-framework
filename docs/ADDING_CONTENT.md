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

Give it `Ranks` to let people move up. Each rank can do everything the ones below it can, and the default police job is a
good one to copy. Someone with `Perm.Manage` can hire, promote and fire by pressing E on people.

Check a permission with `who.Can( "press_pass" )`. It's only true while they're on duty. The built-in ones are in
`Perm`. The job shows up at City Hall by itself, and needs a `DutyStation` somewhere to
sign on at.

Set `Whitelisted = true` and people have to apply at that station. Someone with `Perm.Manage` in the job reads it and
decides, or an admin with `/applications`. `Questions` changes what it asks. `Content/Sanitation.cs` is a complete public
job in one file.

## A shop

```csharp
Shops.Add( new ShopInfo
{
	Id = "pawn_shop",
	Name = "Pawn Shop",
	Stock = new() { ["crowbar"] = 60 },
	Buys = new() { ["scrap_metal"] = 10 }      // what players can sell here
} );
```

Then put a `ShopStation` in the map with the same `ShopId`. **Without code:** New, Serious Shop.

## A business to own

```csharp
Businesses.Add( new BusinessInfo
{
	Id = "pawn_shop",
	Name = "Second Chance Pawn",
	JobId = "pawnbroker",              // a whitelisted job. Its last rank is the owner's
	ShopId = "pawn_shop",
	Price = 40000,
	Basics = new() { "crowbar" },      // what an NPC sells when no staff are in
	NpcMarkup = 1.5f
} );
```

That's all it takes. The shop's counter becomes its desk, where people apply, clock in, order stock and read the books.
With staff on duty nearby it sells everything from its own stock, at the owner's prices.

## A vehicle

```csharp
VehicleModels.Add( new VehicleModel
{
	Id = "taxi",
	Name = "City Cab",
	Price = 6000,
	Color = new Color( 0.9f, 0.7f, 0.1f ),
	TopSpeed = 85,             // mph
	Acceleration = 15,
	Body = "sedan",            // a body from Assets/vehicles
	Wheels = "wheel_five"
} );
```

The bodies are `compact`, `sedan`, `sport`, `van`, `police_car`, `cab`, `ambulance` and `garbage_truck`. To use a model of
your own, set `ModelPath` to a `.vmdl` with its middle on the ground and its nose along X, `WheelPath` if you have wheels
for it, and `Size` to its length, width and height. `SeatAt` moves the driver.

New bodies can also be made without a modelling program: describe one in `tools/cars/models.py` and run
`tools/cars/cars.py`.

## Clothes, hair and faces

```csharp
Wardrobe.Add( new WardrobeItem
{
	Id = "models/my_clothes/work_vest.clothing",
	Slot = "jacket",           // face, hair, beard, top, bottoms, jacket, shoes, hat, glasses, neck, wrist or gloves
	Name = "Work vest"
} );
```

It shows up in the character creator and at every `WardrobeStation`. `Wardrobe.AddSlot` adds a row of its own. The list is
in `Content/DefaultWardrobe.cs`.

## Something to make

```csharp
Recipes.Add( new Recipe
{
	Id = "coffee",
	Bench = "kitchen",
	Needs = new() { ["water"] = 1, ["coffee_beans"] = 1 },
	Makes = new() { ["coffee"] = 2 },
	Seconds = 5
} );
```

Put a `CraftingStation` in the map with the Bench `kitchen`, and it lists every recipe for that bench. For the raw
materials, a `GatherStation` gives an item after a progress bar, needs no code, and can ask for a tool.

## A button when you press E on someone

```csharp
PersonActions.Add( new PersonAction
{
	Id = "high_five",
	Label = "High five",
	Icon = "back_hand",
	Show = ( who, them ) => !them.IsCuffed,                // runs on both sides, so don't use Data here
	Run = ( who, them ) => who.Act( "gives a high five." ) // server
} );
```

## A menu, a question or a progress bar

You don't need to make any interface. All of these are called on the server, and the code in them runs there too.

```csharp
who.ShowMenu( "Taxi stand", new[]
{
	new MenuOption( "City Hall", () => Ride( who, "city_hall" ), "$15", "local_taxi" ),
	new MenuOption( "Hospital", () => Ride( who, "hospital" ), "$20", "local_taxi" )
}, near: station );

who.AskNumber( "How much do you want to bet?", "Dollars", amount => Bet( who, amount ) );
who.AskText( "Name your gang", "Name", name => who.SetPublic( "gang.name", name ) );
who.Confirm( "Sell the boat?", "You can't undo this.", () => SellBoat( who ) );
who.Progress( "Filling the tank", 8, () => Fill( car ), near: car );
who.StartAction( safe, "Cracking the safe", 5, 1.3f, success => { if ( success ) Loot( who ); } );
```

A menu can stay open while the world changes, so check again inside it that they can still afford it.

## Reacting to what happens

Hooks work like `hook.Add` in Garry's Mod. Add them in `Register`:

```csharp
Hooks.CharacterLoaded.Add( who => who.Notify( "Read the rules at our Discord" ) );

Hooks.Damage.Add( hit =>
{
	if ( hit.Victim.GetData( "armor.on", false ) ) hit.Amount *= 0.5f;
} );

Hooks.Trading.Add( trade =>
{
	if ( trade.Selling || trade.Who.JobId != "police" ) return;
	trade.Price /= 2;
} );
```

| Hook | When | Can be stopped with `Cancel()` |
|---|---|---|
| `ServerStarted`, `EveryMinute` | | |
| `Dispatch` | Before a call goes out to the police | Yes |
| `CharacterCreated`, `CharacterLoaded`, `CharacterLeaving` | | |
| `EverySecond` | For each person playing | |
| `JobChanged`, `DutyChanged` | | |
| `Damage` | Before it hurts. Change `Amount` | Yes |
| `Downed`, `Revived`, `Jailed` | | |
| `UsingItem`, `UsingStation` | Before | Yes |
| `Trading` | Before buying or selling. Change `Price` | Yes |
| `Payday` | Before. Change `Amount` | Yes |
| `Chat` | Before talking. Change `Text` | Yes |

The shop menu shows the normal price, so tell people about a discount yourself. For hooks of your own, make a
`public static readonly Hook<YourType>` and call `Run` on it.

## Saving things

```csharp
who.SetData( "fishing.level", 3 );                    // saved, only the server knows
who.SetData( "fishing.level", 3, show: true );        // the player's own screen can read it too
var level = who.GetData( "fishing.level", 1 );        // 1 if it was never set

who.SetPublic( "gang.name", "Northside" );            // everyone can read it, not saved
GameManager.Current.City.Custom.Set( "lottery.pot", 5000 );   // belongs to the city
```

Numbers, text, lists and your own classes all work. Start every key with your add-on's name.

## A bar like hunger

```csharp
Statuses.Add( new StatusInfo
{
	Id = "stress",
	Name = "Stress",
	Icon = "psychology",
	Color = Color.Red,
	Start = 0,
	PerMinute = -2,
	ShowAbove = 5,             // hidden while they're calm
	OnSecond = ( who, value ) => { if ( value >= 100 ) who.Notify( "You need a break" ); }
} );
```

Change it with `who.AddStatus( "stress", 10 )`. Hunger and thirst are in `Content/DefaultNeeds.cs`.

## Something hidden

```csharp
HiddenPlaces.Add( new HiddenPlaceInfo
{
	Id = "still",
	Name = "Moonshine still",
	Rumour = "somebody making moonshine",
	Supply = 30,               // runs out, and comes back when it restocks
	PerPerson = 10,            // the most one person gets before then
	Stock = place => { },      // runs at each restock, to fill in place.Notes
	Build = place =>
	{
		HiddenPlaces.Prop( place, "models/sbox/warehouse/oil_drums/oil_drum_a.vmdl", Vector3.Zero );
		HiddenPlaces.Place<MyStillStation>( place, "still", "Still", "liquor", "Fill a jar", Vector3.Zero, new Vector3( 28, 28, 38 ) );
	}
} );
```

Inherit the station from `HiddenStation`, and police can shut it down without any more work. The man in the coat sells
tips about it, and burner phones hear when it restocks. `Content/Underworld.cs` has fields, a lab and buyers to copy.

To give it a permanent home, put a `Hidden Place` component in the map with the same `PlaceId`, stand it where somebody can
stand, and put its stations inside it. That's how Harlow's grow room, warehouse and meth lab are made. `LabStation` has a
`Bench` for what gets made there: `lab_weed`, `lab_cocaine`, `lab_meth`, or `lab` for everything.

`Build` is for places without one. On a map with no permanent places, or with `serious.moving_places` on, they're put
together wherever there's a `Hidden Spot`. With fewer than five of those, the starter city uses its own list, and any other
map gets searched for open ground.

To sell something on the black market, add it in `Register`: `BlackMarket.Goods["my_item"] = 5000`. Give your class an
`Order` above 1.

## A skill

```csharp
Skills.Add( new SkillInfo { Id = "fishing", Name = "Fishing", Description = "Bigger fish." } );
```

`who.AddExperience( "fishing", 5 )` raises it, and `who.GetSkill( "fishing" )` is the level, from 0 to 20.

## Finding mistakes

The server looks for mistakes when it starts and prints them in the console: a shop selling an item that doesn't exist,
two stations with the same id, a map without a jail cell. Type `serious_check` to run it again.

Content reloads when you save a code file while the game is running. The exception is a map component or a menu that's
already open.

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

Open `Assets/scenes/harlow.scene`. `city.scene` is the older, flat version of the same city. Everything in it is ordinary: buildings are meshes you can edit with the mapping tools,
furniture is props, and the parts the game uses are components you can move, copy and delete.

| Component | What it's for |
|---|---|
| `Map Marker` | Where people spawn, wake up in hospital, get jailed and let out, and where parked cars appear |
| `Home For Sale` | A front door that can be bought. Give it an unused `PropertyId`, and put a `StashStation` with the same one inside |
| Any `Station` | A counter, cash machine, locker or mailbox |
| `CraftingStation`, `GatherStation` | A bench to make things at, and somewhere to get raw materials |
| `Hidden Place` | A permanent grow room, lab, dealer or black market, with its stations inside it |
| `Hidden Spot` | Somewhere hidden places can turn up when `serious.moving_places` is on |
| `WardrobeStation` | Somewhere to change hair and clothes |
| `Scenery Car` | A car that's only for looks, in one piece or wrecked |
| `SiteTaskStation`, `TrashBinStation`, `TrashDumpStation`, `VaultStation` | For construction, trash collection and the bank job |
| `Clerk` | Somebody standing behind a counter. Only for looks |
| `Greenery` | A tree or a pot plant, any height |

The city was laid out by the Python scripts in `tools/city`, and `terrain.py` there decides how high the ground is. You don't need them. If you do run `city.py`, it writes the
whole scene again, so anything you changed by hand is lost.

## Using your own map

1. Make a new scene, and copy the `Game`, `Camera`, `Sun` and `Sky` objects into it from `harlow.scene`.
2. Add your map.
3. Place `Map Marker` components: at least one each of `Spawn`, `Lobby`, `Hospital`, `PoliceStation`, `JailExit` and `Cell`.
4. Place stations and homes, then set your scene as the startup scene in the project settings.

## Things a Character can do

| | |
|---|---|
| Items | `GiveItem`, `TakeItem`, `HasItem`, `CountItem`, `CanCarry` |
| Money | `AddCash`, `TakeCash`, `AddBank`, `Charge` |
| Health | `Heal`, `Hurt`, `Revive`, `Stun`, `AddStatus`, `GetStatus` |
| Business | `SendBill`, `Businesses.Data`, `Businesses.SetOwner`, `Businesses.Staff` |
| Work | `OpenDesk`, `AskAll`, `SetJob`, `SetRank`, `Hire`, `Fire`, `Craft`, `OpenBench` |
| Saving | `SetData`, `GetData`, `SetPublic`, `GetPublic` |
| Screen | `Notify`, `SetObjective`, `Progress`, `ShowMenu`, `AskText`, `AskNumber`, `Confirm`, `StartAction` for the timing game |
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
