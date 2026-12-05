// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves and observes the members of a binding path.</summary>
internal sealed partial class BindingValueObserver : IDisposable
{
    /// <summary>Stores the target value.</summary>
    private readonly DependencyObject _target;

    /// <summary>Stores the binding value.</summary>
    private readonly Binding _binding;

    /// <summary>Stores the changed value.</summary>
    private readonly Action _changed;

    /// <summary>Scopes source notification reads for an owning single-source expression.</summary>
    private readonly Func<bool, bool, bool>? _sourceChangeTransfer;

    /// <summary>Stores the subscriptions value.</summary>
    private readonly IDisposable?[] _notificationSubscriptions;

    /// <summary>Stores dependency property subscriptions by path segment.</summary>
    private readonly IDisposable?[] _dependencySubscriptions;

    /// <summary>Stores the observed owner of each path segment.</summary>
    private readonly object?[] _owners;

    /// <summary>Retains member identities while their path owners remain unchanged.</summary>
    private readonly object?[] _pathProperties;

    /// <summary>Caches accessor value types while their owners remain resolved.</summary>
    private readonly Type?[] _pathTypes;

    /// <summary>Retains accessor-cache owner types without retaining retired source items.</summary>
    private readonly Type?[] _pathOwnerTypes;

    /// <summary>Stores the properties value.</summary>
    private readonly Dictionary<(Type Type, string Name), Reflection.PropertyInfo> _properties = [];

    /// <summary>Whether automatic source resolution avoids reading the final accessor.</summary>
    private readonly bool _sourceOnly;

    /// <summary>Stores the source path segments.</summary>
    private readonly BindingPathStep[] _segments;

    /// <summary>Retains the admitted nonvisual live-source policy independently of mutable definitions.</summary>
    private readonly bool _observeNonvisualSource;

    /// <summary>Retains whether visual source-path members are observed independently of context and currency.</summary>
    private readonly bool _observeVisualSource;

    /// <summary>Retains the admitted explicit source independently of mutable binding definitions.</summary>
    private readonly object? _nonvisualSource;

    /// <summary>Identifies a nonvisual source resolved through a Freezable inheritance-context chain.</summary>
    private readonly bool _usesNonvisualContext;

    /// <summary>Identifies the DataContext target whose implicit source belongs to its captured parent.</summary>
    private readonly bool _usesContentParentContext;

    /// <summary>Retains the effective source-write policy resolved from target metadata.</summary>
    private readonly bool _writesSource;

    /// <summary>Owns the captured weak parent source only for content DataContext bindings.</summary>
    private ContentParentContext? _contentParentContext;

    /// <summary>Retains the framework mentor whose DataContext is currently observed.</summary>
    private DependencyObject? _nonvisualMentor;

    /// <summary>Retains the mentor found for the target until its inheritance context changes.</summary>
    private DependencyObject? _cachedMentor;

    /// <summary>Retains the framework element through which a nonvisual target resolves names and tree-relative sources.</summary>
    private FrameworkElement? _lookupRoot;

    /// <summary>Whether the cached mentor reflects the current inheritance-context chain of the target.</summary>
    private bool _mentorCacheValid;

    /// <summary>Stores the owner value.</summary>
    private object? _owner;

    /// <summary>Stores the leaf value.</summary>
    private object? _leaf;

    /// <summary>The critical exception escaping the most recent source getter.</summary>
    private Exception? _criticalGetterFailure;

    /// <summary>The exception escaping default converter preparation.</summary>
    private Exception? _converterSetupFailure;

    /// <summary>Retains the declared type captured when the current leaf was resolved.</summary>
    private Type _valueType = typeof(object);

    /// <summary>Stores the disposed value.</summary>
    private bool _disposed;

    /// <summary>Tracks whether deferred observation has started.</summary>
    private bool _started;

    /// <summary>Tracks the first attached source resolution while registration callbacks can reenter.</summary>
    private bool _initializing;

    /// <summary>Whether the current refresh explicitly requests a source-only leaf read.</summary>
    private bool _readSourceOnlyLeaf;

    /// <summary>Tracks whether a source root has already been resolved.</summary>
    private bool _hasResolvedRoot;

