## WYVRN SDK sample, modeled on the WYVRN C++, Unity and Unreal game samples.
##
## Hotkeys
##   Effects (like the C++ game sample):
##     UP / DOWN        select the previous / next effect and play it
##     0-9, numpad 0-9  type an effect number (1-15)
##     BACKSPACE        delete the last typed digit
##     ENTER            play the selected effect
##   Config events (like CSDK_WyvrnSDK_UnitTests):
##     Q idle, W unset_idle, E clear_idle, R play_animation, T play_animation_nointerrupt,
##     Y play_animation_loop, U play_animation_loop_nointerrupt, I stop_animation,
##     O stop_category, P stop_all
##   Fallback tests:
##     F1-F8 run one test, F12 runs them all
##   Hotkeys parameters (all tabs; sent as "<event>;hotkeys=W,A,S,D[;hotkey_cooldown=N]"):
##     H  turn the hotkeys parameters on or off, K show the on-screen keyboard
##   Tabs:
##     PAGE UP / PAGE DOWN  switch between Effects, Generic Library and Fallback
##     (see generic_library_panel.gd for the keys of those two tabs)
##   ESC  uninit and quit
##
## Effects only play when Razer Synapse 4 has the "Game Sample Application" WYVRN configuration.
extends Control

const FallbackTests := preload("res://sample/fallback_tests.gd")
const Hotkeys := preload("res://sample/hotkeys.gd")
const GenericLibraryPanel := preload("res://sample/generic_library_panel.gd")

# Same title and category as the WYVRN C++, Unity and Unreal game samples, so the
# "Game Sample Application" configuration in Synapse (HapticFolders in those repos) applies.
const APP_TITLE := "Game Sample: Application"
const MAX_EFFECT := 15

const CONFIG_EVENTS := {
	KEY_Q: "idle",
	KEY_W: "unset_idle",
	KEY_E: "clear_idle",
	KEY_R: "play_animation",
	KEY_T: "play_animation_nointerrupt",
	KEY_Y: "play_animation_loop",
	KEY_U: "play_animation_loop_nointerrupt",
	KEY_I: "stop_animation",
	KEY_O: "stop_category",
	KEY_P: "stop_all",
}

enum Tab { EFFECTS, GENERIC_LIBRARY, FALLBACK }

const FALLBACK_KEYS := [KEY_F1, KEY_F2, KEY_F3, KEY_F4, KEY_F5, KEY_F6, KEY_F7, KEY_F8]

var _app_info: WyvrnAppInfo
var _fallback_tests: RefCounted
var _selection := 0
var _typed := ""

var _status: Label
var _log: Label
var _selection_label: Label
var _effect_buttons: Array[Button] = []
var _test_output: TextEdit
var _hotkeys := Hotkeys.new()
var _tabs: TabContainer
var _generic_panel: GenericLibraryPanel
var _fallback_panel: GenericLibraryPanel


func _ready() -> void:
	_app_info = WyvrnAppInfo.new()
	_app_info.title = APP_TITLE
	_app_info.description = "A Godot sample application using Razer WYVRN SDK"
	_app_info.author_name = "Razer"
	_app_info.author_contact = "https://wyvrn.com"
	_app_info.category = WyvrnAppInfo.CATEGORY_APP
	_fallback_tests = FallbackTests.new(_app_info)

	_build_ui()

	_init_sdk()


func _init_sdk() -> void:
	if not WyvrnSDK.is_available():
		_set_status("WYVRN SDK not available (install Razer Synapse 4 and the Chroma App on Windows). Result: %s"
			% WyvrnSDK.get_result_name(WyvrnSDK.get_last_result()))
		return

	var result := WyvrnSDK.init_sdk(_app_info)
	if result == WyvrnSDK.RZRESULT_SUCCESS:
		_set_status("WYVRN SDK initialized as \"%s\"." % APP_TITLE)
		_send("Start", false)
	else:
		_set_status("WYVRN SDK init failed: %s" % WyvrnSDK.get_result_name(result))


func _exit_tree() -> void:
	# The extension also uninitializes on shutdown; doing it here is explicit.
	WyvrnSDK.uninit()


