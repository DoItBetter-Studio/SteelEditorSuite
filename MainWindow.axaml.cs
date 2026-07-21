using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using SteelEditorSuite.Controls;
using SteelEditorSuite.Hub;
using SteelEditorSuite.Theme;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Tomlyn;

namespace SteelEditorSuite
{
	public partial class MainWindow : Window
	{
		private Grid? _mainRoot;
		private Border? _titleBar;
		private Grid? _content;
		private TextBlock? _titleBlock;

		// Main content area panels
		private Border? _sideBar;
		private StackPanel? _projectList;
		private Grid? _mainPanel;

		private string _rootPath = string.Empty;
		private Config? _activeConfig;

		public MainWindow()
		{
			Title = "Steel Editor Suite";
			Width = 1100;
			Height = 700;
			MinWidth = 800;
			MinHeight = 500;
			CanResize = true;
			WindowDecorations = WindowDecorations.BorderOnly;
			ExtendClientAreaToDecorationsHint = true;
			Background = HubTheme.WindowBackground;

			_mainRoot = new Grid
			{
				RowDefinitions = new RowDefinitions("32, *")
			};

			InitializeTitleBar();
			InitializeUI();

			_mainRoot.Children.Add(_titleBar!);
			_mainRoot.Children.Add(_content!);

			Grid.SetRow(_titleBar!, 0);
			Grid.SetRow(_content!, 1);

			Content = _mainRoot;
		}

		private void InitializeTitleBar()
		{
			var platformSettings = Application.Current?.PlatformSettings;
			var accentColor = platformSettings?.GetColorValues().AccentColor1 ?? Color.Parse("#D2D2D2");
			var accentBrush = new SolidColorBrush(accentColor);

			_titleBar = new Border { Background = accentBrush };

			var chromeLayout = new Grid();
			chromeLayout.ColumnDefinitions.Add(new ColumnDefinition(28, GridUnitType.Pixel));
			chromeLayout.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
			chromeLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

			// Title spans full width for true center
			var titleArea = new Border
			{
				Background = Brushes.Transparent,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				VerticalAlignment = VerticalAlignment.Stretch,
			};

			_titleBlock = new TextBlock
			{
				Text = "Steel Editor Suite",
				Foreground = HubTheme.TextPrimary,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				IsHitTestVisible = false
			};

			titleArea.Child = _titleBlock;

			titleArea.PointerPressed += (_, e) =>
			{
				if (e.GetCurrentPoint(titleArea).Properties.IsLeftButtonPressed)
					BeginMoveDrag(e);
			};

			WindowDecorationProperties.SetElementRole(titleArea, WindowDecorationsElementRole.TitleBar);

			Grid.SetColumn(titleArea, 0);
			Grid.SetColumnSpan(titleArea, 3);
			chromeLayout.Children.Add(titleArea);

			// Icon
			Icon = HubTheme.Icon;
			var icon = new Image
			{
				Source = HubTheme.WindowBitmap,
				Width = 20,
				Height = 20,
				Margin = new Thickness(4, 0, 4, 0),
				VerticalAlignment = VerticalAlignment.Center,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			Grid.SetColumn(icon, 0);
			chromeLayout.Children.Add(icon);

			// Window controls
			var controls = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				HorizontalAlignment = HorizontalAlignment.Right
			};
			Grid.SetColumn(controls, 2);

			controls.Children.Add(MakeChromeButton("🗕", () => WindowState = WindowState.Minimized));
			controls.Children.Add(MakeChromeButton("🗖", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized));
			controls.Children.Add(MakeChromeButton("✕", Close));

			chromeLayout.Children.Add(controls);
			_titleBar.Child = chromeLayout;

			if (platformSettings != null)
			{
				platformSettings.ColorValuesChanged += (_, e) =>
				{
					_titleBar.Background = new SolidColorBrush(e.AccentColor1);
				};
			}
		}

		private static Button MakeChromeButton(string content, Action onClick)
		{
			var btn = new Button
			{
				Content = content,
				Width = 40,
				Background = Brushes.Transparent,
				VerticalAlignment = VerticalAlignment.Stretch,
				HorizontalContentAlignment = HorizontalAlignment.Center,
				VerticalContentAlignment = VerticalAlignment.Center,
				CornerRadius = new CornerRadius(0)
			};
			btn.Click += (_, _) => onClick();
			return btn;
		}