    /// <summary>Initializes a new instance of the <see cref="BindingValueObserver"/> class.</summary>
    /// <param name="target">The binding context.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="changed">The change callback.</param>
    /// <param name="deferInitialization">Whether the owner will initialize after retaining the observer.</param>
    /// <param name="writesSource">Whether the effective binding mode writes source values.</param>
    /// <param name="sourceChangeTransfer">The optional transfer-state exchange around notification source reads.</param>
    /// <param name="observeVisualSource">Whether visual source-path members are observed.</param>
    internal BindingValueObserver(
        FrameworkElement target,
        Binding binding,
        Action changed,
        bool deferInitialization = false,
        bool writesSource = false,
        Func<bool, bool, bool>? sourceChangeTransfer = null,
        bool observeVisualSource = true)
        : this(target, binding, changed, binding.Path.Path)
    {
        _writesSource = writesSource;
        _sourceChangeTransfer = sourceChangeTransfer;
        _observeVisualSource = observeVisualSource;
        _sourceOnly = writesSource && binding.Mode == BindingMode.OneWayToSource;
        if (deferInitialization)
        {
            return;
        }

        Initialize();
    }

    /// <summary>Initializes a new instance of the <see cref="BindingValueObserver"/> class.</summary>
    /// <param name="target">The admitted nonvisual owner.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="changed">The change callback.</param>
    /// <param name="source">The source captured before application callbacks.</param>
    /// <param name="path">The path captured before application callbacks.</param>
    /// <param name="observeSource">Whether the admitted mode requires live source notifications.</param>
    /// <param name="writesSource">Whether the admitted mode writes through the source accessor.</param>
    internal BindingValueObserver(DependencyObject target, Binding binding, Action changed, object? source, string path, bool observeSource, bool writesSource = false)
        : this(target, binding, changed, path)
    {
        _nonvisualSource = source;
        _observeNonvisualSource = observeSource;
        _writesSource = writesSource;
        _sourceOnly = writesSource && binding.Mode == BindingMode.OneWayToSource;
    }

    /// <summary>Initializes a new instance of the <see cref="BindingValueObserver"/> class.</summary>
    /// <param name="target">The admitted nonvisual owner.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="changed">The change callback.</param>
    /// <param name="path">The immutable path snapshot.</param>
    /// <param name="observeSource">Whether the admitted mode requires live source notifications.</param>
    /// <param name="targetProperty">The target identity when parent DataContext resolution is required.</param>
    /// <param name="writesSource">Whether the admitted mode writes through the source accessor.</param>
    internal BindingValueObserver(DependencyObject target, Binding binding, Action changed, string path, bool observeSource, DependencyProperty? targetProperty = null, bool writesSource = false)
        : this(target, binding, changed, path)
    {
        _observeNonvisualSource = observeSource;
        _writesSource = writesSource;
        _sourceOnly = writesSource && binding.Mode == BindingMode.OneWayToSource;
        _usesNonvisualContext = true;
        _usesContentParentContext = target is FrameworkContentElement && ReferenceEquals(targetProperty, FrameworkContentElement.DataContextProperty);
        target.InheritanceContextChanged += OnTargetInheritanceContextChanged;
    }

    /// <summary>Initializes a new instance of the <see cref="BindingValueObserver"/> class.</summary>
    /// <param name="target">The owner.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="changed">The change callback.</param>
    /// <param name="path">The immutable path snapshot.</param>
    private BindingValueObserver(DependencyObject target, Binding binding, Action changed, string path)
    {
        _target = target;
        _binding = binding;
        _changed = changed;
        _pathDefinition = binding.Path;
        _segments = string.Equals(_pathDefinition.Path, path, StringComparison.Ordinal)
            ? _pathDefinition.GetBindingSteps()
            : BindingPathStep.Parse(path);
        _owners = new object?[_segments.Length];
        _pathProperties = new object?[_segments.Length];
        _pathTypes = new Type?[_segments.Length];
        _pathOwnerTypes = new Type?[_segments.Length];
        _notificationSubscriptions = new IDisposable?[_segments.Length];
        _dependencySubscriptions = new IDisposable?[_segments.Length];
        _currencySubscriptions = new CurrencySubscription?[_segments.Length];
    }

    /// <summary>Gets the resolved source value.</summary>
    internal object? Value { get; private set; }

    /// <summary>Gets whether the current source path contains an unresolved member or owner.</summary>
    internal bool HasPathError { get; private set; }

    /// <summary>Gets whether the current notification came from collection currency.</summary>
    internal bool IsCurrencyChange { get; private set; }

    /// <summary>Gets or sets whether a source waiting for its mentor reports an unavailable value, so that a priority selection moves on to the next child.</summary>
    internal bool UnsetWhenWaitingForMentor { get; set; }

    /// <summary>Gets or sets the source-only callback for a pending current-item change.</summary>
    internal Action? CurrencyChanging { get; set; }

