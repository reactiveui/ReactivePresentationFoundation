// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes canonical template data-context precedence and initialization against generated consumers.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>Supplies independent observations at the actual generated initialization boundaries.</summary>
    private const string ContextInitializationSupport = """
        public readonly record struct ContextObservation(
            object? Value, global::System.Windows.BaseValueSource Source, object? LocalValue,
            global::System.Windows.DependencyObject? Parent, global::System.Windows.DependencyObject? Owner);
        public partial class View
        {
            private static ContextObservation RootContext;
            private void OnContextReady(object sender, EventArgs args) => RootContext = ContextProbe.Capture((global::System.Windows.FrameworkElement)sender);
        }
        public sealed class ContextProbe : global::System.Windows.Controls.Border
        {
            public static ContextObservation Context;
            public static ContextObservation Capture(global::System.Windows.FrameworkElement element) => new(
                element.DataContext,
                global::System.Windows.DependencyPropertyHelper.GetValueSource(element, global::System.Windows.FrameworkElement.DataContextProperty).BaseValueSource,
                element.ReadLocalValue(global::System.Windows.FrameworkElement.DataContextProperty),
                global::System.Windows.Media.VisualTreeHelper.GetParent(element), element.TemplatedParent);
            protected override void OnInitialized(EventArgs args)
            {
                Context = Capture(this);
                base.OnInitialized(args);
            }
        }
        """;

    /// <summary>Compiled data trees inherit item context before initialization while preserving template-defined overrides.</summary>
    /// <param name="explicitContext">Whether the root declares its own data context.</param>
    /// <returns>The native-matched ownership, value-source, and local-clear observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompiledDataContextPreservesNativeTemplatePrecedence(bool explicitContext)
    {
        var contextAttribute = explicitContext ? "DataContext=\"explicit-root\"" : string.Empty;
        var markup = $$"""
            <UserControl xmlns:probe="clr-namespace:InitializationFixture">
              <UserControl.Resources>
                <DataTemplate x:Key="Row">
                  <Border Name="Root" {{contextAttribute}} Initialized="OnContextReady"><probe:ContextProbe Name="Child" /></Border>
                </DataTemplate>
              </UserControl.Resources>
              <ContentControl x:Name="Host" Content="item" ContentTemplate="{StaticResource Row}" />
            </UserControl>
            """;
        var expected = explicitContext ? "explicit-root" : "item";
        var source = explicitContext ? "ParentTemplate" : "Inherited";
        var verify = $$"""
            var view = new View(); view.InitializeComponent();
            view.Host.Measure(new global::System.Windows.Size(100, 100));
            var presenter = (global::System.Windows.Controls.ContentPresenter)global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            var root = (global::System.Windows.Controls.Border)global::System.Windows.Media.VisualTreeHelper.GetChild(presenter, 0);
            var child = (ContextProbe)root.Child;
            if (!Equals(presenter.DataContext, "item") || !Equals(RootContext.Value, "{{expected}}") ||
                !Equals(ContextProbe.Context.Value, "{{expected}}")) return false;
            if (RootContext.Source != global::System.Windows.BaseValueSource.{{source}} ||
                ContextProbe.Context.Source != global::System.Windows.BaseValueSource.Inherited) return false;
            if (!ReferenceEquals(RootContext.LocalValue, global::System.Windows.DependencyProperty.UnsetValue) ||
                !ReferenceEquals(ContextProbe.Context.LocalValue, global::System.Windows.DependencyProperty.UnsetValue)) return false;
            if (!ReferenceEquals(RootContext.Parent, presenter) || !ReferenceEquals(ContextProbe.Context.Parent, root) ||
                !ReferenceEquals(RootContext.Owner, presenter) || !ReferenceEquals(ContextProbe.Context.Owner, presenter)) return false;
            root.DataContext = "runtime-local";
            if (!Equals(child.DataContext, "runtime-local") ||
                global::System.Windows.DependencyPropertyHelper.GetValueSource(root, global::System.Windows.FrameworkElement.DataContextProperty).BaseValueSource !=
                    global::System.Windows.BaseValueSource.Local) return false;
            root.ClearValue(global::System.Windows.FrameworkElement.DataContextProperty);
            return Equals(root.DataContext, "{{expected}}") && Equals(child.DataContext, "{{expected}}") &&
                ReferenceEquals(root.ReadLocalValue(global::System.Windows.FrameworkElement.DataContextProperty), global::System.Windows.DependencyProperty.UnsetValue) &&
                global::System.Windows.DependencyPropertyHelper.GetValueSource(root, global::System.Windows.FrameworkElement.DataContextProperty).BaseValueSource ==
                    global::System.Windows.BaseValueSource.{{source}};
            """;
        await Assert.That(await ExecuteAsync(markup, verify, ContextInitializationSupport)).IsTrue();
    }

    /// <summary>Compiled control-template nodes observe their real owner and inherited context before initialization completes.</summary>
    /// <returns>The native-matched context and actual-parent observations.</returns>
    [Test]
    public async Task CompiledControlContextIsAvailableBeforeInitialized()
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture">
              <Control x:Name="Host" DataContext="owner-context">
                <Control.Template>
                  <ControlTemplate TargetType="Control">
                    <Border Name="Root" Initialized="OnContextReady"><probe:ContextProbe Name="Child" /></Border>
                  </ControlTemplate>
                </Control.Template>
              </Control>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (!view.Host.ApplyTemplate()) return false;
            var root = (global::System.Windows.Controls.Border)global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            return Equals(RootContext.Value, "owner-context") && Equals(ContextProbe.Context.Value, "owner-context") &&
                RootContext.Source == global::System.Windows.BaseValueSource.Inherited &&
                ContextProbe.Context.Source == global::System.Windows.BaseValueSource.Inherited &&
                ReferenceEquals(RootContext.LocalValue, global::System.Windows.DependencyProperty.UnsetValue) &&
                ReferenceEquals(ContextProbe.Context.LocalValue, global::System.Windows.DependencyProperty.UnsetValue) &&
                ReferenceEquals(RootContext.Parent, view.Host) && ReferenceEquals(ContextProbe.Context.Parent, root) &&
                ReferenceEquals(RootContext.Owner, view.Host) && ReferenceEquals(ContextProbe.Context.Owner, view.Host);
            """;
        await Assert.That(await ExecuteAsync(markup, verify, ContextInitializationSupport)).IsTrue();
    }

    /// <summary>The parity placeholder retains its explicitly compiled template context after a local value is cleared.</summary>
    /// <returns>The placeholder's canonical value-source observation.</returns>
    [Test]
    public async Task CompiledPlaceholderDataContextUsesTemplatePrecedence()
    {
        const string markup = """
            <UserControl Name="root">
              <Control x:Name="Host">
                <Control.Template>
                  <ControlTemplate TargetType="Control">
                    <AdornedElementPlaceholder DataContext="explicit-placeholder" />
                  </ControlTemplate>
                </Control.Template>
              </Control>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            view.Host.ApplyTemplate();
            var placeholder = (global::System.Windows.Controls.AdornedElementPlaceholder)global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            if (!Equals(placeholder.DataContext, "explicit-placeholder") ||
                !ReferenceEquals(placeholder.ReadLocalValue(global::System.Windows.FrameworkElement.DataContextProperty), global::System.Windows.DependencyProperty.UnsetValue) ||
                global::System.Windows.DependencyPropertyHelper.GetValueSource(placeholder, global::System.Windows.FrameworkElement.DataContextProperty).BaseValueSource !=
                    global::System.Windows.BaseValueSource.ParentTemplate) return false;
            placeholder.DataContext = "local";
            placeholder.ClearValue(global::System.Windows.FrameworkElement.DataContextProperty);
            return Equals(placeholder.DataContext, "explicit-placeholder");
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }
}
