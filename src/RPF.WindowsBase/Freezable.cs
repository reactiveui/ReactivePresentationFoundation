// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides deep cloning, graph change notification and an immutable shareable state.</summary>
/// <remarks>
/// Animation clocks and unsupported expression families are not copied by this base implementation.
/// Data-binding expressions participate in freezing, cloning, and inheritance-context resolution.
/// Derived classes must use the preamble/postscript methods for CLR fields and implement their clone/freeze hooks.
/// Unseen mutable dependency-object metadata defaults are rejected after freezing.
/// </remarks>
public abstract partial class Freezable : DependencyObject
{
    /// <summary>The native initial capacity for a Freezable's effective entries.</summary>
    private const int CloneEntriesInitialCapacity = 2;

    /// <summary>The native growth factor outside property initialization.</summary>
    private const double CloneEntriesGrowthFactor = 1.2;

    /// <summary>Remembers metadata-default values read before freezing.</summary>
    private readonly Dictionary<DependencyProperty, object?> _readValues = [];

    /// <summary>Stores weak child-owner links, including ordinary dependency-object owners.</summary>
    private readonly List<OwnerLink> _owners = [];

    /// <summary>Tracks manually owned Freezable CLR fields by reference.</summary>
    private readonly Dictionary<Freezable, int> _fieldChildren = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Retains the first context strongly until ownership enters list storage.</summary>
    private DependencyObject? _singletonContextOwner;

    /// <summary>Remembers ambiguity permanently, independently of weak change-notification ownership.</summary>
    private bool _hasMultipleInheritanceContexts;

    /// <summary>Keeps list ownership weak until an explicit removal empties the list.</summary>
    private bool _usingContextList;

    /// <summary>Stores a publication token for immutable state.</summary>
    private FreezePublication? _publication;

    /// <summary>Reserves mutable objects while freeze operations snapshot their graph.</summary>
    private int _operationDepth;

    /// <summary>Retains the inheritance context while the frozen notification is pending or has failed.</summary>
    private DependencyObject? _publishedInheritanceContext;

    /// <summary>Tracks which current property scope already published its Changed notification.</summary>
    private PropertyChangeFrame? _propertyFrame;

    /// <summary>Stores explicit change subscriptions without cloning them.</summary>
    private EventHandler? _changed;

    /// <summary>Stores sorted accepted identities only on Freezable owners.</summary>
    private CloneEntry[]? _cloneEntries;

    /// <summary>Counts the occupied entries independently of allocated capacity.</summary>
    private int _cloneEntryCount;

    /// <summary>Publishes array identity and count together for immutable readers.</summary>
    private FrozenCloneEntries? _frozenCloneEntries;

    /// <summary>Initializes a new instance of the <see cref="Freezable"/> class.</summary>
    protected Freezable()
    {
        InheritanceContextChanged += RefreshContextInheritedValues;
    }

    /// <summary>Occurs when this object or one of its owned Freezable descendants changes.</summary>
#nullable disable annotations
    public event EventHandler Changed
#nullable restore annotations
    {
        add
        {
            WritePreamble();
            _changed += value;
        }

        remove
        {
            WritePreamble();
            _changed -= value;
        }
    }

    /// <summary>Gets whether the current graph can become immutable.</summary>
    public bool CanFreeze => IsFrozen || RunFreeze(checking: true, checkAccess: false);

    /// <summary>Gets whether the object's immutable snapshot has been published.</summary>
    public bool IsFrozen => Volatile.Read(ref _publication)?.Completed == true;

    /// <summary>Gets whether final freeze publication is capturing this object's values.</summary>
    internal bool IsGraphOperationActive => _operationDepth != 0;

    /// <summary>Gets the unique live inheritance-context owner, or null for ambiguous ownership.</summary>
    internal override DependencyObject? InheritanceContext => GetInheritanceContext();

    /// <inheritdoc/>
    internal override bool IsSealedCore => IsFrozen;

    /// <inheritdoc/>
    protected override bool IsReadAccessThreadIndependent => IsFrozen;

    /// <summary>Creates a mutable deep copy of base local property values.</summary>
    /// <returns>A new mutable object with the same runtime type.</returns>
#nullable disable annotations
    public Freezable Clone()
#nullable restore annotations
        => RunClone(CloneKind.Base);