    /// <summary>Gets or sets the owning expression's leaf-type preparation callback.</summary>
    internal Action<Type>? PrepareValueType { get; set; }

    /// <summary>Gets whether application code is running within a source notification read.</summary>
    internal bool IsReadingSourceNotification { get; private set; }

    /// <summary>Gets whether the current observer callback originated from a path or currency subscription.</summary>
    internal bool IsDirectSourceChange { get; private set; }

    /// <summary>Gets the root source identity.</summary>
    internal object? Root { get; private set; }

    /// <summary>Gets the resolved property type.</summary>
    internal Type ValueType => _valueType;

    /// <summary>Gets the object that owns the currently resolved leaf property.</summary>
    internal object? SourceItem => _owner;

    /// <summary>Gets whether the resolved data column accepts database null values.</summary>
    internal bool AcceptsDatabaseNull => _owner is System.Data.DataRowView row && _leaf is PropertyDescriptor descriptor &&
        row.Row.Table.Columns[descriptor.Name] is { AllowDBNull: true };

    /// <summary>Gets the currently resolved leaf property name.</summary>
    internal string? SourcePropertyName => _segments.Length > 0 && _segments[^1].IsIndexer ? GetIndexerSourcePropertyName() : GetAccessorName(_leaf);

    /// <summary>Gets the typed owner only for existing visual-context source routes.</summary>
    private FrameworkElement ContextTarget => _target as FrameworkElement ?? _lookupRoot!;

    /// <summary>Gets the object a tree-relative source or a named source is resolved from.</summary>
    private DependencyObject RelativeStart => WalksInheritanceAncestors ? _target : _target as FrameworkElement ?? _lookupRoot!;

    /// <summary>Gets whether the source belongs to a mentor that the target does not have yet.</summary>
    private bool WaitsForMentor => _usesNonvisualContext && !_usesContentParentContext && _nonvisualMentor is null && !WalksInheritanceAncestors;

    /// <summary>Gets the value reported while the target has no mentor.</summary>
    private object MentorWaitValue => UnsetWhenWaitingForMentor ? DependencyProperty.UnsetValue : Binding.DoNothing;

    /// <summary>Gets whether an ancestor search of a target that is not an element follows the inheritance-context route of the target.</summary>
    private bool WalksInheritanceAncestors => _target is not FrameworkElement && _binding.RelativeSource?.Mode == RelativeSourceMode.FindAncestor;

    /// <summary>Gets whether the source of a mentored nonvisual target is the DataContext of its mentor.</summary>
    private bool UsesMentorDataContext => string.IsNullOrEmpty(_binding.ElementName) && _binding.RelativeSource is null;

    /// <inheritdoc/>
    public void Dispose()
    {
        _target.VerifyAccess();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        DisposeCore(ref failure);
        failure?.Throw();
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="type">The type value.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property identity.</returns>
    internal static DependencyProperty? FindDependencyProperty(Type type, string name) =>
        RPF.RuntimeTypeRegistry.GetPublicStaticField(type, $"{name}Property")?.GetValue(null) as DependencyProperty;

    /// <summary>Checks the exact exception escaping a source getter.</summary>
    /// <param name="exception">The candidate exception.</param>
    /// <returns>Whether this observer recorded it at a getter boundary.</returns>
    internal bool IsCriticalGetterFailure(Exception exception) => ReferenceEquals(_criticalGetterFailure, exception);

    /// <summary>Checks whether an exception escaped converter preparation.</summary>
    /// <param name="exception">The candidate exception.</param>
    /// <returns>Whether preparation raised this exception.</returns>
    internal bool IsConverterSetupFailure(Exception exception) => ReferenceEquals(_converterSetupFailure, exception);

    /// <summary>Starts observation after the expression has retained this observer.</summary>
    /// <param name="failOnRetiredRegistration">Whether initial registration follows ordinary WPF binding attachment.</param>
    /// <param name="preserveCriticalGetterFailure">Whether an initial getter failure retains its source subscriptions.</param>
    /// <param name="preserveConverterSetupFailure">Whether an initial converter setup failure retains its source subscriptions.</param>
    internal void Initialize(bool failOnRetiredRegistration = false, bool preserveCriticalGetterFailure = false, bool preserveConverterSetupFailure = false)
    {
        if (_started || _disposed)
        {
            return;
        }

        _started = true;
        ObserveContext();

        _initializing = failOnRetiredRegistration;
        try
        {
            Refresh();
        }
        catch (Exception exception)
        {
            if (!_disposed && ((preserveCriticalGetterFailure && ReferenceEquals(_criticalGetterFailure, exception)) ||
                (preserveConverterSetupFailure && ReferenceEquals(_converterSetupFailure, exception))))
            {
                throw;
            }

            var original = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = original;
            DisposeCore(ref failure);
            original.Throw();
        }
        finally
        {
            _initializing = false;
        }
    }

    /// <summary>Resolves the path and retains subscriptions for unchanged owners.</summary>
    /// <param name="readSourceOnlyLeaf">Whether an explicit target update requests the source-only leaf value.</param>
    internal void Refresh(bool readSourceOnlyLeaf = false)
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        ResetAsyncReads();
        var previousRead = _readSourceOnlyLeaf;
        _readSourceOnlyLeaf = readSourceOnlyLeaf;
        try
        {
            if (_usesContentParentContext)
            {
                RefreshContentParentSource();
            }
            else
            {
                RefreshCore();
            }
        }
        finally
        {
            _readSourceOnlyLeaf = previousRead;
        }
    }

