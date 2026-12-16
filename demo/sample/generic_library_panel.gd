## The Generic Library and Fallback tabs of the sample scene, modeled on the GENERIC LIBRARY
## and FALLBACK screens of the WYVRN Unity game sample.
##
## Generic Library: every generic event with its Normal, Haptic and Chroma calls.
## Fallback: sends "<primary>;fallback=<event>". The fallback plays only when the primary
## is in neither the app's config nor the generic library.
## Both tabs decorate what they send with the shared hotkeys parameters.
##
## Keys (when no text field has focus): UP / DOWN select an effect, LEFT / RIGHT select
## Normal / Haptic / Chroma, ENTER sends it, H toggles hotkeys, K the on-screen keyboard,
## F5 reloads the library. Fallback tab only: M sets a missing primary, X an existing one.
extends VBoxContainer

const GenericLibrary := preload("res://sample/generic_library.gd")

enum Mode { GENERIC, FALLBACK }

## A primary event that no config has, so the fallback plays.
const MISSING_EVENT := "NotAuthored_Event"

signal event_sent(text: String)

var mode := Mode.GENERIC
var library_path := GenericLibrary.DEFAULT_PATH
## Events of the app's own config (the "Game Sample Application" commands).
var app_events := PackedStringArray()
var hotkeys: RefCounted

var entries: Array = []
var selection := 0
var variant := GenericLibrary.NORMAL
## The last string passed to set_event_name, and its result.
var last_sent := ""
var last_result := 0

var _filter := ""
var _visible_rows: Array[int] = []
var _rows: Array = []  # per entry: [label, normal button, haptic button, chroma button]
var _grid: GridContainer
var _scroll: ScrollContainer
var _count_label: Label
var _result_label: Label
var _primary_edit: LineEdit
var _hint_label: Label


func setup(panel_mode: Mode, settings: RefCounted, events: PackedStringArray) -> void:
	mode = panel_mode
	hotkeys = settings
	app_events = events


func _ready() -> void:
	size_flags_vertical = Control.SIZE_EXPAND_FILL
	_build()
	reload()


func is_fallback() -> bool:
	return mode == Mode.FALLBACK


func primary() -> String:
	return _primary_edit.text.strip_edges() if _primary_edit else ""


func set_primary(text: String) -> void:
	_primary_edit.text = text
	_update_hint()


func reload() -> void:
	entries = GenericLibrary.load_file(library_path)
	_fill_grid()
	_count_label.text = "%d effects - %s" % [entries.size(), library_path.get_file()]
	select(0, variant)


## Selects an entry (an index into entries) and a variant.
func select(index: int, new_variant: int) -> void:
	selection = clampi(index, 0, maxi(entries.size() - 1, 0))
	variant = clampi(new_variant, GenericLibrary.NORMAL, GenericLibrary.CHROMA)
	for i in _rows.size():
		var row: Array = _rows[i]
		var selected := i == selection
		row[0].text = ("> " if selected else "   ") + entries[i].label
		for v in 3:
			row[v + 1].button_pressed = selected and v == variant
	if selection < _rows.size() and _scroll and _rows[selection][0].is_visible_in_tree():
		_scroll.ensure_control_visible(_rows[selection][0])


## Sends the selected call: on its own (Generic Library) or as the fallback (Fallback).
func send_selected() -> int:
	if entries.is_empty():
		return WyvrnSDK.RZRESULT_INVALID_PARAMETER
	var command: String = entries[selection].command(variant)
	if command.is_empty():
		# The library has no such variant; use the first one it has.
		for v in 3:
			command = entries[selection].command(v)
			if not command.is_empty():
				break
	return fire_fallback(command) if is_fallback() else fire(command)


## Sends a generic command on its own, with the hotkeys parameters.
func fire(command: String) -> int:
	return _send(hotkeys.apply(command), "Played %s" % command.lstrip("@"))


