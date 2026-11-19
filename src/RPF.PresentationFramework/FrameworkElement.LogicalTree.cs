// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows;

/// <summary>Provides logical ownership independently of retained visual membership.</summary>
public partial class FrameworkElement : IParentContext, IVisualParentContext
{
    /// <summary>Captures ordinary small child routes without allocating snapshot containers.</summary>
    private const int ContextChildInlineCapacity = 4;

    /// <summary>Reserves the first larger complete child route without changing inline admission.</summary>
    private const int ContextChildOverflowCapacity = 8;

    /// <summary>Retains only the top synchronous tree-change walk for this dispatcher thread.</summary>
    [ThreadStatic]
    private static ContextTreeChangeFrame? _contextTreeChange;

    /// <summary>Stores logical ownership and reusable context state only when needed.</summary>
    private LogicalOwnershipState? _logicalOwnership;

    /// <summary>Gets this element's actual logical parent.</summary>
#nullable disable annotations
    public DependencyObject Parent
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return _logicalOwnership?.Parent;
        }
    }

    /// <summary>Gets raw logical ownership authority without allocating context state.</summary>
    internal ulong LogicalOwnershipVersion => _logicalOwnership?.OwnershipVersion ?? 0;

    /// <inheritdoc/>
    internal override bool HasFrameworkInheritanceParent => GetInheritanceParent() is not null;

    /// <inheritdoc/>
    internal override DependencyObject? ValueSourceInheritanceParent => GetInheritanceParent();

    /// <summary>Gets the logical children supplied by a derived content model.</summary>
#nullable disable annotations
    protected internal virtual IEnumerator LogicalChildren
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return null;
        }
    }

    /// <summary>Completes a previously committed logical child's pending initialization.</summary>
    /// <param name="child">The already attached logical child.</param>
    internal static void CompleteLogicalChildInitialization(object child)
    {
        if (child is FrameworkElement element)
        {
            element.CompleteInitialization();
        }
        else if (child is FrameworkContentElement content)
        {
            content.CompleteInitialization();
        }
    }

    /// <summary>Captures an immutable property identity set only after a new identity is tracked.</summary>
    /// <returns>The reusable immutable property snapshot.</returns>
    internal DependencyProperty[] GetInheritedPropertySnapshot()
    {
        if (_logicalOwnership?.InheritedRequests is not { Count: > 0 } requests)
        {
            return [];
        }

        var state = _logicalOwnership;
        if (state.InheritedProperties is null || state.InheritedProperties.Length != requests.Count)
        {
            state.InheritedProperties = [.. requests.Keys];
        }

        return state.InheritedProperties;
    }

    /// <summary>Reserves one inherited identity before evaluating a potentially reentrant source.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The ancestry and exact property request revisions.</returns>
    internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) BeginInheritedValueUpdate(DependencyProperty property)
    {
        VerifyAccess();
        var state = _logicalOwnership ??= new();
        var requests = state.InheritedRequests ??= [];
        _ = requests.TryGetValue(property, out var revision);
        revision.RequestVersion = unchecked(revision.RequestVersion + 1);
        requests[property] = revision;
        return (state.Version, revision.RequestVersion, revision.SourceVersion);
    }

    /// <summary>Reads request authority without allocating inactive context state.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The current ancestry and exact property request revisions.</returns>
    internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) ReadInheritedValueContext(DependencyProperty property)
    {
        var revision = _logicalOwnership?.InheritedRequests?.GetValueOrDefault(property) ?? default;
        return (_logicalOwnership?.Version ?? 0, revision.RequestVersion, revision.SourceVersion);
    }

    /// <summary>Preserves a newer source assignment without fencing ordinary source writes.</summary>
    /// <param name="property">The changed identity.</param>
    internal override void InvalidateInheritedValueRequest(DependencyProperty property)
    {
        base.InvalidateInheritedValueRequest(property);
        if (property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { Inherits: true })
        {
            return;
        }

        var requests = (_logicalOwnership ??= new()).InheritedRequests ??= [];
        _ = requests.TryGetValue(property, out var revision);
        revision.SourceVersion = unchecked(revision.SourceVersion + 1);
        requests[property] = revision;
    }

    /// <summary>Attaches stored content only while its owner still selects the captured transition.</summary>
    /// <param name="child">The proposed logical content.</param>
    /// <param name="isCurrent">The owner-state check after initialization callbacks.</param>
    internal void AddLogicalChildIfCurrent(object? child, Func<bool> isCurrent) => AddLogicalChildCore(child, isCurrent);

    /// <summary>Establishes the parent of a child stored by the derived content model.</summary>
    /// <param name="child">The logical content, including nonvisual objects.</param>