    /// <summary>Writes to the resolved leaf property.</summary>
    /// <param name="value">The source value.</param>
    internal void SetValue(object? value)
    {
        _target.VerifyAccess();
        if (_owner is null || _leaf is null)
        {
            return;
        }

        var direct = _owner is not INotifyPropertyChanged && ResolveParameterAccessor(_segments.Length - 1) is not Reflection.PropertyInfo;
        SetAccessorValue(_leaf, _owner, value, direct);
    }

    /// <summary>Attempts one owned release while retaining the first exception.</summary>
    /// <param name="subscription">The captured owned subscription.</param>
    /// <param name="failure">The original or first cleanup failure.</param>
    private static void ReleaseSubscription(IDisposable? subscription, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            subscription?.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Resolves one source revision without changing a pending content context transfer.</summary>
    private void RefreshCore()
    {
        _pathRevision = unchecked(_pathRevision + 1);
        var relativeRevision = CaptureRelativeSourceRevision();
        if (!TryResolveNewRoot(relativeRevision, out var current))
        {
            return;
        }

        _hasResolvedRoot = true;
        Root = current;
        HasPathError = false;
        _owner = null;
        _leaf = null;
        _valueType = typeof(object);
        if (_previousDataAttached && ReferenceEquals(current, ContentControl.DisconnectedItem))
        {
            SetXmlDocument(null);
            ClearSubscriptions(relativeRevision: relativeRevision);
            if (IsCurrentRelativeSource(relativeRevision))
            {
                Value = Binding.DoNothing;
            }

            return;
        }

        if (current is null)
        {
            SetXmlDocument(null);
            ResolveNullRoot(relativeRevision);
            return;
        }

        var value = ResolvePath(ResolveXmlQuery(current), relativeRevision);
        if (!IsCurrentRelativeSource(relativeRevision))
        {
            return;
        }

        if (!PrepareDirectRoot(!string.IsNullOrEmpty(_binding.XPath) ? value ?? current : current, relativeRevision))
        {
            return;
        }

        Value = value;
    }

    /// <summary>Resolves a null root without confusing it with an unavailable named source.</summary>
    /// <param name="revision">The captured source authority.</param>
    private void ResolveNullRoot(SourceRevision? revision)
    {
        ClearSubscriptions(relativeRevision: revision);
        if (!IsCurrentRelativeSource(revision))
        {
            return;
        }

        if (WaitsForMentor)
        {
            Value = MentorWaitValue;
            return;
        }

        var directNull = _segments is [{ Name.Length: 0, DrillIn: PathDrillIn.Never }] && (_previousDataAttached || UsesDataContext() || _binding.HasExplicitSource);
        HasPathError = !directNull;
        Value = directNull ? null : DependencyProperty.UnsetValue;
    }

    /// <summary>Checks whether the binding obtains its root from the visual data context.</summary>
    /// <returns>Whether the target's data context is the selected source.</returns>
    private bool UsesDataContext() => _target is FrameworkElement && !_binding.HasExplicitSource &&
        string.IsNullOrEmpty(_binding.ElementName) && _binding.RelativeSource is null;

    /// <summary>Prepares a whole-source binding after the root path has attached.</summary>
    /// <param name="root">The non-null root item.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>Whether the source remains current.</returns>
    private bool PrepareDirectRoot(object root, SourceRevision? revision) =>
        _segments is not [{ Name.Length: 0, DrillIn: PathDrillIn.Never }] || PrepareValueTypeCore(root.GetType(), revision);

    /// <summary>Resolves a source root while retaining unchanged source-only owners.</summary>
    /// <param name="revision">The captured source authority.</param>
    /// <param name="current">The normalized source root.</param>
    /// <returns>Whether the caller should process the resolved root.</returns>
    private bool TryResolveNewRoot(SourceRevision? revision, out object? current)
    {
        var source = ResolveStaticSource() ?? ResolveSource();
        var disconnected = _previousDataAttached && ReferenceEquals(source, ContentControl.DisconnectedItem);
        current = NormalizeSource(disconnected ? null : source, revision);
        if (disconnected)
        {
            current = source;
        }

        return IsCurrentRelativeSource(revision) && !ShouldRetainSourceOnlyRoot(current);
    }

    /// <summary>Checks whether a source-only context notification retained the same root.</summary>
    /// <param name="current">The normalized candidate root.</param>
    /// <returns>Whether the existing owner and accessor should remain unchanged.</returns>
    private bool ShouldRetainSourceOnlyRoot(object? current) =>
        !_continuingAsync && _sourceOnly && _hasResolvedRoot && !IsDirectSourceChange && !_readSourceOnlyLeaf && ReferenceEquals(Root, current);

    /// <summary>Retires a partial or complete observer before releasing every owned subscription.</summary>
    /// <param name="failure">The original construction error or first cleanup error.</param>
    private void DisposeCore(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_target is FrameworkElement element)
        {
            element.DataContextChanged -= ContextChanged;
            element.NameScopeParentChanged -= ContextChanged;
        }

        if (_usesNonvisualContext)
        {
            _target.InheritanceContextChanged -= OnTargetInheritanceContextChanged;
            SetNonvisualMentor(null);
        }

        _contentParentContext?.Dispose();
        SetVisualContextParent(null);
        _contentParentContext = null;
        SetXmlDocument(null);

        _owner = null;
        _leaf = null;
        _valueType = typeof(object);
        Value = null;
        Root = null;
        _ancestorSource = null;
        ClearNameSubscriptions();
        ClearRelativeSubscriptions();
        var viewSource = _viewSourceSubscription;
        _viewSourceSubscription = null;
        _viewSource = null;
        ReleaseSubscription(viewSource, ref failure);
        var dataProvider = _dataProviderSubscription;
        _dataProviderSubscription = null;
        _dataProvider = null;
        ReleaseSubscription(dataProvider, ref failure);
        ClearSubscriptions(0, ref failure);
    }

