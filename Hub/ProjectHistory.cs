using System;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;
using Tomlyn;

namespace SteelEditorSuite.Hub
{
	public class ProjectHistoryIndex
	{
		public List<RecentProjectItem> RecentProjects { get; set; } = new();
	}

	public class RecentProjectItem
	{
		public string Name { get; set; } = string.Empty;
		public string SystemPath { get; set; } = string.Empty;
		public DateTime LastOpened { get; set; }
	}

	public static class ProjectHistoryManager
	{
		private static readonly string AppDirectory = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
			"SteelEditorSuite"
		);

		private static readonly string MasterTomlPath = Path.Combine(AppDirectory, "projects_index.toml");

		private static readonly TomlSerializerOptions SerializerOptions = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
		};

		public static ProjectHistoryIndex LoadHistory()
		{
			try
			{
				if (!File.Exists(MasterTomlPath))
				{
					return new ProjectHistoryIndex();
				}

				string tomlContent = File.ReadAllText(MasterTomlPath);
				return TomlSerializer.Deserialize<ProjectHistoryIndex>(tomlContent, SerializerOptions)
					   ?? new ProjectHistoryIndex();
			}
			catch
			{
				return new ProjectHistoryIndex();
			}
		}

		public static void RegisterProject(string projectName, string projectPath, int maxEntries = 10)
		{
			try
			{
				Directory.CreateDirectory(AppDirectory);

				ProjectHistoryIndex history = LoadHistory();

				history.RecentProjects.RemoveAll(p =>
					p.SystemPath.Equals(projectPath, StringComparison.OrdinalIgnoreCase));

				history.RecentProjects.Insert(0, new RecentProjectItem
				{
					Name = projectName,
					SystemPath = projectPath,
					LastOpened = DateTime.UtcNow
				});

				if (history.RecentProjects.Count > maxEntries)
				{
					history.RecentProjects = history.RecentProjects.Take(maxEntries).ToList();
				}

				string tomlOutputStr = TomlSerializer.Serialize(history, SerializerOptions);
				File.WriteAllText(MasterTomlPath, tomlOutputStr);
			}
			catch (Exception ex)
			{
				System.Diagnostics.Trace.WriteLine($"Failed to save history index: {ex.Message}");
			}
		}
	}
}
