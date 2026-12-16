// C# version of demo/sample/fallback_tests.gd. Each test checks that the SDK fails safely
// and recovers, and leaves the SDK in the state it found it in.
using System;
using System.Collections.Generic;
using WyvrnSDK;

public sealed class FallbackTestsCs
{
	private const string UnknownEvent = "WYVRN_Fallback_Unknown_Event";

	private readonly APPINFOTYPE _appInfo;
	private readonly (string Name, Func<List<string>> Run)[] _tests;

	public FallbackTestsCs(APPINFOTYPE appInfo)
	{
		_appInfo = appInfo;
		_tests = new (string, Func<List<string>>)[]
		{
			("Event before init is ignored", EventBeforeInit),
			("Double init is harmless", DoubleInit),
			("Unknown event name", UnknownEventName),
			("Empty event name", EmptyEventName),
			("Long and Unicode event names", LongUnicodeEventName),
			("Invalid app info is rejected", InvalidAppInfo),
			("Uninit twice, then re-init", UninitTwice),
			("Synapse missing: calls are safe no-ops", NotAvailable),
		};
	}

	public int Count => _tests.Length;

	public string Name(int index) => _tests[index].Name;

	public List<string> Run(int index)
	{
		List<string> lines = _tests[index].Run();
		string status = "PASS";
		foreach (string line in lines)
		{
			if (line.StartsWith("FAIL")) { status = "FAIL"; break; }
			if (line.StartsWith("SKIP")) status = "SKIP";
			else if (line.StartsWith("INFO") && status == "PASS") status = "INFO";
		}
		var result = new List<string> { $"[{status}] F{index + 1} {Name(index)}" };
		foreach (string line in lines) result.Add("    " + line);
		return result;
	}

	public List<string> RunAll()
	{
		var result = new List<string>();
		for (int i = 0; i < _tests.Length; i++) result.AddRange(Run(i));
		return result;
	}

	private int Init()
	{
		APPINFOTYPE info = _appInfo;
		return WyvrnAPI.CoreInitSDK(ref info);
	}

	private static void Expect(List<string> lines, string what, int expected, int actual) =>
		lines.Add($"{(expected == actual ? "OK  " : "FAIL")} {what}: expected {expected}, got {actual}");

	private static void ExpectBool(List<string> lines, string what, bool expected, bool actual) =>
		lines.Add($"{(expected == actual ? "OK  " : "FAIL")} {what}: expected {expected}, got {actual}");

	private static void Info(List<string> lines, string what, int result) => lines.Add($"INFO {what} -> {result}");

	private static bool RequireAvailable(List<string> lines)
	{
		if (WyvrnAPI.IsWyvrnSDKAvailable()) return true;
		lines.Add($"SKIP WYVRN SDK not available ({WyvrnAPI.LastResult})");
		return false;
	}

	private void Restore(List<string> lines, bool wasInitialized)
	{
		if (wasInitialized && !WyvrnAPI.IsInitialized())
			Expect(lines, "re-init", RazerErrors.RZRESULT_SUCCESS, Init());
	}

	private List<string> EventBeforeInit()
	{
		var lines = new List<string>();
		if (!RequireAvailable(lines)) return lines;
		bool wasInitialized = WyvrnAPI.IsInitialized();
		WyvrnAPI.CoreUnInit();
		ExpectBool(lines, "IsInitialized after uninit", false, WyvrnAPI.IsInitialized());
		Expect(lines, "CoreSetEventName(\"Effect1\") while not initialized", RazerErrors.RZRESULT_INVALID, WyvrnAPI.CoreSetEventName("Effect1"));
		Restore(lines, wasInitialized);
		return lines;
	}

	private List<string> DoubleInit()
	{
		var lines = new List<string>();
		if (!RequireAvailable(lines)) return lines;
		Expect(lines, "CoreInitSDK", RazerErrors.RZRESULT_SUCCESS, Init());
		Expect(lines, "CoreInitSDK again", RazerErrors.RZRESULT_SUCCESS, Init());
		ExpectBool(lines, "IsInitialized", true, WyvrnAPI.IsInitialized());
		Expect(lines, "CoreSetEventName(\"Effect1\") still works", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreSetEventName("Effect1"));
		return lines;
	}

