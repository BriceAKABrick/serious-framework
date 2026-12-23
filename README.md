# Serious Framework

A serious roleplay gamemode for [s&box](https://sbox.game), built so other people can make their own servers from it.
The stakes come from Garry's Mod serious RP, and the hands-on play comes from FiveM.

**Status: early.** It compiles and runs in the December 2026 version of s&box. Most of it hasn't been played through
yet, so expect rough edges.

## Run it

1. Get s&box on Steam, and open its editor.
2. Download this repository, then add `serious_framework.sbproj` in the editor's project list.
3. Wait for it to compile, open `Assets/scenes/harlow.scene`, and press Play.
4. Make a character. Press F1 in the game for the controls.

To try multiplayer, join your own game with a second copy from the network menu at the top of the editor.

## What's in it

| | |
|---|---|
| Characters | Three each, with a background, permanent death, and names people only learn when you introduce yourself |
| Character creator | Faces, skin, eyes, age, hair, facial hair, clothes and extras on a person you can turn round. Change outfits later at the clothes rail in the 24/7 |
| Items | Weight, stacks, dropping, giving, shops, and a stash at home |
| Public jobs | Courier, cab driver, construction worker and trash collector. Walk in and sign on |
| Metal detecting | Follow the signal, dig, and sell what you find |
| Skills | Six things people get better at by doing them. `/skills` |
| The drug trade | A grow room under the diner, a cocaine warehouse, a meth lab and three buyers. They run out, restock, and limit what one person gets |
| Black market | Hidden, different stock each time, and marked bills only |
| Bank vault | Three rounds of drilling with the whole police force on the way |
| Whitelisted jobs | Police, paramedic, gun shop, mechanic, dealership and hardware store. Apply at the counter, and the boss reads it, calls you in and hires you |
| Businesses | Apply to the city to own one. Prices, stock that couriers bring, wages, commission, bills, and books the police can go over |
| Ranks | Pay and permissions for each step, uniforms, borrowed gear, and bosses who promote and fire |
| Making things | Benches, recipes and raw materials, and shops that buy as well as sell |
| Needs | Hunger and thirst, which you can turn off |
| Crime | Lockpicking, car theft, a scrapper, store robberies, and marked bills that need laundering |
| Police | Handcuffs, escorting, searches, fines, jail, warrants, records and dispatch calls |
| Medical | Going down instead of dying, paramedics, and a hospital that costs you |
| Vehicles | Driving, seats, keys, damage, sirens, a dealership, garages and an impound |
| Phone | Texts, contacts, bank transfers and 911 |
| City | Harlow, set among hills: a main street of furnished shops and services, six homes to buy, a park, a building site, and two places that aren't on any sign |

## Test it alone

Whoever hosts is an admin. Type these in chat (T):

| Command | What it does |
|---|---|
| `/dummy` | Makes a test person to arrest, search and revive |
| `/item me pistol` | Gives you an item. A wrong name lists them all |
| `/money me 5000` | Gives you cash |
| `/car sport` | Makes a vehicle |
| `/owner me gun_shop` | Makes you own a business, for free |
| `/applications` | Everything people have applied for |
| `/hidden` | Lists where every hidden place is. `/hidden lab` takes you there |
| `/movehidden` | Restocks and reopens them all now, and moves any that can move |
| `/rank me 3` | Sets your rank in the job you have |
| `/status me hunger 10` | Sets hunger or thirst |
| `/down me` and `/revive me` | Tries out the medical side |
| `/help` | Lists everything |

## Add your own content

Hooks, saved values, menus, progress bars, recipes, ranks and buttons on people are all one call each.

See [docs/ADDING_CONTENT.md](docs/ADDING_CONTENT.md). The short version is one file, anywhere in `Code/`:

```csharp
namespace Serious;

public sealed class MyContent : SeriousContent
{
	public override void Register()
	{
		Items.Add( new ItemInfo
		{
			Id = "energy_drink",
			Name = "Energy drink",
			Icon = "bolt",
			OnUse = ( who, stack ) => { who.Heal( 15 ); return true; }
		} );
	}
}
```

## Settings

Type these in the server console. They're saved.

| Setting | Default | |
|---|---|---|
| `serious.open_jobs` | false | Anyone can take a whitelisted job without applying. For testing |
| `serious.min_police` | 0 | Police needed on duty before cars and stores can be hit |
| `serious.starting_cash`, `serious.starting_bank` | 500, 2500 | |
| `serious.bleedout_seconds` | 120 | |
| `serious.max_jail_minutes` | 30 | |
| `serious.character_slots` | 3 | |
| `serious.pay_minutes` | 10 | |
| `serious.move_minutes` | 40 | Roughly how long until a hidden place restocks, or moves if it can |
| `serious.moving_places` | false | Hidden places without a permanent spot in the map turn up around the city and keep moving |
| `serious.shut_minutes` | 20 | How long a hidden place stays shut after a police raid |
| `serious.heist_police` | 0 | Police needed on duty for the bank vault. **Raise this on a real server** |
| `serious.needs` | true | Hunger and thirst |

On a dedicated server, make yourself an admin with `serious_admin <your steamid64>`.

## Before you publish

- Change `Org` and `Ident` in `serious_framework.sbproj` to your own.
- Players control their own movement, as in most s&box games, so there's no protection against speed hacks yet.
- Saves are JSON files in the game's data folder, under `serious/`. Back that folder up.

## Credits

The code was written for this project. Bongo RP and DarkRP for s&box were studied for ideas, and none of their code or
assets are used. The project settings started from Facepunch's Sandbox, which is MIT licensed. Models, clothing,
weapons and most sounds ship with s&box. The engine, siren, lock and message sounds, the city, the
vehicles, and everything in `Assets/materials/serious` were made for this project. The lettering on the signs uses fonts under the
SIL Open Font License.
