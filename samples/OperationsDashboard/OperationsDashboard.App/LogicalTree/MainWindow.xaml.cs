// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace LogicalTreeResourceSample;

/// <summary>Exercises logical document traversal, live resources, and reparenting.</summary>
public partial class MainWindow : Window
{
    /// <summary>The live document resource key.</summary>
    private const string AccentKey = "DocumentAccent";

    /// <summary>The named inline used for root lookup.</summary>
    private const string TargetName = "TargetRun";

    /// <summary>The text child exposed by the named inline.</summary>
    private const string TargetText = "This named Run keeps its live foreground while its nearest resource scope and document ownership change.";

    /// <summary>The initial host-resource stage.</summary>
    private const int InitialStage = 0;

    /// <summary>The nearer paragraph-resource stage.</summary>
    private const int ParagraphScopeStage = 1;

    /// <summary>The replaced paragraph-resource stage.</summary>
    private const int UpdatedResourceStage = 2;

    /// <summary>The second-document reparenting stage.</summary>
    private const int ReparentedStage = 3;

    /// <summary>The common document font size.</summary>
    private const double DocumentFontSize = 20D;

    /// <summary>The resource owned by the Window.</summary>
    private readonly SolidColorBrush _hostBrush = new(Color.FromRgb(0x2B, 0x6C, 0xB0));

    /// <summary>The nearer resource owned by the first Paragraph.</summary>
    private readonly SolidColorBrush _paragraphBrush = new(Color.FromRgb(0xC0, 0x56, 0x21));

    /// <summary>The replacement for the first Paragraph resource.</summary>
    private readonly SolidColorBrush _updatedBrush = new(Color.FromRgb(0x2F, 0x85, 0x5A));

    /// <summary>The resource owned by the second FlowDocument.</summary>
    private readonly SolidColorBrush _movedBrush = new(Color.FromRgb(0x80, 0x56, 0xAD));

    /// <summary>The original document root.</summary>
    private FlowDocument _firstDocument = null!;

    /// <summary>The reparenting destination root.</summary>
    private FlowDocument _secondDocument = null!;

    /// <summary>The original section.</summary>
    private Section _firstSection = null!;

    /// <summary>The original paragraph and nearer resource scope.</summary>
    private Paragraph _firstParagraph = null!;

    /// <summary>The destination paragraph.</summary>
    private Paragraph _secondParagraph = null!;

    /// <summary>The original inline owner.</summary>
    private Span _firstSpan = null!;

    /// <summary>The named resource consumer that is moved between documents.</summary>
    private Run _targetRun = null!;

