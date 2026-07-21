using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using SteelEditorSuite.Hub;
using SteelEditorSuite.Theme;
using SteelEditorSuite.Update;
using System;
using System.Diagnostics;

namespace SteelEditorSuite.Controls
{
	public class ToolCard : Border
	{
		private readonly ToolUpdateChecker _checker;
		private readonly TextBlock _statusDot;
		private readonly Border _actionBtn;
		private readonly TextBlock _actionLabel;
		private readonly ProgressBar _progressBar;

		public ToolCard(string toolName, ToolSection tool, string projectRoot)
		{
			_checker = new ToolUpdateChecker(projectRoot, toolName, tool);
			_checker.StatusChanged += OnStatusChanged;

			Width = 180;
			Height = 220;
			Margin = new Thickness(8);
			CornerRadius = new CornerRadius(4);
			BorderBrush = HubTheme.BorderBrush;
			BorderThickness = new Thickness(1);
			Background = HubTheme.ContainerBackground;

			var root = new Grid
			{
				RowDefinitions = new RowDefinitions("Auto, *, Auto, Auto")
			};

			// Header
			var header = new Grid
			{
				Background = HubTheme.HeaderBackground,
				ColumnDefinitions = new ColumnDefinitions("Auto, *, Auto"),
			};

			var icon = new Image
			{
				Source = LoadIcon(toolName),
				Width = 28,
				Height = 28
			};

			var nameBlock = new TextBlock
			{
				Text = toolName,
				Foreground = HubTheme.TextPrimary,
				FontSize = HubTheme.CardTitleSize,
				FontWeight = FontWeight.SemiBold,
				Margin = new Thickness(10, 8, 4, 8),
				VerticalAlignment = VerticalAlignment.Center
			};

			_statusDot = new TextBlock
			{
				Text = "●",
				FontSize = 10,
				Foreground = HubTheme.TextMuted,
				Margin = new Thickness(4, 8, 10, 8),
				VerticalAlignment = VerticalAlignment.Center
			};

			Grid.SetColumn(icon, 0);
			Grid.SetColumn(nameBlock, 1);
			Grid.SetColumn(_statusDot, 2);
			header.Children.Add(icon);
			header.Children.Add(nameBlock);
			header.Children.Add(_statusDot);
			Grid.SetRow(header, 0);
			root.Children.Add(header);

			// Body
			var body = new StackPanel
			{
				Margin = new Thickness(10, 10, 10, 6),
				VerticalAlignment = VerticalAlignment.Top
			};

			body.Children.Add(new TextBlock
			{
				Text = $"v{tool.Version}",
				Foreground = HubTheme.TextMuted,
				FontSize = HubTheme.CardSubSize
			});

			body.Children.Add(new TextBlock
			{
				Text = tool.Repo,
				Foreground = HubTheme.TextMuted,
				FontSize = HubTheme.CardSubSize - 1,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0, 4, 0, 0),
				Opacity = 0.6
			});

			Grid.SetRow(body, 1);
			root.Children.Add(body);

			// Progress bar (hidden until updating)
			_progressBar = new ProgressBar
			{
				Minimum = 0,
				Maximum = 100,
				Value = 0,
				Height = 3,
				Margin = new Thickness(0),
				IsVisible = false,
				Foreground = HubTheme.AccentPrimary,
				Background = HubTheme.ButtonBackground,
				CornerRadius = new CornerRadius(0)
			};

			Grid.SetRow(_progressBar, 2);
			root.Children.Add(_progressBar);

			// Action button
			_actionBtn = new Border
			{
				Background = HubTheme.ButtonBackground,
				BorderBrush = HubTheme.BorderBrush,
				BorderThickness = new Thickness(0, 1, 0, 0),
				Height = 36,
				Cursor = new Cursor(StandardCursorType.Hand)
			};

			_actionLabel = new TextBlock
			{
				Text = "Checking...",
				Foreground = HubTheme.TextMuted,
				FontSize = HubTheme.CardSubSize,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};

			_actionBtn.Child = _actionLabel;
			Grid.SetRow(_actionBtn, 3);
			root.Children.Add(_actionBtn);

			Child = root;

			// Kick off the version check immediately
			_ = _checker.CheckAsync();
		}