    /// <summary>Creates a mutable deep copy of current effective property values.</summary>
    /// <returns>A new mutable object with the same runtime type.</returns>
#nullable disable annotations
    public Freezable CloneCurrentValue()
#nullable restore annotations
        => RunClone(CloneKind.Current);

    /// <summary>Creates a frozen deep copy of base values, sharing frozen descendants.</summary>
    /// <returns>The frozen copy.</returns>
#nullable disable annotations
    public Freezable GetAsFrozen()
#nullable restore annotations
        => RunClone(CloneKind.FrozenBase);

    /// <summary>Creates a frozen deep copy of current values, sharing frozen descendants.</summary>
    /// <returns>The frozen copy.</returns>
#nullable disable annotations
    public Freezable GetCurrentValueAsFrozen()
#nullable restore annotations
        => RunClone(CloneKind.FrozenCurrent);

    /// <summary>Makes this object immutable after processing its Freezable descendants.</summary>
    /// <exception cref="InvalidOperationException">The object cannot be frozen.</exception>
    public void Freeze()
    {
        if (CanFreeze && (IsFrozen || RunFreeze(false)))
        {
            return;
        }

        throw new InvalidOperationException("The Freezable graph cannot become immutable.");
    }

    /// <inheritdoc/>
    internal override void SuppressGraphNotificationForFreeze() => _propertyFrame?.SuppressGraphNotification = true;

    /// <summary>Detaches an internal handler from a mutable default instance.</summary>
    /// <param name="handler">The handler to detach.</param>
    internal void RemoveMutableDefaultHandler(EventHandler handler)
    {
        if (IsFrozen)
        {
            return;
        }

        Changed -= handler;
    }

    /// <summary>Captures the array and occupied count without evaluating any values.</summary>
    /// <returns>The native-style effective-entry cursor.</returns>
    internal CloneEntryCursor CaptureCloneEntries()
    {
        VerifyAccess();
        return Volatile.Read(ref _frozenCloneEntries)?.Cursor ?? new(_cloneEntries, _cloneEntryCount);
    }

    /// <summary>Reads the current numeric slot for mutable captures and the retained slot for immutable captures.</summary>
    /// <param name="captured">The cursor retained by the caller.</param>
    /// <param name="index">The captured numeric position.</param>
    /// <param name="useCurrentValue">Whether to resolve the effective value.</param>
    /// <returns>The current slot's effective value or local projection.</returns>
    internal object? ReadCloneValue(CloneEntryCursor captured, int index, bool useCurrentValue)
    {
        var entries = captured.IsFrozen ? captured.Entries : _cloneEntries;
        var property = entries![index].Property;
        if (property is null)
        {
            return useCurrentValue ? null : DependencyProperty.UnsetValue;
        }

        return useCurrentValue
            ? ReadCurrentCloneSlotValue(property, captured.GetEntry(index).Property)
            : ReadLocalValue(property);
    }

    /// <summary>Applies callback-free accepted membership while retaining native array history.</summary>
    /// <param name="property">The accepted property.</param>
    /// <param name="present">Whether a genuine raw source or modifier remains.</param>
    /// <param name="expression">Whether the raw slot contains an expression.</param>
    internal void AcceptCloneCursorEntry(DependencyProperty property, bool present, bool expression)
    {
        var index = new CloneEntryCursor(_cloneEntries, _cloneEntryCount).FindProperty(property.GlobalIndex);
        var found = index < _cloneEntryCount && ReferenceEquals(_cloneEntries![index].Property, property);
        if (!present && !found)
        {
            return;
        }

        PrepareCloneEntryMutation();
        if (!present)
        {
            Array.Copy(_cloneEntries!, index + 1, _cloneEntries!, index, _cloneEntryCount - index - 1);
            _cloneEntryCount--;
            _cloneEntries![_cloneEntryCount] = default;
            CompleteCloneEntryMutation();
            return;
        }

        var entry = new CloneEntry(property, expression);
        if (found)
        {
            _cloneEntries![index] = entry;
            CompleteCloneEntryMutation();
            return;
        }

        InsertCloneEntry(index, entry);
        CompleteCloneEntryMutation();
    }

    /// <summary>Publishes the complete immutable cursor through one reference.</summary>
    internal void PublishCloneCursor() =>
        Volatile.Write(ref _frozenCloneEntries, new(new(_cloneEntries, _cloneEntryCount, true)));

    /// <inheritdoc/>
    internal override void WriteAnimationPreamble() => VerifyMutationAccess();

