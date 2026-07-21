using System;
using System.IO;
using System.Text.Json;

namespace SteelEditorSuite.Hub
{
	public class BuildSettings
	{
		public string? LastDistro { get; set; } = "Vanilla";
		public bool LastDebug { get; set; } = false;
		public bool LastVerbose { get; set; } = true;
		public bool LastForce { get; set; } = false;

		private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

		private string? _path;

		/// <summary>
		/// Loads build settings for the given project root.
		/// Falls back to defaults if no settings file exists yet.
		/// </summary>
		public static BuildSettings Load(string projectRoot)
		{
			string path = SettingsPath(projectRoot);

			try
			{
				if (File.Exists(path))
				{
					var json = File.ReadAllText(path);
					var settings = JsonSerializer.Deserialize<BuildSettings>(json, Options) ?? new BuildSettings();
					settings._path = path;
					return settings;
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Failed to load build settings: {ex.Message}");
			}

			return new BuildSettings { _path = path };
		}

		/// <summary>
		/// Saves current settings back to the project's .steel folder.
		/// </summary>
		public void Save()
		{
			if (_path == null) return;

			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
				File.WriteAllText(_path, JsonSerializer.Serialize(this, Options));
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Failed to save build settings: {ex.Message}");
			}
		}

		private static string SettingsPath(string projectRoot) =>
			Path.Combine(projectRoot, ".steel", "build_settings.json");
	}
}