## Sends "<primary>;fallback=<command>", with the hotkeys parameters.
func fire_fallback(command: String) -> int:
	if primary().is_empty():
		_result_label.text = "Type a primary event name first (or press Missing / Existing)."
		return WyvrnSDK.RZRESULT_INVALID_PARAMETER
	var sent: String = hotkeys.apply(GenericLibrary.fallback_event(primary(), command))
	return _send(sent, "Expect: " + expectation(command))


## Where the primary is authored ("" when in neither the app's config nor the library).
func primary_source() -> String:
	var name := primary()
	if name in app_events:
		return "the app's config"
	if GenericLibrary.contains(entries, name):
		return "the generic library"
	return ""


func expectation(fallback: String) -> String:
	var source := primary_source()
	if source.is_empty():
		return "'%s' plays (the primary is not authored)" % fallback
	return "'%s' plays and the fallback is ignored (the primary is in %s)" % [primary(), source]


## Handles the tab's keys. Returns true when the key was used.
func handle_key(code: Key) -> bool:
	if code == KEY_UP:
		select(_step(-1), variant)
	elif code == KEY_DOWN:
		select(_step(1), variant)
	elif code == KEY_LEFT:
		select(selection, variant - 1)
	elif code == KEY_RIGHT:
		select(selection, variant + 1)
	elif code == KEY_ENTER or code == KEY_KP_ENTER:
		send_selected()
	elif code == KEY_H:
		hotkeys.enabled = not hotkeys.enabled
	elif code == KEY_K:
		hotkeys.keyboard_visible = not hotkeys.keyboard_visible
	elif code == KEY_F5:
		reload()
	elif code == KEY_M and is_fallback():
		set_primary(MISSING_EVENT)
	elif code == KEY_X and is_fallback():
		set_primary(_existing_event())
	else:
		return false
	return true


# Next visible (filtered) entry in the given direction.
func _step(direction: int) -> int:
	if _visible_rows.is_empty():
		return selection
	var pos := _visible_rows.find(selection)
	if pos < 0:
		return _visible_rows[0]
	return _visible_rows[clampi(pos + direction, 0, _visible_rows.size() - 1)]


func _existing_event() -> String:
	for name in app_events:
		if name != "Start":
			return name
	return app_events[0] if not app_events.is_empty() else ""


func _send(sent: String, note: String) -> int:
	get_viewport().gui_release_focus()
	last_sent = sent
	last_result = WyvrnSDK.set_event_name(sent)
	_result_label.text = "Sent %s -> %s.  %s" % [sent, WyvrnSDK.get_result_name(last_result), note]
	print(_result_label.text)
	event_sent.emit(_result_label.text)
	return last_result


func _update_hint() -> void:
	if _hint_label == null:
		return
	if primary().is_empty():
		_hint_label.text = "Type a primary event name, or press Missing / Existing."
	elif primary_source().is_empty():
		_hint_label.text = "'%s' is in neither the app's config nor the generic library: the fallback you click should play." % primary()
	else:
		_hint_label.text = "'%s' is authored (in %s): it should play and the fallback you click is ignored." % [primary(), primary_source()]


func _apply_filter(text: String) -> void:
	_filter = text.strip_edges().to_lower()
	_visible_rows.clear()
	for i in _rows.size():
		var shown: bool = _filter.is_empty() or entries[i].label.to_lower().contains(_filter)
		for control in _rows[i]:
			control.visible = shown
		if shown:
			_visible_rows.append(i)
	if not _visible_rows.is_empty() and not selection in _visible_rows:
		select(_visible_rows[0], variant)


func _fill_grid() -> void:
	for child in _grid.get_children():
		_grid.remove_child(child)
		child.queue_free()
	_rows.clear()
	for i in entries.size():
		var entry = entries[i]
		var label := Label.new()
		label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		label.clip_text = true
		_grid.add_child(label)
		var row: Array = [label]
		for v in 3:
			var command: String = entry.command(v)
			var button := Button.new()
			button.text = GenericLibrary.VARIANT_NAMES[v]
			button.tooltip_text = command
			button.toggle_mode = true
			button.focus_mode = Control.FOCUS_NONE
			button.disabled = command.is_empty()
			button.custom_minimum_size = Vector2(80, 0)
			button.pressed.connect(func() -> void:
				select(i, v)
				send_selected())
			_grid.add_child(button)
			row.append(button)
		_rows.append(row)
	_apply_filter(_filter)
	_update_hint()


