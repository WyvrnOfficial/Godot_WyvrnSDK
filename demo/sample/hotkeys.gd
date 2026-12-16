## WYVRN hotkeys parameters, shared by every tab of the sample scene, like the Hotkeys row
## of the WYVRN Unity game sample. When enabled, every event the sample sends is decorated
## as "<event>;hotkeys=W,A,S,D[;hotkey_cooldown=N]": Synapse then lights those keys for
## the event, and hotkey_cooldown sets how long (in ms) they stay lit.
extends RefCounted

signal changed

## Keys of the on-screen keyboard, like the Unity sample.
const KEYBOARD_ROWS := [
	["1", "2", "3", "4", "5", "6", "7", "8", "9", "0"],
	["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P"],
	["A", "S", "D", "F", "G", "H", "J", "K", "L"],
	["Z", "X", "C", "V", "B", "N", "M"],
	["Space"],
]

var enabled := false:
	set(value):
		if enabled != value:
			enabled = value
			changed.emit()
var keys := "W,A,S,D":
	set(value):
		if keys != value:
			keys = value
			changed.emit()
## Milliseconds as text; empty leaves hotkey_cooldown out of the event.
var cooldown := "":
	set(value):
		if cooldown != value:
			cooldown = value
			changed.emit()
var keyboard_visible := false:
	set(value):
		if keyboard_visible != value:
			keyboard_visible = value
			changed.emit()


## Returns the event with the hotkeys parameters, or the bare event when they are off or empty.
func apply(event_name: String) -> String:
	return build_event_string(event_name, enabled, keys, cooldown)


static func build_event_string(event_name: String, hotkeys_enabled: bool, hotkeys: String, hotkey_cooldown: String) -> String:
	if not hotkeys_enabled:
		return event_name
	var key_list := hotkeys.replace(" ", "").lstrip(",;").rstrip(",;")
	var cd := hotkey_cooldown.strip_edges()
	var result := event_name
	if not key_list.is_empty():
		result += ";hotkeys=" + key_list
	if not cd.is_empty():
		result += ";hotkey_cooldown=" + cd
	return result


func has_key(key: String) -> bool:
	return _key_list().has(key.to_upper())


## Adds the key to the list, or removes it when it is already there.
func toggle_key(key: String) -> void:
	var list := _key_list()
	var index := list.find(key.to_upper())
	var names := PackedStringArray()
	for i in list.size():
		if i != index:
			names.append(_display(list[i]))
	if index < 0:
		names.append(key)
	keys = ",".join(names)


func _key_list() -> PackedStringArray:
	var result := PackedStringArray()
	for part in keys.replace(" ", "").split(",", false):
		result.append(part.to_upper())
	return result


func _display(upper: String) -> String:
	return "Space" if upper == "SPACE" else upper


## Builds the Hotkeys row (toggle, keys, cooldown, keyboard) bound to these settings.
## Several rows can be bound to the same settings; they stay in sync.
func make_row() -> VBoxContainer:
	var box := VBoxContainer.new()
	var row := HBoxContainer.new()
	box.add_child(row)

	var toggle := CheckButton.new()
	toggle.text = "Hotkeys (H)"
	toggle.focus_mode = Control.FOCUS_NONE
	toggle.toggled.connect(func(on: bool) -> void: enabled = on)
	row.add_child(toggle)

	var keys_edit := LineEdit.new()
	keys_edit.custom_minimum_size = Vector2(160, 0)
	keys_edit.placeholder_text = "W,A,S,D"
	keys_edit.text_changed.connect(func(text: String) -> void: keys = text)
	keys_edit.text_submitted.connect(func(_text: String) -> void: keys_edit.release_focus())
	row.add_child(keys_edit)

	var cd_label := Label.new()
	cd_label.text = "cooldown"
	row.add_child(cd_label)
	var cd_edit := LineEdit.new()
	cd_edit.custom_minimum_size = Vector2(70, 0)
	cd_edit.placeholder_text = "frames"
	cd_edit.text_changed.connect(func(text: String) -> void: cooldown = text)
	cd_edit.text_submitted.connect(func(_text: String) -> void: cd_edit.release_focus())
	row.add_child(cd_edit)

	var keyboard_button := Button.new()
	keyboard_button.text = "Keyboard (K)"
	keyboard_button.toggle_mode = true
	keyboard_button.focus_mode = Control.FOCUS_NONE
	keyboard_button.toggled.connect(func(on: bool) -> void: keyboard_visible = on)
	row.add_child(keyboard_button)

	var preview := Label.new()
	preview.modulate = Color(1, 1, 1, 0.7)
	box.add_child(preview)

	var keyboard := VBoxContainer.new()
	box.add_child(keyboard)
	var key_buttons := {}
	for keys_row in KEYBOARD_ROWS:
		var line := HBoxContainer.new()
		keyboard.add_child(line)
		for key in keys_row:
			var button := Button.new()
			button.text = key
			button.toggle_mode = true
			button.focus_mode = Control.FOCUS_NONE
			button.custom_minimum_size = Vector2(120 if key == "Space" else 32, 30)
			button.pressed.connect(toggle_key.bind(key))
			line.add_child(button)
			key_buttons[key] = button
	var clear := Button.new()
	clear.text = "Clear"
	clear.focus_mode = Control.FOCUS_NONE
	clear.pressed.connect(func() -> void: keys = "")
	keyboard.get_child(keyboard.get_child_count() - 1).add_child(clear)

	var refresh := func() -> void:
		toggle.set_pressed_no_signal(enabled)
		keyboard_button.set_pressed_no_signal(keyboard_visible)
		if keys_edit.text != keys:
			keys_edit.text = keys
		if cd_edit.text != cooldown:
			cd_edit.text = cooldown
		keys_edit.editable = enabled
		cd_edit.editable = enabled
		preview.text = "-> " + (apply("<event>") if enabled else "<event>  (hotkeys off)")
		keyboard.visible = keyboard_visible
		for key in key_buttons:
			key_buttons[key].set_pressed_no_signal(has_key(key))
	changed.connect(refresh)
	box.tree_exiting.connect(func() -> void:
		if changed.is_connected(refresh):
			changed.disconnect(refresh))
	refresh.call()
	return box
