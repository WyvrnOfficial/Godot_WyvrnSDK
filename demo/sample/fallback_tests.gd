## Fallback tests for the sample scene. Each test checks that the SDK fails safely and
## recovers: calls before init, double init, unknown or empty events, invalid app info,
## uninit/re-init and the "Synapse not installed" path. Every test leaves the SDK in the
## state it found it in, so they can run while you test effects.
extends RefCounted

const UNKNOWN_EVENT := "WYVRN_Fallback_Unknown_Event"

## [name, method] pairs, in hotkey order (F1..F8).
const TESTS := [
	["Event before init is ignored", "_test_event_before_init"],
	["Double init is harmless", "_test_double_init"],
	["Unknown event name", "_test_unknown_event"],
	["Empty event name", "_test_empty_event"],
	["Long and Unicode event names", "_test_long_unicode_event"],
	["Invalid app info is rejected", "_test_invalid_app_info"],
	["Uninit twice, then re-init", "_test_uninit_twice"],
	["Synapse missing: calls are safe no-ops", "_test_not_available"],
]

var _app_info: WyvrnAppInfo


func _init(app_info: WyvrnAppInfo) -> void:
	_app_info = app_info


static func count() -> int:
	return TESTS.size()


static func test_name(index: int) -> String:
	return TESTS[index][0]


## Runs one test. Returns "PASS ...", "FAIL ..." or "INFO ..." (no expected result) lines.
func run(index: int) -> PackedStringArray:
	var lines: PackedStringArray = call(TESTS[index][1])
	var status := "PASS"
	for line in lines:
		if line.begins_with("FAIL"):
			status = "FAIL"
			break
		if line.begins_with("SKIP"):
			status = "SKIP"
		elif line.begins_with("INFO") and status == "PASS":
			status = "INFO"
	var result := PackedStringArray(["[%s] F%d %s" % [status, index + 1, TESTS[index][0]]])
	for line in lines:
		result.append("    " + line)
	return result


func run_all() -> PackedStringArray:
	var result := PackedStringArray()
	for i in TESTS.size():
		result.append_array(run(i))
	return result


# ----------------------------------------------------------------------------

func _expect(lines: PackedStringArray, what: String, expected: int, actual: int) -> void:
	var ok := expected == actual
	lines.append("%s %s: expected %s, got %s" % ["OK  " if ok else "FAIL", what,
		WyvrnSDK.get_result_name(expected), WyvrnSDK.get_result_name(actual)])


func _expect_bool(lines: PackedStringArray, what: String, expected: bool, actual: bool) -> void:
	lines.append("%s %s: expected %s, got %s" % ["OK  " if expected == actual else "FAIL", what, expected, actual])


func _info(lines: PackedStringArray, what: String, result: int) -> void:
	lines.append("INFO %s -> %s" % [what, WyvrnSDK.get_result_name(result)])


## Skips tests that need a working SDK.
func _require_available(lines: PackedStringArray) -> bool:
	if WyvrnSDK.is_available():
		return true
	lines.append("SKIP WYVRN SDK not available (%s)" % WyvrnSDK.get_result_name(WyvrnSDK.get_last_result()))
	return false


## Re-initializes if the test had to uninit.
func _restore(lines: PackedStringArray, was_initialized: bool) -> void:
	if was_initialized and not WyvrnSDK.is_initialized():
		_expect(lines, "re-init", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.init_sdk(_app_info))


func _test_event_before_init() -> PackedStringArray:
	var lines := PackedStringArray()
	if not _require_available(lines):
		return lines
	var was_initialized := WyvrnSDK.is_initialized()
	WyvrnSDK.uninit()
	_expect_bool(lines, "is_initialized after uninit", false, WyvrnSDK.is_initialized())
	_expect(lines, "set_event_name(\"Effect1\") while not initialized", WyvrnSDK.RZRESULT_INVALID, WyvrnSDK.set_event_name("Effect1"))
	_restore(lines, was_initialized)
	return lines


func _test_double_init() -> PackedStringArray:
	var lines := PackedStringArray()
	if not _require_available(lines):
		return lines
	_expect(lines, "init_sdk", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.init_sdk(_app_info))
	_expect(lines, "init_sdk again", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.init_sdk(_app_info))
	_expect_bool(lines, "is_initialized", true, WyvrnSDK.is_initialized())
	_expect(lines, "set_event_name(\"Effect1\") still works", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.set_event_name("Effect1"))
	return lines