func _build() -> void:
	var title := Label.new()
	title.add_theme_font_size_override("font_size", 18)
	add_child(title)
	var subtitle := Label.new()
	subtitle.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	subtitle.modulate = Color(1, 1, 1, 0.7)
	add_child(subtitle)

	if is_fallback():
		title.text = "Fallback"
		subtitle.text = "set_event_name(\"<primary>;fallback=<event>\"). The primary is looked up in the app's config, then in the generic library; only if it is in neither does the fallback play."
		var primary_row := HBoxContainer.new()
		add_child(primary_row)
		var primary_label := Label.new()
		primary_label.text = "Primary event"
		primary_row.add_child(primary_label)
		_primary_edit = LineEdit.new()
		_primary_edit.text = MISSING_EVENT
		_primary_edit.custom_minimum_size = Vector2(260, 0)
		_primary_edit.text_changed.connect(func(_text: String) -> void: _update_hint())
		_primary_edit.text_submitted.connect(func(_text: String) -> void: _primary_edit.release_focus())
		primary_row.add_child(_primary_edit)
		_add_button(primary_row, "Missing (M)", func() -> void: set_primary(MISSING_EVENT))
		_add_button(primary_row, "Existing (X)", func() -> void: set_primary(_existing_event()))
		_add_button(primary_row, "Send primary alone", func() -> void:
			if not primary().is_empty():
				_send(hotkeys.apply(primary()), "The primary on its own."))
		_hint_label = Label.new()
		_hint_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		add_child(_hint_label)
	else:
		title.text = "Generic Library"
		subtitle.text = "WYVRN generic events (Razer Synapse GenericEvent config). They play on top of whichever app is initialized."

	add_child(hotkeys.make_row())

	var columns := HBoxContainer.new()
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	columns.add_theme_constant_override("separation", 16)
	add_child(columns)

	if is_fallback():
		var same := VBoxContainer.new()
		same.custom_minimum_size = Vector2(260, 0)
		columns.add_child(same)
		var same_title := Label.new()
		same_title.text = "Fallback: same config (%d events)" % app_events.size()
		same.add_child(same_title)
		var same_scroll := ScrollContainer.new()
		same_scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
		same.add_child(same_scroll)
		var same_list := VBoxContainer.new()
		same_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		same_scroll.add_child(same_list)
		for name in app_events:
			_add_button(same_list, name, fire_fallback.bind(name))

	var library := VBoxContainer.new()
	library.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	columns.add_child(library)
	var header := HBoxContainer.new()
	library.add_child(header)
	var library_title := Label.new()
	library_title.text = "Fallback: generic library" if is_fallback() else "Effects"
	header.add_child(library_title)
	_count_label = Label.new()
	_count_label.modulate = Color(1, 1, 1, 0.7)
	_count_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(_count_label)
	var filter := LineEdit.new()
	filter.placeholder_text = "Filter"
	filter.custom_minimum_size = Vector2(160, 0)
	filter.text_changed.connect(_apply_filter)
	filter.text_submitted.connect(func(_text: String) -> void: filter.release_focus())
	header.add_child(filter)
	_add_button(header, "Reload (F5)", reload)

	_scroll = ScrollContainer.new()
	_scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	library.add_child(_scroll)
	_grid = GridContainer.new()
	_grid.columns = 4
	_grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_scroll.add_child(_grid)

	_result_label = Label.new()
	_result_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_result_label.text = "Click a call, or select one with the arrow keys and press ENTER."
	add_child(_result_label)


func _add_button(parent: Control, text: String, action: Callable) -> Button:
	var button := Button.new()
	button.text = text
	button.focus_mode = Control.FOCUS_NONE
	button.alignment = HORIZONTAL_ALIGNMENT_LEFT
	button.pressed.connect(action)
	parent.add_child(button)
	return button
