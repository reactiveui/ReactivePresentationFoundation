// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides ordinary custom-storage visual parenting and framework context safety.</summary>
public partial class Visual
{
    /// <summary>Reads logical ancestry where a framework object supplies it.</summary>
    /// <param name="value">The current ancestor.</param>
    /// <returns>The actual context ancestor.</returns>
    internal static DependencyObject? GetParentContext(DependencyObject value) => (value as IParentContext)?.LogicalParentContext ?? GetPhysicalParent(value);

    /// <summary>Rejects cycles through both current ancestry and masked visual fallback ancestry.</summary>
    /// <param name="parent">The proposed owner.</param>
    /// <param name="child">The actual object to attach.</param>
    internal static void ValidateParentContextAttachment(DependencyObject parent, object child)
    {
        DependencyObject? ancestor = parent;
        List<DependencyObject>? pending = null;
        HashSet<DependencyObject>? visited = null;
        while (ancestor is not null)
        {
            if (ReferenceEquals(ancestor, child))
            {
                throw new InvalidOperationException("Parent context cannot contain a cycle.");
            }

            if (visited?.Add(ancestor) == false)
            {
                ancestor = TakePendingParent(pending);
                continue;
            }

            ancestor = GetNextContextAncestor(ancestor, ref pending, ref visited);
        }
    }

    /// <summary>Attaches an actual child when custom storage supplies the declared visual hooks.</summary>
    /// <param name="child">The visual child, or null for an empty custom slot.</param>
    protected void AddVisualChild(Visual? child)
    {
        VerifyAccess();
        if (child is null)
        {
            return;
        }

        AttachVisual(child);
    }

    /// <summary>Detaches the actual child before custom storage publishes another slot.</summary>
    /// <param name="child">The visual child, or null for an empty custom slot.</param>
    protected void RemoveVisualChild(Visual? child)
    {
        VerifyAccess();
        if (child is null)
        {
            return;
        }

        child.VerifyAccess();
        DetachVisual(child);
    }

    /// <summary>Reads the physical owner of a visual: its visual parent, the surface that hosts it or the parent of a three-dimensional visual.</summary>
    /// <param name="value">The visual or three-dimensional visual.</param>
    /// <returns>The physical owner, or null.</returns>
    private static DependencyObject? GetPhysicalParent(DependencyObject value) => value switch
    {
        Visual visual => visual.ParentVisual ?? (DependencyObject?)visual.Host3D,
        Media3D.Visual3D visual3D => visual3D.Parent3D,
        _ => null,
    };

    /// <summary>Preserves a masked visual branch before following the logical-first route.</summary>
    /// <param name="ancestor">The already admitted current ancestor.</param>
    /// <param name="pending">The lazily allocated branch stack.</param>
    /// <param name="visited">The identity set created only for a branching route.</param>
    /// <returns>The next actual ancestor.</returns>
    private static DependencyObject? GetNextContextAncestor(
        DependencyObject ancestor,
        ref List<DependencyObject>? pending,
        ref HashSet<DependencyObject>? visited)
    {
        var logical = (ancestor as IParentContext)?.LogicalParentContext;
        var visual = GetPhysicalParent(ancestor);
        if (logical is not null && visual is not null && !ReferenceEquals(logical, visual))
        {
            pending ??= [];
            visited ??= [with(comparer: ReferenceEqualityComparer.Instance)];
            _ = visited.Add(ancestor);
            pending.Add(visual);
        }

        return logical ?? visual ?? TakePendingParent(pending);
    }

    /// <summary>Takes a deferred masked visual branch without allocating on linear ancestry.</summary>
    /// <param name="pending">The lazily allocated branch stack.</param>
    /// <returns>The next unvisited branch, or null.</returns>
    private static DependencyObject? TakePendingParent(List<DependencyObject>? pending)
    {
        if (pending is not { Count: > 0 })
        {
            return null;
        }

        var ancestor = pending[^1];
        pending.RemoveAt(pending.Count - 1);
        return ancestor;
    }

    /// <summary>Captures only nearest framework contexts before any framework callback runs.</summary>
    /// <param name="parent">The transparent visual container.</param>
    /// <param name="descendants">The lazily allocated immutable route contents.</param>
    private static void CaptureTransparentContextDescendants(
        Visual parent,
        ref List<(Visual Element, IVisualParentContext Context, Visual? Parent, ulong VisualVersion, ulong ContextVersion)>? descendants)
    {
        foreach (var child in parent._children)
        {
            if (child is IVisualParentContext context)
            {
                descendants ??= [];
                descendants.Add((child, context, child.ParentVisual, child._parentChangeVersion, context.ContextVersion));
            }
            else
            {
                CaptureTransparentContextDescendants(child, ref descendants);
            }
        }
    }

    /// <summary>Rejects cycles through mixed logical and visual ancestry before storage changes.</summary>
    /// <param name="child">The proposed visual child.</param>
    private void ValidateContextAttachment(Visual child)
    {
        ValidateParentContextAttachment(this, child);
    }

    /// <summary>Refreshes nearest framework descendants after a transparent visual changes parent.</summary>
    /// <param name="parent">The captured actual visual parent.</param>
    /// <param name="version">The captured ownership revision.</param>
    /// <param name="failure">The first original notification failure.</param>
    private void NotifyTransparentContextDescendants(Visual? parent, ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (this is IVisualParentContext || _parentChangeVersion != version || !ReferenceEquals(ParentVisual, parent))
        {
            return;
        }

        List<(Visual Element, IVisualParentContext Context, Visual? Parent, ulong VisualVersion, ulong ContextVersion)>? descendants = null;
        CaptureTransparentContextDescendants(this, ref descendants);
        if (descendants is null)
        {
            return;
        }

        foreach (var entry in descendants)
        {
            if (_parentChangeVersion != version || !ReferenceEquals(ParentVisual, parent))
            {
                break;
            }

            if (!entry.Element.IsCurrentTransparentContext(entry.Parent, entry.VisualVersion, entry.Context, entry.ContextVersion, this))
            {
                continue;
            }

            try
            {
                entry.Context.RefreshVisualAncestorContext();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Checks the captured route before a framework context notification.</summary>
    /// <param name="parent">The captured direct parent.</param>
    /// <param name="visualVersion">The captured visual revision.</param>
    /// <param name="context">The captured framework context.</param>
    /// <param name="contextVersion">The captured framework revision.</param>
    /// <param name="ancestor">The captured transparent ancestor.</param>
    /// <returns>Whether every captured revision and actual route remains current.</returns>
    private bool IsCurrentTransparentContext(Visual? parent, ulong visualVersion, IVisualParentContext context, ulong contextVersion, Visual ancestor) =>
        _parentChangeVersion == visualVersion && ReferenceEquals(ParentVisual, parent) &&
        context.ContextVersion == contextVersion && IsActualVisualDescendantOf(ancestor);

    /// <summary>Checks actual visual ancestry after a callback may have moved an intermediate bridge.</summary>
    /// <param name="ancestor">The captured transparent ancestor.</param>
    /// <returns>Whether the visual still belongs below that ancestor.</returns>
    private bool IsActualVisualDescendantOf(Visual ancestor)
    {
        for (var current = ParentVisual; current is not null; current = current.ParentVisual)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }
}