func _unhandled_key_input(event: InputEvent) -> void:
	var key := event as InputEventKey
	if key == null or not key.pressed or key.echo:
		return
	var code := key.keycode
	var digit := _digit(key)

	if code == KEY_ESCAPE:
		WyvrnSDK.uninit()
		get_tree().quit()
	elif code == KEY_PAGEUP or code == KEY_PAGEDOWN:
		_tabs.current_tab = posmod(_tabs.current_tab + (1 if code == KEY_PAGEDOWN else -1), _tabs.get_tab_count())
	elif _tabs.current_tab != Tab.EFFECTS:
		var panel := _generic_panel if _tabs.current_tab == Tab.GENERIC_LIBRARY else _fallback_panel
		if not panel.handle_key(code):
			return
	elif code == KEY_H:
		_hotkeys.enabled = not _hotkeys.enabled
	elif code == KEY_K:
		_hotkeys.keyboard_visible = not _hotkeys.keyboard_visible
	elif code == KEY_UP:
		_select(maxi(_selection - 1, 1), true)
	elif code == KEY_DOWN:
		_select(mini(_selection + 1, MAX_EFFECT), true)
	elif code == KEY_ENTER or code == KEY_KP_ENTER:
		_typed = ""
		_play_selection()
	elif code == KEY_BACKSPACE:
		_typed = _typed.left(-1)
		_select(_typed.to_int() if _typed != "" else _selection, false)
	elif digit >= 0:
		_typed = (_typed + str(digit)).right(2)
		var value := _typed.to_int()
		if value > MAX_EFFECT:
			_typed = str(digit)
			value = digit
		_select(value, false)
	elif CONFIG_EVENTS.has(code):
		_send(CONFIG_EVENTS[code])
	elif code in FALLBACK_KEYS:
		_run_fallback(FALLBACK_KEYS.find(code))
	elif code == KEY_F12:
		_run_all_fallback()
	else:
		return
	get_viewport().set_input_as_handled()


func _digit(key: InputEventKey) -> int:
	if key.keycode >= KEY_0 and key.keycode <= KEY_9:
		return key.keycode - KEY_0
	if key.keycode >= KEY_KP_0 and key.keycode <= KEY_KP_9:
		return key.keycode - KEY_KP_0
	return -1


func _select(effect: int, play: bool) -> void:
	_selection = clampi(effect, 0, MAX_EFFECT)
	for i in _effect_buttons.size():
		_effect_buttons[i].button_pressed = (i + 1 == _selection)
	var typed := (" (typed: %s)" % _typed) if _typed != "" else ""
	_selection_label.text = ("Selected: Effect%d - press ENTER to play%s" % [_selection, typed]) if _selection > 0 else "Selected: (none)"
	if play:
		_play_selection()


func _play_selection() -> void:
	if _selection >= 1:
		_send("Effect%d" % _selection)


## Sends an event; with decorate, the hotkeys parameters are added when they are on.
func _send(event_name: String, decorate := true) -> void:
	if decorate:
		event_name = _hotkeys.apply(event_name)
	var start := Time.get_ticks_usec()
	var result := WyvrnSDK.set_event_name(event_name)
	var elapsed_ms := (Time.get_ticks_usec() - start) / 1000.0
	_log.text = "Last event: %s -> %s (%.3f ms)" % [event_name, WyvrnSDK.get_result_name(result), elapsed_ms]
	print(_log.text)


func _run_fallback(index: int) -> void:
	_show_test_output(_fallback_tests.run(index))


func _run_all_fallback() -> void:
	_show_test_output(_fallback_tests.run_all())


func _show_test_output(lines: PackedStringArray) -> void:
	var text := "\n".join(lines)
	_test_output.text = text
	print(text)
	var summary := {"PASS": 0, "FAIL": 0, "INFO": 0, "SKIP": 0}
	for line in lines:
		for status in summary:
			if line.begins_with("[%s]" % status):
				summary[status] += 1
	_log.text = "Fallback tests: %d passed, %d failed, %d info, %d skipped" % [summary.PASS, summary.FAIL, summary.INFO, summary.SKIP]


func _set_status(text: String) -> void:
	_status.text = text
	print(text)


