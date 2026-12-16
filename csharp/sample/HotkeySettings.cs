// WYVRN hotkeys parameters, shared by every tab of the C# sample scene (see hotkeys.gd).
// When enabled, every event the sample sends is decorated as
// "<event>;hotkeys=W,A,S,D[;hotkey_cooldown=N]".
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public sealed class HotkeySettings
{
	public static readonly string[][] KeyboardRows =
	{
		new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" },
		new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P" },
		new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L" },
		new[] { "Z", "X", "C", "V", "B", "N", "M" },
		new[] { "Space" },
	};

	public event Action Changed;

	private bool _enabled;
	private string _keys = "W,A,S,D";
	private string _cooldown = "";
	private bool _keyboardVisible;

	public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }
	public string Keys { get => _keys; set => Set(ref _keys, value ?? ""); }
	/// <summary>Milliseconds as text; empty leaves hotkey_cooldown out of the event.</summary>
	public string Cooldown { get => _cooldown; set => Set(ref _cooldown, value ?? ""); }
	public bool KeyboardVisible { get => _keyboardVisible; set => Set(ref _keyboardVisible, value); }

	private void Set<T>(ref T field, T value)
	{
		if (EqualityComparer<T>.Default.Equals(field, value)) return;
		field = value;
		Changed?.Invoke();
	}

	public string Apply(string eventName) => GenericLibrary.WithHotkeys(eventName, Enabled, Keys, Cooldown);

	private List<string> KeyList() =>
		Keys.Replace(" ", "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(k => k.ToUpperInvariant()).ToList();

	public bool HasKey(string key) => KeyList().Contains(key.ToUpperInvariant());

	public void ToggleKey(string key)
	{
		var list = KeyList();
		int index = list.IndexOf(key.ToUpperInvariant());
		var names = list.Where((_, i) => i != index).Select(k => k == "SPACE" ? "Space" : k).ToList();
		if (index < 0) names.Add(key);
		Keys = string.Join(",", names);
	}

	/// <summary>Builds the Hotkeys row (toggle, keys, cooldown, keyboard) bound to these settings.</summary>
	public VBoxContainer MakeRow()
	{
		var box = new VBoxContainer();
		var row = new HBoxContainer();
		box.AddChild(row);

		var toggle = new CheckButton { Text = "Hotkeys (H)", FocusMode = Control.FocusModeEnum.None };
		toggle.Toggled += on => Enabled = on;
		row.AddChild(toggle);

		var keysEdit = new LineEdit { CustomMinimumSize = new Vector2(160, 0), PlaceholderText = "W,A,S,D" };
		keysEdit.TextChanged += text => Keys = text;
		keysEdit.TextSubmitted += _ => keysEdit.ReleaseFocus();
		row.AddChild(keysEdit);

		row.AddChild(new Label { Text = "cooldown" });
		var cdEdit = new LineEdit { CustomMinimumSize = new Vector2(70, 0), PlaceholderText = "frames" };
		cdEdit.TextChanged += text => Cooldown = text;
		cdEdit.TextSubmitted += _ => cdEdit.ReleaseFocus();
		row.AddChild(cdEdit);

		var keyboardButton = new Button { Text = "Keyboard (K)", ToggleMode = true, FocusMode = Control.FocusModeEnum.None };
		keyboardButton.Toggled += on => KeyboardVisible = on;
		row.AddChild(keyboardButton);

		var preview = new Label { Modulate = new Color(1, 1, 1, 0.7f) };
		box.AddChild(preview);

		var keyboard = new VBoxContainer();
		box.AddChild(keyboard);
		var keyButtons = new Dictionary<string, Button>();
		HBoxContainer line = null;
		foreach (string[] keysRow in KeyboardRows)
		{
			line = new HBoxContainer();
			keyboard.AddChild(line);
			foreach (string key in keysRow)
			{
				var button = new Button
				{
					Text = key,
					ToggleMode = true,
					FocusMode = Control.FocusModeEnum.None,
					CustomMinimumSize = new Vector2(key == "Space" ? 120 : 32, 30),
				};
				button.Pressed += () => ToggleKey(key);
				line.AddChild(button);
				keyButtons[key] = button;
			}
		}
		var clear = new Button { Text = "Clear", FocusMode = Control.FocusModeEnum.None };
		clear.Pressed += () => Keys = "";
		line.AddChild(clear);

		void Refresh()
		{
			toggle.SetPressedNoSignal(Enabled);
			keyboardButton.SetPressedNoSignal(KeyboardVisible);
			if (keysEdit.Text != Keys) keysEdit.Text = Keys;
			if (cdEdit.Text != Cooldown) cdEdit.Text = Cooldown;
			keysEdit.Editable = Enabled;
			cdEdit.Editable = Enabled;
			preview.Text = "-> " + (Enabled ? Apply("<event>") : "<event>  (hotkeys off)");
			keyboard.Visible = KeyboardVisible;
			foreach (var pair in keyButtons) pair.Value.SetPressedNoSignal(HasKey(pair.Key));
		}
		Changed += Refresh;
		box.TreeExiting += () => Changed -= Refresh;
		Refresh();
		return box;
	}
}