    /// <inheritdoc/>
    internal override void ReadAnimationPreamble() => ReadPreamble();

    /// <inheritdoc/>
    internal override void WriteAnimationPostscript() => WritePostscript();

    /// <summary>Adds a child context, retaining singleton ownership strongly.</summary>
    /// <param name="owner">The owner whose value retains this child.</param>
    /// <param name="property">The optional property identity.</param>
    internal void AddOwner(DependencyObject owner, DependencyProperty? property)
    {
        if (IsFrozen)
        {
            return;
        }

        PruneDeadOwners();
        var previous = InheritanceContext;
        if (!IsInheritanceContextSealed && owner.CanBeInheritanceContext && previous is not null && !ReferenceEquals(previous, owner))
        {
            _hasMultipleInheritanceContexts = true;
        }

        _usingContextList |= _owners.Count != 0;
        _singletonContextOwner = _usingContextList ? null : owner;
        _owners.Add(new(new(owner), property));
        if (ReferenceEquals(previous, InheritanceContext))
        {
            return;
        }

        _contextVersion = unchecked(_contextVersion + 1);
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <summary>Removes one matching ownership edge and dead weak links.</summary>
    /// <param name="owner">The previous owner.</param>
    /// <param name="property">The optional property identity.</param>
    internal void RemoveOwner(DependencyObject owner, DependencyProperty? property)
    {
        if (IsFrozen)
        {
            return;
        }

        var previous = InheritanceContext;
        var removed = false;
        for (var index = _owners.Count - 1; index >= 0; index--)
        {
            var link = _owners[index];
            var alive = link.Owner.TryGetTarget(out var target);
            if (!alive || (!removed && ReferenceEquals(target, owner) && ReferenceEquals(link.Property, property)))
            {
                _owners.RemoveAt(index);
                removed |= alive;
            }
        }

        if (_owners.Count == 0)
        {
            _singletonContextOwner = null;
            _usingContextList = false;
        }

        if (ReferenceEquals(previous, InheritanceContext))
        {
            return;
        }

        _contextVersion = unchecked(_contextVersion + 1);
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <summary>Checks or freezes a child through the current graph operation.</summary>
    /// <param name="freezable">The child, or null.</param>
    /// <param name="isChecking">Whether only feasibility is checked.</param>
    /// <returns>Whether the operation succeeds.</returns>
#nullable disable annotations
    protected internal static bool Freeze(Freezable freezable, bool isChecking)
#nullable restore annotations
    {
        if (freezable is null)
        {
            return true;
        }

        return _freezeSession is { } session ? session.ProcessNode(freezable, isChecking) : freezable.RunFreeze(isChecking);
    }

    /// <inheritdoc/>
#nullable disable annotations
    protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        var value = base.GetValueCore(dp);
        if (Volatile.Read(ref _publication) is null && _operationDepth == 0)
        {
            _readValues[dp] = value;
        }

        return value;
    }

    /// <summary>Creates an instance through the derived object's factory.</summary>
    /// <returns>A fresh mutable object with this runtime type.</returns>
#nullable disable annotations
    protected Freezable CreateInstance()
#nullable restore annotations
    {
        ReadPreamble();
        var instance = CreateInstanceCore();
        if (instance is null || ReferenceEquals(instance, this) || instance.IsFrozen || instance.GetType() != GetType())
        {
            throw new InvalidOperationException("CreateInstanceCore must return a fresh mutable object of the same runtime type.");
        }

        instance.WritePreamble();
        return instance;
    }

    /// <summary>Creates a fresh instance of the derived runtime type.</summary>
    /// <returns>The new mutable instance.</returns>
#nullable disable annotations
    protected abstract Freezable CreateInstanceCore();
#nullable restore annotations

    /// <summary>Copies base values into this instance.</summary>
    /// <param name="sourceFreezable">The source object.</param>
#nullable disable annotations
    protected virtual void CloneCore(Freezable sourceFreezable)
#nullable restore annotations
        => CopyProperties(sourceFreezable, CloneKind.Base);

    /// <summary>Copies current effective values into this instance.</summary>
    /// <param name="sourceFreezable">The source object.</param>
#nullable disable annotations
    protected virtual void CloneCurrentValueCore(Freezable sourceFreezable)
#nullable restore annotations
        => CopyProperties(sourceFreezable, CloneKind.Current);

    /// <summary>Copies base values, reusing frozen descendants.</summary>
    /// <param name="sourceFreezable">The source object.</param>
#nullable disable annotations
    protected virtual void GetAsFrozenCore(Freezable sourceFreezable)
#nullable restore annotations
        => CopyProperties(sourceFreezable, CloneKind.FrozenBase);

    /// <summary>Copies current values, reusing frozen descendants.</summary>
    /// <param name="sourceFreezable">The source object.</param>
#nullable disable annotations
    protected virtual void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
#nullable restore annotations
        => CopyProperties(sourceFreezable, CloneKind.FrozenCurrent);

    /// <summary>Checks or prepares the descendants for freezing.</summary>
    /// <param name="isChecking">Whether only feasibility is checked.</param>
    /// <returns>Whether all owned descendants permit freezing.</returns>
    protected virtual bool FreezeCore(bool isChecking) => _freezeSession is { } session ? session.ProcessChildren(this, isChecking) : RunFreeze(isChecking, baseOnly: true);

    /// <summary>Provides a derived-class hook before Changed handlers execute.</summary>
    protected virtual void OnChanged()
    {
    }

    /// <summary>Reconciles context pointers for a modified CLR child field.</summary>
    /// <param name="oldValue">The former child.</param>
    /// <param name="newValue">The current child.</param>
#nullable disable annotations
    protected void OnFreezablePropertyChanged(DependencyObject oldValue, DependencyObject newValue)
#nullable restore annotations
        =>
        OnFreezablePropertyChanged(oldValue, newValue, null);

    /// <summary>Reconciles context pointers for a modified owned field.</summary>
    /// <param name="oldValue">The former child.</param>
    /// <param name="newValue">The current child.</param>
    /// <param name="property">The optional associated property identity.</param>
#nullable disable annotations
    protected void OnFreezablePropertyChanged(DependencyObject oldValue, DependencyObject newValue, DependencyProperty property)
#nullable restore annotations
    {
        WritePreamble();
        newValue?.VerifyAccess();
        if (ReferenceEquals(oldValue, newValue))
        {
            return;
        }

        if (oldValue is Freezable previous)
        {
            previous.ValidateOwnerRemoval(this, property);
            RemoveFieldChild(previous);
        }

        _ = RemoveSelfAsInheritanceContext(oldValue, property);

        if (newValue is not Freezable current)
        {
            _ = ProvideSelfAsInheritanceContext(newValue, property);
            return;
        }

        _fieldChildren[current] = _fieldChildren.GetValueOrDefault(current) + 1;
        _ = ProvideSelfAsInheritanceContext(current, property);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        RetireReplacedFactoryDefault(e.Property);
        base.OnPropertyChanged(e);
        if (_propertyFrame is { } frame)
        {
            frame.Notified = true;
            if (frame.SuppressGraphNotification)
            {
                return;
            }
        }

        RaiseGraphChanged();
    }

    /// <summary>Validates a CLR-field read on the owning thread or from immutable state.</summary>
    protected void ReadPreamble() => VerifyAccess();

    /// <summary>Validates a write before changing any CLR field.</summary>
    protected void WritePreamble()
    {
        VerifyAccess();
        if (Volatile.Read(ref _publication) is null && _operationDepth == 0)
        {
            return;
        }

        throw new InvalidOperationException("A frozen or reserved Freezable cannot be modified.");
    }

    /// <summary>Publishes one CLR-field modification through the owned graph.</summary>
    protected void WritePostscript()
    {
        WritePreamble();
        RaiseGraphChanged();
    }

    /// <inheritdoc/>
    protected override void VerifyMutationAccess() => WritePreamble();

    /// <inheritdoc/>
    protected override void OnEffectiveValueCommitted(DependencyPropertyChangedEventArgs args)
    {
        base.OnEffectiveValueCommitted(args);
        RetireReplacedFactoryDefault(args.Property);
        if (IsFrozen || _propertyFrame?.Notified == true)
        {
            return;
        }

        if (_propertyFrame is { } frame)
        {
            frame.Notified = true;
        }

        RaiseGraphChanged();
    }

    /// <inheritdoc/>
    protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
    {
        var frame = new PropertyChangeFrame(_propertyFrame, base.BeginPropertyChange(args));
        _propertyFrame = frame;
        return frame;
    }

    /// <inheritdoc/>
    protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
    {
        var frame = (PropertyChangeFrame?)state;
        _propertyFrame = frame?.Previous;
        base.EndPropertyChange(args, frame?.BaseState);
    }

    /// <summary>Checks a raw foreign-thread value through the normal child feasibility helper.</summary>
    /// <param name="value">The raw value obtained without executing an application getter.</param>
    /// <returns>Whether the value can be shared without a dispatcher.</returns>
    private static bool IsForeignFreezeValueShareable(object? value) => value switch
    {
        Freezable child => Freeze(child, isChecking: true),
        DispatcherObject { Dispatcher: not null } or Expression => false,
        _ => true,
    };

    /// <summary>Traverses weak ownership edges once even when the graph has cycles.</summary>
    /// <param name="node">The affected descendant.</param>
    /// <param name="affected">The callback snapshot.</param>
    /// <param name="seen">The visited identities.</param>
    /// <param name="ordinary">Ordinary dependency-property owners requiring metadata notification.</param>
    private static void GatherChangedOwners(
        Freezable node,
        List<Freezable> affected,
        HashSet<Freezable> seen,
        ref List<OwnerNotification>? ordinary)
    {
        if (node.IsFrozen || !seen.Add(node))
        {
            return;
        }

        affected.Add(node);
        node.PruneDeadOwners();
        if (node._owners.Count == 0)
        {
            // WPF PruneContexts removes an empty list during change traversal. Reads and
            // additions preserve list mode: an addition inserts its new entry before pruning.
            node._usingContextList = false;
        }

        foreach (var link in node._owners)
        {
            if (!link.Owner.TryGetTarget(out var owner))
            {
                continue;
            }

            if (owner is Freezable parent)
            {
                GatherChangedOwners(parent, affected, seen, ref ordinary);
            }
            else if (link.Property is { } property)
            {
                (ordinary ??= []).Add(new(owner, property, node));
            }
        }
    }

    /// <summary>Delivers captured ordinary-owner notifications while preserving the first graph failure.</summary>
    /// <param name="ordinary">The ordinary-owner snapshot, or null when the graph contains none.</param>
    /// <param name="failure">The first failure from the affected graph.</param>
    private static void NotifyOrdinaryOwners(List<OwnerNotification>? ordinary, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (ordinary is null)
        {
            return;
        }

        foreach (var notification in ordinary)
        {
            try
            {
                notification.Owner.NotifyFreezableSubProperty(notification.Property, notification.Child);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Resolves a unique context after validating mutable read access.</summary>
    /// <returns>The unique live owner, or null for frozen, detached or ambiguous ownership.</returns>
    private DependencyObject? GetInheritanceContext()
    {
        ReadPreamble();
        if (IsFrozen)
        {
            return Volatile.Read(ref _publishedInheritanceContext);
        }

        if (_hasMultipleInheritanceContexts)
        {
            return null;
        }

        if (_singletonContextOwner is { CanBeInheritanceContext: true } singleton)
        {
            return singleton;
        }

        PruneDeadOwners();
        foreach (var link in _owners)
        {
            if (!link.Owner.TryGetTarget(out var owner) || !owner.CanBeInheritanceContext)
            {
                continue;
            }

            return owner;
        }

        return null;
    }

    /// <summary>Compacts dead context links on the mutable object's owner thread.</summary>
    private void PruneDeadOwners()
    {
        for (var index = _owners.Count - 1; index >= 0; index--)
        {
            if (!_owners[index].Owner.TryGetTarget(out _))
            {
                _owners.RemoveAt(index);
            }
        }
    }

    /// <summary>Rejects a protected field removal without a matching mutable ownership edge.</summary>
    /// <param name="owner">The owner withdrawing its field.</param>
    /// <param name="property">The optional property identity.</param>
    private void ValidateOwnerRemoval(DependencyObject owner, DependencyProperty? property)
    {
        if (IsFrozen)
        {
            return;
        }

        foreach (var link in _owners)
        {
            if (link.Owner.TryGetTarget(out var target) && ReferenceEquals(target, owner) && ReferenceEquals(link.Property, property))
            {
                return;
            }
        }

        throw new ArgumentException("The child does not have a matching ownership context.", nameof(owner));
    }

    /// <summary>Releases one manually owned field edge.</summary>
    /// <param name="child">The former field value.</param>
    private void RemoveFieldChild(Freezable child)
    {
        var count = _fieldChildren.GetValueOrDefault(child);
        if (count <= 1)
        {
            _ = _fieldChildren.Remove(child);
            return;
        }

        _fieldChildren[child] = count - 1;
    }

    /// <summary>Checks foreign-thread raw entries without invoking thread-affine value providers.</summary>
    /// <returns>Whether the selected raw values can be shared without thread-affine providers.</returns>
    private bool CheckForeignFreezeValues()
    {
        var count = Volatile.Read(ref _cloneEntryCount);
        var entries = Volatile.Read(ref _cloneEntries);
        for (var index = 0; index < count; index++)
        {
            var entry = entries![index];
            if (entry.IsExpression)
            {
                return false;
            }

            if (entry.Property is not { } property || property.PropertyType.IsValueType)
            {
                continue;
            }

            if (!TryReadForeignFreezeValue(property, out var value))
            {
                ReadPreamble();
            }

            if (!IsForeignFreezeValueShareable(value))
            {
                return false;
            }
        }

        if (_fieldChildren.Count == 0)
        {
            return true;
        }

        ReadPreamble();
        return true;
    }

    /// <summary>Publishes values and detaches on the first completed preparation.</summary>
    /// <param name="observed">Validated RPF fallback values selected before the hook.</param>
    private void PublishFreeze(Dictionary<DependencyProperty, object?>? observed)
    {
        if (IsFrozen)
        {
            return;
        }

        var publication = new FreezePublication();
        CaptureFrozenValues(observed);
        _publishedInheritanceContext = GetInheritanceContext();
        _readValues.Clear();
        Volatile.Write(ref _publication, publication);
        DetachFromDispatcher();
        publication.Complete();
        _freezeProgress++;
    }

    /// <summary>Delivers notifications for each preparation that began while mutable.</summary>
    /// <param name="notify">Whether the owner-retained value can emit a notification without changing its source.</param>
    private void NotifyFreezeCompleted(bool notify)
    {
        if (notify)
        {
            FireFreezeChanged();
        }

        ReleaseFreezableChildren();
        _fieldChildren.Clear();
        ClearFreezeContextAndHandlers();
        if (!notify)
        {
            return;
        }

        OnChanged();
    }

    /// <summary>Collects and invokes the first change wave before clearing ownership.</summary>
    private void FireFreezeChanged()
    {
        List<EventHandler> handlers = [];
        GatherFreezeHandlers(handlers, [with(comparer: ReferenceEqualityComparer.Instance)]);
        foreach (var handler in handlers)
        {
            handler(this, EventArgs.Empty);
        }
    }

    /// <summary>Clears context and handlers after the first freeze notification succeeds.</summary>
    private void ClearFreezeContextAndHandlers()
    {
        _owners.Clear();
        _singletonContextOwner = null;
        _usingContextList = false;
        ClearInheritanceContextListeners();
        _contextRequests.Clear();
        _changed = null;
        Volatile.Write(ref _publishedInheritanceContext, null);
    }

    /// <summary>Walks owner paths before collecting handlers for the current object.</summary>
    /// <param name="handlers">The handlers to invoke with the frozen sender.</param>
    /// <param name="path">The active path used to stop cycles in ownership.</param>
    private void GatherFreezeHandlers(List<EventHandler> handlers, HashSet<Freezable> path)
    {
        if (!path.Add(this))
        {
            return;
        }

        OnChanged();
        PruneDeadOwners();
        var owners = _owners.ToArray();
        DependencyObject? previous = null;
        foreach (var link in owners)
        {
            if (!link.Owner.TryGetTarget(out var owner))
            {
                continue;
            }

            if (!ReferenceEquals(previous, owner) && owner is Freezable parent)
            {
                parent.GatherFreezeHandlers(handlers, path);
            }

            if (link.Property is { } property)
            {
                owner.NotifyFreezableSubProperty(property, this, isFreezeNotification: true);
            }

            previous = owner;
        }

        if (_changed is { } handler)
        {
            handlers.Add(handler);
        }

        _ = path.Remove(this);
    }

    /// <summary>Captures an affected owner graph before invoking reentrant callbacks.</summary>
    private void RaiseGraphChanged()
    {
        var affected = new List<Freezable>();
        var seen = new HashSet<Freezable>(ReferenceEqualityComparer.Instance);
        List<OwnerNotification>? ordinary = null;
        GatherChangedOwners(this, affected, seen, ref ordinary);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var node in affected)
        {
            node.NotifyChanged(ref failure);
        }

        NotifyOrdinaryOwners(ordinary, ref failure);
        failure?.Throw();
    }

    /// <summary>Delivers every captured handler while preserving the first exception.</summary>
    /// <param name="failure">The first failure from the complete affected graph.</param>
    private void NotifyChanged(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var handlers = _changed?.GetInvocationList();
        try
        {
            OnChanged();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (handlers is null)
        {
            return;
        }

        for (var index = 0; index < handlers.Length; index++)
        {
            try
            {
                ((EventHandler)handlers[index])(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Detaches accepted storage from any cursor already published to frozen readers.</summary>
    private void PrepareCloneEntryMutation()
    {
        if (_frozenCloneEntries is null || _cloneEntries is null)
        {
            return;
        }

        _cloneEntries = (CloneEntry[])_cloneEntries.Clone();
    }

    /// <summary>Publishes a new immutable cursor after an admitted operation completes on a frozen owner.</summary>
    private void CompleteCloneEntryMutation()
    {
        if (_frozenCloneEntries is null)
        {
            return;
        }

        PublishCloneCursor();
    }

    /// <summary>Preserves WPF capacity growth and in-place shifts across copy callbacks.</summary>
    /// <param name="index">The sorted insertion position.</param>
    /// <param name="entry">The accepted entry.</param>
    private void InsertCloneEntry(int index, CloneEntry entry)
    {
        if (_cloneEntries is null)
        {
            _cloneEntries = new CloneEntry[CloneEntriesInitialCapacity];
        }
        else if (_cloneEntryCount == _cloneEntries.Length)
        {
            var capacity = Math.Max(_cloneEntryCount + 1, (int)(_cloneEntryCount * CloneEntriesGrowthFactor));
            var replacement = new CloneEntry[capacity];
            Array.Copy(_cloneEntries, 0, replacement, 0, index);
            Array.Copy(_cloneEntries, index, replacement, index + 1, _cloneEntryCount - index);
            replacement[index] = entry;
            _cloneEntries = replacement;
            _cloneEntryCount++;
            return;
        }

        Array.Copy(_cloneEntries, index, _cloneEntries, index + 1, _cloneEntryCount - index);
        _cloneEntries[index] = entry;
        _cloneEntryCount++;
    }

    /// <summary>Tracks one reentrant property publication without retaining it after cleanup.</summary>
    /// <param name="previous">The enclosing property publication.</param>
    /// <param name="baseState">The base class's change scope.</param>
    private sealed class PropertyChangeFrame(PropertyChangeFrame? previous, object? baseState)
    {
        /// <summary>Gets the enclosing frame.</summary>
        internal PropertyChangeFrame? Previous { get; } = previous;

        /// <summary>Gets the base scope.</summary>
        internal object? BaseState { get; } = baseState;

        /// <summary>Gets or sets whether this scope already notified its graph.</summary>
        internal bool Notified { get; set; }

        /// <summary>Gets or sets whether this notification already belongs to a freeze wave.</summary>
        internal bool SuppressGraphNotification { get; set; }
    }

    /// <summary>Publishes a node after its complete forward graph becomes immutable.</summary>
    private sealed class FreezePublication
    {
        /// <summary>Stores the completion barrier.</summary>
        private bool _completed;

        /// <summary>Gets whether immutable publication is complete.</summary>
        internal bool Completed => Volatile.Read(ref _completed);

        /// <summary>Releases the immutable-state publication barrier.</summary>
        internal void Complete() => Volatile.Write(ref _completed, true);
    }

    /// <summary>Captures one ordinary dependency-property ownership edge for metadata notification.</summary>
    /// <param name="Owner">The live owning object.</param>
    /// <param name="Property">The property whose sub-object changed.</param>
    /// <param name="Child">The changed sub-object.</param>
    private sealed record OwnerNotification(DependencyObject Owner, DependencyProperty Property, Freezable Child);

    /// <summary>Stores one ownership identity without a strong reverse reference.</summary>
    /// <param name="Owner">The weak owning object.</param>
    /// <param name="Property">The optional ownership identity.</param>
    private sealed record OwnerLink(WeakReference<DependencyObject> Owner, DependencyProperty? Property);

    /// <summary>Publishes a captured array and count through one atomic reference.</summary>
    /// <param name="Cursor">The immutable effective-entry cursor.</param>
    private sealed record FrozenCloneEntries(CloneEntryCursor Cursor);
}