    /// <summary>Reads and observes each source property segment.</summary>
    /// <param name="current">The root source.</param>
    /// <param name="relativeRevision">The optional captured relative-context authority.</param>
    /// <returns>The resolved leaf value or the unavailable sentinel.</returns>
    private object? ResolvePath(object? current, SourceRevision? relativeRevision)
    {
        for (var index = 0; index < _segments.Length; index++)
        {
            if (!TryResolvePathStep(ref current, _segments[index], index, relativeRevision))
            {
                return DependencyProperty.UnsetValue;
            }
        }

        return current;
    }

    /// <summary>Resolves one path step while preserving its current source authority.</summary>
    /// <param name="current">The preceding value, replaced with the resolved value.</param>
    /// <param name="step">The parsed path step.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="relativeRevision">The captured source authority.</param>
    /// <returns>Whether resolution may continue.</returns>
    private bool TryResolvePathStep(ref object? current, BindingPathStep step, int index, SourceRevision? relativeRevision)
    {
        if (ReferenceEquals(current, DependencyProperty.UnsetValue))
        {
            _ = RetireFailedValue(index, relativeRevision);
            return false;
        }

        current = ResolveStepOwner(current, step, index, relativeRevision, out var indexer, out var emptyCurrency);
        if (!IsCurrentRelativeSource(relativeRevision))
        {
            return false;
        }

        if (current is null && emptyCurrency && index < _segments.Length - 1)
        {
            _ = ClearUnavailableOwner(index, relativeRevision, true);
            return false;
        }

        if (step.Name.Length == 0)
        {
            _owner = null;
            _leaf = null;
            _valueType = typeof(object);
            return true;
        }

        if (current is null)
        {
            _ = ClearUnavailableOwner(index, relativeRevision, emptyCurrency);
            return false;
        }

        return TryReadPathStep(ref current, step.Name, index, relativeRevision, indexer);
    }

