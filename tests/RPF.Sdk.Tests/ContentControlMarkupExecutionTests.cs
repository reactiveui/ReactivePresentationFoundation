// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes actual generated custom and canonical Content contracts on current portable products.</summary>
[NotInParallel(GeneratedFixtureConcurrency.CompilerProcess)]
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>A custom class needs no interface or content-attribute redeclaration.</summary>
    /// <param name="type">The ordinary application class.</param>
    /// <returns>The generated actual-content observation.</returns>
    [Test]
    [Arguments("PlainView")]
    [Arguments("PlainContent")]
    public async Task InheritedCustomMarkupOwnsItsRealVisualContent(string type)
    {
        var markup = $"<local:{type} x:Name=\"Host\"><Border x:Name=\"Leaf\" Width=\"16\" Height=\"11\" Background=\"Red\"/></local:{type}>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var context = new object(); view.Host.DataContext = context;
            view.Host.Measure(new(80, 60)); view.Host.Arrange(new(0, 0, 80, 60));
            return ReferenceEquals(view.Host.Content, view.Leaf)
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(view.Leaf), view.Host)
                && ReferenceEquals(view.Leaf.DataContext, context) && view.Leaf.RenderSize.Width > 0 && view.Leaf.RenderSize.Height > 0;
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Plain text reaches the real text adapter and emits actual drawing commands.</summary>
    /// <param name="type">The actual source QName.</param>
    /// <returns>The real text-layout and drawing observation.</returns>
    [Test]
    [Arguments("local:PlainView")]
    [Arguments("local:PlainContent")]
    [Arguments("ContentControl")]
    [Arguments("UserControl")]
    public async Task ImplicitPlaintextIsRealMeasuredAndDrawnContent(string type)
    {
        var markup = $"<{type} x:Name=\"Host\">actual text content</{type}>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            view.Host.Measure(new(180, 60)); view.Host.Arrange(new(0, 0, 180, 60));
            var text = global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0) as global::System.Windows.Controls.TextBlock;
            if (text is null) return false;
            using var drawing = new global::RPF.Presentation.DrawingRecorder(); text.RenderDrawing(drawing);
            var drawn = false;
            foreach (var command in drawing.Commands)
            {
                // Text in an installed font is recorded as a glyph run, and text without a font file as one text command.
                if (command is global::System.Windows.Media.FormattedTextDrawCommand { Text.Text: "actual text content" }) drawn = true;
                if (command is global::System.Windows.Media.GeometryDrawCommand { GlyphRun: { } run, Brush: not null }
                    && string.Concat(run.Characters) == "actual text content") drawn = true;
            }
            return Equals(view.Host.Content, "actual text content") && text.Text == "actual text content"
                && text.RenderSize.Width > 0 && text.RenderSize.Height > 0 && drawn;
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Actual custom protected overrides receive markup and the inherited AddText-to-AddChild base dispatch.</summary>
    /// <param name="type">The ordinary application override class.</param>
    /// <returns>The independently stated call and ownership observations.</returns>
    [Test]
    [Arguments("TrackingView")]
    [Arguments("TrackingContent")]
    public async Task GeneratedInterfaceCallsTheActualVirtualOverrides(string type)
    {
        var markup = $"<local:{type} x:Name=\"Host\"><Border x:Name=\"Leaf\"/></local:{type}>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (view.Host.ChildValues.Count != 1 || !ReferenceEquals(view.Host.ChildValues[0], view.Leaf) || view.Host.TextValues.Count != 0) return false;
            var markup = (global::System.Windows.Markup.IAddChild)view.Host;
            markup.AddChild(null); markup.AddText("after");
            return view.Host.ChildValues.Count == 3 && view.Host.ChildValues[1] is null && Equals(view.Host.ChildValues[2], "after")
                && view.Host.TextValues.Count == 1 && Equals(view.Host.TextValues[0], "after") && Equals(view.Host.Content, "after")
                && global::System.Windows.Media.VisualTreeHelper.GetParent(view.Leaf) is null;
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Explicit custom and inherited canonical property owners assign actual retained content.</summary>
    /// <param name="type">The actual source class.</param>
    /// <param name="owner">The explicit declaring QName.</param>
    /// <returns>The generated ownership observation.</returns>
    [Test]
    [Arguments("PlainView", "local:PlainView")]
    [Arguments("PlainView", "ContentControl")]
    [Arguments("PlainView", "UserControl")]
    [Arguments("PlainContent", "local:PlainContent")]
    [Arguments("PlainContent", "ContentControl")]
    public async Task ExplicitContentQualifiersKeepActualVisualOwnership(string type, string owner)
    {
        var markup = $"<local:{type} x:Name=\"Host\"><{owner}.Content><Border x:Name=\"Leaf\"/></{owner}.Content></local:{type}>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return ReferenceEquals(view.Host.Content, view.Leaf)
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(view.Leaf), view.Host);
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>An unrelated class cannot impersonate a canonical Content owner by declaring its own property.</summary>
    /// <returns>The real ordinary C# conversion diagnostic.</returns>
    [Test]
    public async Task CanonicalContentRejectsAnUnrelatedImpostorProperty()
    {
        const string markup = "<local:Impostor><ContentControl.Content><Border/></ContentControl.Content></local:Impostor>";
        var result = await BuildAndRunAsync(markup, "return true;", execute: false, strict: false);
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Diagnostics).Contains("CS0030");
    }

    /// <summary>A real custom override can aggregate ordered text, CDATA and objects into retained rendered content.</summary>
    /// <returns>The actual interface order and content-tree observations.</returns>
    [Test]
    public async Task CustomTextAndObjectOrderDrivesARealContentTree()
    {
        const string markup = "<local:GatheringView x:Name=\"Host\">before<Border x:Name=\"First\" Width=\"5\" Height=\"7\"/>" +
            "between<![CDATA[  ]]><Border x:Name=\"Second\"/>after</local:GatheringView>";
        const string verify = """
            var view = new View(); view.InitializeComponent(); var sequence = view.Host.Sequence;
            view.Host.Measure(new(180, 160)); view.Host.Arrange(new(0, 0, 180, 160));
            return sequence.Count == 6 && Equals(sequence[0], "before") && ReferenceEquals(sequence[1], view.First)
                && Equals(sequence[2], "between") && Equals(sequence[3], "  ") && ReferenceEquals(sequence[4], view.Second) && Equals(sequence[5], "after")
                && ReferenceEquals(view.Host.Content, view.Host.ItemsPanel) && view.Host.ItemsPanel.Children.Count == 6
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(view.Host.ItemsPanel), view.Host)
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(view.First), view.Host.ItemsPanel)
                && view.Host.ItemsPanel.RenderSize.Height > 0;
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>The same explicit custom Content route works inside a real generated control template namescope.</summary>
    /// <returns>The actual names and retained ownership observation.</returns>
    [Test]
    public async Task TemplateContentKeepsItsNamesAndActualOwners()
    {
        const string markup = """
            <Button x:Name="Target"><Button.Template><ControlTemplate TargetType="Button">
              <local:PlainView x:Name="Card"><local:PlainView.Content><Border x:Name="Leaf"/></local:PlainView.Content></local:PlainView>
            </ControlTemplate></Button.Template></Button>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var template = view.Target.Template;
            if (template is null || !view.Target.ApplyTemplate()) return false;
            var card = template.FindName("Card", view.Target) as PlainView;
            var leaf = template.FindName("Leaf", view.Target) as global::System.Windows.Controls.Border;
            return card is not null && leaf is not null && ReferenceEquals(card.Content, leaf)
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(leaf), card);
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>An ordinary strict read needs no null-forgiving operator or consumer annotation workaround.</summary>
    /// <returns>The real warning-as-error compile and null/value observations.</returns>
    [Test]
    public async Task OrdinaryObliviousContentReadCompilesStrictly()
    {
        const string verify = """
            var owner = new global::System.Windows.Controls.ContentControl();
            if (StrictContentRead.Read(owner) is not null) return false;
            var value = new object(); owner.Content = value;
            if (!ReferenceEquals(StrictContentRead.Read(owner), value)) return false;
            ((global::System.Windows.Markup.IAddChild)owner).AddChild(null);
            return StrictContentRead.Read(owner) is null;
            """;
        var result = await BuildAndRunAsync("<ContentControl/>", verify, execute: true, strict: true);
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Diagnostics);
    }

    /// <summary>The actual page compiler rejects an attribute plus explicit property instead of silently overwriting the first value.</summary>
    /// <returns>The real source-located full-generator diagnostic.</returns>
    [Test]
    public async Task ActualPageCompilationRejectsContentAttributeAndElementTogether()
    {
        const string markup = "<ContentControl Content=\"first\"><ContentControl.Content>second</ContentControl.Content></ContentControl>";
        InvalidDataException? failure = null;
        try
        {
            _ = await BuildAndRunAsync(markup, "return true;", execute: false, strict: false);
        }
        catch (InvalidDataException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.Message).Contains("error RPF1001: A Content property accepts only one value.");
        await Assert.That(failure?.Message).Contains("View.xaml(");
    }

    /// <summary>Asserts actual successful compilation and execution of the independently stated observations.</summary>
    /// <param name="markup">The source content.</param>
    /// <param name="verify">The actual application observations.</param>
    /// <returns>The asynchronous child execution assertion.</returns>
    private static async Task ExecuteAsync(string markup, string verify)
    {
        var result = await BuildAndRunAsync(markup, verify, execute: true, strict: false);
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Diagnostics);
    }
}
