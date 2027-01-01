# Plugins for my Sea Power mods

Source code of the DLL files in my mods for *Sea Power: Naval Combat in the Missile Age* on the Steam Workshop (author: mrresident).
To play, subscribe on the Workshop. You don't need anything from here.

| Plugin | DLL | Version | What it does | Used in |
|---|---|---|---|---|
| [TroopLanding](TroopLanding) | `Mi24aTroopLanding.dll` | 0.9.19 | Helicopters land and let troops, guns and vehicles out. Armoured vehicles let their squads out. | My Soviet and Polish helicopters, Warsaw Pact Air Power, Desant, Swedish ground forces, Swedish Armed Forces |
| [ModernSquads](ModernSquads) | `ModernSquads.dll` | 0.1.1 | Makes the men of a rifle squad run when it moves. | Desant |
| [StrfDismount](StrfDismount) | `StrfDismount.dll` | 0.2.1 | The Strf 9040B and C open the rear door and let their squad out. | Swedish ground forces, Swedish Armed Forces |
| [Paradrop](Paradrop) | `Paradrop.dll` | 0.7.3 | The Il-76 drops squads and vehicles by parachute or lands and unloads them. Ground units can take airfields. | Ilyushin Il-76 |

A mod on the Workshop can have an older version than the one here. Each version that is uploaded gets a release tag in this repository.

The plugins are ordinary BepInEx 5 plugins, started by the mod loader Keel. They change the running game only. They do not change game files and contain no code that uses the network, starts programs or writes files of its own. BepInEx keeps the settings in `BepInEx/config`. One block in `Paradrop.cs`, between `#if TEST` and `#endif`, writes model files for tests. It is not compiled into the DLL.

## Build and check

You need:

- The Mono C# compiler. The published files were built with version 6.8.0.105 (Debian and Ubuntu: `apt install mono-mcs`).
- A folder with the reference DLLs, copied from your own game. They belong to their owners and are not in this repository:
  - everything in `Sea Power_Data/Managed` (game version 0.9.3)
  - `BepInEx.dll` and `0Harmony.dll` from `BepInEx/core` (BepInEx 5.4.23.2)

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

## Credits and rights

Own work, built with Claude (Anthropic), written against the game's own code. Sea Power is made by Triassic Games. This is not an official project.

The source is public so that it can be read and checked. All rights reserved, see [LICENSE.txt](LICENSE.txt).
