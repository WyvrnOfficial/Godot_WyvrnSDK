# Changelog

All notable changes to the WYVRN SDK for Godot. Versions follow [Semantic Versioning](https://semver.org/).

## 1.0.0 (2026-11-06)

First release.

### GDExtension (`addons/wyvrnsdk`)

* `WyvrnSDK` static API: `is_available`, `init_sdk`, `set_event_name`, `uninit`, `is_initialized`, `get_last_result`, `get_result_name`, `get_version` and the `RZRESULT_*` constants.
* `WyvrnAppInfo` resource for the app title, description, author and category.
* Same behaviour as the WYVRN C++, Unity and Unreal SDKs: the Chromatic library loads from the Windows system folder only, must be version 2.0.2.0 or newer and signed by Razer USA Ltd., and double init, early events and repeated uninit are safe.
* Ships DLLs for Windows x86_64 and x86_32 (32-bit Godot loads `RzChromatic.dll` from SysWOW64). Godot 4.3 or newer.
* Version resource in the Windows DLLs.

### C# for Godot .NET (`addons/wyvrnsdk_csharp`)

* `WyvrnAPI.cs`, a single file with no plugin DLL and the Unity SDK names (`CoreInitSDK`, `CoreSetEventName`, `CoreUnInit`), with the same safety checks. `WyvrnAPI.SdkVersion` is `"1.0.0"`.

### Sample scene

* Registers as `Game Sample: Application` like the other WYVRN game samples.
* Effects tab: `Effect1` to `Effect15`, config events and eight fallback tests, all on hotkeys.
* Generic Library tab: the Synapse GenericEvent commands with Normal, Haptic and Chroma calls.
* Fallback tab: `"<primary>;fallback=<event>"` with a missing or existing primary.
* Shared hotkeys parameters (`hotkeys=...;hotkey_cooldown=...`) with an on-screen keyboard.
* The same scene in C#.

### Docs

* Prebuilt Windows DLLs in `demo/addons/wyvrnsdk/bin/`, so the addon works straight from the repository.
* Usage guide in the README, with screenshots of the sample scene.
