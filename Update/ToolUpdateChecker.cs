using SteelEditorSuite.Hub;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SteelEditorSuite.Update
{
	public enum ToolStatus
	{
		NotInstalled,
		UpToDate,
		UpdateAvailable,
		Checking,
		Updating,
		Error
	}

	public class ToolUpdateChecker
	{
		private static readonly HttpClient _client = new();

		private readonly string _projectRoot;
		private readonly string _toolName;
		private readonly ToolSection _tool;

		public ToolStatus Status { get; private set; } = ToolStatus.Checking;
		public string? RemoteVersion { get; private set; }
		public string? ErrorMessage { get; private set; }

		public event Action<ToolStatus>? StatusChanged;

		public ToolUpdateChecker(string projectRoot, string toolName, ToolSection tool)
		{
			_projectRoot = projectRoot;
			_toolName = toolName.ToLower();
			_tool = tool;
		}

		public string BinaryPath =>
			Path.Combine(_projectRoot, "tools", _toolName,
				OperatingSystem.IsWindows() ? $"{_tool.Binary}.exe" : _tool.Binary);

		public bool IsInstalled => File.Exists(BinaryPath);

		/// <summary>
		/// Checks GitHub for the latest version and updates Status accordingly.
		/// </summary>
		public async Task CheckAsync()
		{
			SetStatus(ToolStatus.Checking);

			if (!IsInstalled)
			{
				SetStatus(ToolStatus.NotInstalled);
				return;
			}

			try
			{
				string versionUrl = $"https://raw.githubusercontent.com/{_tool.Repo}/main/version.txt";
				var response = await _client.GetStringAsync(versionUrl);
				RemoteVersion = response.Trim();

				var remote = new Version(RemoteVersion);
				var current = new Version(_tool.Version);

				SetStatus(remote > current ? ToolStatus.UpdateAvailable : ToolStatus.UpToDate);
			}
			catch (Exception ex)
			{
				ErrorMessage = ex.Message;
				SetStatus(ToolStatus.Error);
			}
		}

		/// <summary>
		/// Downloads and installs the latest version of the tool, then updates the .steel file.
		/// </summary>
		public async Task UpdateAsync(Action<double>? onProgress = null)
		{
			if (RemoteVersion == null)
				throw new InvalidOperationException("CheckAsync must be called before UpdateAsync.");

			SetStatus(ToolStatus.Updating);

			try
			{
				string platform = OperatingSystem.IsWindows() ? "win-x64" : "linux-x64";
				string url = $"https://github.com/{_tool.Repo}/releases/download/v{RemoteVersion}/{_tool.Binary}-{platform}.zip";
				string toolDir = Path.Combine(_projectRoot, "tools", _toolName);
				string zipPath = Path.Combine(toolDir, "update.zip");

				Directory.CreateDirectory(toolDir);

				// Download with progress
				await DownloadWithProgressAsync(url, zipPath, onProgress);

				// Extract over existing install
				ZipFile.ExtractToDirectory(zipPath, toolDir, overwriteFiles: true);

				// Restore execute permissions on Linux
				if (!OperatingSystem.IsWindows())
				{
					try
					{
						File.SetUnixFileMode(BinaryPath,
							UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
							UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
							UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"Warning: could not set execute permissions: {ex.Message}");
					}
				}

				try { File.Delete(zipPath); } catch { }

				// Update the .steel file to reflect the new installed version
				UpdateSteelFile(RemoteVersion);

				SetStatus(ToolStatus.UpToDate);
			}
			catch (Exception ex)
			{
				ErrorMessage = ex.Message;
				SetStatus(ToolStatus.Error);
			}
		}

		/// <summary>
		/// Writes the new version back into the .steel project file for this tool's section.
		/// Uses regex to target only the correct [tools.<name>] block so other sections are untouched.
		/// </summary>
		private void UpdateSteelFile(string newVersion)
		{
			try
			{
				string[] steelFiles = Directory.GetFiles(_projectRoot, "*.steel");
				if (steelFiles.Length == 0) return;

				string path = steelFiles[0];
				string content = File.ReadAllText(path);

				// Match version = "x.x.x" specifically inside [tools.<toolname>] block
				string pattern = $@"(\[tools\.{_toolName}\][^\[]*?version\s*=\s*"")[^""]*("")";
				string replacement = $"${{1}}{newVersion}${{2}}";

				string updated = Regex.Replace(content, pattern, replacement, RegexOptions.Singleline);

				File.WriteAllText(path, updated);

				Debug.WriteLine($"Updated {_toolName} version to {newVersion} in .steel file.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to update .steel version for {_toolName}: {ex.Message}");
			}
		}

		private async Task DownloadWithProgressAsync(string url, string destPath, Action<double>? onProgress)
		{
			using var response = await _client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
			response.EnsureSuccessStatusCode();

			long? totalBytes = response.Content.Headers.ContentLength;

			using var contentStream = await response.Content.ReadAsStreamAsync();
			using var fileStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

			var buffer = new byte[8192];
			long bytesReceived = 0;
			int bytesRead;

			while ((bytesRead = await contentStream.ReadAsync(buffer)) > 0)
			{
				await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead));
				bytesReceived += bytesRead;

				if (totalBytes.HasValue)
					onProgress?.Invoke((double)bytesReceived / totalBytes.Value * 100.0);
			}
		}

		private void SetStatus(ToolStatus status)
		{
			Status = status;
			StatusChanged?.Invoke(status);
		}
	}
}