    /// <summary>Resolves an accessor and reads it without losing notification recovery.</summary>
    /// <param name="current">The owner, replaced with its value.</param>
    /// <param name="name">The path member name.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="relativeRevision">The captured source authority.</param>
    /// <param name="indexer">The preselected indexer, if any.</param>
    /// <returns>Whether the read remains current.</returns>
    private bool TryReadPathStep(ref object? current, string name, int index, SourceRevision? relativeRevision, object? indexer)
    {
        var previousNextOwner = index + 1 < _owners.Length ? _owners[index + 1] : null;
        if (!TryResolveSegment(current!, name, index, relativeRevision, indexer, out var property))
        {
            return false;
        }

        ArgumentNullException.ThrowIfNull(property);
        _owner = current;
        _leaf = property;
        _valueType = _pathTypes[index] ?? typeof(object);
        if (!PrepareLeafValueType(index, relativeRevision))
        {
            return false;
        }

        if (_sourceOnly && !_continuingAsync && !_readSourceOnlyLeaf && index == _segments.Length - 1)
        {
            current = DependencyProperty.UnsetValue;
            return IsCurrentRelativeSource(relativeRevision);
        }

        if (UsesAsyncAccessor(current!, property))
        {
            current = ReadAsyncAccessor(property, current!, index);
            return IsCurrentRelativeSource(relativeRevision);
        }

        return TryReadSynchronousAccessor(ref current, property, index, previousNextOwner, relativeRevision);
    }

    /// <summary>Invokes a synchronous accessor while preserving the source failure policy.</summary>
    /// <param name="current">The source owner, replaced by its value.</param>
    /// <param name="property">The resolved accessor.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="previousNextOwner">The previous following owner.</param>
    /// <param name="relativeRevision">The current source authority.</param>
    /// <returns>Whether the source authority remains current.</returns>
    private bool TryReadSynchronousAccessor(ref object? current, object property, int index, object? previousNextOwner, SourceRevision? relativeRevision)
    {
        try
        {
            _criticalGetterFailure = null;
            current = GetAccessorValue(property, current!);
            if (ShouldRepeatSourceOnlyIntermediate(index, previousNextOwner, current) && IsCurrentRelativeSource(relativeRevision))
            {
                current = GetAccessorValue(property, _owner!);
            }
        }
        catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
        {
            // A failed getter leaves its accessor observable so a later notification can recover.
            current = DependencyProperty.UnsetValue;
        }
        catch (Exception exception)
        {
            _criticalGetterFailure = exception;
            throw;
        }

        return IsCurrentRelativeSource(relativeRevision);
    }

    /// <summary>Prepares the leaf's declared value type while preserving path ownership.</summary>
    /// <param name="index">The resolved path slot.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>Whether the path still owns the pending getter.</returns>
    private bool PrepareLeafValueType(int index, SourceRevision? revision)
    {
        return index != _segments.Length - 1 || PrepareValueType is null
            ? IsCurrentRelativeSource(revision)
            : PrepareValueTypeCore(_valueType, revision);
    }

    /// <summary>Prepares a resolved value type and tracks any exception at that boundary.</summary>
    /// <param name="valueType">The type used for converter selection.</param>
    /// <param name="revision">The captured source authority.</param>
    /// <returns>Whether the observer still owns the current path.</returns>
    private bool PrepareValueTypeCore(Type valueType, SourceRevision? revision)
    {
        if (PrepareValueType is not { } prepare)
        {
            return IsCurrentRelativeSource(revision);
        }

        _converterSetupFailure = null;
        try
        {
            prepare(valueType);
        }
        catch (Exception exception)
        {
            _converterSetupFailure = exception;
            throw;
        }

        return IsCurrentRelativeSource(revision);
    }

    /// <summary>Matches WPF's second parent read when an explicit refresh replaces the next path item.</summary>
    /// <param name="index">The current path slot.</param>
    /// <param name="previousOwner">The previously resolved next owner.</param>
    /// <param name="value">The current parent value.</param>
    /// <returns>Whether to repeat the parent getter.</returns>
    private bool ShouldRepeatSourceOnlyIntermediate(int index, object? previousOwner, object? value) =>
        _sourceOnly && _readSourceOnlyLeaf && index + 1 < _segments.Length && !AreSourceItemsEqual(previousOwner, value);

