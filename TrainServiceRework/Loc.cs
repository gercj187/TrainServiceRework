// File: Loc.cs
//
// Translations of TrainServiceRework (rules: Grundregeln, section 5).
// - Texts live in Mods\TrainServiceRework\lang\<code>.json (one file per game language, en.json = reference).
// - The mod ALWAYS uses the game language; there is no own language setting.
// - Language logic runs only at mod start and when the game fires LocalizationManager.OnLocalizeEvent
//   (player changed and saved the language). T() is a plain dictionary lookup.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using I2.Loc;
using Newtonsoft.Json.Linq;

namespace TrainServiceRework
{
	public static class Loc
	{
		private static readonly Dictionary<string, Dictionary<string, string>> langs = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
		private static Dictionary<string, string> english = new Dictionary<string, string>();
		private static Dictionary<string, string> current = new Dictionary<string, string>();
		private static bool subscribed;

		/// <summary>Active language code (file name in lang\).</summary>
		public static string Code { get; private set; } = "";

		/// <summary>Fires only when the language really changed.</summary>
		public static event Action? LanguageChanged;

		/// <summary>All loaded language files (file code → texts) – used once to feed the game's I2 source.</summary>
		public static IReadOnlyDictionary<string, Dictionary<string, string>> Languages => langs;

		/// <summary>English texts (reference, contains every key).</summary>
		public static IReadOnlyDictionary<string, string> English => english;

		public static void Init(string modPath)
		{
			if (langs.Count == 0)
				LoadFiles(modPath);

			english = langs.TryGetValue("en", out var en) ? en : new Dictionary<string, string>();
			Refresh();

			if (!subscribed)
			{
				LocalizationManager.OnLocalizeEvent += Refresh;
				subscribed = true;
			}
		}

		public static void Shutdown()
		{
			if (subscribed)
			{
				LocalizationManager.OnLocalizeEvent -= Refresh;
				subscribed = false;
			}
		}

		/// <summary>Only from the I2 event (and once in Init / after the game loaded its languages) – never from Update/OnGUI.</summary>
		public static void Refresh()
		{
			string code = ResolveCode();

			if (code == Code)
				return;							// nothing changed → nothing to do

			Code = code;
			current = langs.TryGetValue(code, out var dict) ? dict : english;
			Main.Log("Language: " + code);
			LanguageChanged?.Invoke();
		}

		public static string T(string key)
		{
			if (current.TryGetValue(key, out var text))
				return text;
			if (english.TryGetValue(key, out var en))
				return en;
			return key;
		}

		public static string T(string key, params object[] args)
		{
			try { return string.Format(T(key), args); }
			catch (FormatException) { return T(key); }
		}

		// always the game language – no own mod language
		private static string ResolveCode()
		{
			string game = "";
			try { game = LocalizationManager.CurrentLanguageCode ?? ""; }
			catch { /* I2 not ready yet */ }

			return Map(game);
		}

		// game language code → file name in lang\ (only here, never in T())
		private static string Map(string game)
		{
			if (string.IsNullOrEmpty(game))
				return "en";
			string g = game.ToLowerInvariant();
			if (g.StartsWith("zh"))
				return g.Contains("tw") || g.Contains("hant") ? "zh-TW" : "zh-CN";
			if (g.StartsWith("pt"))
				return g.Contains("br") ? "pt-BR" : "pt-PT";
			if (g.StartsWith("nb") || g.StartsWith("nn"))
				return langs.ContainsKey("no") ? "no" : "en";	// I2 uses "nb" for Norwegian
			string two = g.Length >= 2 ? g.Substring(0, 2) : g;
			return langs.ContainsKey(two) ? two : "en";
		}

		private static void LoadFiles(string modPath)
		{
			string dir = Path.Combine(modPath, "lang");
			if (!Directory.Exists(dir))
			{
				Main.LogWarning("Language folder missing: " + dir + " – texts are shown as keys");
				return;
			}

			foreach (string file in Directory.GetFiles(dir, "*.json"))
			{
				try
				{
					string code = Path.GetFileNameWithoutExtension(file);
					string json = File.ReadAllText(file, new UTF8Encoding(false)).TrimStart('\uFEFF');
					var dict = new Dictionary<string, string>();
					foreach (var p in JObject.Parse(json).Properties())
						dict[p.Name] = p.Value.ToString();
					langs[code] = dict;
				}
				catch (Exception e)
				{
					Main.LogWarning("Language file failed: " + Path.GetFileName(file) + " – " + e.Message);
				}
			}

			Main.Log($"Language files loaded: {langs.Count}");
		}
	}
}
