# Gang Beasts 8P

Play local Gang Beasts with more than four Xbox controllers again.

The game still has eight local player slots, but on Windows it only sees Xbox controllers through
XInput, which stops at four. This mod reads every controller through Windows.Gaming.Input instead
(no four-controller limit) and hands them to the game, so a fifth, sixth, seventh controller can
join like they used to.

- Steam version, Windows 10/11.
- Tested with five Xbox controllers on one Xbox Wireless Adapter, game build from December 2025.
- Local input only: nothing about online play, saves or game rules is changed.

## Install

1. Download **BepInEx 6 (bleeding edge), Unity IL2CPP, Windows x64** from
   <https://builds.bepinex.dev/projects/bepinex_be>. The file is named
   `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.NNN.zip`; build 755 is the one this was tested with.
2. Extract it into the game folder (right-click Gang Beasts in Steam → Manage → Browse local files),
   so `winhttp.dll` sits next to `Gang Beasts.exe`.
3. Start the game once and wait. The first launch takes a few minutes while BepInEx prepares itself,
   then the game opens normally. Close it.
4. Download `GangBeasts8P.dll` from the [latest release](../../releases/latest) and put it in
   `Gang Beasts\BepInEx\plugins\`.
5. Start the game. Connect your controllers and join as usual.

To uninstall, delete `GangBeasts8P.dll` (or delete `winhttp.dll` to remove BepInEx entirely).

## Good to know

- **Not yet tested with eight controllers.** The keyboard also counts as one of the eight players,
  so the eighth controller may not get a slot. Reports welcome.
- **PlayStation / Switch controllers** are left to the game's own handling. If Windows also reports
  one as an Xbox-style gamepad (for example through Steam Input or DS4Windows) it could show up twice.
- **Vibration** is forwarded to the controllers on a best-effort basis. If it misbehaves, turn it off
  (below); everything else works the same.
- Controllers only respond while the game window has focus.
- A game update can break the mod until BepInEx regenerates its files; start the game once and try
  again before reporting a problem.

## Settings

`Gang Beasts\BepInEx\config\com.andrew1431.gangbeasts8p.cfg`, created on first run:

| Setting | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Turn the whole mod off without removing it. |
| `Rumble` | `true` | Forward controller vibration. Needs a restart. |
| `VerboseLogging` | `false` | Write controller status to `BepInEx\LogOutput.log` every few seconds. |

If something goes wrong, `Gang Beasts\BepInEx\LogOutput.log` says what the mod saw; lines start with
`Gang Beasts 8P`.

## How it works

One device is created in Unity's Input System per physical controller, using the same device type
the game already knows (`XInputControllerWindows`), and each controller's state is sent to it every
frame. Unity's own XInput devices are removed so the first four controllers are not counted twice.
The game's existing controller-assignment code does the rest. See [CLAUDE.md](CLAUDE.md) for the
code map.

## Build from source

Needs the .NET SDK and the game with BepInEx installed and launched once.

```powershell
.\build.ps1            # dev build, installed into the game
.\package.ps1          # release build + dist\GangBeasts8P-<version>.zip
```

Pass `-GameDirectory` if the game is not in the default Steam library.

## License

MIT. Not affiliated with Boneloaf or Coatsink.