    /// <summary>Resolves and observes one path segment while retaining unchanged ownership.</summary>
    /// <param name="current">The current segment owner.</param>
    /// <param name="name">The segment name.</param>
    /// <param name="index">The segment index.</param>
    /// <param name="relativeRevision">The optional captured relative-context authority.</param>
    /// <param name="indexer">The already resolved indexer, if this is an indexer step.</param>
    /// <param name="property">The resolved property when available.</param>
    /// <returns>Whether the property is available and the source request remains current.</returns>
    private bool TryResolveSegment(object current, string name, int index, SourceRevision? relativeRevision, object? indexer, out object? property)
    {
        property = _pathProperties[index];
        if (ReferenceEquals(_owners[index], current))
        {
            return AcceptCachedAccessor(property, current, index, relativeRevision);
        }

        var previousType = _pathOwnerTypes[index];
        var previousPropertyType = _pathTypes[index];
        ClearSubscriptions(index, relativeRevision, preserveCurrency: true, preserveMetadata: true);
        if (!IsCurrentRelativeSource(relativeRevision))
        {
            return false;
        }

        var reuseAccessor = CanReuseAccessor(current, previousType, property, indexer);
        var resolved = reuseAccessor ? property : ResolveUncachedAccessor(current, name, index, indexer);
        if (resolved is null)
        {
            _ = ClearMissingRelativePath(index, relativeRevision);
            return false;
        }

        var propertyType = reuseAccessor ? previousPropertyType : GetAccessorType(resolved);
        if (!IsCurrentRelativeSource(relativeRevision))
        {
            return false;
        }

        property = resolved;
        _pathProperties[index] = property;
        _pathTypes[index] = propertyType;
        _pathOwnerTypes[index] = current.GetType();
        _owners[index] = current;
        Observe(current, property, index, relativeRevision);
        ThrowIfRetiredDuringInitialRegistration();
        return IsCurrentRelativeSource(relativeRevision) && CheckWritableLeaf(property, current, index, relativeRevision);
    }

    /// <summary>Matches WPF when a registration callback retires an initial binding.</summary>
    [SuppressMessage("Usage", "CA2201", Justification = "Native WPF exposes NullReferenceException for this initial registration reentry.")]
    [SuppressMessage("Style", "SST2409", Justification = "Native WPF exposes NullReferenceException for this initial registration reentry.")]
    private void ThrowIfRetiredDuringInitialRegistration()
    {
        if (!_initializing || !_disposed)
        {
            return;
        }

        // WPF fails its initial attachment when registration synchronously retires the expression.
        throw new NullReferenceException();
    }

    /// <summary>Retires an unavailable path only while this refresh still owns its slots.</summary>
    /// <param name="index">The first unavailable segment.</param>
    /// <param name="relativeRevision">The optional captured relative-context authority.</param>
    /// <returns>The unavailable-source sentinel.</returns>
    private object ClearMissingRelativePath(int index, SourceRevision? relativeRevision)
    {
        ClearSubscriptions(index, relativeRevision, preserveCurrency: true);
        if (IsCurrentRelativeSource(relativeRevision))
        {
            HasPathError = true;
            _owner = null;
            _leaf = null;
            _valueType = typeof(object);
        }

        return DependencyProperty.UnsetValue;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="start">The first segment to detach.</param>
    /// <param name="relativeRevision">The optional source request whose obsolete cleanup must stop.</param>
    /// <param name="preserveCurrency">Whether the first slot still observes the view supplying a missing or replaced item.</param>
    /// <param name="preserveMetadata">Whether owner replacement retains accessor metadata until each new item is resolved.</param>
    private void ClearSubscriptions(int start = 0, SourceRevision? relativeRevision = null, bool preserveCurrency = false, bool preserveMetadata = false)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ClearSubscriptions(start, ref failure, relativeRevision, preserveCurrency, preserveMetadata);
        failure?.Throw();
    }

