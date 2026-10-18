// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies public logical traversal through real document content.</summary>
public sealed class LogicalTreeHelperTests
{
    /// <summary>The named terminal node.</summary>
    private const string TargetName = "TargetRun";

    /// <summary>Traverses names, ownership and the ordinary string child of a Run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentTraversalUsesProviderOrderAndCurrentOwnership()
    {
        var run = new Run("terminal text") { Name = TargetName };
        var span = new Span(run) { Name = "NamedSpan" };
        var paragraph = new Paragraph(span) { Name = "NamedParagraph" };
        var section = new Section(paragraph) { Name = "NamedSection" };
        var document = new FlowDocument(section) { Name = "DocumentRoot" };

        var documentChildren = Snapshot(document);
        var sectionChildren = Snapshot(section);
        var paragraphChildren = Snapshot(paragraph);
        var spanChildren = Snapshot(span);
        var runChildren = Snapshot(run);

        await Assert.That(documentChildren.Length).IsEqualTo(1);
        await Assert.That(ReferenceEquals(documentChildren[0], section)).IsTrue();
        await Assert.That(sectionChildren.Length == 1 && ReferenceEquals(sectionChildren[0], paragraph)).IsTrue();
        await Assert.That(paragraphChildren.Length == 1 && ReferenceEquals(paragraphChildren[0], span)).IsTrue();
        await Assert.That(spanChildren.Length == 1 && ReferenceEquals(spanChildren[0], run)).IsTrue();
        await Assert.That(runChildren.Length == 1 ? runChildren[0] : null).IsEqualTo("terminal text");
        await Assert.That(ReferenceEquals(LogicalTreeHelper.GetParent(run), span)).IsTrue();
        await Assert.That(ReferenceEquals(LogicalTreeHelper.FindLogicalNode(document, TargetName), run)).IsTrue();

        _ = span.Inlines.Remove(run);
        await Assert.That(LogicalTreeHelper.GetParent(run)).IsNull();
        await Assert.That(LogicalTreeHelper.FindLogicalNode(document, TargetName)).IsNull();
    }

    /// <summary>Copies one single-use logical provider cursor for stable assertions.</summary>
    /// <param name="node">The node whose current children are required.</param>
    /// <returns>The provider-order snapshot.</returns>
    private static object[] Snapshot(DependencyObject node)
    {
        var result = new List<object>();
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            result.Add(child);
        }

        return [.. result];
    }
}
