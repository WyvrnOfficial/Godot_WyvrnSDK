# WYVRN SDK for Godot

**Version 1.0.0**. See [CHANGELOG.md](CHANGELOG.md) for the release history.

The `WYVRN SDK` is the all-in-one SDK for all Razer technologies: AI Gaming Tools, Chroma RGB, and Sensa HD Haptics.

The WYVRN SDK doesn't play effects itself. Your game sends named events, such as `"Jump"` or `"Damage"`, with one call, `set_event_name()`, and the WYVRN configuration for your game in Razer Synapse decides which Chroma animation, Sensa HD haptic effect or AI interaction each event plays. The WYVRN team builds that configuration with you, so the work on the game side is choosing good event names and sending them at the right moments. Contact us on [Discord](https://discord.gg/RGrvJWV7Wm).

**Requirements:** Godot 4.3 or newer (standard or .NET build), and Windows with [Razer Synapse 4 and the Chroma App](https://www.razer.com/synapse-4). On a Windows PC without Synapse every call safely does nothing.

**Contents**

* [1. Install](#1-install)
* [2. Describe your game](#2-describe-your-game)
* [3. Initialize and shut down](#3-initialize-and-shut-down)
* [4. Send events](#4-send-events)
* [5. Hotkeys, fallbacks and the generic library](#5-hotkeys-fallbacks-and-the-generic-library)
* [6. Sample scene](#6-sample-scene)
* [7. Export your game](#7-export-your-game)
* [8. Troubleshooting](#8-troubleshooting)
* [9. C# (Godot .NET)](#9-c-godot-net)
* [Documentation](#documentation)
* [License](#license)

## 1. Install

1. Download this repository ([zip](https://github.com/WyvrnOfficial/Godot_WyvrnSDK/archive/refs/heads/main.zip)).
2. Copy `demo/addons/wyvrnsdk/` into your project as `res://addons/wyvrnsdk/`. The plugin libraries are included.
3. To try the sample, also copy `demo/sample/` into your project as `res://sample/`.

Restart the editor. `WyvrnSDK` and `WyvrnAppInfo` now appear in the class list and in autocomplete. There's no plugin to enable: Godot loads the GDExtension on its own. Check with `print(WyvrnSDK.get_version())`.

## 2. Describe your game

Synapse finds your WYVRN configuration by the app title, so create the app info once and keep it in a resource:

1. In the FileSystem dock, right-click, **New Resource...**, pick `WyvrnAppInfo` and save it as `res://wyvrn_app_info.tres`.
2. In the inspector, fill in:

| Property | Value |
|---|---|
| `title` | Your game's title, exactly as agreed with the WYVRN team (up to 255 characters). |
| `description` | A short description (up to 1023 characters). |
| `author_name` | Your studio (up to 255 characters). |
| `author_contact` | A website or email (up to 255 characters). |
| `category` | `CATEGORY_GAME` (2, the default) or `CATEGORY_APP` (1). |

You can also build it in code with `WyvrnAppInfo.new()` and the same properties.

## 3. Initialize and shut down

Initialize once when the game starts and uninitialize when it quits. An autoload does both:

```gdscript
# res://wyvrn.gd, added in Project Settings > Globals > Autoload with the name "Wyvrn"
extends Node

const APP_INFO := preload("res://wyvrn_app_info.tres")


func _ready() -> void:
	var result := WyvrnSDK.init_sdk(APP_INFO)
	if result != WyvrnSDK.RZRESULT_SUCCESS:
		# Normal on PCs without Razer Synapse.
		print_verbose("WYVRN not active: " + WyvrnSDK.get_result_name(result))


func event(name: String) -> void:
	WyvrnSDK.set_event_name(name)  # does nothing when the SDK isn't initialized


func _exit_tree() -> void:
	WyvrnSDK.uninit()
```

Things you don't need to handle:

* Players without Synapse. `init_sdk` returns `RZRESULT_DLL_NOT_FOUND` and every other call is a safe no-op, so you don't need a separate code path or a platform check.
* Calling `init_sdk` twice. The second call returns `RZRESULT_SUCCESS` without reinitializing.
* Forgetting `uninit`. The extension uninitializes when it unloads. Calling it yourself is still cleaner.

`WyvrnSDK.is_available()` tells you up front whether the Razer library is installed, recent enough (2.0.2.0 or newer) and signed by Razer. Use it to show or hide a "Razer Chroma" option in your settings menu. You don't need it before `init_sdk`.

## 4. Send events

Call `set_event_name` whenever something happens that should light up or rumble:

```gdscript
func _on_player_jumped() -> void:
	Wyvrn.event("Jump")


func _on_player_damaged(amount: int) -> void:
	Wyvrn.event("Damage_Heavy" if amount > 50 else "Damage_Light")
```

Tips for event names:

* Agree on the list with the WYVRN team. The [WYVRN Design Template](https://github.com/WyvrnOfficial/CSDK_WyvrnSDK_GameSample/releases/tag/2.0.1.6) is the usual starting point.
* Name game states and actions (`Menu`, `Idle`, `LowHealth`, `Reload`, `BossPhase2`), not effects (`RedFlash`). The configuration can then change the effects without a game update.
* Send state events when the state changes, not every frame.
* An event that isn't in the configuration is ignored by Synapse, so you can add events before their effects exist.

`set_event_name` returns `RZRESULT_INVALID` (-1) before `init_sdk` has succeeded and otherwise returns what Synapse reports. Games normally ignore the result.

## 5. Hotkeys, fallbacks and the generic library

An event string can carry parameters after `;`. These are the same strings the WYVRN C++, Unity and Unreal SDKs send. The sample scene has a tab for each.

**Hotkeys.** Light specific keys in the colour of the event's keyboard animation. `hotkey_cooldown` is counted in Chroma animation frames (30 is about one second), `0` removes the hotkeys, and `@ClearHotkeys` removes them all:

```gdscript
WyvrnSDK.set_event_name("@Idle_Green;hotkeys=W,A,S,D")
WyvrnSDK.set_event_name("@Idle_Red;hotkeys=Q;hotkey_cooldown=30")
WyvrnSDK.set_event_name("@ClearHotkeys")
```

**Fallback.** Play another event when the first one isn't configured:

```gdscript
WyvrnSDK.set_event_name("Boss_Enrage;fallback=@Damage")
```

Synapse looks for `Boss_Enrage` in your game's configuration, then in the generic library, and plays `@Damage` only if it's in neither.

**Generic library.** Synapse ships a set of generic events whose names start with `@`, such as `@Heal`, with `_Haptic` and `_Chroma` variants (`@Heal_Haptic`, `@Heal_Chroma`) that play only the haptic or only the lighting part. They work for any initialized app, so you can use them before your own configuration exists. The list the sample uses is in `sample/generic_library.txt`.

## 6. Sample scene

`sample/game_sample.tscn` is a ready-made test bench: open it and press **F6**. It uses the `Game Sample: Application` title, which matches the `Game Sample Application` configuration the WYVRN team provides. To see effects without Razer hardware, run Synapse with the [Chroma Emulator](https://github.com/WyvrnOfficial/ChromaEmulator).

* **Effects**: the sample's own effects (`Effect1` to `Effect15`, UP/DOWN or type a number and press ENTER), the config events (Q to P) and fallback tests that check the SDK fails safely (F1 to F8, F12 for all).

![Sample scene, Effects tab](images/sample_effects.png)

* **Generic Library**: the generic `@` events, each with a **Normal**, **Haptic** and **Chroma** call.

![Sample scene, Generic Library tab](images/sample_generic_library.png)

* **Fallback**: sends `"<primary>;fallback=<event>"` and says which of the two should play.

![Sample scene, Fallback tab](images/sample_fallback.png)

Every tab has a **Hotkeys** row (H) that adds the hotkeys parameter to every event the scene sends. PAGE UP and PAGE DOWN switch tabs, ESC uninitializes and quits.

## 7. Export your game

* Export as usual. Godot copies the right `libwyvrnsdk` DLL for the export template (debug or release, 64-bit or 32-bit) next to the game executable.
* Don't ship `RzChromatic64.dll` or `RzChromatic.dll`. Synapse installs them on players' PCs, and the SDK only loads them from the Windows system folder.
* Effects play on Windows with Razer Synapse 4 and the Chroma App. Other platforms have no plugin library, so scripts that name `WyvrnSDK` fail to load there. Keep every WYVRN call in one autoload, as in [step 3](#3-initialize-and-shut-down), so there's a single file to change if you ship on another platform.
* If you keep the sample's `generic_library.txt` in your game, add `*.txt` to **Filters to export non-resource files** in the export preset.
* Remove the sample folders before shipping if you don't use them.

## 8. Troubleshooting

`WyvrnSDK.get_result_name(WyvrnSDK.get_last_result())` explains most problems.

| Result | Meaning | What to do |
|---|---|---|
| `RZRESULT_DLL_NOT_FOUND` | The Razer library isn't installed, is older than 2.0.2.0, or lacks the WYVRN calls. | Install or update Razer Synapse 4 and the Chroma app. Expected on PCs without Synapse. |
| `RZRESULT_DLL_INVALID_SIGNATURE` | The library isn't signed by Razer USA Ltd. | Reinstall Synapse. For an unsigned development build, build the extension with `no_signature_check=yes` (never ship it). |
| `RZRESULT_INVALID_PARAMETER` | `init_sdk(null)` or a category other than 1 or 2. | Pass a filled-in `WyvrnAppInfo`. |
| `RZRESULT_INVALID` | `set_event_name` before a successful `init_sdk`. | Check the result of `init_sdk`. |
| `RZRESULT_SERVICE_NOT_ACTIVE` | Synapse is installed but its service isn't running. | Start Synapse. |
| Success, but nothing plays | Synapse has no configuration for your title, or not for that event. | Check `title` matches the configuration exactly, and check the event name with the WYVRN team. |

If `WyvrnSDK` isn't recognized in the editor, check that `addons/wyvrnsdk/wyvrnsdk.gdextension` and the `bin/` folder are both present, that you're on Godot 4.3 or newer, and restart the editor.

## 9. C# (Godot .NET)

With the .NET build of Godot you can call the GDExtension from C# through `ClassDB`, but the simpler option is `addons/wyvrnsdk_csharp/WyvrnAPI.cs`: one C# file, no native plugin, with the same names as the WYVRN Unity SDK.

```csharp
using Godot;
using WyvrnSDK;

public partial class Wyvrn : Node
{
    public override void _Ready()
    {
        WyvrnAPI.LogError = message => GD.PushError(message);
        APPINFOTYPE appInfo = WyvrnAPI.CreateAppInfo("My Game", "My game description", "My Studio", "https://my.studio", WyvrnAPI.CATEGORY_GAME);
        WyvrnAPI.CoreInitSDK(ref appInfo);
    }

    public static void Event(string name) => WyvrnAPI.CoreSetEventName(name);

    public override void _ExitTree() => WyvrnAPI.Shutdown();
}
```

It has the same safety checks and the same event parameters. In this repository it is in `csharp/addons/wyvrnsdk_csharp/` (copy it to `res://addons/wyvrnsdk_csharp/`), with a C# sample scene in `csharp/sample/`. See [C# for Godot .NET](https://doc.wyvrn.com/docs/wyvrn-sdk/godot/#c-for-godot-net).

## Documentation

* [WYVRN Godot SDK](https://doc.wyvrn.com/docs/wyvrn-sdk/godot/): the full API.
* [WYVRN SDK](https://doc.wyvrn.com/docs/wyvrn-sdk/): how WYVRN works and how to get started.
* [WYVRN Effects Library](https://doc.wyvrn.com/docs/wyvrn-sdk/wyvrn-effects-library/): ready-made `@` events you can use right away.

## License

[WYVRN EULA](https://www.wyvrn.com/eula)
