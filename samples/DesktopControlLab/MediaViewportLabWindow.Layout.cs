// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopControlLab;

/// <summary>Builds the shared scene, transport and observation layout.</summary>
public sealed partial class MediaViewportLabWindow
{
    /// <summary>Keeps this white lab readable when launched from an application with dark implicit styles.</summary>
    private void ConfigureLightSurface()
    {
        var foreground = new SolidColorBrush(Color.FromRgb(31, 41, 55));
        Foreground = foreground;
        var text = new Style(typeof(TextBlock));
        text.Setters.Add(new Setter(TextBlock.ForegroundProperty, foreground));
        Resources.Add(typeof(TextBlock), text);
        var button = new Style(typeof(Button));
        button.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        button.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(236, 241, 247))));
        Resources.Add(typeof(Button), button);
        var input = new Style(typeof(TextBox));
        input.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        input.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.White));
        Resources.Add(typeof(TextBox), input);
    }

    /// <summary>Builds a labeled row above the supplied real drawing surface.</summary>
    /// <param name="label">The displayed label for this real drawing surface or command.</param>
    /// <param name="surface">The real drawing surface placed below the label.</param>
    /// <returns>The configured layout or command control.</returns>
    private static Grid LabeledSurface(string label, FrameworkElement surface)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4) });
        Grid.SetRow(surface, 1);
        grid.Children.Add(surface);
        return grid;
    }

    /// <summary>Builds the scene, media surfaces and observation rows in their retained order.</summary>
    /// <returns>The configured layout or command control.</returns>
    private Grid CreateContents()
    {
        var root = new Grid { Margin = new Thickness(18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(190) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var heading = new TextBlock { Text = "Media and 3D lab · shared desktop controls", FontSize = 26, Margin = new Thickness(0, 0, 0, 12) };
        root.Children.Add(heading);
        _sceneLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        _sceneLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _sceneLayout.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(18, 25, 42)), Child = _viewport, Margin = new Thickness(0, 0, 12, 0) });
        var commands = CreateSceneCommands();
        Grid.SetColumn(commands, 1);
        _sceneLayout.Children.Add(commands);
        Grid.SetRow(_sceneLayout, 1);
        root.Children.Add(_sceneLayout);
        var transport = CreateTransport();
        Grid.SetRow(transport, 2);
        root.Children.Add(transport);
        var surfaces = CreateMediaSurfaces();
        Grid.SetRow(surfaces, 3);
        root.Children.Add(surfaces);
        var observations = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        observations.Children.Add(_mediaStatus);
        observations.Children.Add(_runStatus);
        observations.Children.Add(_metrics);
        Grid.SetRow(observations, 4);
        root.Children.Add(observations);
        return root;
    }

    /// <summary>Creates the actual scene command buttons in their retained order.</summary>
    /// <returns>The scene command stack.</returns>
    private StackPanel CreateSceneCommands()
    {
        var commands = new StackPanel();
        commands.Children.Add(_sceneStatus);
        commands.Children.Add(ActionButton("Animate / stop shared rotation", () => SetAnimation(!_animationActive)));
        commands.Children.Add(ActionButton("Perspective / orthographic", ToggleProjection));
        commands.Children.Add(ActionButton("Change viewport layout", ToggleViewportLayout));
        commands.Children.Add(ActionButton("Pick viewport center", PickViewportCenter));
        commands.Children.Add(ActionButton("Replace shared scene resources", () => ReplaceScene(_instanceCount == DefaultSceneCount ? AlternateSceneCount : DefaultSceneCount)));
        commands.Children.Add(ActionButton("Run scene/layout samples", () => StartScenario(false)));
        commands.Children.Add(ActionButton("Run resource replacement samples", () => StartScenario(true)));
        commands.Children.Add(ActionButton("Check frozen / mutable worker access", StartThreadScenario));
        commands.Children.Add(ActionButton("Stop scenario", StopScenario));
        return commands;
    }

    /// <summary>Creates both independent media drawing surfaces without changing their layout ownership.</summary>
    /// <returns>The side-by-side media grid.</returns>
    private Grid CreateMediaSurfaces()
    {
        var surfaces = new Grid();
        surfaces.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        surfaces.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var first = LabeledSurface("MediaElement · lifecycle transport", _elementSlot);
        first.Margin = new Thickness(0, 0, 8, 0);
        surfaces.Children.Add(first);
        var second = LabeledSurface("MediaPlayer · independent retained drawing", new Border { Background = Brushes.Black, Child = _playerSurface });
        Grid.SetColumn(second, 1);
        surfaces.Children.Add(second);
        return surfaces;
    }

    /// <summary>Builds commands that invoke the independent media transport APIs.</summary>
    /// <returns>The configured layout or command control.</returns>
    private StackPanel CreateTransport()
    {
        var panel = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
        var source = new Grid();
        source.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        source.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        source.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        source.Children.Add(new TextBlock { Text = "Local media path", Margin = new Thickness(0, 0, 8, 0) });
        Grid.SetColumn(_source, 1);
        source.Children.Add(_source);
        var open = ActionButton("Open both", () => OpenMedia(_source.Text));
        open.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(open, 2);
        source.Children.Add(open);
        panel.Children.Add(source);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        buttons.Children.Add(ActionButton("Play", () => SetPlayback(true)));
        buttons.Children.Add(ActionButton("Pause", () => SetPlayback(false)));
        buttons.Children.Add(ActionButton("Close both", CloseMedia));
        buttons.Children.Add(new TextBlock { Text = "Seek seconds", Margin = new Thickness(8, 6, 6, 0) });
        buttons.Children.Add(_seek);
        buttons.Children.Add(ActionButton("Seek", ReadSeek));
        buttons.Children.Add(ActionButton("Manual / loaded Play", ToggleLoadedPolicy));
        buttons.Children.Add(ActionButton("Detach / reattach element", ToggleMediaAttachment));
        panel.Children.Add(buttons);
        return panel;
    }

    /// <summary>Routes the supplied owner-thread command through the expected-failure display.</summary>
    /// <param name="label">The displayed label for this real drawing surface or command.</param>
    /// <param name="action">The owner-thread command to invoke.</param>
    /// <returns>The configured layout or command control.</returns>
    private Button ActionButton(string label, Action action)
    {
        var button = new Button { Content = label, MinHeight = 28, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 3, 6, 0) };
        button.Click += (_, _) => Guarded(action);
        return button;
    }
}