		private void InitializeUI()
		{
			_content = new Grid
			{
				Background = HubTheme.WindowBackground,
				ColumnDefinitions =
				{
					new ColumnDefinition(220, GridUnitType.Pixel),
					new ColumnDefinition(GridLength.Star)
				}
			};

			BuildSidebar();
			BuildMainPanel();

			_content.Children.Add(_sideBar!);
			_content.Children.Add(_mainPanel!);

			Grid.SetColumn(_sideBar!, 0);
			Grid.SetColumn(_mainPanel!, 1);
		}

		private void BuildSidebar()
		{
			_sideBar = new Border
			{
				Background = HubTheme.ContainerBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 0, 1, 0)
			};

			var sideGrid = new Grid
			{
				RowDefinitions = new RowDefinitions("Auto, *, Auto")
			};

			// Sidebar header
			var sideHeader = new Border
			{
				Background = HubTheme.HeaderBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 0, 0, 1),
				Padding = new Thickness(12, 10)
			};

			sideHeader.Child = new TextBlock
			{
				Text = "Projects",
				Foreground = HubTheme.TextMuted,
				FontSize = HubTheme.HeaderFontSize,
				FontWeight = FontWeight.SemiBold
			};

			Grid.SetRow(sideHeader, 0);
			sideGrid.Children.Add(sideHeader);

			// Project list
			_projectList = new StackPanel();
			var scroll = new ScrollViewer
			{
				Content = _projectList,
				Padding = new Thickness(0, 4)
			};

			Grid.SetRow(scroll, 1);
			sideGrid.Children.Add(scroll);

			// Load recent projects
			var history = ProjectHistoryManager.LoadHistory();
			foreach (var project in history.RecentProjects)
			{
				var p = project; // capture
				AddProjectButton(p.Name, p.SystemPath);
			}

			// Select Project button
			var selectBtn = new Button
			{
				Content = "Open Project",
				Margin = new Thickness(10, 8),
				Background = HubTheme.ButtonBackground,
				Foreground = HubTheme.TextPrimary,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(1)
			};
			selectBtn.Click += async (_, _) =>
			{
				var result = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
				{
					AllowMultiple = false,
					Title = "Select Project Folder"
				});

