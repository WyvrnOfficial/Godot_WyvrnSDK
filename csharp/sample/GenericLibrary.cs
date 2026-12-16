// The WYVRN generic library (see generic_library.gd): the generic events ("@" commands)
// that Razer Synapse ships in its GenericEvent config. Parse() groups the @X, @X_Haptic and
// @X_Chroma commands of generic_library.txt into one entry with Normal, Haptic and Chroma calls.
// No Godot types here, so it also builds outside Godot.
using System;
using System.Collections.Generic;
using System.Linq;

public static class GenericLibrary
{
	public const string DefaultPath = "res://sample_cs/generic_library.txt";
	public const int Normal = 0;
	public const int Haptic = 1;
	public const int Chroma = 2;
	public static readonly string[] VariantNames = { "Normal", "Haptic", "Chroma" };

	/// <summary>One generic effect. A command is "" when the library has no such variant.</summary>
	public sealed class Entry
	{
		public string Label = "";
		public string NormalCommand = "";
		public string HapticCommand = "";
		public string ChromaCommand = "";

		public string Command(int variant) => variant switch
		{
			Haptic => HapticCommand,
			Chroma => ChromaCommand,
			_ => NormalCommand,
		};

		public bool HasCommand(string name) =>
			!string.IsNullOrEmpty(name) && (name == NormalCommand || name == HapticCommand || name == ChromaCommand);
	}

	public static List<Entry> Parse(string text)
	{
		var entries = new List<Entry>();
		var byBase = new Dictionary<string, Entry>();
		foreach (string raw in text.Split('\n'))
		{
			string line = raw.Trim();
			if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';') || line.StartsWith("//") || IsDirective(line))
			{
				continue;
			}
			string baseId = line;
			int variant = Normal;
			if (line.EndsWith("_Haptic", StringComparison.Ordinal))
			{
				baseId = line[..^"_Haptic".Length];
				variant = Haptic;
			}
			else if (line.EndsWith("_Chroma", StringComparison.Ordinal))
			{
				baseId = line[..^"_Chroma".Length];
				variant = Chroma;
			}
			if (!byBase.TryGetValue(baseId, out Entry entry))
			{
				entry = new Entry { Label = baseId.TrimStart('@') };
				byBase[baseId] = entry;
				entries.Add(entry);
			}
			switch (variant)
			{
				case Haptic: entry.HapticCommand = line; break;
				case Chroma: entry.ChromaCommand = line; break;
				default: entry.NormalCommand = line; break;
			}
		}
		return entries;
	}

	public static bool Contains(IEnumerable<Entry> entries, string name) => entries.Any(e => e.HasCommand(name));

	/// <summary>"&lt;primary&gt;;fallback=&lt;fallback&gt;": the fallback plays only when neither the
	/// app's config nor the generic library has the primary.</summary>
	public static string FallbackEvent(string primary, string fallback) => $"{primary.Trim()};fallback={fallback}";

	/// <summary>"&lt;event&gt;;hotkeys=W,A,S,D[;hotkey_cooldown=N]", or the bare event when disabled.</summary>
	public static string WithHotkeys(string eventName, bool enabled, string keys, string cooldown)
	{
		if (!enabled) return eventName;
		string keyList = (keys ?? "").Replace(" ", "").Trim(',', ';');
		string cd = (cooldown ?? "").Trim();
		string result = eventName;
		if (keyList.Length > 0) result += ";hotkeys=" + keyList;
		if (cd.Length > 0) result += ";hotkey_cooldown=" + cd;
		return result;
	}

	private static bool IsDirective(string line)
	{
		int eq = line.IndexOf('=');
		if (eq <= 0) return false;
		string key = line[..eq].Trim().ToUpperInvariant();
		return key is "APP_NAME" or "APPNAME" or "TITLE" or "NAME" or "DESCRIPTION" or "DESC";
	}
}
