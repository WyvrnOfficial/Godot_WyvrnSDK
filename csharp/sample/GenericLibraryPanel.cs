// C# version of demo/sample/generic_library_panel.gd: the Generic Library and Fallback tabs
// of the sample scene, modeled on the WYVRN Unity game sample.
//
// Keys (when no text field has focus): UP / DOWN select an effect, LEFT / RIGHT select
// Normal / Haptic / Chroma, ENTER sends it, H toggles hotkeys, K the on-screen keyboard,
// F5 reloads the library. Fallback tab only: M sets a missing primary, X an existing one.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WyvrnSDK;

public partial class GenericLibraryPanel : VBoxContainer
{
	public enum PanelMode { Generic, Fallback }

	/// <summary>A primary event that no config has, so the fallback plays.</summary>
	public const string MissingEvent = "NotAuthored_Event";

	public event Action<string> EventSent;

	public PanelMode Mode { get; private set; }
	public string LibraryPath { get; set; } = GenericLibrary.DefaultPath;
	public string[] AppEvents { get; private set; } = Array.Empty<string>();
	public HotkeySettings Hotkeys { get; private set; }

	public List<GenericLibrary.Entry> Entries { get; private set; } = new();
	public int Selection { get; private set; }
	public int Variant { get; private set; } = GenericLibrary.Normal;
	public string LastSent { get; private set; } = "";
	public int LastResult { get; private set; }

	private string _filter = "";
	private readonly List<int> _visibleRows = new();
	private readonly List<(Label Label, Button[] Buttons)> _rows = new();
	private GridContainer _grid;
	private ScrollContainer _scroll;
	private Label _countLabel;
	private Label _resultLabel;
	private LineEdit _primaryEdit;
	private Label _hintLabel;

	public void Setup(PanelMode mode, HotkeySettings hotkeys, string[] appEvents)
	{
		Mode = mode;
		Hotkeys = hotkeys;
		AppEvents = appEvents;
	}

	public override void _Ready()
	{
		SizeFlagsVertical = SizeFlags.ExpandFill;
		Build();
		Reload();
	}

	public bool IsFallback => Mode == PanelMode.Fallback;

	public string Primary => _primaryEdit?.Text.Trim() ?? "";

	public void SetPrimary(string text)
	{
		_primaryEdit.Text = text;
		UpdateHint();
	}

	public void Reload()
	{
		if (FileAccess.FileExists(LibraryPath))
		{
			Entries = GenericLibrary.Parse(FileAccess.GetFileAsString(LibraryPath));
		}
		else
		{
			GD.PushWarning($"Generic library file not found: {LibraryPath}");
			Entries = new List<GenericLibrary.Entry>();
		}
		FillGrid();
		_countLabel.Text = $"{Entries.Count} effects - {LibraryPath.GetFile()}";
		Select(0, Variant);
	}

	public void Select(int index, int variant)
	{
		Selection = Math.Clamp(index, 0, Math.Max(Entries.Count - 1, 0));
		Variant = Math.Clamp(variant, GenericLibrary.Normal, GenericLibrary.Chroma);
		for (int i = 0; i < _rows.Count; i++)
		{
			bool selected = i == Selection;
			_rows[i].Label.Text = (selected ? "> " : "   ") + Entries[i].Label;
			for (int v = 0; v < 3; v++)
			{
				_rows[i].Buttons[v].ButtonPressed = selected && v == Variant;
			}
		}
		if (Selection < _rows.Count && _scroll != null && _rows[Selection].Label.IsVisibleInTree())
		{
			_scroll.EnsureControlVisible(_rows[Selection].Label);
		}
	}

	public int SendSelected()
	{
		if (Entries.Count == 0)
		{
			return RazerErrors.RZRESULT_INVALID_PARAMETER;
		}
		GenericLibrary.Entry entry = Entries[Selection];
		string command = entry.Command(Variant);
		if (command.Length == 0)
		{
			// The library has no such variant; use the first one it has.
			command = Enumerable.Range(0, 3).Select(entry.Command).FirstOrDefault(c => c.Length > 0) ?? "";
		}
		return IsFallback ? FireFallback(command) : Fire(command);
	}

