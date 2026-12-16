// C# version of demo/sample/game_sample.gd for Godot .NET, using addons/wyvrnsdk_csharp.
// Attach to a Control node (see GameSampleCs.tscn).
//
// Hotkeys
//   Effects (like the C++ game sample):
//     UP / DOWN        select the previous / next effect and play it
//     0-9, numpad 0-9  type an effect number (1-15)
//     BACKSPACE        delete the last typed digit
//     ENTER            play the selected effect
//   Config events (like CSDK_WyvrnSDK_UnitTests):
//     Q idle, W unset_idle, E clear_idle, R play_animation, T play_animation_nointerrupt,
//     Y play_animation_loop, U play_animation_loop_nointerrupt, I stop_animation,
//     O stop_category, P stop_all
//   Fallback tests: F1-F8 run one test, F12 runs them all
//   Hotkeys parameters (all tabs; sent as "<event>;hotkeys=W,A,S,D[;hotkey_cooldown=N]"):
//     H  turn them on or off, K show the on-screen keyboard
//   PAGE UP / PAGE DOWN  switch between Effects, Generic Library and Fallback
//     (see GenericLibraryPanel.cs for the keys of those two tabs)
//   ESC  uninit and quit
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using WyvrnSDK;

public partial class GameSampleCs : Control
{
	// Same title and category as the WYVRN C++, Unity and Unreal game samples, so the
	// "Game Sample Application" configuration in Synapse applies.
	private const string AppTitle = "Game Sample: Application";
	private const int MaxEffect = 15;

	private static readonly Dictionary<Key, string> ConfigEvents = new()
	{
		{ Key.Q, "idle" },
		{ Key.W, "unset_idle" },
		{ Key.E, "clear_idle" },
		{ Key.R, "play_animation" },
		{ Key.T, "play_animation_nointerrupt" },
		{ Key.Y, "play_animation_loop" },
		{ Key.U, "play_animation_loop_nointerrupt" },
		{ Key.I, "stop_animation" },
		{ Key.O, "stop_category" },
		{ Key.P, "stop_all" },
	};

	private static readonly Key[] FallbackKeys = { Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8 };

	private APPINFOTYPE _appInfo;
	private FallbackTestsCs _fallbackTests;
	private int _selection;
	private string _typed = "";

	private Label _status;
	private Label _log;
	private Label _selectionLabel;
	private readonly List<Button> _effectButtons = new();
	private TextEdit _testOutput;
	private readonly HotkeySettings _hotkeys = new();
	private TabContainer _tabs;
	private GenericLibraryPanel _genericPanel;
	private GenericLibraryPanel _fallbackPanel;

	public HotkeySettings Hotkeys => _hotkeys;
	public TabContainer Tabs => _tabs;
	public GenericLibraryPanel GenericPanel => _genericPanel;
	public GenericLibraryPanel FallbackPanel => _fallbackPanel;

	public override void _Ready()
	{
		WyvrnAPI.LogError = message => GD.PushError(message);
		_appInfo = WyvrnAPI.CreateAppInfo(
			AppTitle,
			"A Godot .NET sample application using Razer WYVRN SDK",
			"Razer",
			"https://wyvrn.com",
			WyvrnAPI.CATEGORY_APP);
		_fallbackTests = new FallbackTestsCs(_appInfo);

		BuildUi();

		InitSdk();
	}

	private void InitSdk()
	{
		if (!WyvrnAPI.IsWyvrnSDKAvailable())
		{
			SetStatus($"WYVRN SDK not available (install Razer Synapse 4 and the Chroma App on Windows). Result: {WyvrnAPI.LastResult}");
			return;
		}

		APPINFOTYPE appInfo = _appInfo;
		int result = WyvrnAPI.CoreInitSDK(ref appInfo);
		if (result == RazerErrors.RZRESULT_SUCCESS)
		{
			SetStatus($"WYVRN SDK initialized as \"{AppTitle}\".");
			Send("Start", false);
		}
		else
		{
			SetStatus($"WYVRN SDK init failed: {result}");
		}
	}

	public override void _ExitTree()
	{
		WyvrnAPI.Shutdown();
	}

	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
		{
			return;
		}
		Key code = key.Keycode;
		int digit = Digit(code);
		int fallbackIndex = System.Array.IndexOf(FallbackKeys, code);

