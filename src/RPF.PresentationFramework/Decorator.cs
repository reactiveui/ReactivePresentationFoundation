// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using LogicalChildChange = (
    System.Windows.FrameworkElement Element,
    System.Windows.DependencyObject? Parent,
    System.Windows.DependencyObject? OldParent,
    ulong OwnershipVersion,
    ulong ContextVersion,
    ulong VisualVersion);

namespace System.Windows.Controls;

/// <summary>Owns one logical and visual child.</summary>
[Markup.ContentProperty(nameof(Child))]
[Localizability(LocalizationCategory.Ignore, Readability = Readability.Unreadable)]
public class Decorator : FrameworkElement, Markup.IAddChild
{
    /// <summary>Stores the authoritative single-child membership independently of virtual accessors.</summary>
    private UIElement? _child;

    /// <summary>Exposes the proposed slot during owner initialization before either parent link is committed.</summary>
    private UIElement? _initializingChild;

    /// <summary>Tracks child assignment attempts that can invalidate an outer transaction.</summary>
    private ulong _childAssignmentVersion;

    /// <summary>Gets or sets the single logical and visual child.</summary>
    [DefaultValue(null)]
#nullable disable annotations
    public virtual UIElement Child
#nullable restore annotations
    {
        get => DeclaredChild;

        set => SetChild(value);
    }

    /// <summary>Gets the current child assignment authority.</summary>
    internal ulong ChildAssignmentVersion => _childAssignmentVersion;

    /// <summary>Gets actual single-child storage for exact-type context capture without a temporary enumerator.</summary>
    internal UIElement? RetainedChild => _child;

    /// <summary>Gets the slot exposed through the public and protected child queries.</summary>
    internal UIElement? DeclaredChild => _initializingChild ?? _child;

    /// <summary>Gets a snapshot enumerator for the derived logical content model.</summary>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            return new ChildEnumerator(DeclaredChild);
        }
    }

    /// <summary>Gets the declared visual child count.</summary>
    protected override int VisualChildrenCount => DeclaredChild is null ? 0 : 1;

    /// <summary>Gets the single declared visual child.</summary>
    /// <param name="index">The child index, which must be zero.</param>
    /// <returns>The retained child.</returns>
#nullable disable annotations
    protected override Visual GetVisualChild(int index)