	private List<string> UnknownEventName()
	{
		var lines = new List<string>();
		if (!RequireAvailable(lines)) return lines;
		Init();
		Info(lines, $"CoreSetEventName(\"{UnknownEvent}\") (not in the config; nothing should play)", WyvrnAPI.CoreSetEventName(UnknownEvent));
		ExpectBool(lines, "still initialized", true, WyvrnAPI.IsInitialized());
		Expect(lines, "CoreSetEventName(\"Effect1\") afterwards", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreSetEventName("Effect1"));
		return lines;
	}

	private List<string> EmptyEventName()
	{
		var lines = new List<string>();
		if (!RequireAvailable(lines)) return lines;
		Init();
		Info(lines, "CoreSetEventName(\"\")", WyvrnAPI.CoreSetEventName(""));
		Info(lines, "CoreSetEventName(\" \")", WyvrnAPI.CoreSetEventName(" "));
		Expect(lines, "CoreSetEventName(null)", RazerErrors.RZRESULT_INVALID_PARAMETER, WyvrnAPI.CoreSetEventName(null));
		ExpectBool(lines, "still initialized", true, WyvrnAPI.IsInitialized());
		Expect(lines, "CoreSetEventName(\"Effect1\") afterwards", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreSetEventName("Effect1"));
		return lines;
	}

	private List<string> LongUnicodeEventName()
	{
		var lines = new List<string>();
		if (!RequireAvailable(lines)) return lines;
		Init();
		Info(lines, "CoreSetEventName(2000 characters)", WyvrnAPI.CoreSetEventName(new string('E', 2000)));
		Info(lines, "CoreSetEventName(\"Ünïcödé 日本語 🎮\")", WyvrnAPI.CoreSetEventName("Ünïcödé 日本語 🎮"));
		Expect(lines, "CoreSetEventName(\"Effect1\") afterwards", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreSetEventName("Effect1"));
		return lines;
	}

	private List<string> InvalidAppInfo()
	{
		var lines = new List<string>();
		bool wasInitialized = WyvrnAPI.IsInitialized();
		APPINFOTYPE bad = _appInfo;
		bad.Category = 7;
		Expect(lines, "CoreInitSDK(Category = 7)", RazerErrors.RZRESULT_INVALID_PARAMETER, WyvrnAPI.CoreInitSDK(ref bad));
		ExpectBool(lines, "initialized state unchanged", wasInitialized, WyvrnAPI.IsInitialized());
		return lines;
	}

	private List<string> UninitTwice()
	{
		var lines = new List<string>();
		if (!RequireAvailable(lines)) return lines;
		bool wasInitialized = WyvrnAPI.IsInitialized();
		Init();
		Expect(lines, "CoreUnInit", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreUnInit());
		Expect(lines, "CoreUnInit again (no-op)", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreUnInit());
		Expect(lines, "re-init", RazerErrors.RZRESULT_SUCCESS, Init());
		Expect(lines, "CoreSetEventName(\"Effect1\") after re-init", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreSetEventName("Effect1"));
		if (!wasInitialized) WyvrnAPI.CoreUnInit();
		return lines;
	}

	private List<string> NotAvailable()
	{
		var lines = new List<string>();
		if (WyvrnAPI.IsWyvrnSDKAvailable())
		{
			lines.Add("SKIP Synapse is installed; uninstall it or run on another machine to test this path");
			return lines;
		}
		ExpectBool(lines, "IsInitialized", false, WyvrnAPI.IsInitialized());
		int result = Init();
		bool ok = result == RazerErrors.RZRESULT_DLL_NOT_FOUND || result == RazerErrors.RZRESULT_DLL_INVALID_SIGNATURE;
		lines.Add($"{(ok ? "OK  " : "FAIL")} CoreInitSDK -> {result}");
		Expect(lines, "CoreSetEventName(\"Effect1\")", RazerErrors.RZRESULT_INVALID, WyvrnAPI.CoreSetEventName("Effect1"));
		Expect(lines, "CoreUnInit", RazerErrors.RZRESULT_SUCCESS, WyvrnAPI.CoreUnInit());
		return lines;
	}
}
