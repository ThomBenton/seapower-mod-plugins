# Plugins for my Sea Power mods

Source code of the DLL files in my mods for *Sea Power: Naval Combat in the Missile Age* on the Steam Workshop (author: mrresident).
To play, subscribe on the Workshop. You don't need anything from here.

| Plugin | DLL | Version | What it does | Used in |
|---|---|---|---|---|
| [TroopLanding](TroopLanding) | `Mi24aTroopLanding.dll` | 0.9.32 | Helicopters land and let troops, guns and vehicles out. Armoured vehicles let their squads out. | My Soviet and Polish helicopters, Warsaw Pact Air Power, Desant, Swedish ground forces, Swedish Armed Forces |
| [ModernSquads](ModernSquads) | `ModernSquads.dll` | 0.3.0 | Makes the men of a rifle squad run when it moves. Bullets up to 14.5 mm do damage by their own power to a squad, instead of the game's minimum per hit. A destroyed squad disappears when its fire has died down. | Desant |
| [StrfDismount](StrfDismount) | `StrfDismount.dll` | 0.3.1 | The Strf 9040B and C open the rear door and let their squad out. | Swedish ground forces, Swedish Armed Forces |
| [Paradrop](Paradrop) | `Paradrop.dll` | 0.11.1 | The Il-76 drops squads and vehicles by parachute or lands and unloads them; the C-130 of the base game drops US squads by its side doors. Ground units can take airfields. | Ilyushin Il-76, C-130 Paradrop |
| [PolnocnyLanding](PolnocnyLanding) | `PolnocnyLanding.dll` | 0.4.2 | The Polnocny-C runs up on a beach, opens the bow, lowers the ramp and lands six vehicles. AI ships do it by themselves. The idea of beaching the ship comes from Stan's Project 775 Ropucha-class Landing Ship, used with his permission. | Project 773 (Polnocny-C) |
| [GarboEndDate](GarboEndDate) | `CampaignEndDate.dll` | 0.2.1 | Ends a Dynamic Campaign Mod campaign on a set date and counts the war will. Hands chosen fleets and bases to the AI. | Operation Garbo 1992 (in testing, not on the Workshop) |
| [DcmHelicopters](DcmHelicopters) | `DcmHelicopters.dll` | 0.1.0 | Lets helicopters with a base on land load as helicopters in Dynamic Campaign Mod battles. | Operation Garbo 1992 (in testing, not on the Workshop) |
| [IlluminationRockets](IlluminationRockets) | `IlluminationRockets.dll` | 0.1.1 | The destroyers Öland and Uppland fire illumination rockets at night. Targets near a burning light are seen and aimed at almost as in daylight, by both sides. | HMS Öland (in testing, not on the Workshop) |

`Shared/FoldWindow.cs` is the window that folds to a small button. It is built into Paradrop, StrfDismount, PolnocnyLanding and IlluminationRockets.

A mod on the Workshop can have an older version than the one here. Each version that is uploaded gets a release tag in this repository.

The plugins are ordinary BepInEx 5 plugins, started by the mod loader Keel. They change the running game only. They do not change game files and contain no code that uses the network, starts programs or writes files of its own, with one exception: `DcmHelicopters` corrects the battle file that the Dynamic Campaign Mod has just written in its own folder. BepInEx keeps the settings in `BepInEx/config`. One block in `Paradrop.cs`, between `#if TEST` and `#endif`, writes model files for tests. It is not compiled into the DLL.

## Build and check

You need:

- The Mono C# compiler. The published files were built with version 6.8.0.105 (Debian and Ubuntu: `apt install mono-mcs`).
- A folder with the reference DLLs, copied from your own game. They belong to their owners and are not in this repository:
  - everything in `Sea Power_Data/Managed` (game version 0.9.3)
  - `BepInEx.dll` and `0Harmony.dll` from `BepInEx/core` (BepInEx 5.4.23.2)
  - `AnchorChain.dll`, only for `GarboEndDate` and `DcmHelicopters`

```
sh build.sh <folder with the reference DLLs>            # all plugins
sh build.sh <folder with the reference DLLs> Paradrop   # one of them
```

The DLLs are written to `out`, and their SHA-256 sums are shown. Compare them with [checksums.txt](checksums.txt) and with the DLL in the mod's folder. The same source, compiler and reference DLLs give the same file, byte for byte.

`Paradrop/DropTests.cs` tests the falling and the rules for taking an airfield without the game:

```
cd Paradrop
mcs -out:tests.exe DropMath.cs DropTests.cs
mono tests.exe
```

## Loads from your own mod

Since Paradrop 0.11.0 a mod with vehicles can give the Il-76 (`sov_il76`) loadouts to land with. No plugin has to be changed.

1. A file in the vehicle mod, in any folder, that adds to the aircraft's file. The list of loadouts has to be given whole:

```
#!extend aircraft/sov_il76.ini
[WeaponSystems]
AvailableLoadouts=Transport,Paradrop,...,AirlandT54
[WeaponSystem1AirlandT54]
ReadyUpTime=60
CoolDownTime=120
Airland_Vehicles=sov_t54
```

`Airland_Vehicles` is a list with commas, in the order they drive out; `sov_bmp1*2` is two of them. `Airland_Squads` and `Airland_Gunners` (squads with an anti-aircraft gunner) are optional: without them as many rifle squads go along as the floor (17.6 m), the weight (48 t) and the number of people (145) allow.

