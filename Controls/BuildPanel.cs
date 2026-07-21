using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using SteelEditorSuite.Hub;
using SteelEditorSuite.Theme;
using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SteelEditorSuite.Controls
{
	public class BuildPanel : Grid
	{
		private readonly string _projectRoot;
		private readonly BuildSettings _settings;

		private TextBox? _console;
		private Border? _buildBtn;
		private TextBlock? _buildLabel;
		private TextBlock? _statusLabel;
		private bool _isBuilding = false;

		// Radio state
		private string _selectedDistro = "Vanilla";
		private Border? _distroVanilla;
		private Border? _distroSteam;
		private Border? _distroGog;
		private Border? _distroAll;

		// Toggle state
		private bool _debug = false;
		private bool _verbose = true;
		private bool _force = false;

		private Border? _debugBtn;
		private Border? _verboseBtn;
		private Border? _forceBtn;

		public BuildPanel(string projectRoot, BuildSettings settings)
		{
			_projectRoot = projectRoot;
			_settings = settings;

			// Restore persisted settings
			_selectedDistro = settings.LastDistro ?? "Vanilla";
			_debug = settings.LastDebug;
			_verbose = settings.LastVerbose;
			_force = settings.LastForce;

			RowDefinitions = new RowDefinitions("Auto, *, Auto");
			Background = HubTheme.WindowBackground;

			BuildTopStrip();
			BuildConsolePane();
			BuildBottomStrip();
		}

		// =====================================================================
		//  Top Strip — Distro + Toggles
		// =====================================================================

		private void BuildTopStrip()
		{
			var strip = new Border
			{
				Background = HubTheme.HeaderBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 0, 0, 1),
				Padding = new Thickness(12, 8)
			};

			var layout = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 16
			};

			// Distro group
			layout.Children.Add(SectionLabel("Distro"));

			_distroVanilla = RadioBtn("Vanilla", _selectedDistro == "Vanilla", () => SelectDistro("Vanilla"));
			_distroSteam = RadioBtn("Steam", _selectedDistro == "Steam", () => SelectDistro("Steam"));
			_distroGog = RadioBtn("GOG", _selectedDistro == "GOG", () => SelectDistro("GOG"));
			_distroAll = RadioBtn("All", _selectedDistro == "All", () => SelectDistro("All"));

			layout.Children.Add(_distroVanilla);
			layout.Children.Add(_distroSteam);
			layout.Children.Add(_distroGog);
			layout.Children.Add(_distroAll);

			// Divider
			layout.Children.Add(new Border
			{
				Width = 1,
				Background = HubTheme.BorderBrush,
				Margin = new Thickness(4, 0)
			});

			// Toggle group
			layout.Children.Add(SectionLabel("Mode"));

			_debugBtn = ToggleBtn("Debug", _debug, () => { _debug = !_debug; RefreshToggle(_debugBtn!, _debug); SaveSettings(); });
			_verboseBtn = ToggleBtn("Verbose", _verbose, () => { _verbose = !_verbose; RefreshToggle(_verboseBtn!, _verbose); SaveSettings(); });
			_forceBtn = ToggleBtn("Force", _force, () => { _force = !_force; RefreshToggle(_forceBtn!, _force); SaveSettings(); });

			layout.Children.Add(_debugBtn);
			layout.Children.Add(_verboseBtn);
			layout.Children.Add(_forceBtn);

			strip.Child = layout;
			Grid.SetRow(strip, 0);
			Children.Add(strip);
		}

		private void SelectDistro(string distro)
		{
			_selectedDistro = distro;

			RefreshRadio(_distroVanilla!, distro == "Vanilla");
			RefreshRadio(_distroSteam!, distro == "Steam");
			RefreshRadio(_distroGog!, distro == "GOG");
			RefreshRadio(_distroAll!, distro == "All");

			SaveSettings();
		}

		private static TextBlock SectionLabel(string text) => new TextBlock
		{
			Text = text,
			Foreground = HubTheme.TextMuted,
			FontSize = 11,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0, 0, 4, 0)
		};

		private static Border RadioBtn(string label, bool selected, Action onClick)
		{
			var btn = new Border
			{
				Background = selected ? HubTheme.ButtonHighlight : HubTheme.ButtonBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(1),
				CornerRadius = new CornerRadius(3),
				Padding = new Thickness(10, 4),
				Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
			};

			btn.Child = new TextBlock
			{
				Text = label,
				Foreground = HubTheme.TextPrimary,
				FontSize = 11,
				VerticalAlignment = VerticalAlignment.Center
			};

			btn.PointerPressed += (_, _) => onClick();
			return btn;
		}

		private static Border ToggleBtn(string label, bool active, Action onClick)
		{
			var btn = new Border
			{
				Background = active ? HubTheme.ButtonHighlight : HubTheme.ButtonBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(1),
				CornerRadius = new CornerRadius(3),
				Padding = new Thickness(10, 4),
				Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
			};

			btn.Child = new TextBlock
			{
				Text = label,
				Foreground = HubTheme.TextPrimary,
				FontSize = 11,
				VerticalAlignment = VerticalAlignment.Center
			};

			btn.PointerPressed += (_, _) => onClick();
			return btn;
		}

		private static void RefreshRadio(Border btn, bool selected) =>
			btn.Background = selected ? HubTheme.ButtonHighlight : HubTheme.ButtonBackground;

		private static void RefreshToggle(Border btn, bool active) =>
			btn.Background = active ? HubTheme.ButtonHighlight : HubTheme.ButtonBackground;

		// =====================================================================
		//  Console Pane
		// =====================================================================

		private void BuildConsolePane()
		{
			var scroll = new ScrollViewer
			{
				Background = HubTheme.ContainerBackground
			};

			_console = new TextBox
			{
				Background = HubTheme.ContainerBackground,
				Foreground = HubTheme.TextPrimary,
				FontFamily = new FontFamily("Cascadia Code, Consolas, Courier New, monospace"),
				FontSize = 12,
				IsReadOnly = true,
				AcceptsReturn = true,
				BorderThickness = new Thickness(0),
				Padding = new Thickness(12),
				TextWrapping = TextWrapping.Wrap,
				IsHitTestVisible = false
			};

			scroll.Content = _console;
			Grid.SetRow(scroll, 1);
			Children.Add(scroll);
		}

		private void AppendConsole(string text)
		{
			Dispatcher.UIThread.Post(() =>
			{
				_console!.Text += StripAnsi(text) + "\n";

				// Auto scroll to bottom
				if (_console.Parent is ScrollViewer sv)
					sv.ScrollToEnd();
			});
		}

		// Strip ANSI escape codes from Makefile output
		private static readonly Regex AnsiRegex = new(@"\x1B\[[0-9;]*[mK]", RegexOptions.Compiled);
		private static string StripAnsi(string input) => AnsiRegex.Replace(input, string.Empty);

		// =====================================================================
		//  Bottom Strip — Build Button + Status
		// =====================================================================

		private void BuildBottomStrip()
		{
			var strip = new Border
			{
				Background = HubTheme.HeaderBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 1, 0, 0),
				Padding = new Thickness(12, 8)
			};

			var layout = new Grid
			{
				ColumnDefinitions = new ColumnDefinitions("*, Auto, Auto")
			};

			// Status label
			_statusLabel = new TextBlock
			{
				Text = "Ready",
				Foreground = HubTheme.TextMuted,
				FontSize = 11,
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid.SetColumn(_statusLabel, 0);
			layout.Children.Add(_statusLabel);

			// Clear button
			var clearBtn = new Border
			{
				Background = HubTheme.ButtonBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(1),
				CornerRadius = new CornerRadius(3),
				Padding = new Thickness(12, 6),
				Margin = new Thickness(0, 0, 8, 0),
				Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
			};

			clearBtn.Child = new TextBlock
			{
				Text = "Clear",
				Foreground = HubTheme.TextPrimary,
				FontSize = 11,
				VerticalAlignment = VerticalAlignment.Center
			};

			clearBtn.PointerPressed += (_, _) =>
			{
				_console!.Text = string.Empty;
				SetStatus("Ready", HubTheme.TextMuted);
			};

			Grid.SetColumn(clearBtn, 1);
			layout.Children.Add(clearBtn);

			// Build button
			_buildBtn = new Border
			{
				Background = HubTheme.AccentHighlight,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(1),
				CornerRadius = new CornerRadius(3),
				Padding = new Thickness(20, 6),
				Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
			};

			_buildLabel = new TextBlock
			{
				Text = "Build",
				Foreground = HubTheme.TextPrimary,
				FontSize = 11,
				FontWeight = FontWeight.SemiBold,
				VerticalAlignment = VerticalAlignment.Center
			};

			_buildBtn.Child = _buildLabel;
			_buildBtn.PointerPressed += (_, _) => _ = RunBuildAsync();

			Grid.SetColumn(_buildBtn, 2);
			layout.Children.Add(_buildBtn);

			strip.Child = layout;
			Grid.SetRow(strip, 2);
			Children.Add(strip);
		}

		// =====================================================================
		//  Build Execution
		// =====================================================================

		private async Task RunBuildAsync()
		{
			if (_isBuilding) return;

			_isBuilding = true;
			_buildBtn!.Opacity = 0.5;
			_buildLabel!.Text = "Building...";
			_console!.Text = string.Empty;

			SetStatus("Building...", new SolidColorBrush(Color.Parse("#FFC107")));

			try
			{
				string makeArgs = BuildMakeArgs();

				string fileName;
				string arguments;

				if (OperatingSystem.IsWindows())
				{
					fileName = "wsl.exe";
					string wslPath = ConvertToWslPath(_projectRoot);
					arguments = $"--cd \"{wslPath}\" make {makeArgs}";
				}
				else
				{
					fileName = "make";
					arguments = makeArgs;
				}

				AppendConsole($"$ make {makeArgs}");
				AppendConsole(new string('─', 60));

				var psi = new ProcessStartInfo
				{
					FileName = fileName,
					Arguments = arguments,
					WorkingDirectory = OperatingSystem.IsWindows() ? null : _projectRoot,
					UseShellExecute = false,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					CreateNoWindow = true
				};

				using var process = new Process { StartInfo = psi };

				process.OutputDataReceived += (_, e) => { if (e.Data != null) AppendConsole(e.Data); };
				process.ErrorDataReceived += (_, e) => { if (e.Data != null) AppendConsole(e.Data); };

				process.Start();
				process.BeginOutputReadLine();
				process.BeginErrorReadLine();

				await process.WaitForExitAsync();

				AppendConsole(new string('─', 60));

				if (process.ExitCode == 0)
				{
					AppendConsole("✔ Build succeeded.");
					SetStatus("Build succeeded", new SolidColorBrush(Color.Parse("#28A745")));
				}
				else
				{
					AppendConsole($"✖ Build failed (exit code {process.ExitCode}).");
					SetStatus($"Build failed (exit {process.ExitCode})", new SolidColorBrush(Color.Parse("#DC3545")));
				}
			}
			catch (Exception ex)
			{
				AppendConsole($"✖ Failed to start build: {ex.Message}");
				SetStatus("Error", new SolidColorBrush(Color.Parse("#DC3545")));
			}
			finally
			{
				_isBuilding = false;
				_buildBtn!.Opacity = 1.0;
				_buildLabel!.Text = "Build";
			}
		}

		private string BuildMakeArgs()
		{
			var args = $"VERBOSE={(_verbose ? "true" : "false")} DEBUG={(_debug ? "true" : "false")} FORCE={(_force ? "true" : "false")}";

			if (_selectedDistro != "All")
				args += $" DISTROS={_selectedDistro}";

			return args;
		}

		private static string ConvertToWslPath(string windowsPath)
		{
			// C:\Users\... → /mnt/c/Users/...
			if (windowsPath.Length >= 2 && windowsPath[1] == ':')
			{
				char drive = char.ToLower(windowsPath[0]);
				string rest = windowsPath.Substring(2).Replace('\\', '/');
				return $"/mnt/{drive}{rest}";
			}

			return windowsPath.Replace('\\', '/');
		}

		private void SetStatus(string message, IBrush color)
		{
			Dispatcher.UIThread.Post(() =>
			{
				_statusLabel!.Text = message;
				_statusLabel!.Foreground = color;
			});
		}

		private void SaveSettings()
		{
			_settings.LastDistro = _selectedDistro;
			_settings.LastDebug = _debug;
			_settings.LastVerbose = _verbose;
			_settings.LastForce = _force;
			_settings.Save();
		}
	}
}