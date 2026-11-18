// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root.
using System.Windows;

namespace CompiledBindingsSample;

/// <summary>Demonstrates metadata defaults, root replacement and nested subscription replacement.</summary>
public partial class MainWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new Workspace();
        System.Windows.Data.BindingOperations.SetBinding(
            NullSourceResult,
            System.Windows.Controls.TextBlock.TextProperty,
            new System.Windows.Data.Binding(nameof(Workspace.Name)) { Source = null, FallbackValue = "No source" });
    }

    private void OnReplaceAddress(object sender, RoutedEventArgs args)
    {
        if (DataContext is Workspace workspace)
        {
            workspace.Address = new Address { City = "Cambridge" };
            workspace.Accent = System.Windows.Media.Colors.LightSkyBlue;
        }
    }

    private void OnApplyNote(object sender, RoutedEventArgs args) =>
        System.Windows.Data.BindingOperations.GetBindingExpressionBase(ExplicitNoteEditor, System.Windows.Controls.TextBox.TextProperty)?.UpdateSource();

    private void OnReplaceWorkspace(object sender, RoutedEventArgs args) =>
        DataContext = new Workspace { Name = "Another workspace", Address = null };

    private void OnChangeXml(object sender, RoutedEventArgs args)
    {
        if (DataContext is Workspace workspace && workspace.Document.DocumentElement?.FirstChild is { } message)
        {
            message.InnerText = "Updated XML message";
        }
    }
}