    /// <summary>The current scenario stage.</summary>
    private int _stage;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ResetScenario();
    }

    /// <summary>Describes a brush without relying on platform-specific object formatting.</summary>
    /// <param name="brush">The brush to describe.</param>
    /// <returns>An ARGB value or the runtime brush name.</returns>
    private static string DescribeBrush(Brush? brush) => brush is SolidColorBrush solid
        ? $"#{solid.Color.A:X2}{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}"
        : brush?.GetType().Name ?? "null";

    /// <summary>Consumes one logical provider into a stable snapshot.</summary>
    /// <param name="node">The provider owner.</param>
    /// <returns>The children returned by one complete enumeration.</returns>
    private static object[] Snapshot(DependencyObject node)
    {
        var result = new List<object>();
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            result.Add(child);
        }

        return [.. result];
    }

    /// <summary>Installs the nearer Paragraph resource.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnUseParagraphScope(object sender, RoutedEventArgs e)
    {
        EnsureFirstDocument();
        ApplyParagraphScope();
        UpdateReceipt("Nearest paragraph scope installed");
    }

    /// <summary>Replaces the nearer resource while preserving the resource expression.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnChangeLiveResource(object sender, RoutedEventArgs e)
    {
        EnsureFirstDocument();
        ApplyParagraphScope();
        _firstParagraph.Resources[AccentKey] = _updatedBrush;
        _stage = UpdatedResourceStage;
        UpdateReceipt("Nearest resource replaced live");
    }

    /// <summary>Moves the named Run to the second document.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnMoveToSecondDocument(object sender, RoutedEventArgs e)
    {
        EnsureFirstDocument();
        ApplyParagraphScope();
        _firstParagraph.Resources[AccentKey] = _updatedBrush;
        MoveToSecondDocument();
        UpdateReceipt("Named Run reparented to the second document");
    }

    /// <summary>Runs every resource and ownership transition in sequence.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnRunFullScenario(object sender, RoutedEventArgs e)
    {
        ResetScenario();
        ApplyParagraphScope();
        _firstParagraph.Resources[AccentKey] = _updatedBrush;
        _stage = UpdatedResourceStage;
        MoveToSecondDocument();
        UpdateReceipt("Full scope, mutation, traversal, and reparent scenario");
    }

    /// <summary>Restores the initial document and resource state.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs e) => ResetScenario();

    /// <summary>Creates both document trees and selects the original document.</summary>
    private void ResetScenario()
    {
        Resources[AccentKey] = _hostBrush;
        _targetRun = new(TargetText) { Name = TargetName };
        _firstSpan = new(_targetRun) { Name = "PrimarySpan" };
        _firstParagraph = new(_firstSpan) { Name = "PrimaryParagraph" };
        _firstSection = new(_firstParagraph) { Name = "PrimarySection" };
        _firstDocument = new(_firstSection) { Name = "PrimaryDocument", FontSize = DocumentFontSize };

        _secondParagraph = new() { Name = "SecondaryParagraph" };
        _secondDocument = new(_secondParagraph) { Name = "SecondaryDocument", FontSize = DocumentFontSize };
        _secondDocument.Resources[AccentKey] = _movedBrush;

        DocumentHost.Document = _firstDocument;
        _targetRun.SetResourceReference(dp: TextElement.ForegroundProperty, name: AccentKey);
        _stage = InitialStage;
        UpdateReceipt("Initial host resource lookup");
    }

    /// <summary>Resets a completed scenario before applying a first-document operation.</summary>
    private void EnsureFirstDocument()
    {
        if (_stage != ReparentedStage)
        {
            return;
        }

        ResetScenario();
    }

    /// <summary>Installs the nearer resource scope on the first Paragraph.</summary>
    private void ApplyParagraphScope()
    {
        _firstParagraph.Resources[AccentKey] = _paragraphBrush;
        _stage = ParagraphScopeStage;
    }

    /// <summary>Transfers the target Run through the owning inline collections.</summary>
    private void MoveToSecondDocument()
    {
        _ = _firstSpan.Inlines.Remove(_targetRun);
        _secondParagraph.Inlines.Add(_targetRun);
        DocumentHost.Document = _secondDocument;
        _stage = ReparentedStage;
    }

    /// <summary>Refreshes the visible compatibility receipt.</summary>
    /// <param name="operation">The operation shown to the user.</param>
    private void UpdateReceipt(string operation)
    {
        var reparented = _stage == ReparentedStage;
        var activeDocument = reparented ? _secondDocument : _firstDocument;
        var inactiveDocument = reparented ? _firstDocument : _secondDocument;
        DependencyObject expectedParent = reparented ? _secondParagraph : _firstSpan;
        var expectedBrush = GetExpectedBrush();

        var runChildren = Snapshot(_targetRun);
        var rootChildren = Snapshot(activeDocument);
        var found = LogicalTreeHelper.FindLogicalNode(activeDocument, TargetName);
        var absentFromInactive = LogicalTreeHelper.FindLogicalNode(inactiveDocument, TargetName) is null;
        var resource = _targetRun.TryFindResource(AccentKey);
        var parentMatches = ReferenceEquals(LogicalTreeHelper.GetParent(_targetRun), expectedParent);
        var rootChildMatches = rootChildren.Length == 1 && rootChildren[0] is FrameworkContentElement;
        var textChildMatches = runChildren.Length == 1 && Equals(runChildren[0], TargetText);
        var resourceMatches = ReferenceEquals(resource, expectedBrush);
        var foregroundMatches = _targetRun.Foreground is SolidColorBrush actual && actual.Color == expectedBrush.Color;
        var checks = new[]
        {
            ReferenceEquals(found, _targetRun),
            absentFromInactive,
            parentMatches,
            rootChildMatches,
            textChildMatches,
            resourceMatches,
            foregroundMatches,
        };
        var pass = Array.TrueForAll(checks, static value => value);

        ResultStatus.Text = $"{operation}: {(pass ? "PASS" : "FAIL")} | stage={_stage} " +
            $"| named={ReferenceEquals(found, _targetRun)} | inactive-clear={absentFromInactive}";
        TraversalStatus.Text = $"Traversal: {DescribePath()} | root children={rootChildren.Length} | Run text child={textChildMatches}";
        ResourceStatus.Text = $"Resource: expected={DescribeBrush(expectedBrush)} | lookup={DescribeBrush(resource as Brush)} " +
            $"| foreground={DescribeBrush(_targetRun.Foreground)} | identity={resourceMatches}";
        MutationStatus.Text = DescribeMutation();
    }

    /// <summary>Gets the brush expected at the current scenario stage.</summary>
    /// <returns>The effective live-resource value.</returns>
    private SolidColorBrush GetExpectedBrush() => _stage switch
    {
        InitialStage => _hostBrush,
        ParagraphScopeStage => _paragraphBrush,
        UpdatedResourceStage => _updatedBrush,
        _ => _movedBrush,
    };

    /// <summary>Describes the ownership and resource transition represented by the current stage.</summary>
    /// <returns>The explanatory receipt text.</returns>
    private string DescribeMutation() => _stage switch
    {
        InitialStage => "Initial state resolves the Window resource through the RichTextBox formatting owner.",
        ParagraphScopeStage => "A nearer Paragraph.Resources entry now wins without replacing the live resource expression.",
        UpdatedResourceStage => "Replacing the same Paragraph resource updates the Run foreground on the next effective-value read.",
        _ => "The Run was removed from its Span, attached to another Paragraph and FlowDocument, found only from the new root, and resolved the second document's resource.",
    };

    /// <summary>Describes the current public logical parent chain.</summary>
    /// <returns>The formatted path from the Run to its root.</returns>
    private string DescribePath()
    {
        var names = new List<string>();
        var seen = new HashSet<DependencyObject>();
        DependencyObject? node = _targetRun;
        while (node is not null && seen.Add(node))
        {
            var name = node switch
            {
                FrameworkElement element => element.Name,
                FrameworkContentElement content => content.Name,
                _ => string.Empty,
            };
            names.Add(string.IsNullOrEmpty(name) ? node.GetType().Name : name);
            node = LogicalTreeHelper.GetParent(node);
        }

        names.Add(node is null ? "null" : "cycle");
        return string.Join(" -> ", names);
    }
}
