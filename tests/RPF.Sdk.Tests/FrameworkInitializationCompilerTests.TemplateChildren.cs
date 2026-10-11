// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises logical ownership of generated template children during initialization.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>A child records its actual ancestry and context at its initialization boundary.</summary>
    private const string TemplateChildSupport = """
        public sealed class TemplateChildProbe : global::System.Windows.Controls.Border
        {
            public static TemplateChildProbe? Last { get; private set; }
            public global::System.Windows.DependencyObject? LogicalParentAtInitialization { get; private set; }
            public global::System.Windows.DependencyObject? VisualParentAtInitialization { get; private set; }
            public global::System.Windows.DependencyObject? OwnerAtInitialization { get; private set; }
            public object? ContextAtInitialization { get; private set; }
            public int InitializationCount { get; private set; }
            protected override void OnInitialized(EventArgs e)
            {
                Last = this;
                InitializationCount++;
                LogicalParentAtInitialization = Parent;
                VisualParentAtInitialization = global::System.Windows.Media.VisualTreeHelper.GetParent(this);
                OwnerAtInitialization = TemplatedParent;
                ContextAtInitialization = DataContext;
                base.OnInitialized(e);
            }
        }
        """;

    /// <summary>Explicit item and inline child properties establish logical ancestry before initialization.</summary>
    /// <param name="dataTemplate">Whether the owner is a content presenter with a data template.</param>
    /// <param name="inline">Whether the child belongs to an inline UI container instead of an item collection.</param>
    /// <returns>The generated consumer's native-matched observations.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CompiledTemplateLogicalChildrenObserveParentAndContextDuringInitialization(bool dataTemplate, bool inline)
    {
        var root = inline
            ? "<TextBlock><InlineUIContainer><probe:TemplateChildProbe /></InlineUIContainer></TextBlock>"
            : "<ItemsControl><ItemsControl.Items><probe:TemplateChildProbe /></ItemsControl.Items></ItemsControl>";
        var template = dataTemplate ? $"<DataTemplate x:Key=\"Row\">{root}</DataTemplate>" : $"<ControlTemplate x:Key=\"Row\" TargetType=\"Control\">{root}</ControlTemplate>";
        var host = dataTemplate
            ? "<ContentPresenter x:Name=\"Host\" Content=\"owner-context\" ContentTemplate=\"{StaticResource Row}\" />"
            : "<Control x:Name=\"Host\" DataContext=\"owner-context\" Template=\"{StaticResource Row}\" />";
        var markup = $$"""
            <UserControl xmlns:probe="clr-namespace:InitializationFixture">
              <UserControl.Resources>{{template}}</UserControl.Resources>
              {{host}}
            </UserControl>
            """;
        var expectedParent = inline
            ? "((global::System.Windows.Controls.TextBlock)root).Inlines.FirstInline"
            : "root";
        var verify = $$"""
            var view = new View(); view.InitializeComponent();
            if (!view.Host.ApplyTemplate()) return false;
            var root = global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            var child = TemplateChildProbe.Last;
            return child is not null && child.InitializationCount == 1 &&
                ReferenceEquals(child.LogicalParentAtInitialization, {{expectedParent}}) &&
                child.VisualParentAtInitialization is null && ReferenceEquals(child.OwnerAtInitialization, view.Host) &&
                Equals(child.ContextAtInitialization, "owner-context");
            """;
        await Assert.That(await ExecuteAsync(markup, verify, TemplateChildSupport)).IsTrue();
    }
}