#nullable disable annotations
    protected internal void AddLogicalChild(object child)
#nullable restore annotations
        => AddLogicalChildCore(child, null);

    /// <summary>Clears this owner's parent pointer after derived storage removes the child.</summary>
    /// <param name="child">The logical content removed from the content model.</param>
#nullable disable annotations
    protected internal void RemoveLogicalChild(object child)
#nullable restore annotations
    {
        if (child is null)
        {
            return;
        }

        VerifyAccess();
        (child as DependencyObject)?.VerifyAccess();
        if (ReferenceEquals(ComposedStatics.GetLogicalParent(child), this))
        {
            if (child is FrameworkElement element)
            {
                var change = CommitLogicalChildDetachment(element)!.Value;
                element.PublishLogicalParentChange(change.ContextVersion, null, change.OldParent, change.OwnershipVersion, change.VisualVersion);
            }
            else if (child is FrameworkContentElement content)
            {
                var contentChange = content.SetParentWithoutNotification(null);
                content.PublishParentChange(contentChange);
            }
        }

        var hasChildren = LogicalChildren?.MoveNext() == true;
        if (_logicalOwnership is not { } state)
        {
            return;
        }

        state.HasLogicalChildren = hasChildren;
    }

    /// <summary>Gets the actual logical context independently of visual fallback ancestry.</summary>
    DependencyObject? IParentContext.LogicalParentContext => Parent;

    /// <summary>Gets the current context revision without allocating idle element state.</summary>
    ulong IVisualParentContext.ContextVersion => _logicalOwnership?.Version ?? 0;

    /// <summary>Refreshes a changed visual ancestor without reporting a fabricated direct-parent change.</summary>
    void IVisualParentContext.RefreshVisualAncestorContext()
    {
        VerifyAccess();
        var version = AdvanceContextVersion();
        var visualVersion = ParentChangeVersion;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            MaterializeFlowDirectionBindingForTreeChange(GetInheritanceParent());
            RefreshContextInheritance();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (IsContextRevisionCurrent(version, visualVersion))
        {
            try
            {
                RefreshLoadedState();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        if (IsContextRevisionCurrent(version, visualVersion))
        {
            try
            {
                NameScopeParentChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Completes owner initialization before validating and committing current logical content.</summary>
    /// <param name="child">The proposed logical content.</param>
    /// <param name="isCurrent">The optional owner-state check after callbacks.</param>
    private void AddLogicalChildCore(object? child, Func<bool>? isCurrent)
    {
        if (child is null)
        {
            return;
        }

        VerifyAccess();
        CompleteInitialization();
        if (isCurrent?.Invoke() == false)
        {
            return;
        }

        (_logicalOwnership ??= new()).HasLogicalChildren = true;
        (child as DependencyObject)?.VerifyAccess();
        if (!ValidateLogicalChildParent(child))
        {
            return;
        }

        Visual.ValidateParentContextAttachment(this, child);
        if (child is FrameworkElement element)
        {
            PrepareLogicalChildAttachment(element);
            var change = CommitPreparedLogicalChildAttachment(element)!.Value;
            element.PublishLogicalParentChange(change.ContextVersion, this, change.OldParent, change.OwnershipVersion, change.VisualVersion);
            return;
        }

        if (child is not FrameworkContentElement content)
        {
            return;
        }

        var contentChange = content.SetParentWithoutNotification(this);
        content.PublishParentChange(contentChange);
    }

    /// <summary>Validates logical ownership before committing the child's parent pointer.</summary>
    /// <param name="child">The proposed logical child.</param>
    /// <returns>Whether the child requires attachment to this owner.</returns>
    private bool ValidateLogicalChildParent(object child)
    {
        var previous = ComposedStatics.GetLogicalParent(child);
        if (ReferenceEquals(previous, this))
        {
            CompleteLogicalChildInitialization(child);
            return false;
        }

        if (previous is not null)
        {
            throw new InvalidOperationException("The logical child already has a parent.");
        }

        return ReferenceEquals(this, child)
            ? throw new InvalidOperationException("Element cannot be its own parent.")
            : true;
    }

    /// <summary>Advances the reusable context revision for logical or visual ancestry changes.</summary>
    /// <returns>The new context revision.</returns>
    private ulong AdvanceContextVersion()
    {
        var state = _logicalOwnership ??= new();
        state.Version = unchecked(state.Version + 1);
        return state.Version;
    }

    /// <summary>Tracks a source property without replacing an in-flight inherited request.</summary>
    /// <param name="property">The inherited property identity.</param>
    private void TrackInheritedProperty(DependencyProperty property)
    {
        var state = _logicalOwnership ??= new();
        _ = (state.InheritedRequests ??= []).TryAdd(property, default);
    }

    /// <summary>Finds the nearest framework value source along the actual context route.</summary>
    /// <returns>The nearest framework ancestor.</returns>
    private DependencyObject? GetInheritanceParent()
    {
        for (var ancestor = Visual.GetParentContext(this); ancestor is not null; ancestor = Visual.GetParentContext(ancestor))
        {
            if (ancestor is FrameworkElement or FrameworkContentElement)
            {
                return ancestor;
            }
        }

        return GetFrameworkParent(this);
    }

    /// <summary>Publishes only the still-current committed logical transition.</summary>
    /// <param name="version">The committed logical revision.</param>
    /// <param name="parent">The committed logical parent.</param>
    /// <param name="oldParent">The previous owner captured before committing this transition.</param>
    /// <param name="enabledOwnership">The raw logical revision captured at commit.</param>
    /// <param name="enabledVisual">The visual revision captured at commit.</param>
    private void PublishLogicalParentChange(ulong version, DependencyObject? parent, DependencyObject? oldParent, ulong enabledOwnership, ulong enabledVisual)
    {
        if (parent is not null)
        {
            ClearVisualInheritanceContext();
        }

        MaterializeCommittedLogicalFlowDirection(version, parent, oldParent, enabledVisual);
        RefreshContextInheritance();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;

        try
        {
            RefreshEnabledLogicalParent(parent, oldParent, enabledOwnership, enabledVisual);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (_logicalOwnership is { } state && state.Version == version && ReferenceEquals(state.Parent, parent))
        {
            InitializeSubtreePreservingFailure(this, ref failure);
            if (state.Version == version && ReferenceEquals(state.Parent, parent))
            {
                try
                {
                    NameScopeParentChanged?.Invoke(this, EventArgs.Empty);
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }

        failure?.Throw();
    }

    /// <summary>Refreshes inherited values and resources without continuing a stale ownership route.</summary>
    private void RefreshContextInheritance()
    {
        if (_logicalOwnership?.HasLogicalChildren != true && VisualChildrenCount == 0)
        {
            RefreshContextInheritanceCore();
            return;
        }

        var previous = _contextTreeChange;
        if (previous?.WasVisited(this) == true)
        {
            return;
        }

        _contextTreeChange = new(this);
        try
        {
            RefreshContextInheritanceCore();
        }
        finally
        {
            _contextTreeChange = previous;
        }
    }

    /// <summary>Refreshes one admitted tree-change route without replacing its active walker context.</summary>
    private void RefreshContextInheritanceCore()
    {
        using var inheritedRoute = BeginInheritedParentContextRefresh();
        var logicalVersion = _logicalOwnership?.Version ?? 0;
        var visualVersion = ParentChangeVersion;
        var properties = GetInheritedPropertySnapshot();
        var parentProperties = GetInheritanceParent() switch
        {
            FrameworkElement element => element.GetInheritedPropertySnapshot(),
            FrameworkContentElement content => content.GetInheritedPropertySnapshot(),
            _ => [],
        };
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RefreshContextProperty(DataContextProperty, logicalVersion, visualVersion, ref failure);
        RefreshContextProperty(Controls.Control.ForegroundProperty, logicalVersion, visualVersion, ref failure);
        RefreshContextProperty(Controls.Control.FontSizeProperty, logicalVersion, visualVersion, ref failure);
        RefreshContextProperty(LanguageProperty, logicalVersion, visualVersion, ref failure);
        RefreshTrackedContextProperties(properties, parentProperties, logicalVersion, visualVersion, ref failure);
        if (IsContextRevisionCurrent(logicalVersion, visualVersion))
        {
            try
            {
                RefreshResources();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Refreshes the pre-callback property identity snapshots without consulting mutable tracking membership.</summary>
    /// <param name="properties">The original owned identity snapshot.</param>
    /// <param name="parentProperties">The original parent identity snapshot.</param>
    /// <param name="logicalVersion">The captured logical revision.</param>
    /// <param name="visualVersion">The captured visual revision.</param>
    /// <param name="failure">The first original refresh failure.</param>
    private void RefreshTrackedContextProperties(
        DependencyProperty[] properties,
        DependencyProperty[] parentProperties,
        ulong logicalVersion,
        ulong visualVersion,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        foreach (var property in properties)
        {
            if (!ComposedStatics.IsCommonContextProperty(property))
            {
                RefreshContextProperty(property, logicalVersion, visualVersion, ref failure);
            }
        }

        foreach (var property in parentProperties)
        {
            if (!ComposedStatics.IsCommonContextProperty(property) && Array.IndexOf(properties, property) < 0)
            {
                RefreshContextProperty(property, logicalVersion, visualVersion, ref failure);
            }
        }
    }

    /// <summary>Completes independent property phases while retaining the original first failure.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="logicalVersion">The captured logical revision.</param>
    /// <param name="visualVersion">The captured visual revision.</param>
    /// <param name="failure">The first original notification failure.</param>
    private void RefreshContextProperty(DependencyProperty property, ulong logicalVersion, ulong visualVersion, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsContextRevisionCurrent(logicalVersion, visualVersion))
        {
            return;
        }

        try
        {
            RefreshInheritedProperty(property);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Checks both ancestry revisions after callback reentry.</summary>
    /// <param name="logicalVersion">The captured logical revision.</param>
    /// <param name="visualVersion">The captured visual revision.</param>
    /// <returns>Whether later work still belongs to this transition.</returns>
    private bool IsContextRevisionCurrent(ulong logicalVersion, ulong visualVersion) =>
        (_logicalOwnership?.Version ?? 0) == logicalVersion && ParentChangeVersion == visualVersion;

    /// <summary>Snapshots derived logical membership and independently owned visual fallback children.</summary>
    /// <param name="failure">The first original enumeration failure.</param>
    /// <returns>The captured actual child identities and ancestry revisions.</returns>
    private ContextChildSnapshot SnapshotContextChildren(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        ContextChildSnapshot children = default;
        IEnumerator? iterator = null;
        try
        {
            if (!TryCaptureRetainedContextChild(ref children))
            {
                iterator = LogicalChildren;
                while (iterator?.MoveNext() == true)
                {
                    CaptureLogicalContextChild(iterator, ref children);
                }
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                (iterator as IDisposable)?.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        CaptureVisualContextChildren(this, ref children);
        CaptureExistingBoundaryChildren(ref children);
        return children;
    }

    /// <summary>Captures exact built-in single-child models while retaining derived logical enumerator authority.</summary>
    /// <param name="children">The captured child routes.</param>
    /// <returns>Whether this exact type supplies built-in retained membership.</returns>
    private bool TryCaptureRetainedContextChild(ref ContextChildSnapshot children)
    {
        if (GetType() == typeof(ContentControl) || GetType() == typeof(UserControl))
        {
            CaptureRetainedContentContextChild(((ContentControl)this).RetainedLogicalContent, ref children);
            return true;
        }

        if (GetType() != typeof(Decorator) && GetType() != typeof(Border))
        {
            return false;
        }

        if (((Decorator)this).RetainedChild is not FrameworkElement element || !ReferenceEquals(element.Parent, this))
        {
            return true;
        }

        children.Add((element, element._logicalOwnership?.Version ?? 0, element.ParentChangeVersion));
        return true;
    }

    /// <summary>Admits built-in retained content only while its actual logical owner still matches this owner.</summary>
    /// <param name="child">The captured actual membership, independently of effective Content and generated visuals.</param>
    /// <param name="children">The captured child routes.</param>
    private void CaptureRetainedContentContextChild(object? child, ref ContextChildSnapshot children)
    {
        if (child is FrameworkElement element && ReferenceEquals(element.Parent, this))
        {
            children.Add((element, element._logicalOwnership?.Version ?? 0, element.ParentChangeVersion));
        }
        else if (child is FrameworkContentElement content && ReferenceEquals(content.Parent, this))
        {
            children.Add((content, content.LogicalParentVersion, 0));
        }
    }

    /// <summary>Admits only actual logical members while preserving the derived iterator's current-read order.</summary>
    /// <param name="iterator">The active derived membership enumerator.</param>
    /// <param name="children">The lazily allocated captured child routes.</param>
    private void CaptureLogicalContextChild(IEnumerator iterator, ref ContextChildSnapshot children)
    {
        if (iterator.Current is FrameworkElement element && ReferenceEquals(element.Parent, this))
        {
            children.Add((element, element._logicalOwnership?.Version ?? 0, element.ParentChangeVersion));
        }
        else if (iterator.Current is FrameworkContentElement content && ReferenceEquals(content.Parent, this))
        {
            children.Add((content, content.LogicalParentVersion, 0));
        }
    }

    /// <summary>Finds the next framework children through transparent visual-only containers.</summary>
    /// <param name="parent">The actual visual container.</param>
    /// <param name="children">The lazily allocated captured framework routes.</param>
    private void CaptureVisualContextChildren(Visual parent, ref ContextChildSnapshot children)
    {
        var visuals = parent.VisualChildren;
        for (var index = 0; index < visuals.Count; index++)
        {
            var visual = visuals[index];
            if (visual is FrameworkElement { Parent: null } element)
            {
                children.Add((element, element._logicalOwnership?.Version ?? 0, element.ParentChangeVersion));
            }
            else if (visual is not FrameworkElement)
            {
                CaptureVisualContextChildren(visual, ref children);
            }
        }
    }

    /// <summary>Checks an actual framework or document child against its captured ownership revision.</summary>
    /// <param name="entry">The captured framework or document child route.</param>
    /// <returns>Whether this owner still supplies that child's context.</returns>
    private bool IsContextChildCurrent((DependencyObject Element, ulong LogicalVersion, ulong VisualVersion) entry) => entry.Element switch
    {
        FrameworkElement element => element.IsContextRevisionCurrent(entry.LogicalVersion, entry.VisualVersion) && ReferenceEquals(element.GetInheritanceParent(), this),
        FrameworkContentElement content => content.LogicalParentVersion == entry.LogicalVersion && ReferenceEquals(content.Parent, this),
        _ => false,
    };

    /// <summary>Propagates an inheritable value only along still-current child routes.</summary>
    /// <param name="property">The inherited property identity.</param>
    private void RefreshContextChildren(DependencyProperty property)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var children = SnapshotContextChildren(ref failure);
        for (var index = 0; index < children.Count; index++)
        {
            var entry = children.GetEntry(index);
            if (IsContextChildCurrent(entry))
            {
                try
                {
                    using var inheritedRefresh = BeginInheritedChildRefresh(entry.Element, property);
                    if (entry.Element is FrameworkElement element)
                    {
                        element.RefreshInheritedProperty(property);
                    }
                    else if (entry.Element is FrameworkContentElement content)
                    {
                        content.RefreshInheritedProperty(property);
                    }
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }

        failure?.Throw();
    }

    /// <summary>Retains one complete phase's identities locally, with a private larger-route fallback.</summary>
    private ref struct ContextChildSnapshot
    {
        /// <summary>Stores GC-tracked ordinary child identities and revisions in the current frame.</summary>
        private ContextChildInlineEntries _inline;

        /// <summary>Stores larger complete snapshots without exposing mutable state to callbacks.</summary>
        private List<(DependencyObject Element, ulong LogicalVersion, ulong VisualVersion)>? _overflow;

        /// <summary>Tracks the admitted prefix independently of the selected storage.</summary>
        private int _count;

        /// <summary>Gets the number of entries admitted before notification begins.</summary>
        internal readonly int Count => _count;

        /// <summary>Reads a captured identity and both ownership revisions by value.</summary>
        /// <param name="index">The captured entry index.</param>
        /// <returns>The original captured entry.</returns>
        internal (DependencyObject Element, ulong LogicalVersion, ulong VisualVersion) GetEntry(int index)
        {
            if ((uint)index >= (uint)_count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _overflow is { } overflow ? overflow[index] : _inline[index];
        }

        /// <summary>Appends in the original admission order without identity or value comparisons.</summary>
        /// <param name="entry">The admitted actual child and revisions.</param>
        internal void Add((DependencyObject Element, ulong LogicalVersion, ulong VisualVersion) entry)
        {
            if (_overflow is { } overflow)
            {
                overflow.Add(entry);
                _count++;
                return;
            }

            if (_count < ContextChildInlineCapacity)
            {
                _inline[_count] = entry;
                _count++;
                return;
            }

            var promoted = new List<(DependencyObject Element, ulong LogicalVersion, ulong VisualVersion)>(ContextChildOverflowCapacity);
            for (var index = 0; index < _count; index++)
            {
                promoted.Add(_inline[index]);
            }

            promoted.Add(entry);
            _overflow = promoted;
            _inline = default;
            _count++;
        }
    }

    /// <summary>Stores a bounded sequence of managed-reference entries without untracked pointers.</summary>
    [Runtime.CompilerServices.InlineArray(ContextChildInlineCapacity)]
    private struct ContextChildInlineEntries
    {
        /// <summary>Gets or sets the first identity and revisions through the inline array's sole backing field.</summary>
        internal (DependencyObject Element, ulong LogicalVersion, ulong VisualVersion) First { readonly get; set; }
    }

    /// <summary>Tracks the native top walk and split-parent admissions without suppressing ordinary value writes.</summary>
    private sealed class ContextTreeChangeFrame
    {
        /// <summary>The actual admitted tree-change root.</summary>
        private readonly DependencyObject _root;

        /// <summary>The node admissions already recorded across inherited-property phases.</summary>
        private HashSet<DependencyObject>? _recorded;

        /// <summary>The admitted nodes with distinct logical and visual parents.</summary>
        private HashSet<DependencyObject>? _splitNodes;

        /// <summary>Initializes a new instance of the <see cref="ContextTreeChangeFrame"/> class.</summary>
        /// <param name="root">The actual walk root.</param>
        internal ContextTreeChangeFrame(DependencyObject root) => _root = root;

        /// <summary>Checks current framework ancestry using native visual priority and split-node membership.</summary>
        /// <param name="node">The proposed nested walk root.</param>
        /// <returns>Whether the top walk already covers this root.</returns>
        internal bool WasVisited(DependencyObject node)
        {
            DependencyObject? ancestor = node;
            while (ancestor is not null && !ReferenceEquals(ancestor, _root))
            {
                var logical = ComposedStatics.GetLogicalParent(ancestor);
                if (ancestor is FrameworkElement element && element.ParentVisual is { } visual)
                {
                    if (logical is not null && !ReferenceEquals(visual, logical))
                    {
                        return _splitNodes?.Contains(ancestor) == true;
                    }

                    ancestor = visual;
                }
                else
                {
                    ancestor = logical;
                }
            }

            return ancestor is not null;
        }

        /// <summary>Records a first node admission independently of repeated inherited-property refreshes.</summary>
        /// <param name="node">The current inherited-refresh node.</param>
        internal void RecordInheritedRefresh(DependencyObject node)
        {
            if (ReferenceEquals(node, _root) || !(_recorded ??= [with(comparer: ReferenceEqualityComparer.Instance)]).Add(node))
            {
                return;
            }

            if (node is not FrameworkElement element || element.ParentVisual is not { } visual ||
                element.Parent is not { } logical || ReferenceEquals(visual, logical))
            {
                return;
            }

            _ = (_splitNodes ??= [with(comparer: ReferenceEqualityComparer.Instance)]).Add(node);
        }
    }

    /// <summary>Holds no derived membership and allocates only for actual parenting or context caching.</summary>
    private sealed class LogicalOwnershipState
    {
        /// <summary>Gets or sets inherited-value listeners only for framework sources with mentees.</summary>
        internal EventHandler<DependencyPropertyChangedEventArgs>? MentorValueChanged { get; set; }

        /// <summary>Gets or sets resource ancestry listeners only for framework sources with mentees.</summary>
        internal EventHandler? MentorResourcesChanged { get; set; }

        /// <summary>Gets or sets the actual logical parent.</summary>
        internal DependencyObject? Parent { get; set; }

        /// <summary>Gets or sets the native logical-child flag, retained on unsuccessful publication.</summary>
        internal bool HasLogicalChildren { get; set; }

        /// <summary>Gets or sets the ownership revision used to fence callbacks.</summary>
        internal ulong Version { get; set; }

        /// <summary>Gets or sets raw logical ownership authority independently of visual context refreshes.</summary>
        internal ulong OwnershipVersion { get; set; }

        /// <summary>Gets or sets the immutable inherited-property snapshot.</summary>
        internal DependencyProperty[]? InheritedProperties { get; set; }

        /// <summary>Gets or sets lazy property tracking and current inherited request revisions.</summary>
        internal Dictionary<DependencyProperty, (ulong RequestVersion, ulong SourceVersion)>? InheritedRequests { get; set; }
    }
}