	public int Fire(string command) => Send(Hotkeys.Apply(command), $"Played {command.TrimStart('@')}");

	public int FireFallback(string command)
	{
		if (Primary.Length == 0)
		{
			_resultLabel.Text = "Type a primary event name first (or press Missing / Existing).";
			return RazerErrors.RZRESULT_INVALID_PARAMETER;
		}
		return Send(Hotkeys.Apply(GenericLibrary.FallbackEvent(Primary, command)), "Expect: " + Expectation(command));
	}

	/// <summary>Where the primary is authored ("" when in neither the app's config nor the library).</summary>
	public string PrimarySource()
	{
		if (AppEvents.Contains(Primary)) return "the app's config";
		if (GenericLibrary.Contains(Entries, Primary)) return "the generic library";
		return "";
	}

	public string Expectation(string fallback)
	{
		string source = PrimarySource();
		return source.Length == 0
			? $"'{fallback}' plays (the primary is not authored)"
			: $"'{Primary}' plays and the fallback is ignored (the primary is in {source})";
	}

	/// <summary>Handles the tab's keys. Returns true when the key was used.</summary>
	public bool HandleKey(Key code)
	{
		switch (code)
		{
			case Key.Up: Select(Step(-1), Variant); break;
			case Key.Down: Select(Step(1), Variant); break;
			case Key.Left: Select(Selection, Variant - 1); break;
			case Key.Right: Select(Selection, Variant + 1); break;
			case Key.Enter or Key.KpEnter: SendSelected(); break;
			case Key.H: Hotkeys.Enabled = !Hotkeys.Enabled; break;
			case Key.K: Hotkeys.KeyboardVisible = !Hotkeys.KeyboardVisible; break;
			case Key.F5: Reload(); break;
			case Key.M when IsFallback: SetPrimary(MissingEvent); break;
			case Key.X when IsFallback: SetPrimary(ExistingEvent()); break;
			default: return false;
		}
		return true;
	}

	public void ApplyFilter(string text)
	{
		_filter = text.Trim().ToLowerInvariant();
		_visibleRows.Clear();
		for (int i = 0; i < _rows.Count; i++)
		{
			bool shown = _filter.Length == 0 || Entries[i].Label.ToLowerInvariant().Contains(_filter);
			_rows[i].Label.Visible = shown;
			foreach (Button button in _rows[i].Buttons) button.Visible = shown;
			if (shown) _visibleRows.Add(i);
		}
		if (_visibleRows.Count > 0 && !_visibleRows.Contains(Selection))
		{
			Select(_visibleRows[0], Variant);
		}
	}

	private int Step(int direction)
	{
		if (_visibleRows.Count == 0) return Selection;
		int pos = _visibleRows.IndexOf(Selection);
		if (pos < 0) return _visibleRows[0];
		return _visibleRows[Math.Clamp(pos + direction, 0, _visibleRows.Count - 1)];
	}

	private string ExistingEvent() => AppEvents.FirstOrDefault(e => e != "Start") ?? AppEvents.FirstOrDefault() ?? "";

	private int Send(string sent, string note)
	{
		GetViewport()?.GuiReleaseFocus();
		LastSent = sent;
		LastResult = WyvrnAPI.CoreSetEventName(sent);
		_resultLabel.Text = $"Sent {sent} -> {LastResult}.  {note}";
		GD.Print(_resultLabel.Text);
		EventSent?.Invoke(_resultLabel.Text);
		return LastResult;
	}

	private void UpdateHint()
	{
		if (_hintLabel == null) return;
		if (Primary.Length == 0)
			_hintLabel.Text = "Type a primary event name, or press Missing / Existing.";
		else if (PrimarySource().Length == 0)
			_hintLabel.Text = $"'{Primary}' is in neither the app's config nor the generic library: the fallback you click should play.";
		else
			_hintLabel.Text = $"'{Primary}' is authored (in {PrimarySource()}): it should play and the fallback you click is ignored.";
	}