2. A section in the vehicle's own file (`land_units/<id>.ini`). Metres from the vehicle's zero point:

| Key in `[AirTransport]` | Meaning | Without it |
|---|---|---|
| `Name`, `Squad` | what the panel says: "T-54", and "squad" if men ride inside | the id |
| `Crew` | people in it, passengers too | 3 |
| `Weight` | tons | `[Physics] Mass` |
| `Back`, `Nose` | its ends, `Back` is negative; the gun counts | half of `[General] Length` each way |
| `GunAhead` | how far the gun may reach out over the shut ramp | 0 |
| `TrackHalf` | half the length that stands on the ground | 0.3 x length |
| `MenBeside=True` | at most 2.72 m wide: men stand beside it | no |
| `TailFirst=True` | backs out; then also `WheelsToExit`, `WheelsFromExit`, `Belly` | drives out forwards |
| `Stern`, `SternHeight` | what hangs out low behind the tracks: how far back and how high | nothing |
| `RadarOffOnBoard=True` | its radar starts when it has parked | no |

The hold is 3.4 m wide. Whether a vehicle clears the roof and the ramp is not checked by the plugin.

## Changes

- **Paradrop 0.11.1** (2 January 2027): vehicles that leave a landed Il-76 drive round troops and vehicles already on the field, for example those of the aircraft before, and men walk round standing vehicles.
- **Paradrop 0.11.0** (2 January 2027): landing loads can be written in the mods' own files, so a vehicle mod can give the Il-76 a loadout (see "Loads from your own mod"). First one: a T-54 and eleven rifle squads, from Desant.
- **TroopLanding 0.9.32** (2 January 2027): no error in the log any more when the window is opened or folded.
- **Paradrop 0.10.1, StrfDismount 0.3.1, PolnocnyLanding 0.4.2, IlluminationRockets 0.1.1** (2 January 2027): the windows fold to a small button, which is how they start, and take clicks while the map is maximised, as in TroopLanding. The source of IlluminationRockets is new here.
- **TroopLanding 0.9.31** (2 January 2027): when the Mi-24A or Mi-24D picks up a squad, men who come from behind run round the stub wings.
- **Paradrop 0.10.0** (2 January 2027): full loads for the Il-76: 15 rifle squads by parachute and 18 to land with, and rifle squads beside or ahead of the vehicles; a third SA-9, and a BTR-D with the two BTR-ZD. The windows take clicks and can be moved while the map is maximised.
- **Paradrop 0.9.0** (2 January 2027): side doors, first on the C-130 of the base game: eight US squads that match the year of the mission.
- **PolnocnyLanding 0.4.1** (source added 1 January 2027): first version here, the same as in the mod on the Workshop.
- **Paradrop 0.8.0** (1 January 2027): three BMD-4 or two BMD-4M by parachute, two BMD-4M with two squads to land with; the squads with an anti-aircraft gunner match the year of the mission as well (SA-7 before 1994, Igla after that).
- **StrfDismount 0.3.0** (1 January 2027): in missions from 2025 on, the Strf 9040B and C carry soldiers of 2025 instead of those of about 2000.
- **TroopLanding 0.9.30** (2 January 2027): the troop window takes clicks and can be moved while the map is maximised.
- **TroopLanding 0.9.29** (2 January 2027): helicopters can pick a squad up again: they land beside it, the men run to the doors and climb in, and the squad leaves the map until it is landed again.
- **TroopLanding 0.9.28** (2 January 2027): the troop window is a small button until it is clicked and remembers its place; the MH-6 can hover and let its men slide down ropes, also over forest, towns and slopes.
- **TroopLanding 0.9.27** (1 January 2027): the teams of six from the MH-6 walk again; in 0.9.26 they appeared at their place at once.
- **TroopLanding 0.9.26** (1 January 2027): the MH-6 Little Bird. Six men sit outside on two benches and step off on both sides; teams of six from the US squads of 2000 and 2025.
- **TroopLanding 0.9.25** (1 January 2027): every load of the Mi-26 carries soldiers of the mission's year (Soviet of about 1970, Russian of about 2000, modern Russian).
- **TroopLanding 0.9.24** (1 January 2027): the loadouts with Soviet soldiers of about 1970, Russian ones of about 2000 and modern Russian ones work in all the helicopters.
- **Paradrop 0.7.4** (1 January 2027): the rifle squads match the year of the mission (Soviet of about 1970, Russian of about 2000, modern Russian) when a mod with those soldiers is switched on.
- **TroopLanding 0.9.22 and 0.9.23** (1 January 2027): the Mi-6A and the Mi-24D can carry the Soviet soldiers of about 1970 and the Russian ones of about 2000 (loadouts Assault1970 and Assault2000; the Mi-6A also AssaultModern).
- **TroopLanding 0.9.20 and 0.9.21** (1 January 2027): BMD-4 and BMD-4M; vehicles carry soldiers of their own time.
- **StrfDismount 0.2.2** (1 January 2027): fixes a fault in 0.2.0 and 0.2.1 that made shells from ships and aircraft burst about 50 m from the gun.

## Credits and rights

Own work, built with Claude (Anthropic), written against the game's own code. Sea Power is made by Triassic Games. The Dynamic Campaign Mod is made by Bungalow. This is not an official project.

The source is public so that it can be read and checked. All rights reserved, see [LICENSE.txt](LICENSE.txt).