func _build_ui() -> void:
	var margin := MarginContainer.new()
	margin.set_anchors_preset(Control.PRESET_FULL_RECT)
	for side in ["left", "right", "top", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)

	var root := VBoxContainer.new()
	margin.add_child(root)

	var title := Label.new()
	title.text = "WYVRN SDK for Godot %s - Game Sample" % WyvrnSDK.get_version()
	title.add_theme_font_size_override("font_size", 24)
	root.add_child(title)

	_status = Label.new()
	root.add_child(_status)
	_log = Label.new()
	_log.text = "Last event: (none)"
	_log.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	_status.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	root.add_child(_log)

	_tabs = TabContainer.new()
	_tabs.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_tabs.focus_mode = Control.FOCUS_NONE
	root.add_child(_tabs)

	var columns := HBoxContainer.new()
	columns.name = "Effects"
	columns.add_theme_constant_override("separation", 24)
	_tabs.add_child(columns)

	# Left: effects and config events.
	var left := VBoxContainer.new()
	left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	columns.add_child(left)

	_add_header(left, "Effects (UP/DOWN, or type 1-15 + ENTER)")
	_selection_label = Label.new()
	left.add_child(_selection_label)
	var grid := GridContainer.new()
	grid.columns = 5
	left.add_child(grid)
	for i in range(1, MAX_EFFECT + 1):
		var button := Button.new()
		button.text = "Effect%d" % i
		button.toggle_mode = true
		button.focus_mode = Control.FOCUS_NONE
		button.pressed.connect(func() -> void:
			_typed = ""
			_select(i, true))
		grid.add_child(button)
		_effect_buttons.append(button)

	_add_header(left, "Config events")
	var events := GridContainer.new()
	events.columns = 2
	left.add_child(events)
	for code in CONFIG_EVENTS:
		var button := Button.new()
		button.text = "%s  %s" % [OS.get_keycode_string(code), CONFIG_EVENTS[code]]
		button.alignment = HORIZONTAL_ALIGNMENT_LEFT
		button.focus_mode = Control.FOCUS_NONE
		button.pressed.connect(_send.bind(CONFIG_EVENTS[code]))
		events.add_child(button)

	_add_header(left, "Hotkeys parameters")
	left.add_child(_hotkeys.make_row())

	# Right: fallback tests.
	var right := VBoxContainer.new()
	right.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	columns.add_child(right)

	_add_header(right, "Fallback tests")
	var tests := GridContainer.new()
	tests.columns = 2
	right.add_child(tests)
	for i in FallbackTests.count():
		var button := Button.new()
		button.text = "F%d  %s" % [i + 1, FallbackTests.test_name(i)]
		button.alignment = HORIZONTAL_ALIGNMENT_LEFT
		button.focus_mode = Control.FOCUS_NONE
		button.pressed.connect(_run_fallback.bind(i))
		tests.add_child(button)
	var run_all := Button.new()
	run_all.text = "F12  Run all fallback tests"
	run_all.focus_mode = Control.FOCUS_NONE
	run_all.pressed.connect(_run_all_fallback)
	right.add_child(run_all)

	_test_output = TextEdit.new()
	_test_output.editable = false
	_test_output.focus_mode = Control.FOCUS_NONE  # keep arrow keys for the effect hotkeys
	_test_output.placeholder_text = "Fallback test results appear here."
	_test_output.size_flags_vertical = Control.SIZE_EXPAND_FILL
	right.add_child(_test_output)

	var app_events := PackedStringArray(["Start"])
	for i in range(1, MAX_EFFECT + 1):
		app_events.append("Effect%d" % i)
	_generic_panel = _add_panel("Generic Library", GenericLibraryPanel.Mode.GENERIC, app_events)
	_fallback_panel = _add_panel("Fallback", GenericLibraryPanel.Mode.FALLBACK, app_events)

	var footer := Label.new()
	footer.text = "PAGE UP / PAGE DOWN switch tab    H hotkeys on/off    K keyboard    ESC uninit and quit"
	root.add_child(footer)

	_select(0, false)


func _add_panel(title: String, mode: GenericLibraryPanel.Mode, app_events: PackedStringArray) -> GenericLibraryPanel:
	var panel := GenericLibraryPanel.new()
	panel.name = title
	panel.setup(mode, _hotkeys, app_events)
	panel.event_sent.connect(func(text: String) -> void:
		_log.text = "Last event: " + text)
	_tabs.add_child(panel)
	return panel


func _add_header(parent: Control, text: String) -> void:
	var label := Label.new()
	label.text = text
	label.add_theme_font_size_override("font_size", 18)
	parent.add_child(label)
