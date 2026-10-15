// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DesktopControlLab;

/// <summary>Builds the interactive control scene shared by both presentation SDKs.</summary>
public partial class MainWindow
{
    /// <summary>Creates the shared WPF and portable control scene.</summary>
    /// <returns>The root layout.</returns>
    private Grid CreateContents()
    {
        const int Gap = 12;
        const int Grip = 8;
        const int PaneMinimum = 180;
        var root = new Grid { Margin = new(24) };
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var heading = new StackPanel { Margin = new(0, 0, 0, Gap) };
        _ = heading.Children.Add(CreateMenu());
        heading.Children.Add(new TextBlock { Text = "Desktop Control Lab", FontSize = 30 });
        heading.Children.Add(new TextBlock { Text = "Menus, masked input, resizable panes, and independent help surfaces", FontSize = 16 });
        root.Children.Add(heading);
        _panes.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MinWidth = PaneMinimum });
        _panes.ColumnDefinitions.Add(new() { Width = new(Grip) });
        _panes.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MinWidth = PaneMinimum });
        _panes.Children.Add(CreateControls());
        var splitter = new GridSplitter
        {
            Background = Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        };
        Grid.SetColumn(splitter, 1);
        _panes.Children.Add(splitter);
        var runs = CreateRuns();
        Grid.SetColumn(runs, 2);
        _panes.Children.Add(runs);
        Grid.SetRow(_panes, 1);
        root.Children.Add(_panes);
        _status.Margin = new(0, Gap, 0, 0);
        Grid.SetRow(_status, 2);
        root.Children.Add(_status);
        return root;
    }

    /// <summary>Creates interactive button, password and transient surface examples.</summary>
    /// <returns>The control pane.</returns>
    private StackPanel CreateControls()
    {
        const int Gap = 12;
        var controls = new StackPanel { Margin = new(0, 0, Gap, 0) };
        controls.Children.Add(_counter);
        controls.Children.Add(new Button { Content = "Open media and 3D lab", Height = 34, Margin = new(0, Gap, 0, 0), Command = new LabCommand(OpenMediaLab) });
        var repeat = new RepeatButton { Content = "Hold to add actions", Height = 38, Delay = 250, Interval = 60, Margin = new(0, Gap, 0, Gap), Command = new LabCommand(AddAction) };
        controls.Children.Add(repeat);
        controls.Children.Add(new Button { Content = "Add on press", ClickMode = ClickMode.Press, Height = 34, Command = new LabCommand(AddAction) });
        controls.Children.Add(new Button { Content = "Add on release", ClickMode = ClickMode.Release, Height = 34, Margin = new(0, Gap, 0, Gap), Command = new LabCommand(AddAction) });
        controls.Children.Add(new Button { Content = "Unavailable action", Height = 34, IsEnabled = false });
        controls.Children.Add(new TextBlock { Text = "Masked input", FontSize = 18, Margin = new(0, Gap, 0, Gap) });
        var password = new PasswordBox { Password = "sample", FontSize = 22, Height = 40, MaxLength = 32 };
        controls.Children.Add(password);
        controls.Children.Add(new Button { Content = "Clear input", Height = 34, Margin = new(0, Gap, 0, Gap), Command = new LabCommand(password.Clear) });
        var helpButton = new Button { Content = "Show or hide help", Height = 34 };
        _help.PlacementTarget = helpButton;
        _help.Placement = PlacementMode.Bottom;
        helpButton.Command = new LabCommand(() => _help.IsOpen = !_help.IsOpen);
        controls.Children.Add(helpButton);
        var messageButton = new Button { Content = "Show or hide message", Height = 34, Margin = new(0, Gap, 0, Gap) };
        _message.PlacementTarget = messageButton;
        _message.Placement = PlacementMode.Right;
        _message.Child = new Border { Background = Brushes.White, Padding = new(Gap), Child = new TextBlock { Text = "This message belongs to the lab window.", FontSize = 16 } };
        messageButton.Command = new LabCommand(() => _message.IsOpen = !_message.IsOpen);
        controls.Children.Add(messageButton);
        return controls;
    }

    /// <summary>Creates commands for bounded interactive runs.</summary>
    /// <returns>The run pane.</returns>
    private StackPanel CreateRuns()
    {
        const int Gap = 12;
        var runs = new StackPanel { Margin = new(Gap, 0, 0, 0) };
        runs.Children.Add(new TextBlock { Text = "Short runs", FontSize = 22 });
        runs.Children.Add(new Button { Content = "Run responsiveness check", Height = 34, Margin = new(0, Gap, 0, Gap), Command = new LabCommand(() => StartRun(false)) });
        runs.Children.Add(new Button { Content = "Run memory check", Height = 34, Command = new LabCommand(() => StartRun(true)) });
        runs.Children.Add(new Button { Content = "Run background updates", Height = 34, Margin = new(0, Gap, 0, Gap), Command = new LabCommand(StartBackgroundRun) });
        runs.Children.Add(new Button { Content = "Stop runs", Height = 34, Command = new LabCommand(StopRuns) });
        runs.Children.Add(_activity);
        return runs;
    }
}