	private void FillGrid()
	{
		foreach (Node child in _grid.GetChildren())
		{
			_grid.RemoveChild(child);
			child.QueueFree();
		}
		_rows.Clear();
		for (int i = 0; i < Entries.Count; i++)
		{
			int index = i;
			var label = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true };
			_grid.AddChild(label);
			var buttons = new Button[3];
			for (int v = 0; v < 3; v++)
			{
				int variant = v;
				string command = Entries[i].Command(v);
				var button = new Button
				{
					Text = GenericLibrary.VariantNames[v],
					TooltipText = command,
					ToggleMode = true,
					FocusMode = FocusModeEnum.None,
					Disabled = command.Length == 0,
					CustomMinimumSize = new Vector2(80, 0),
				};
				button.Pressed += () =>
				{
					Select(index, variant);
					SendSelected();
				};
				_grid.AddChild(button);
				buttons[v] = button;
			}
			_rows.Add((label, buttons));
		}
		ApplyFilter(_filter);
		UpdateHint();
	}

	private void Build()
	{
		var title = new Label();
		title.AddThemeFontSizeOverride("font_size", 18);
		AddChild(title);
		var subtitle = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) };
		AddChild(subtitle);

		if (IsFallback)
		{
			title.Text = "Fallback";
			subtitle.Text = "CoreSetEventName(\"<primary>;fallback=<event>\"). The primary is looked up in the app's config, then in the generic library; only if it is in neither does the fallback play.";
			var primaryRow = new HBoxContainer();
			AddChild(primaryRow);
			primaryRow.AddChild(new Label { Text = "Primary event" });
			_primaryEdit = new LineEdit { Text = MissingEvent, CustomMinimumSize = new Vector2(260, 0) };
			_primaryEdit.TextChanged += _ => UpdateHint();
			_primaryEdit.TextSubmitted += _ => _primaryEdit.ReleaseFocus();
			primaryRow.AddChild(_primaryEdit);
			AddButton(primaryRow, "Missing (M)", () => SetPrimary(MissingEvent));
			AddButton(primaryRow, "Existing (X)", () => SetPrimary(ExistingEvent()));
			AddButton(primaryRow, "Send primary alone", () =>
			{
				if (Primary.Length > 0) Send(Hotkeys.Apply(Primary), "The primary on its own.");
			});
			_hintLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
			AddChild(_hintLabel);
		}
		else
		{
			title.Text = "Generic Library";
			subtitle.Text = "WYVRN generic events (Razer Synapse GenericEvent config). They play on top of whichever app is initialized.";
		}

		AddChild(Hotkeys.MakeRow());

		var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
		columns.AddThemeConstantOverride("separation", 16);
		AddChild(columns);

		if (IsFallback)
		{
			var same = new VBoxContainer { CustomMinimumSize = new Vector2(260, 0) };
			columns.AddChild(same);
			same.AddChild(new Label { Text = $"Fallback: same config ({AppEvents.Length} events)" });
			var sameScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
			same.AddChild(sameScroll);
			var sameList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
			sameScroll.AddChild(sameList);
			foreach (string name in AppEvents)
			{
				AddButton(sameList, name, () => FireFallback(name));
			}
		}

		var library = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		columns.AddChild(library);
		var header = new HBoxContainer();
		library.AddChild(header);
		header.AddChild(new Label { Text = IsFallback ? "Fallback: generic library" : "Effects" });
		_countLabel = new Label { Modulate = new Color(1, 1, 1, 0.7f), SizeFlagsHorizontal = SizeFlags.ExpandFill };
		header.AddChild(_countLabel);
		var filter = new LineEdit { PlaceholderText = "Filter", CustomMinimumSize = new Vector2(160, 0) };
		filter.TextChanged += ApplyFilter;
		filter.TextSubmitted += _ => filter.ReleaseFocus();
		header.AddChild(filter);
		AddButton(header, "Reload (F5)", Reload);

		_scroll = new ScrollContainer
		{
			SizeFlagsVertical = SizeFlags.ExpandFill,
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
		};
		library.AddChild(_scroll);
		_grid = new GridContainer { Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		_scroll.AddChild(_grid);

		_resultLabel = new Label
		{
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			Text = "Click a call, or select one with the arrow keys and press ENTER.",
		};
		AddChild(_resultLabel);
	}

	private static void AddButton(Control parent, string text, Action action)
	{
		var button = new Button { Text = text, FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left };
		button.Pressed += action;
		parent.AddChild(button);
	}
}