    /// <summary>Releases all path layers even when a genuine producer removal fails.</summary>
    /// <param name="start">The first segment to retire.</param>
    /// <param name="failure">The original or first cleanup failure.</param>
    /// <param name="relativeRevision">The optional current source request.</param>
    /// <param name="preserveCurrency">Whether to retain the first currency subscription.</param>
    /// <param name="preserveMetadata">Whether to retain accessor metadata during owner replacement.</param>
    private void ClearSubscriptions(
        int start,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure,
        SourceRevision? relativeRevision = null,
        bool preserveCurrency = false,
        bool preserveMetadata = false)
    {
        for (var index = start; index < _segments.Length; index++)
        {
            if (relativeRevision is not null && !IsCurrentRelativeSource(relativeRevision))
            {
                return;
            }

            var notification = _notificationSubscriptions[index];
            var dependency = _dependencySubscriptions[index];
            var currency = preserveCurrency && index == start ? null : _currencySubscriptions[index];
            if (currency is not null)
            {
                _currencySubscriptions[index] = null;
            }

            _notificationSubscriptions[index] = null;
            _dependencySubscriptions[index] = null;
            _owners[index] = null;
            if (!preserveMetadata)
            {
                _pathProperties[index] = null;
                _pathTypes[index] = null;
                _pathOwnerTypes[index] = null;
            }

            ReleaseSubscription(notification, ref failure);
            ReleaseSubscription(dependency, ref failure);
            ReleaseSubscription(currency, ref failure);
        }
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="source">The source value.</param>
    /// <param name="accessor">The exact accessor identity.</param>
    /// <param name="index">The path segment index.</param>
    /// <param name="relativeRevision">The optional captured relative-context authority.</param>
    private void Observe(object source, object accessor, int index, SourceRevision? relativeRevision)
    {
        if ((_target is FrameworkElement && !_observeVisualSource) || (_target is not FrameworkElement && !_observeNonvisualSource))
        {
            return;
        }

        ObserveNonvisualSource(source, accessor, index, relativeRevision);
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The event arguments.</param>
    private void ContextChanged(object? sender, DependencyPropertyChangedEventArgs args) => RequestChange();

    /// <summary>Processes name scope and relative source notifications.</summary>
    /// <param name="sender">The notification source.</param>
    /// <param name="args">The event arguments.</param>
    private void ContextChanged(object? sender, EventArgs args) => RequestChange();

    /// <summary>Processes binding property synchronization.</summary>
    private void RequestChange()
    {
        if (_target.CheckAccess())
        {
            PublishContextChange();
        }
        else
        {
            _ = _target.Dispatcher.BeginInvoke(PublishContextChange);
        }
    }

    /// <summary>Processes a path-member or currency notification.</summary>
    private void PublishChange() => PublishChange(true);

    /// <summary>Processes a notification while retaining its origin across synchronous reentry.</summary>
    /// <param name="directSourceChange">Whether a path-member or currency subscription raised the notification.</param>
    private void PublishChange(bool directSourceChange)
    {
        _asyncReads = null;
        var previous = IsDirectSourceChange;
        var previousCurrency = IsCurrencyChange;
        IsDirectSourceChange = directSourceChange;
        if (!directSourceChange)
        {
            IsCurrencyChange = false;
        }

        try
        {
            PublishChangeCore();
        }
        finally
        {
            IsDirectSourceChange = previous;
            IsCurrencyChange = previousCurrency;
        }
    }

    /// <summary>Publishes a current-item change while retaining its distinct transfer policy.</summary>
    private void PublishCurrencyChange()
    {
        var previous = IsCurrencyChange;
        IsCurrencyChange = true;
        try
        {
            PublishChange();
        }
        finally
        {
            IsCurrencyChange = previous;
        }
    }

    /// <summary>Processes a source-context notification.</summary>
    private void PublishContextChange() => PublishChange(false);

    /// <summary>Refreshes and publishes one observer notification.</summary>
    private void PublishChangeCore()
    {
        if (_disposed)
        {
            return;
        }

        if (_observeNonvisualSource)
        {
            _changed();
            return;
        }

        var relativeRevision = _relativeContext?.Revision;
        var previousRead = IsReadingSourceNotification;
        IsReadingSourceNotification = _sourceChangeTransfer is not null;
        var previousTransfer = _sourceChangeTransfer?.Invoke(true, false);
        var failed = true;
        try
        {
            Refresh(readSourceOnlyLeaf: _sourceOnly && IsCurrencyChange);
            failed = false;
        }
        finally
        {
            IsReadingSourceNotification = previousRead;
            if (previousTransfer is { } previous)
            {
                _ = _sourceChangeTransfer!(previous, failed);
            }
        }

        if (_disposed || _relativeContext?.Revision != relativeRevision)
        {
            return;
        }

        _changed();
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="source">The source value.</param>
    /// <param name="handler">The handler value.</param>
    private sealed class NotificationSubscription(INotifyPropertyChanged source, PropertyChangedEventHandler handler) : IDisposable
    {
        /// <summary>Tracks a synchronous application-owned registration callback.</summary>
        private bool _registering;

        /// <summary>Tracks retirement before or after registration completes.</summary>
        private bool _disposed;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_registering)
            {
                return;
            }

            source.PropertyChanged -= handler;
        }

        /// <summary>Completes registration before honoring a retirement requested by the producer's add callback.</summary>
        internal void Register()
        {
            _registering = true;
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                source.PropertyChanged += handler;
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            _registering = false;
            if (_disposed)
            {
                try
                {
                    source.PropertyChanged -= handler;
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            failure?.Throw();
        }
    }
}
