// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Windows.Media;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="UIElement"/> to automation clients.</summary>
public class UIElementAutomationPeer : AutomationPeer
{
    /// <summary>Scales a size to its midpoint.</summary>
    private const double Half = 0.5;

    /// <summary>The value of a position in a set, and of the size of a set, that was not given.</summary>
    private const int UnsetSetValue = -1;

    /// <summary>Remembers, for each peer type, whether its children come from the default walk.</summary>
    private static readonly ConcurrentDictionary<Type, bool> DefaultChildrenByType = new();

    /// <summary>Stores the adaptor that exposes the synchronized input pattern, once it is requested.</summary>
    private MS.Internal.Automation.SynchronizedInputAdaptor? _synchronizedInputPattern;

    /// <summary>Initializes a new instance of the <see cref="UIElementAutomationPeer"/> class.</summary>
    /// <param name="owner">The element this peer describes.</param>
    public UIElementAutomationPeer(UIElement owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Owner = owner;
    }

    /// <summary>Gets the element this peer describes.</summary>
    public UIElement Owner { get; }

    /// <summary>Gets the peer for an element, creating and caching it on first use.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The peer, or null when the element type has no peer.</returns>
    public static AutomationPeer? CreatePeerForElement(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetAutomationPeer();
    }

    /// <summary>Gets the peer for an element only if it was already created.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The cached peer, or null.</returns>
    public static AutomationPeer? FromElement(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.PeekAutomationPeer();
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.SynchronizedInput ? _synchronizedInputPattern ??= new MS.Internal.Automation.SynchronizedInputAdaptor(Owner) : null;

    /// <inheritdoc/>
    internal override AutomationPeer? ResolveParent()
    {
        for (var visual = Owner.ParentVisual; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is UIElement element && element.GetAutomationPeer() is { } peer)
            {
                return peer;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    internal override List<AutomationPeer>? CreateChildren()
    {
        // A peer that overrides GetChildrenCore keeps its own list. The default walk allocates a list only when it finds a child.
        if (!UsesDefaultChildren())
        {
            return GetChildrenCore();
        }

        List<AutomationPeer>? children = null;
        CollectChildren(Owner, ref children);
        return children;
    }

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore() => AutomationProperties.GetAcceleratorKey(Owner);

    /// <inheritdoc/>
    protected override string GetAccessKeyCore() => AutomationProperties.GetAccessKey(Owner);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => AutomationProperties.GetAutomationId(Owner);

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore()
    {
        if (!IsEffectivelyVisible(Owner))
        {
            return Rect.Empty;
        }

        double x = 0;
        double y = 0;
        for (Visual? visual = Owner; visual is not null; visual = visual.ParentVisual)
        {
            x += visual.Bounds.X;
            y += visual.Bounds.Y;
        }

        var size = Owner.RenderSize;
        return new(x, y, size.Width, size.Height);
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer>? children = null;
        CollectChildren(Owner, ref children);
        return children ?? [];
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override Point GetClickablePointCore()
    {
        var bounds = GetBoundingRectangleCore();
        return bounds.IsEmpty ? new(double.NaN, double.NaN) : new(bounds.X + (bounds.Width * Half), bounds.Y + (bounds.Height * Half));
    }

    /// <inheritdoc/>
    protected override AutomationHeadingLevel GetHeadingLevelCore() => AutomationProperties.GetHeadingLevel(Owner);

    /// <inheritdoc/>
    protected override string GetHelpTextCore() => AutomationProperties.GetHelpText(Owner);

    /// <inheritdoc/>
    protected override string GetItemStatusCore() => AutomationProperties.GetItemStatus(Owner);

    /// <inheritdoc/>
    protected override string GetItemTypeCore() => AutomationProperties.GetItemType(Owner);

    /// <inheritdoc/>
    protected override AutomationPeer? GetLabeledByCore() => AutomationProperties.GetLabeledBy(Owner) is { } label ? CreatePeerForElement(label) : null;

    /// <inheritdoc/>
    protected override AutomationLiveSetting GetLiveSettingCore() => AutomationProperties.GetLiveSetting(Owner);

    /// <inheritdoc/>
    protected override string GetNameCore() => AutomationProperties.GetName(Owner) is { Length: > 0 } name ? name : GetLabeledByCore()?.GetName() ?? string.Empty;

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None;

    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
    {
        var position = AutomationProperties.GetPositionInSet(Owner);
        return position == UnsetSetValue && GetSetControllerPeer() is { } controller ? controller.GetPositionInSet() : position;
    }

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
    {
        var size = AutomationProperties.GetSizeOfSet(Owner);
        return size == UnsetSetValue && GetSetControllerPeer() is { } controller ? controller.GetSizeOfSet() : size;
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Owner.IsKeyboardFocused;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => true;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <inheritdoc/>
    protected override bool IsDialogCore() => AutomationProperties.GetIsDialog(Owner);

    /// <inheritdoc/>
    protected override bool IsEnabledCore() => Owner.IsEnabled;

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => Owner.Focusable && Owner.IsEnabled && IsEffectivelyVisible(Owner);

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => AutomationProperties.GetIsOffscreenBehavior(Owner) switch
    {
        IsOffscreenBehavior.Onscreen => false,
        IsOffscreenBehavior.Offscreen => true,
        _ => !IsEffectivelyVisible(Owner),
    };

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => false;

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore() => AutomationProperties.GetIsRequiredForForm(Owner);

    /// <inheritdoc/>
    protected override void SetFocusCore() => Owner.Focus();

    /// <summary>Checks that an element and all its ancestors are visible.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when nothing in the chain is hidden or collapsed.</returns>
    private static bool IsEffectivelyVisible(UIElement element)
    {
        for (Visual? visual = element; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the peers below an element, looking through elements that have no peer of their own.</summary>
    /// <param name="parent">The visual whose children are walked.</param>
    /// <param name="children">The list receiving peers, created when the first peer is found.</param>
    private static void CollectChildren(Visual parent, ref List<AutomationPeer>? children)
    {
        var visuals = parent.VisualChildren;
        for (var index = 0; index < visuals.Count; index++)
        {
            var visual = visuals[index];
            if (visual is UIElement element && element.GetAutomationPeer() is { } peer)
            {
                (children ??= []).Add(peer);
            }
            else
            {
                CollectChildren(visual, ref children);
            }
        }
    }

    /// <summary>Gets the peer of the element that answers for the position of the owner in its set.</summary>
    /// <returns>The peer; null when the owner names no such element.</returns>
    private AutomationPeer? GetSetControllerPeer() => Owner.PositionAndSizeOfSetController is { } controller ? CreatePeerForElement(controller) : null;

    /// <summary>Checks whether this peer's children come from the default walk, which is true unless a derived peer overrides <c>GetChildrenCore</c>.</summary>
    /// <returns>True when the default walk supplies the children.</returns>
    private bool UsesDefaultChildren()
    {
        var type = GetType();
        if (DefaultChildrenByType.TryGetValue(type, out var known))
        {
            return known;
        }

        // A delegate to a virtual method names the method that will really run, so no reflection by name is needed and trimming is unaffected.
        Func<List<AutomationPeer>> core = GetChildrenCore;
        var usesDefault = core.Method.DeclaringType == typeof(UIElementAutomationPeer);
        DefaultChildrenByType[type] = usesDefault;
        return usesDefault;
    }
}