		if (code == Key.Escape)
		{
			WyvrnAPI.Shutdown();
			GetTree().Quit();
		}
		else if (code == Key.Pageup || code == Key.Pagedown)
		{
			int count = _tabs.GetTabCount();
			_tabs.CurrentTab = ((_tabs.CurrentTab + (code == Key.Pagedown ? 1 : -1)) % count + count) % count;
		}
		else if (_tabs.CurrentTab != 0)
		{
			GenericLibraryPanel panel = _tabs.CurrentTab == 1 ? _genericPanel : _fallbackPanel;
			if (!panel.HandleKey(code))
			{
				return;
			}
		}
		else if (code == Key.H)
		{
			_hotkeys.Enabled = !_hotkeys.Enabled;
		}
		else if (code == Key.K)
		{
			_hotkeys.KeyboardVisible = !_hotkeys.KeyboardVisible;
		}
		else if (code == Key.Up)
		{
			Select(Mathf.Max(_selection - 1, 1), true);
		}
		else if (code == Key.Down)
		{
			Select(Mathf.Min(_selection + 1, MaxEffect), true);
		}
		else if (code == Key.Enter || code == Key.KpEnter)
		{
			_typed = "";
			PlaySelection();
		}
		else if (code == Key.Backspace)
		{
			_typed = _typed.Length > 0 ? _typed[..^1] : "";
			Select(_typed.Length > 0 ? int.Parse(_typed) : _selection, false);
		}
		else if (digit >= 0)
		{
			_typed = (_typed + digit);
			if (_typed.Length > 2) _typed = _typed[^2..];
			int value = int.Parse(_typed);
			if (value > MaxEffect)
			{
				_typed = digit.ToString();
				value = digit;
			}
			Select(value, false);
		}
		else if (ConfigEvents.TryGetValue(code, out string eventName))
		{
			Send(eventName);
		}
		else if (fallbackIndex >= 0)
		{
			ShowTestOutput(_fallbackTests.Run(fallbackIndex));
		}
		else if (code == Key.F12)
		{
			ShowTestOutput(_fallbackTests.RunAll());
		}
		else
		{
			return;
		}
		GetViewport().SetInputAsHandled();
	}

	private static int Digit(Key code)
	{
		if (code >= Key.Key0 && code <= Key.Key9) return (int)(code - Key.Key0);
		if (code >= Key.Kp0 && code <= Key.Kp9) return (int)(code - Key.Kp0);
		return -1;
	}

	private void Select(int effect, bool play)
	{
		_selection = Mathf.Clamp(effect, 0, MaxEffect);
		for (int i = 0; i < _effectButtons.Count; i++)
		{
			_effectButtons[i].ButtonPressed = i + 1 == _selection;
		}
		string typed = _typed.Length > 0 ? $" (typed: {_typed})" : "";
		_selectionLabel.Text = _selection > 0 ? $"Selected: Effect{_selection} - press ENTER to play{typed}" : "Selected: (none)";
		if (play)
		{
			PlaySelection();
		}
	}

	private void PlaySelection()
	{
		if (_selection >= 1)
		{
			Send($"Effect{_selection}");
		}
	}

	/// <summary>Sends an event; with decorate, the hotkeys parameters are added when they are on.</summary>
	public void Send(string eventName, bool decorate = true)
	{
		if (decorate)
		{
			eventName = _hotkeys.Apply(eventName);
		}
		var timer = Stopwatch.StartNew();
		int result = WyvrnAPI.CoreSetEventName(eventName);
		_log.Text = $"Last event: {eventName} -> {result} ({timer.Elapsed.TotalMilliseconds:F3} ms)";
		GD.Print(_log.Text);
	}

	private void ShowTestOutput(List<string> lines)
	{
		string text = string.Join("\n", lines);
		_testOutput.Text = text;
		GD.Print(text);
		int pass = 0, fail = 0, info = 0, skip = 0;
		foreach (string line in lines)
		{
			if (line.StartsWith("[PASS]")) pass++;
			else if (line.StartsWith("[FAIL]")) fail++;
			else if (line.StartsWith("[INFO]")) info++;
			else if (line.StartsWith("[SKIP]")) skip++;
		}
		_log.Text = $"Fallback tests: {pass} passed, {fail} failed, {info} info, {skip} skipped";
	}

	private void SetStatus(string text)
	{
		_status.Text = text;
		GD.Print(text);
	}

	private void BuildUi()
	{
		var margin = new MarginContainer();
		margin.SetAnchorsPreset(LayoutPreset.FullRect);
		foreach (string side in new[] { "left", "right", "top", "bottom" })
		{
			margin.AddThemeConstantOverride("margin_" + side, 16);
		}
		AddChild(margin);

		var root = new VBoxContainer();
		margin.AddChild(root);

		var title = new Label { Text = $"WYVRN SDK for Godot .NET {WyvrnAPI.SdkVersion} - Game Sample" };
		title.AddThemeFontSizeOverride("font_size", 24);
		root.AddChild(title);

		_status = new Label();
		root.AddChild(_status);
		_status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		_log = new Label { Text = "Last event: (none)", TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
		root.AddChild(_log);

		_tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None };
		root.AddChild(_tabs);

		var columns = new HBoxContainer { Name = "Effects" };
		columns.AddThemeConstantOverride("separation", 24);
		_tabs.AddChild(columns);

		var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		columns.AddChild(left);

		AddHeader(left, "Effects (UP/DOWN, or type 1-15 + ENTER)");
		_selectionLabel = new Label();
		left.AddChild(_selectionLabel);
		var grid = new GridContainer { Columns = 5 };
		left.AddChild(grid);
		for (int i = 1; i <= MaxEffect; i++)
		{
			int effect = i;
			var button = new Button { Text = $"Effect{effect}", ToggleMode = true, FocusMode = FocusModeEnum.None };
			button.Pressed += () =>
			{
				_typed = "";
				Select(effect, true);
			};
			grid.AddChild(button);
			_effectButtons.Add(button);
		}

		AddHeader(left, "Config events");
		var events = new GridContainer { Columns = 2 };
		left.AddChild(events);
		foreach (var pair in ConfigEvents)
		{
			string eventName = pair.Value;
			var button = new Button
			{
				Text = $"{OS.GetKeycodeString(pair.Key)}  {eventName}",
				Alignment = HorizontalAlignment.Left,
				FocusMode = FocusModeEnum.None,
			};
			button.Pressed += () => Send(eventName);
			events.AddChild(button);
		}

		AddHeader(left, "Hotkeys parameters");
		left.AddChild(_hotkeys.MakeRow());

		var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		columns.AddChild(right);

		AddHeader(right, "Fallback tests");
		var tests = new GridContainer { Columns = 2 };
		right.AddChild(tests);
		for (int i = 0; i < _fallbackTests.Count; i++)
		{
			int index = i;
			var button = new Button
			{
				Text = $"F{index + 1}  {_fallbackTests.Name(index)}",
				Alignment = HorizontalAlignment.Left,
				FocusMode = FocusModeEnum.None,
			};
			button.Pressed += () => ShowTestOutput(_fallbackTests.Run(index));
			tests.AddChild(button);
		}
		var runAll = new Button { Text = "F12  Run all fallback tests", FocusMode = FocusModeEnum.None };
		runAll.Pressed += () => ShowTestOutput(_fallbackTests.RunAll());
		right.AddChild(runAll);

		_testOutput = new TextEdit
		{
			Editable = false,
			FocusMode = FocusModeEnum.None,
			PlaceholderText = "Fallback test results appear here.",
			SizeFlagsVertical = SizeFlags.ExpandFill,
		};
		right.AddChild(_testOutput);

		var appEvents = new[] { "Start" }.Concat(Enumerable.Range(1, MaxEffect).Select(i => $"Effect{i}")).ToArray();
		_genericPanel = AddPanel("Generic Library", GenericLibraryPanel.PanelMode.Generic, appEvents);
		_fallbackPanel = AddPanel("Fallback", GenericLibraryPanel.PanelMode.Fallback, appEvents);

		root.AddChild(new Label { Text = "PAGE UP / PAGE DOWN switch tab    H hotkeys on/off    K keyboard    ESC uninit and quit" });

		Select(0, false);
	}

	private GenericLibraryPanel AddPanel(string title, GenericLibraryPanel.PanelMode mode, string[] appEvents)
	{
		var panel = new GenericLibraryPanel { Name = title };
		panel.Setup(mode, _hotkeys, appEvents);
		panel.EventSent += text => _log.Text = "Last event: " + text;
		_tabs.AddChild(panel);
		return panel;
	}

	private static void AddHeader(Control parent, string text)
	{
		var label = new Label { Text = text };
		label.AddThemeFontSizeOverride("font_size", 18);
		parent.AddChild(label);
	}
}