#nullable restore annotations
    {
        if (index != 0 || DeclaredChild is not { } child)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return child;
    }

    /// <summary>Measures the single child within the available content area.</summary>
    /// <param name="constraint">The available content size.</param>
    /// <returns>The child's desired size, or zero for empty content.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        _child?.Measure(constraint);
        return _child?.DesiredSize ?? default;
    }

    /// <summary>Arranges the child to fill the content area.</summary>
    /// <param name="arrangeSize">The allocated content size.</param>
    /// <returns>The allocated size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Decorator override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        _child?.Arrange(new(0, 0, arrangeSize.Width, arrangeSize.Height));
        return arrangeSize;
    }

    /// <summary>Adds one visual child through the same virtual property used by ordinary application code.</summary>
    /// <param name="value">The child object.</param>
    void Markup.IAddChild.AddChild(object value)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(value);
        if (value is not UIElement child)
        {
            throw new ArgumentException("Decorator content must be a UIElement.", nameof(value));
        }

        if (Child is not null)
        {
            throw new InvalidOperationException("Decorator can contain only one child.");
        }

        Child = child;
    }

    /// <summary>Accepts insignificant markup whitespace.</summary>
    /// <param name="text">The text node.</param>
    void Markup.IAddChild.AddText(string text)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("Decorator cannot contain text.", nameof(text));
    }

    /// <summary>Captures initialization authority before any replacement notification can reenter.</summary>
    /// <param name="value">The originally committed child.</param>
    /// <returns>The existing raw logical revision, or zero for a nonframework visual.</returns>
    private static ulong CaptureLogicalInitializationVersion(UIElement? value) => (value as FrameworkElement)?.LogicalOwnershipVersion ?? 0;

    /// <summary>Prepares all capacity and ownership before committing pointers and the authoritative slot.</summary>
    /// <param name="value">The replacement child, or null.</param>
    private void SetChild(UIElement? value)
    {
        VerifyAccess();
        if (ReferenceEquals(DeclaredChild, value))
        {
            return;
        }

        if (value is not null)
        {
            PrepareReplacement(value);
        }

        _childAssignmentVersion = unchecked(_childAssignmentVersion + 1);
        if (value is not null && CanCompleteInitialization && !InitializeOwnerForChild(value))
        {
            return;
        }

        _initializingChild = null;
        var previous = _child;
        var oldVisual = previous is null ? null : CommitChildDetachment(previous);
        var oldLogical = previous is null ? null : CommitLogicalChildDetachment(previous);
        VisualParentChange? newVisual = value is null ? null : CommitPreparedChildAttachment(value, VisualChildren.Count);
        var newLogical = value is null ? null : CommitPreparedLogicalChildAttachment(value);
        _child = value;
        PublishReplacement(oldLogical, oldVisual, newLogical, newVisual, value);
    }

    /// <summary>Validates both routes before any retained membership changes.</summary>
    /// <param name="value">The proposed child.</param>
    private void PrepareReplacement(UIElement value)
    {
        PrepareChildAttachment(value);
        PrepareLogicalChildAttachment(value);
    }

    /// <summary>Runs owner initialization while the proposed child is observable and permits a callback to replace it.</summary>
    /// <param name="value">The proposed child.</param>
    /// <returns>Whether the original assignment remains current.</returns>
    private bool InitializeOwnerForChild(UIElement value)
    {
        _initializingChild = value;
        try
        {
            CompleteInitialization();
            if (!ReferenceEquals(_initializingChild, value))
            {
                return false;
            }
        }
        finally
        {
            _initializingChild = null;
        }

        // The callback can independently attach the proposal to a different owner.
        PrepareReplacement(value);
        return true;
    }

    /// <summary>Publishes committed phases and invalidates layout without overwriting callback winners.</summary>
    /// <param name="oldLogical">The removed logical transition.</param>
    /// <param name="oldVisual">The removed physical transition.</param>
    /// <param name="newLogical">The attached logical transition.</param>
    /// <param name="newVisual">The attached physical transition.</param>
    /// <param name="value">The originally committed child.</param>
    private void PublishReplacement(LogicalChildChange? oldLogical, VisualParentChange? oldVisual, LogicalChildChange? newLogical, VisualParentChange? newVisual, UIElement? value)
    {
        var logicalVersion = CaptureLogicalInitializationVersion(value);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        PublishChildParentChanges(oldLogical, oldVisual, ref failure);
        PublishChildParentChanges(newLogical, newVisual, ref failure);
        if (!newLogical.HasValue && value is not null && ReferenceEquals(_child, value) && newVisual is { IsCurrent: true } && IsLogicalInitializationCurrent(value, logicalVersion))
        {
            InitializeSubtreePreservingFailure(value, ref failure);
        }

        try
        {
            InvalidateMeasure();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Retains physical-only initialization for nonframework visuals while fencing a preowned framework child's logical ABA.</summary>
    /// <param name="value">The originally committed child.</param>
    /// <param name="version">The captured raw logical revision.</param>
    /// <returns>Whether logical ownership still permits this initialization phase.</returns>
    private bool IsLogicalInitializationCurrent(UIElement value, ulong version) => value is not FrameworkElement element ||
        (element.LogicalOwnershipVersion == version && ReferenceEquals(element.Parent, this));

    /// <summary>Enumerates one captured child without maintaining a parallel logical membership list.</summary>
    /// <param name="child">The captured child, or null.</param>
    private sealed class ChildEnumerator(UIElement? child) : IEnumerator
    {
        /// <summary>Stores whether the single captured child is current or exhausted.</summary>
        private int _position = -1;

        /// <summary>Gets the current captured child.</summary>
        public object Current => _position == 0 && child is not null ? child : throw new InvalidOperationException();

        /// <summary>Advances to the single captured child.</summary>
        /// <returns>Whether a child is current.</returns>
        public bool MoveNext()
        {
            if (_position < 0 && child is not null)
            {
                _position = 0;
                return true;
            }

            _position = 1;
            return false;
        }

        /// <summary>Returns the enumerator to its initial position.</summary>
        public void Reset() => _position = -1;
    }
}