				if (result.Count > 0)
					await LoadProject(result[0].Path.LocalPath);
			};

			Grid.SetRow(selectBtn, 2);
			sideGrid.Children.Add(selectBtn);

			_sideBar.Child = sideGrid;
		}

		private void AddProjectButton(string name, string path)
		{
			var btn = new Button
			{
				Content = name,
				Background = Brushes.Transparent,
				Foreground = HubTheme.TextPrimary,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				HorizontalContentAlignment = HorizontalAlignment.Left,
				BorderThickness = new Thickness(0),
				Padding = new Thickness(12, 8),
				CornerRadius = new CornerRadius(0),
				FontSize = 12
			};
			btn.Click += async (_, _) => await LoadProject(path);
			_projectList!.Children.Add(btn);
		}

		private void BuildMainPanel()
		{
			_mainPanel = new Grid
			{
				Background = HubTheme.WindowBackground
			};

			ShowEmptyState();
		}

		private void ShowEmptyState()
		{
			_mainPanel!.Children.Clear();

			var stack = new StackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Spacing = 8
			};

			stack.Children.Add(new TextBlock
			{
				Text = "No project open",
				Foreground = HubTheme.TextPrimary,
				FontSize = 18,
				FontWeight = FontWeight.SemiBold,
				HorizontalAlignment = HorizontalAlignment.Center
			});

			stack.Children.Add(new TextBlock
			{
				Text = "Open a project folder containing a .steel file to get started.",
				Foreground = HubTheme.TextMuted,
				FontSize = 12,
				HorizontalAlignment = HorizontalAlignment.Center
			});

			_mainPanel.Children.Add(stack);
		}

		private void ShowProjectView(Config config)
		{
			_mainPanel!.Children.Clear();

			var root = new Grid
			{
				RowDefinitions = new RowDefinitions("Auto, Auto, *, *")
			};

			// Project header
			var header = new Border
			{
				Background = HubTheme.HeaderBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 0, 0, 1),
				Padding = new Thickness(20, 14)
			};

			var headerContent = new Grid
			{
				ColumnDefinitions = new ColumnDefinitions("*, Auto")
			};

			var projectInfo = new StackPanel { Spacing = 2 };

			projectInfo.Children.Add(new TextBlock
			{
				Text = config.Project.Name,
				Foreground = HubTheme.TextPrimary,
				FontSize = 16,
				FontWeight = FontWeight.SemiBold
			});

			projectInfo.Children.Add(new TextBlock
			{
				Text = $"v{config.Project.Version}  ·  {config.Project.Engine}",
				Foreground = HubTheme.TextMuted,
				FontSize = 11
			});

			Grid.SetColumn(projectInfo, 0);
			headerContent.Children.Add(projectInfo);

			// VS Code button in header
			var vsCodeBtn = new Button
			{
				Content = "Open in VS Code",
				Background = HubTheme.ButtonBackground,
				Foreground = HubTheme.TextPrimary,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(1),
				Padding = new Thickness(12, 6),
				VerticalAlignment = VerticalAlignment.Center
			};
			vsCodeBtn.Click += (_, _) =>
			{
				try
				{
					Process.Start(new ProcessStartInfo
					{
						FileName = "code",
						Arguments = $"\"{_rootPath}\"",
						UseShellExecute = true
					});
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"Failed to open VS Code: {ex.Message}");
				}
			};

			Grid.SetColumn(vsCodeBtn, 1);
			headerContent.Children.Add(vsCodeBtn);
			header.Child = headerContent;
			Grid.SetRow(header, 0);
			root.Children.Add(header);

			// Tools section label
			var toolsLabel = new Border
			{
				Padding = new Thickness(20, 10),
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 0, 0, 1)
			};

			toolsLabel.Child = new TextBlock
			{
				Text = "Tools",
				Foreground = HubTheme.TextMuted,
				FontSize = HubTheme.HeaderFontSize,
				FontWeight = FontWeight.SemiBold
			};

			Grid.SetRow(toolsLabel, 1);
			root.Children.Add(toolsLabel);

			// Tool cards
			var cardScroll = new ScrollViewer();
			var cardWrap = new WrapPanel
			{
				Margin = new Thickness(12),
				Orientation = Orientation.Horizontal
			};

			foreach (var (key, tool) in config.Tools)
			{
				bool show = key.ToLower() switch
				{
					"mapper" => config.Hub.ShowMapper,
					"echo" => config.Hub.ShowEcho,
					"forge" => config.Hub.ShowForge,
					"pigment" => config.Hub.ShowPigment,
					"atlas" => config.Hub.ShowAtlas,
					_ => true
				};

				if (show)
				{
					string displayName = char.ToUpper(key[0]) + key[1..];
					cardWrap.Children.Add(new ToolCard(displayName, tool, _rootPath));
				}
			}

			cardScroll.Content = cardWrap;
			Grid.SetRow(cardScroll, 2);
			root.Children.Add(cardScroll);

			var buildSettings = BuildSettings.Load(_rootPath);
			var buildPanel = new BuildPanel(_rootPath, buildSettings);

			Grid.SetRow(buildPanel, 3);
			root.Children.Add(buildPanel);

			_mainPanel.Children.Add(root);
		}

		private async System.Threading.Tasks.Task LoadProject(string path)
		{
			if (!Directory.Exists(path))
				return;

			string[] steelFiles = Directory.GetFiles(path, "*.steel");

			if (steelFiles.Length == 0)
			{
				ShowError("No .steel configuration file found in this folder.");
				return;
			}

			try
			{
				string tomlContent = File.ReadAllText(steelFiles[0]);

				var options = new TomlSerializerOptions
				{
					PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
				};

				_activeConfig = TomlSerializer.Deserialize<Config>(tomlContent, options);
				_rootPath = path;

				ProjectHistoryManager.RegisterProject(_activeConfig.Project.Name, path);
				RefreshProjectList();
				ShowProjectView(_activeConfig);
			}
			catch (Exception ex)
			{
				ShowError($"Failed to load project: {ex.Message}");
			}
		}

		private void ShowError(string message)
		{
			_mainPanel!.Children.Clear();

			var stack = new StackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Spacing = 8
			};

			stack.Children.Add(new TextBlock
			{
				Text = "Something went wrong",
				Foreground = new SolidColorBrush(Color.Parse("#DC3545")),
				FontSize = 16,
				FontWeight = FontWeight.SemiBold,
				HorizontalAlignment = HorizontalAlignment.Center
			});

			stack.Children.Add(new TextBlock
			{
				Text = message,
				Foreground = HubTheme.TextMuted,
				FontSize = 12,
				HorizontalAlignment = HorizontalAlignment.Center,
				TextWrapping = TextWrapping.Wrap,
				MaxWidth = 400
			});

			_mainPanel.Children.Add(stack);
		}

		private void RefreshProjectList()
		{
			_projectList!.Children.Clear();

			var history = ProjectHistoryManager.LoadHistory();
			foreach (var project in history.RecentProjects)
			{
				var p = project;
				AddProjectButton(p.Name, p.SystemPath);
			}
		}
	}
}