		private Bitmap LoadIcon(string toolName)
		{
			// Define the specific path
			var iconUri = new Uri($"avares://SteelEditorSuite/Assets/{toolName}.ico");

			// Check if it exists
			if (AssetLoader.Exists(iconUri))
			{
				return new Bitmap(AssetLoader.Open(iconUri));
			}

			// Fallback: Use a generic icon if the tool-specific one is missing
			var fallbackUri = new Uri("avares://SteelEditorSuite/Assets/default-tool.ico");
			return new Bitmap(AssetLoader.Open(fallbackUri));
		}

		private void OnStatusChanged(ToolStatus status)
		{
			// Always dispatch UI updates to the UI thread
			Dispatcher.UIThread.Post(() => ApplyStatus(status));
		}

		private void ApplyStatus(ToolStatus status)
		{
			// Reset button state before applying new one
			_actionBtn.PointerEntered -= OnBtnHover;
			_actionBtn.PointerExited -= OnBtnExit;
			_actionBtn.PointerPressed -= OnLaunch;
			_actionBtn.PointerPressed -= OnUpdate;
			_actionBtn.PointerPressed -= OnRetry;
			_actionBtn.Opacity = 1.0;
			_progressBar.IsVisible = false;

			switch (status)
			{
				case ToolStatus.Checking:
					_statusDot.Foreground = HubTheme.TextMuted;
					_actionLabel.Text = "Checking...";
					_actionLabel.Foreground = HubTheme.TextMuted;
					_actionBtn.Opacity = 0.5;
					break;

				case ToolStatus.NotInstalled:
					_statusDot.Foreground = new SolidColorBrush(Color.Parse("#DC3545"));
					_actionLabel.Text = "Not Installed";
					_actionLabel.Foreground = HubTheme.TextMuted;
					_actionBtn.Opacity = 0.4;
					break;

				case ToolStatus.UpToDate:
					_statusDot.Foreground = new SolidColorBrush(Color.Parse("#28A745"));
					_actionLabel.Text = "Launch";
					_actionLabel.Foreground = HubTheme.TextPrimary;
					WireButton(OnLaunch);
					break;

				case ToolStatus.UpdateAvailable:
					_statusDot.Foreground = new SolidColorBrush(Color.Parse("#FFC107"));
					_actionLabel.Text = $"Update to v{_checker.RemoteVersion}";
					_actionLabel.Foreground = new SolidColorBrush(Color.Parse("#FFC107"));
					WireButton(OnUpdate);
					break;

				case ToolStatus.Updating:
					_statusDot.Foreground = new SolidColorBrush(Color.Parse("#FFC107"));
					_actionLabel.Text = "Updating...";
					_actionLabel.Foreground = HubTheme.TextMuted;
					_actionBtn.Opacity = 0.5;
					_progressBar.IsVisible = true;
					_progressBar.Value = 0;
					break;

				case ToolStatus.Error:
					_statusDot.Foreground = new SolidColorBrush(Color.Parse("#DC3545"));
					_actionLabel.Text = "Error — Retry";
					_actionLabel.Foreground = new SolidColorBrush(Color.Parse("#DC3545"));
					WireButton(OnRetry);
					break;
			}
		}

		private void WireButton(EventHandler<PointerPressedEventArgs> handler)
		{
			_actionBtn.PointerEntered += OnBtnHover;
			_actionBtn.PointerExited += OnBtnExit;
			_actionBtn.PointerPressed += handler;
		}

		private void OnBtnHover(object? sender, PointerEventArgs e) => _actionBtn.Background = HubTheme.ButtonHover;
		private void OnBtnExit(object? sender, PointerEventArgs e) => _actionBtn.Background = HubTheme.ButtonBackground;

		private void OnLaunch(object? sender, PointerPressedEventArgs e)
		{
			try
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = _checker.BinaryPath,
					UseShellExecute = false
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to launch: {ex.Message}");
			}
		}

		private void OnUpdate(object? sender, PointerPressedEventArgs e)
		{
			_ = _checker.UpdateAsync(progress =>
			{
				Dispatcher.UIThread.Post(() => _progressBar.Value = progress);
			});
		}

		private void OnRetry(object? sender, PointerPressedEventArgs e)
		{
			_ = _checker.CheckAsync();
		}
	}
}