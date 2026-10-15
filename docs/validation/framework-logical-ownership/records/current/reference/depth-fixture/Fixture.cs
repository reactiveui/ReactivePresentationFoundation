using System.Collections;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

/// <summary>Checks bounded deep context propagation using canonical protected ownership APIs.</summary>
public static class LogicalContextDepthReferenceFixture
{
    private const int VisualFrameworkLinks = 128;
    private const int TransparentVisualsPerLink = 3;
    private const int LogicalLinks = 256;
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
        "BoundedContextDepthProbe", typeof(int), typeof(ContextOwner),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits));
    private static readonly DependencyProperty ContextOwnerProperty = DependencyProperty.RegisterAttached(
        "BoundedContextDepthOwner", typeof(object), typeof(ContextOwner),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Checks 128 framework links, each separated by three plain visual containers.</summary>
    public static int VerifyVisualDepth128()
    {
        var root = new ContextOwner();
        var nodes = new List<ContextOwner> { root };
        var edges = new List<(Visual Parent, Visual Child)>();
        var current = root;
        for (var depth = 0; depth < VisualFrameworkLinks; depth++)
        {
            var first = new BridgeVisual();
            current.AttachVisual(first);
            edges.Add((current, first));
            var previous = first;
            for (var bridge = 1; bridge < TransparentVisualsPerLink; bridge++)
            {
                var next = new BridgeVisual();
                previous.Attach(next);
                edges.Add((previous, next));
                previous = next;
            }

            var child = new ContextOwner();
            previous.Attach(child);
            edges.Add((previous, child));
            nodes.Add(child);
            current = child;
        }

        var checks = new CheckState();
        Prime(nodes, checks);
        CheckVisualAncestry(nodes, edges, checks);
        root.SetValue(ContextOwnerProperty, root);
        root.SetValue(ProbeProperty, 42);
        CheckValues(nodes, root, 42, checks);
        CheckVisualAncestry(nodes, edges, checks);
        root.SetValue(ProbeProperty, 11);
        CheckValues(nodes, root, 11, checks);
        CheckVisualAncestry(nodes, edges, checks);
        root.ClearValue(ProbeProperty);
        CheckValues(nodes, root, 0, checks);
        CheckVisualAncestry(nodes, edges, checks);
        root.ClearValue(ContextOwnerProperty);
        CheckValues(nodes, null, 0, checks);
        CheckVisualAncestry(nodes, edges, checks);
        for (var index = edges.Count - 1; index >= 0; index--)
        {
            var edge = edges[index];
            if (edge.Parent is ContextOwner owner)
            {
                owner.DetachVisual(edge.Child);
            }
            else
            {
                ((BridgeVisual)edge.Parent).Detach(edge.Child);
            }
        }

        foreach (var node in nodes)
        {
            checks.Check(node.Parent is null && VisualTreeHelper.GetParent(node) is null, "Visual cleanup retained a framework parent.");
            checks.Check(Equals(node.GetValue(ProbeProperty), 0) && node.GetValue(ContextOwnerProperty) is null, "Visual cleanup retained an inherited value.");
        }

        return Complete("visual-depth", VisualFrameworkLinks, nodes.Count, edges.Count, checks);
    }

    /// <summary>Checks 256 logical links without visual adoption or an external inheritance parent.</summary>
    public static int VerifyLogicalDepth256()
    {
        var root = new ContextOwner();
        var nodes = new List<ContextOwner> { root };
        var current = root;
        for (var depth = 0; depth < LogicalLinks; depth++)
        {
            var child = new ContextOwner();
            current.AttachLogical(child);
            nodes.Add(child);
            current = child;
        }

        var checks = new CheckState();
        Prime(nodes, checks);
        CheckLogicalAncestry(nodes, checks);
        root.SetValue(ContextOwnerProperty, root);
        root.SetValue(ProbeProperty, 42);
        CheckValues(nodes, root, 42, checks);
        CheckLogicalAncestry(nodes, checks);
        root.SetValue(ProbeProperty, 11);
        CheckValues(nodes, root, 11, checks);
        CheckLogicalAncestry(nodes, checks);
        root.ClearValue(ProbeProperty);
        CheckValues(nodes, root, 0, checks);
        CheckLogicalAncestry(nodes, checks);
        root.ClearValue(ContextOwnerProperty);
        CheckValues(nodes, null, 0, checks);
        CheckLogicalAncestry(nodes, checks);
        for (var index = nodes.Count - 1; index > 0; index--)
        {
            nodes[index - 1].DetachLogical(nodes[index]);
        }

        CheckValues(nodes, null, 0, checks);
        foreach (var node in nodes)
        {
            checks.Check(node.Parent is null && VisualTreeHelper.GetParent(node) is null && node.LogicalCount == 0, "Logical cleanup retained ownership.");
        }

        return Complete("logical-depth", LogicalLinks, nodes.Count, 0, checks);
    }

    private static void Prime(List<ContextOwner> nodes, CheckState checks)
    {
        foreach (var node in nodes)
        {
            checks.Check(Equals(node.GetValue(ProbeProperty), 0), "An initial probe value was not the default.");
            checks.Check(node.GetValue(ContextOwnerProperty) is null, "An initial context identity was not null.");
        }
    }

    private static void CheckValues(List<ContextOwner> nodes, object? expectedOwner, int expectedValue, CheckState checks)
    {
        foreach (var node in nodes)
        {
            checks.Check(Equals(node.GetValue(ProbeProperty), expectedValue), $"A framework node did not observe {expectedValue}.");
            checks.Check(ReferenceEquals(node.GetValue(ContextOwnerProperty), expectedOwner), "A framework node observed the wrong context identity.");
        }
    }

    private static void CheckVisualAncestry(List<ContextOwner> nodes, List<(Visual Parent, Visual Child)> edges, CheckState checks)
    {
        checks.Check(VisualTreeHelper.GetParent(nodes[0]) is null, "The visual root acquired a parent.");
        foreach (var node in nodes)
        {
            checks.Check(node.Parent is null && node.LogicalCount == 0, "A visual link acquired logical ownership.");
        }

        foreach (var edge in edges)
        {
            checks.Check(ReferenceEquals(VisualTreeHelper.GetParent(edge.Child), edge.Parent), "A visual edge has the wrong actual parent.");
            checks.Check(VisualTreeHelper.GetChildrenCount(edge.Parent) == 1 && ReferenceEquals(VisualTreeHelper.GetChild(edge.Parent, 0), edge.Child), "The authoritative visual slot disagrees with the actual edge.");
        }
    }

    private static void CheckLogicalAncestry(List<ContextOwner> nodes, CheckState checks)
    {
        for (var index = 0; index < nodes.Count; index++)
        {
            var node = nodes[index];
            checks.Check(ReferenceEquals(node.Parent, index == 0 ? null : nodes[index - 1]), "A logical node has the wrong actual parent.");
            checks.Check(VisualTreeHelper.GetParent(node) is null && VisualTreeHelper.GetChildrenCount(node) == 0, "A logical-only node acquired visual ownership.");
            checks.Check(node.LogicalCount == (index == nodes.Count - 1 ? 0 : 1), "A logical content slot has the wrong width.");
            if (index < nodes.Count - 1)
            {
                checks.Check(ReferenceEquals(node.FirstLogical, nodes[index + 1]), "The authoritative logical slot has the wrong identity.");
            }
        }
    }

    private static int Complete(string mode, int links, int frameworkNodes, int visualEdges, CheckState checks)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { mode, links, frameworkNodes, visualEdges, checks = checks.Count, firstFailure = checks.FirstFailure, passed = checks.FirstFailure is null }));
        return checks.FirstFailure is null ? 31 : 1;
    }

    private sealed class CheckState
    {
        internal int Count { get; private set; }
        internal string? FirstFailure { get; private set; }

        internal void Check(bool passed, string message)
        {
            Count++;
            if (!passed)
            {
                FirstFailure ??= message;
            }
        }
    }

    private sealed class ContextOwner : FrameworkElement
    {
        private readonly List<ContextOwner> _logical = [];
        private Visual? _visual;

        internal int LogicalCount => _logical.Count;
        internal ContextOwner? FirstLogical => _logical.Count == 0 ? null : _logical[0];
        protected override IEnumerator LogicalChildren => _logical.GetEnumerator();
        protected override int VisualChildrenCount => _visual is null ? 0 : 1;
        protected override Visual GetVisualChild(int index) => index == 0 && _visual is { } child ? child : throw new ArgumentOutOfRangeException(nameof(index));

        internal void AttachLogical(ContextOwner child)
        {
            _logical.Add(child);
            AddLogicalChild(child);
        }

        internal void DetachLogical(ContextOwner child)
        {
            _logical.Remove(child);
            RemoveLogicalChild(child);
        }

        internal void AttachVisual(Visual child)
        {
            _visual = child;
            AddVisualChild(child);
        }

        internal void DetachVisual(Visual child)
        {
            _visual = null;
            RemoveVisualChild(child);
        }
    }

    private sealed class BridgeVisual : Visual
    {
        private Visual? _child;

        protected override int VisualChildrenCount => _child is null ? 0 : 1;
        protected override Visual GetVisualChild(int index) => index == 0 && _child is { } child ? child : throw new ArgumentOutOfRangeException(nameof(index));

        internal void Attach(Visual child)
        {
            _child = child;
            AddVisualChild(child);
        }

        internal void Detach(Visual child)
        {
            _child = null;
            RemoveVisualChild(child);
        }
    }
}
