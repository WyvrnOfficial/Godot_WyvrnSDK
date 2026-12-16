## The WYVRN generic library: the generic events ("@" commands) that Razer Synapse ships
## in its GenericEvent config. They play on top of whichever app is initialized, so a game
## can use them without authoring its own effects.
##
## parse() groups the @X, @X_Haptic and @X_Chroma commands of generic_library.txt into one
## entry with Normal, Haptic and Chroma calls, like the WYVRN Unity game sample.
extends RefCounted

const DEFAULT_PATH := "res://sample/generic_library.txt"

const NORMAL := 0
const HAPTIC := 1
const CHROMA := 2
const VARIANT_NAMES := ["Normal", "Haptic", "Chroma"]


## One generic effect. A command is "" when the library has no such variant.
class Entry:
	var label := ""
	var normal := ""
	var haptic := ""
	var chroma := ""

	func command(variant: int) -> String:
		match variant:
			HAPTIC:
				return haptic
			CHROMA:
				return chroma
		return normal

	func has_command(name: String) -> bool:
		return name != "" and (name == normal or name == haptic or name == chroma)


## Reads the library file. Returns an empty array when the file is missing.
static func load_file(path: String = DEFAULT_PATH) -> Array:
	if not FileAccess.file_exists(path):
		push_warning("Generic library file not found: %s" % path)
		return []
	return parse(FileAccess.get_file_as_string(path))


## Parses library text into Entry objects, in first-seen order.
static func parse(text: String) -> Array:
	var entries: Array = []
	var by_base := {}
	for raw in text.split("\n"):
		var line := raw.strip_edges()
		if line.is_empty() or line.begins_with("#") or line.begins_with(";") or line.begins_with("//"):
			continue
		if _is_directive(line):
			continue
		var base := line
		var variant := NORMAL
		if line.ends_with("_Haptic"):
			base = line.trim_suffix("_Haptic")
			variant = HAPTIC
		elif line.ends_with("_Chroma"):
			base = line.trim_suffix("_Chroma")
			variant = CHROMA
		var entry: Entry = by_base.get(base)
		if entry == null:
			entry = Entry.new()
			entry.label = base.lstrip("@")
			by_base[base] = entry
			entries.append(entry)
		match variant:
			HAPTIC:
				entry.haptic = line
			CHROMA:
				entry.chroma = line
			_:
				entry.normal = line
	return entries


## True when the name is one of the library's commands.
static func contains(entries: Array, name: String) -> bool:
	for entry in entries:
		if entry.has_command(name):
			return true
	return false


## "<primary>;fallback=<fallback>": Synapse plays the primary when the app's config or the
## generic library has it, and the fallback only when neither does.
static func fallback_event(primary: String, fallback: String) -> String:
	return "%s;fallback=%s" % [primary.strip_edges(), fallback]


static func _is_directive(line: String) -> bool:
	var eq := line.find("=")
	if eq <= 0:
		return false
	var key := line.left(eq).strip_edges().to_upper()
	return key in ["APP_NAME", "APPNAME", "TITLE", "NAME", "DESCRIPTION", "DESC"]
