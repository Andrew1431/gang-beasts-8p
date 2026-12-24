# Gang Beasts 8P

BepInEx 6 (IL2CPP) plugin that restores 8-player local play in the Steam version of Gang Beasts.

## Why it broke, and the fix

The game (Unity 2021.3.33, IL2CPP, Unity Input System package) still has 8 local player slots
(`LocalBeastSetupTracker.PlayerInfo.Length == 8`). On Windows the Input System only surfaces Xbox
controllers through XInput, which has four slots, so a fifth Xbox controller never becomes a device.

The plugin reads every gamepad through Windows.Gaming.Input (no four-pad limit), adds one
`XInputControllerWindows` Input System device per pad, queues `XINP` state events for it, and removes
Unity's own XInput devices so the first four are not counted twice. The game's
`GeneralControllerAssigner` pairs the new devices with player slots by itself. The only game methods hooked are the vibration
ones (`Rumble.cs`).

## Code map

- `Plugin.cs` — BepInEx entry, config (`[General] Enabled`, `VerboseLogging`).
- `PadManager.cs` — injected MonoBehaviour: rescan pads every 0.5 s, add/remove devices, send state on
  change, status line in the log (`pads= users= paired=[...] localSlots= joined=`).
- `Wgi.cs` — raw COM vtable binding to `Windows.Gaming.Input.Gamepad` (no WinRT projection needed).
- `tools/wgiprobe` — console that prints how many pads Windows.Gaming.Input reports.

## Build / test

- `.\build.ps1` builds a dev build into `<game>\BepInEx\plugins\GangBeasts8P` (game must be closed).
- `.\package.ps1` builds the release build and `dist\GangBeasts8P-<version>.zip`; bump `PluginVersion`
  in `Plugin.cs` first. Releases live at https://github.com/Andrew1431/gang-beasts-8p (tag `v<version>`,
  assets: the zip and the bare DLL). Run `.\build.ps1` afterwards to go back to the dev build.
- Game: `C:\Program Files (x86)\Steam\steamapps\common\Gang Beasts`; BepInEx 6.0.0-be.755 was copied
  there from the Big Walk Dev profile. Log: `<game>\BepInEx\LogOutput.log`.
- Game API discovery: the dumper from the `bigwalkmodding` skill against `<game>\BepInEx\interop`.

## Known gaps

- Rumble: `Rumble.cs` hooks `UnityInputSystemManager.SetVibration` / `StopVibration` with Harmony and
  calls `Wgi.Vibrate` on the real pad (`[General] Rumble`). The `SetVibration` hook is confirmed firing
  in game (log shows e.g. `Rumble user 3 low=0.6 high=0 for 0.2s`); whether the pads physically shake
  and stop on time still needs a human check.
- The keyboard takes an input user too (user 0), so whether an 8th pad gets a slot is untested.
- Windows.Gaming.Input only returns readings while the game window has focus.
- Non-Xbox pads that Unity handles over HID are left alone; if Windows.Gaming.Input also lists one it
  would appear twice.