func _test_unknown_event() -> PackedStringArray:
	var lines := PackedStringArray()
	if not _require_available(lines):
		return lines
	WyvrnSDK.init_sdk(_app_info)
	_info(lines, "set_event_name(\"%s\") (not in the config; nothing should play)" % UNKNOWN_EVENT, WyvrnSDK.set_event_name(UNKNOWN_EVENT))
	_expect_bool(lines, "still initialized", true, WyvrnSDK.is_initialized())
	_expect(lines, "set_event_name(\"Effect1\") afterwards", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.set_event_name("Effect1"))
	return lines


func _test_empty_event() -> PackedStringArray:
	var lines := PackedStringArray()
	if not _require_available(lines):
		return lines
	WyvrnSDK.init_sdk(_app_info)
	_info(lines, "set_event_name(\"\")", WyvrnSDK.set_event_name(""))
	_info(lines, "set_event_name(\" \")", WyvrnSDK.set_event_name(" "))
	_expect_bool(lines, "still initialized", true, WyvrnSDK.is_initialized())
	_expect(lines, "set_event_name(\"Effect1\") afterwards", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.set_event_name("Effect1"))
	return lines


func _test_long_unicode_event() -> PackedStringArray:
	var lines := PackedStringArray()
	if not _require_available(lines):
		return lines
	WyvrnSDK.init_sdk(_app_info)
	_info(lines, "set_event_name(2000 characters)", WyvrnSDK.set_event_name("E".repeat(2000)))
	_info(lines, "set_event_name(\"Ünïcödé 日本語 🎮\")", WyvrnSDK.set_event_name("Ünïcödé 日本語 🎮"))
	_expect(lines, "set_event_name(\"Effect1\") afterwards", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.set_event_name("Effect1"))
	return lines


func _test_invalid_app_info() -> PackedStringArray:
	var lines := PackedStringArray()
	var was_initialized := WyvrnSDK.is_initialized()
	# Errors about null app info and the category are expected in the Output panel.
	_expect(lines, "init_sdk(null)", WyvrnSDK.RZRESULT_INVALID_PARAMETER, WyvrnSDK.init_sdk(null))
	var bad := _app_info.duplicate() as WyvrnAppInfo
	bad.category = 7
	_expect(lines, "init_sdk(category = 7)", WyvrnSDK.RZRESULT_INVALID_PARAMETER, WyvrnSDK.init_sdk(bad))
	_expect_bool(lines, "initialized state unchanged", was_initialized, WyvrnSDK.is_initialized())
	return lines


func _test_uninit_twice() -> PackedStringArray:
	var lines := PackedStringArray()
	if not _require_available(lines):
		return lines
	var was_initialized := WyvrnSDK.is_initialized()
	WyvrnSDK.init_sdk(_app_info)
	_expect(lines, "uninit", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.uninit())
	_expect(lines, "uninit again (no-op)", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.uninit())
	_expect(lines, "re-init", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.init_sdk(_app_info))
	_expect(lines, "set_event_name(\"Effect1\") after re-init", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.set_event_name("Effect1"))
	if not was_initialized:
		WyvrnSDK.uninit()
	return lines


func _test_not_available() -> PackedStringArray:
	var lines := PackedStringArray()
	if WyvrnSDK.is_available():
		lines.append("SKIP Synapse is installed; uninstall it or run on another machine to test this path")
		return lines
	_expect_bool(lines, "is_initialized", false, WyvrnSDK.is_initialized())
	var result := WyvrnSDK.init_sdk(_app_info)
	lines.append("%s init_sdk -> %s" % ["OK  " if result in [WyvrnSDK.RZRESULT_DLL_NOT_FOUND, WyvrnSDK.RZRESULT_DLL_INVALID_SIGNATURE] else "FAIL", WyvrnSDK.get_result_name(result)])
	_expect(lines, "set_event_name(\"Effect1\")", WyvrnSDK.RZRESULT_INVALID, WyvrnSDK.set_event_name("Effect1"))
	_expect(lines, "uninit", WyvrnSDK.RZRESULT_SUCCESS, WyvrnSDK.uninit())
	return lines
