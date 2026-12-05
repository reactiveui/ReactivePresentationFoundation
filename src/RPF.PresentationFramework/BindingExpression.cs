// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <summary>Synchronizes a source property path with a target property.</summary>
public sealed partial class BindingExpression : BindingExpressionBase
{
    /// <summary>Bounds application callbacks that continuously replace their own binding source.</summary>
    private const int SourceTransferPassLimit = 32;

    /// <summary>Stores the property value.</summary>
    private readonly PropertyInfo? _property;

    /// <summary>Stores the mode value.</summary>
    private readonly BindingMode _mode;

    /// <summary>Stores the trigger value.</summary>
    private readonly UpdateSourceTrigger _trigger;

    /// <summary>Stores whether the target belongs to a template.</summary>
    private readonly bool _template;

    /// <summary>Retains the explicit source captured for a nonvisual expression.</summary>
    private readonly object? _nonvisualSource;

    /// <summary>Retains the source path captured for a nonvisual expression.</summary>
    private readonly string? _nonvisualPath;

    /// <summary>Identifies a nonvisual expression that resolves through inheritance context.</summary>
    private readonly bool _usesNonvisualContext;

    /// <summary>Stores the source value.</summary>
    private BindingValueObserver _source;

    /// <summary>Stores the targetSubscription value.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>Stores the weak subscription to errors on the bound property owner.</summary>
    private NotifyDataErrorSubscription? _notifyDataErrorOwnerSubscription;

    /// <summary>Stores the weak subscription to entity-level errors on the bound value.</summary>
    private NotifyDataErrorSubscription? _notifyDataErrorValueSubscription;

    /// <summary>Retires source handlers when this weakly observed binding becomes unreachable.</summary>
    private NotifyDataErrorCleanup? _notifyDataErrorCleanup;

    /// <summary>Coalesces foreign-thread error notifications into one dispatcher refresh.</summary>
    private int _notifyDataErrorsChangePending;

    /// <summary>Invalidates outer notification-subscription replacements when application accessors reenter.</summary>
    private ulong _notifySubscriptionRevision;

    /// <summary>Stores the updating value.</summary>
    private bool _updating;

    /// <summary>Preserves pending validation while a source setter and its retransfer complete.</summary>
    private bool _updatingSource;

    /// <summary>Allows nested target writes during an equal physical edit's source transfer.</summary>
    private bool _allowNestedPhysicalSourceUpdates;

    /// <summary>Ignores only the equal target observer delivery of an outer physical publication.</summary>
    private bool _suppressEqualPhysicalTargetNotification;

    /// <summary>Distinguishes target conversion from a source-writing transfer.</summary>
    private bool _transferringTarget;

    /// <summary>Identifies the initial ordinary OneTime transfer while application code reenters.</summary>
    private bool _initialOneTimeTransfer;

    /// <summary>Identifies application conversion within that initial transfer.</summary>
    private bool _convertingInitialOneTime;

    /// <summary>Identifies target publication within that initial transfer.</summary>
    private bool _publishingInitialOneTime;

    /// <summary>Tracks context replacements nested in initial target publication.</summary>
    private ulong _initialOneTimeContextRevision;

    /// <summary>Records whether the latest nested initial transfer has no target proposal.</summary>
    private bool _initialOneTimeUnwindDoNothing;

    /// <summary>Identifies prepublication validation within that initial transfer.</summary>
    private bool _validatingInitialOneTime;

    /// <summary>Identifies a nested initial transfer whose proposal has not been published.</summary>
    private bool _stagingInitialOneTime;

    /// <summary>Retains the newest nested proposal until the initial rule returns.</summary>
    private (object? Value, object? SourceValue, ulong Request)? _initialOneTimeProposal;

    /// <summary>Remembers a newer source notification received during target conversion.</summary>
    private bool _sourceTransferPending;

    /// <summary>Stores the source identity used by one-time bindings.</summary>
    private object? _oneTimeSource;

    /// <summary>Stores whether an initial transfer has completed.</summary>
    private bool _initialized;

    /// <summary>Retains the status of the latest source-to-target transfer.</summary>
    private BindingStatus _transferStatus = BindingStatus.Active;

    /// <summary>Stores whether the target contains a proposed value not yet accepted by the source.</summary>
    private bool _isDirty;

    /// <summary>Retains a source-only activation value until a later target edit or transfer.</summary>
    private object? _sourceOnlyActivationValue;

    /// <summary>Whether source writes still use the current activation value.</summary>
    private bool _hasSourceOnlyActivationValue;

    /// <summary>Tracks a target proposal being written before its effective publication.</summary>
    private bool _preparingSourceOnlyProposal;

    /// <summary>Tracks the provisional default exposed during source-only attachment.</summary>
    private SourceOnlyActivationScope? _sourceOnlyActivationScope;

    /// <summary>Retains pending validation independently of a completed source-update lifetime.</summary>
    private bool _needsValidation;

    /// <summary>Marks the native attachment rejection for a source-writing nonframework focus trigger.</summary>
    private bool _invalidNonvisualFocusTrigger;

    /// <summary>Stores the provisional or accepted uncoerced generic local winner.</summary>
    private object? _localBaseValue;

    /// <summary>Distinguishes a real binding transfer from a provisional prior raw winner.</summary>
    private bool _hasAcceptedLocalBase;

    /// <summary>Stores the effective value from the most recent real source-to-target transfer.</summary>
    private object? _lastTransferredTargetValue;

    /// <summary>Stores whether an effective source-to-target value has been cached.</summary>
    private bool _hasTransferredTargetValue;

    /// <summary>Distinguishes a settled expression from its callback-sensitive initial attachment.</summary>
    private bool _hasCompletedTargetTransfer;

    /// <summary>Records that the first transfer from a resolved source item looked for a proposal that its binding group retained.</summary>
    private bool _hasLookedForSharedProposal;

    /// <summary>Identifies the initial attached source read and its synchronous notifications.</summary>
    private bool _readingInitialSource;

    /// <summary>Records whether notification resolution has activated initial target proposals.</summary>
    private bool _initialSourceNotified;

    /// <summary>Retains the outer notification conversion gate across nested callbacks.</summary>
    private bool _convertingInitialNotification;

    /// <summary>Identifies the exact target publication already accepted before storage.</summary>
    private object? _initialTargetPublication;

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    internal BindingExpression(FrameworkElement target, DependencyProperty property, Binding binding, bool template)
        : this(target, null, property, binding, template)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target CLR property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    internal BindingExpression(FrameworkElement target, PropertyInfo property, Binding binding, bool template)
        : this(target, property, null, binding, template)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The nonvisual target.</param>
    /// <param name="property">The writable target identity.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="source">The captured explicit source, including null.</param>
    /// <param name="path">The captured source path.</param>
    /// <param name="mode">The admitted mode captured before application callbacks.</param>
    internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding, object? source, string path, BindingMode mode)
        : base(target, property, binding)
    {
        _mode = mode;
        _trigger = ResolveNonvisualTrigger(target, property, binding);
        _nonvisualSource = source;
        _nonvisualPath = path;
        _source = new(target, binding, SourceChanged, source, path, IsDynamicBinding, WritesSource);
        ConfigureDefaultConverter();
        ConfigureSourceOnlyCurrency();
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The nonvisual Freezable target.</param>
    /// <param name="property">The writable target identity.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="path">The captured source path.</param>
    /// <param name="mode">The admitted mode captured before application callbacks.</param>
    internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding, string path, BindingMode mode)
        : base(target, property, binding)
    {
        _mode = mode;
        _trigger = ResolveNonvisualTrigger(target, property, binding);
        _nonvisualPath = path;
        _usesNonvisualContext = true;
        _source = new(target, binding, SourceChanged, path, IsDynamicBinding, property, WritesSource);
        ConfigureDefaultConverter();
        ConfigureSourceOnlyCurrency();
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class as a child of a priority binding on a target that is not an element.</summary>
    /// <param name="target">The nonvisual target.</param>
    /// <param name="property">The shared target property.</param>
    /// <param name="binding">The child definition.</param>
    /// <param name="owner">The expression coordinating child selection.</param>
    internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding, PriorityBindingExpression owner)
        : base(target, property, binding)
    {
        _priorityOwner = owner;
        var metadata = property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _trigger = ResolveNonvisualTrigger(target, property, binding);
        _nonvisualPath = binding.Path?.Path ?? string.Empty;
        _usesNonvisualContext = !binding.HasExplicitSource;
        _source = CreateNonvisualPrioritySource();
        ConfigureDefaultConverter();
        ConfigureSourceOnlyCurrency();
    }

    /// <summary>Initializes a new instance of the <see cref="BindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target CLR property, when required.</param>
    /// <param name="dependencyProperty">The target dependency property, when present.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the target is a template value.</param>
    /// <param name="priorityOwner">The optional parent coordinating priority selection.</param>
    private BindingExpression(FrameworkElement target, PropertyInfo? property, DependencyProperty? dependencyProperty, Binding binding, bool template, PriorityBindingExpression? priorityOwner = null)
        : base(target, dependencyProperty, binding)
    {
        _priorityOwner = priorityOwner;
        _template = template;
        _property = property;
        var metadata = dependencyProperty?.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _trigger = binding.UpdateSourceTrigger == UpdateSourceTrigger.Default ? metadata?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged : binding.UpdateSourceTrigger;
        _source = new(
            target,
            binding,
            SourceChanged,
            true,
            WritesSource,
            priorityOwner is null && IsDynamicBinding ? ExchangeNotificationTransfer : null,
            ObservesVisualSource);
        _source.ConfigureVisualParentContext(dependencyProperty);
        ConfigureDefaultConverter();
        ConfigureSourceOnlyCurrency();
    }

    /// <summary>Gets the binding definition for this single-source expression.</summary>
    public Binding ParentBinding => (Binding)ParentBindingBase;

    /// <summary>Gets the currently resolved root source object.</summary>
    public object? DataItem => _source.Root;

    /// <summary>Gets the object that owns the resolved source property.</summary>
    public object? ResolvedSource => _source.SourceItem;

    /// <summary>Gets the resolved source property name.</summary>
    public string? ResolvedSourcePropertyName => _source.SourcePropertyName;

    /// <summary>Gets the object that owns the resolved source property.</summary>
    internal object? SourceItem => ResolvedSource;

    /// <summary>Gets the resolved source property name.</summary>
    internal string? SourcePropertyName => ResolvedSourcePropertyName;

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => Target is not FrameworkElement && _priorityOwner is null;

    /// <inheritdoc/>
    internal override bool UsesInitialPendingDefault => UsesRawLocalStorage;

    /// <inheritdoc/>
    internal override bool UsesInitialMetadataDefault => _mode == BindingMode.OneWayToSource;

    /// <inheritdoc/>
    internal override bool RetainsFailedLocalAttachment =>
        UsesRawLocalStorage && WritesSource && (_source.HasReadOnlySourceFailure || _invalidNonvisualFocusTrigger);

    /// <inheritdoc/>
    internal override bool IsDirtyCore => _isDirty;

    /// <inheritdoc/>
    internal override BindingStatus StatusCore => GetBindingStatus();

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _localBaseValue;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _hasAcceptedLocalBase;

    /// <summary>Gets whether the expression supplies a template value.</summary>
    internal override bool IsTemplate => _template;

    /// <summary>Gets or sets whether the compiler lowered a TemplateBinding extension into this expression.</summary>
    internal override bool IsTemplateBinding { get; set; }

    /// <summary>Gets whether a target assignment keeps this source-writing expression.</summary>
    internal override bool PreservesTargetAssignment => !IsDetached && WritesSource;

    /// <summary>Gets whether this expression writes the source, so that edits of the target have to be observed.</summary>
    internal bool WritesSourceValue => WritesSource;

    /// <summary>Gets whether this expression can participate in a group source update.</summary>
    internal bool CanUpdateSource => !IsDetached && WritesSource && IsPriorityActive;

    /// <summary>Gets whether a pending proposal or current synchronous error requires validation.</summary>
    private bool NeedsValidation => _needsValidation || ValidationError is not null;

    /// <summary>Gets processes binding property synchronization.</summary>
    private bool WritesSource => _mode is BindingMode.TwoWay or BindingMode.OneWayToSource;

    /// <summary>Gets whether property changes can write immediately rather than waiting for a delay.</summary>
    private bool UsesImmediateSourceUpdate => _trigger == UpdateSourceTrigger.PropertyChanged && ParentBinding.Delay == 0;

    /// <summary>Gets whether ordinary target edits are governed by property-change updates.</summary>
    private bool UpdatesSourceAutomatically => _trigger == UpdateSourceTrigger.PropertyChanged &&
        !(BindingGroup is not null && ParentBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default);

    /// <summary>Gets whether source-to-target state stays dynamically observed.</summary>
    private bool IsDynamicBinding => _mode is BindingMode.OneWay or BindingMode.TwoWay;

    /// <summary>Gets whether this visual expression observes source-path member changes.</summary>
    private bool ObservesVisualSource => _mode != BindingMode.OneWayToSource && (_priorityOwner is not null || _mode != BindingMode.OneTime);

    /// <summary>Gets whether raw local ownership uses guarded live-source transfers.</summary>
    private bool ObservesRawSource => UsesRawLocalStorage && IsDynamicBinding;

    /// <summary>Refreshes the binding after a context change.</summary>
    public void Refresh()
    {
        Target.VerifyAccess();
        if (!CanInitializeForRefresh())
        {
            return;
        }

        if (ObservesRawSource)
        {
            RefreshRawSource();
            return;
        }

        var request = BeginValueRequest();
        var initialized = _initialized;
        using var activation = BeginSourceOnlyActivation(request, initialized);
        if (!_initialized && !InitializeTargetObservers(request))
        {
            return;
        }

        var publicationCurrentBeforeSource = IsValuePublicationCurrent(request);
        RefreshSourceObserverWithFailureRetention(request, initialized);
        var sourceRead = (publicationCurrentBeforeSource, CaptureValueRequestState().EffectiveRevision);
        RefreshBindingGroupMembership();
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        if (_mode == BindingMode.OneTime && initialized && ReferenceEquals(_oneTimeSource, _source.Root))
        {
            return;
        }

        _oneTimeSource = _source.Root;
        _initialized = true;
        CompleteRefreshWithDynamicFailureRetention(request, sourceRead, initialized);
    }

    /// <summary>Copies the current source value to the target.</summary>
    public override void UpdateTarget()
    {
        base.UpdateTarget();
        if (IsInitializingTargetNullValue)
        {
            return;
        }

        if (!_updating && _mode != BindingMode.OneWayToSource)
        {
            _transferStatus = BindingStatus.Active;
        }

        TransferTargetValue(true, allowSourceOnly: true);
    }

    /// <summary>Copies the current target value to the source.</summary>
    public override void UpdateSource()
    {
        base.UpdateSource();
        _needsValidation = true;
        _isDirty = true;
        if (_failedConverterSetup && WritesSource)
        {
            _transferStatus = BindingStatus.UpdateSourceError;
            _isDirty = false;
            return;
        }

        if (IsDetached || _transferringTarget || !WritesSource || !IsPriorityActive || _failedGetterAwaitingRead)
        {
            return;
        }

        var wasUpdating = _updating;
        _updating = true;
        try
        {
            UpdateSourceCore();
        }
        finally
        {
            _updating = wasUpdating;
        }
    }

    /// <summary>Identifies application exceptions that must not be converted into validation state.</summary>
    /// <param name="exception">The application exception.</param>
    /// <returns>Whether the exception is process- or security-critical.</returns>
    internal static bool IsCriticalException(Exception exception)
    {
        exception = UnwrapException(exception);
        return exception is StackOverflowException or OutOfMemoryException or ThreadAbortException or System.Security.SecurityException;
    }

    /// <inheritdoc/>
    internal override void RefreshExpression() => Refresh();

    /// <inheritdoc/>
    internal override object? GetSourceItem(object? newValue) => SourceItem;

    /// <inheritdoc/>
    internal override Expression CopyForFreezable(DependencyObject target, DependencyProperty property)
    {
        var path = _nonvisualPath ?? string.Empty;
        return _usesNonvisualContext
            ? new BindingExpression(target, property, ParentBinding, path, _mode)
            : new BindingExpression(target, property, ParentBinding, _nonvisualSource, path, _mode);
    }

    /// <inheritdoc/>
    internal override bool ValidateWithoutUpdateCore()
    {
        if (!NeedsValidation)
        {
            return true;
        }

        // WPF detachment replaces the proposal with UnsetValue. Validating it
        // attempts a forbidden status change from Detached to UpdateSourceError.
        if (IsDetached)
        {
            throw new InvalidOperationException("The detached binding expression cannot change its validation status.");
        }

        var value = GetSourceWriteProposal();
        if (!ValidateRules(value, ValidationStep.RawProposedValue))
        {
            return false;
        }

        value = ConvertProposedValue(value);
        if (ReferenceEquals(value, Binding.DoNothing))
        {
            return !IsDetached;
        }

        if (ShouldSkipSourceUpdate(value) || !ValidateRules(value, ValidationStep.ConvertedProposedValue))
        {
            return false;
        }

        return !IsDetached;
    }

    /// <inheritdoc/>
    internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(TargetProperty, property);

    /// <inheritdoc/>
    internal override void PrepareLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = false;
    }

    /// <inheritdoc/>
    internal override void AcceptLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = true;
    }

    /// <inheritdoc/>
    internal override IDisposable? BeginPreparedTargetPublication(object? value, object publicationIdentity)
    {
        return UsesRawLocalStorage ? BeginSourceOnlyTargetProposal(value, publicationIdentity) : null;
    }

    /// <summary>Commits a source-only property-change proposal before its target publication.</summary>
    /// <param name="value">The proposed effective value.</param>
    /// <param name="publicationIdentity">The exact target publication identity.</param>
    /// <returns>The scope suppressing a duplicate post-commit transfer.</returns>
    internal IDisposable? BeginSourceOnlyTargetProposal(object? value, object publicationIdentity)
    {
        if (!CanPrepareSourceOnlyTargetProposal())
        {
            return null;
        }

        var scope = new InitialTargetPublicationScope(this, _initialTargetPublication);
        _initialTargetPublication = publicationIdentity;
        _hasSourceOnlyActivationValue = false;
        _needsValidation = true;
        _isDirty = true;
        var previousUpdating = _updating;
        var previousPreparing = _preparingSourceOnlyProposal;
        _updating = true;
        _preparingSourceOnlyProposal = true;
        try
        {
            UpdateSourceCore(value, retransfer: false);
            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
        finally
        {
            _updating = previousUpdating;
            _preparingSourceOnlyProposal = previousPreparing;
        }
    }

    /// <inheritdoc/>
    internal override void ValidateLocalTarget()
    {
        if (TargetProperty is { } property && !property.ReadOnly && property.GetMetadata(Target.GetType()) is not FrameworkPropertyMetadata { IsDataBindingAllowed: false })
        {
            return;
        }

        throw new ArgumentException("The target dependency property does not permit data binding.", "dp");
    }

    /// <inheritdoc/>
    internal override void InitializeLocalSource() => RefreshExpression();

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources()
    {
        ClearValidationErrors();
        ReleaseBindingResources();
    }

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer)
    {
        if (!ReferenceEquals(observer, _source))
        {
            return false;
        }

        TransferSourceChange();
        return true;
    }

    /// <summary>Accepts a committed target mutation, including a physical edit with an equal value.</summary>
    /// <param name="value">The accepted target value.</param>
    internal void AcceptTargetMutation(object? value)
    {
        if (IsDetached || !IsPriorityActive)
        {
            return;
        }

        if (AcceptPendingGetterTargetEdit(value) || AcceptTransferringTargetMutation(value))
        {
            return;
        }

        RetainRecoveredGetterTargetEdit(value);
        _lastTransferredTargetValue = value;
        _hasTransferredTargetValue = true;
        _pendingFailedVisualActivation = _retainsDeferredTargetPublication;
        _hasSourceOnlyActivationValue = false;
        _needsValidation = true;
        _isDirty = true;
        if (!UpdatesSourceAutomatically || DeferSourceUpdate(WritesSource, _trigger))
        {
            return;
        }

        if (_updating && _allowNestedPhysicalSourceUpdates)
        {
            UpdateSourceCore();
            return;
        }

        UpdateSource();
    }

    /// <summary>Accepts an equal physical target edit under a scoped source-transfer lifetime.</summary>
    /// <param name="value">The accepted target value.</param>
    internal void AcceptPhysicalTargetMutation(object? value)
    {
        var previous = _allowNestedPhysicalSourceUpdates;
        _allowNestedPhysicalSourceUpdates = true;
        try
        {
            AcceptTargetMutation(value);
        }
        finally
        {
            _allowNestedPhysicalSourceUpdates = previous;
        }
    }

    /// <summary>Accepts an activated initial proposal before its effective target value is stored.</summary>
    /// <param name="value">The validated effective target proposal.</param>
    /// <param name="publicationIdentity">The identity of this exact target publication.</param>
    /// <returns>A scope retiring the matching target observer suppression.</returns>
    internal IDisposable? BeginInitialTargetProposal(object? value, object publicationIdentity)
    {
        if (!CanAcceptInitialTargetProposal())
        {
            return null;
        }

        var scope = new InitialTargetPublicationScope(this, _initialTargetPublication);
        _initialTargetPublication = publicationIdentity;
        _needsValidation = true;
        _isDirty = true;
        _updating = true;
        try
        {
            UpdateSourceCore(value, retransfer: false);
            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Publishes an equal physical event without repeating the source transfer.</summary>
    /// <param name="publish">The genuine property publication.</param>
    internal void PublishEqualPhysicalTargetNotification(Action publish)
    {
        var previous = _suppressEqualPhysicalTargetNotification;
        _suppressEqualPhysicalTargetNotification = true;
        try
        {
            publish();
        }
        finally
        {
            _suppressEqualPhysicalTargetNotification = previous;
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || IsDetached)
        {
            return;
        }

        if (UsesRawLocalStorage && TargetProperty is { } property)
        {
            Target.DisposeLocalExpression(property, this);
            return;
        }

        if (_priorityOwner is not null)
        {
            DisposePriorityChild();
            return;
        }

        base.Dispose(disposing);
        ReleaseBindingResources();
    }

    /// <summary>Resolves source-update timing from the target metadata.</summary>
    /// <param name="target">The receiving nonvisual owner.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="binding">The retained definition.</param>
    /// <returns>The admitted source-update trigger.</returns>
    private static UpdateSourceTrigger ResolveNonvisualTrigger(DependencyObject target, DependencyProperty property, Binding binding) =>
        binding.UpdateSourceTrigger == UpdateSourceTrigger.Default
            ? (property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata)?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged
            : binding.UpdateSourceTrigger;

    /// <summary>Checks whether a non-sentinel converter result still needs WPF's default conversion.</summary>
    /// <param name="value">The converter result.</param>
    /// <param name="targetType">The required assignment type.</param>
    /// <returns>Whether a default conversion must be chained.</returns>
    private static bool NeedsDefaultConversion(object? value, Type targetType)
    {
        if (value is null || ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return false;
        }

        var conversionType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return !targetType.IsInstanceOfType(value) && !conversionType.IsInstanceOfType(value);
    }

    /// <summary>Attempts one owned release while preserving the first cleanup exception.</summary>
    /// <param name="subscription">The captured owned subscription.</param>
    /// <param name="failure">The first captured cleanup failure, if any.</param>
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

    /// <summary>Reads one notification source with WPF-compatible concurrent-enumeration retries.</summary>
    /// <param name="source">The application error source.</param>
    /// <param name="propertyName">The requested property or empty entity-level name.</param>
    /// <param name="destination">The successful payload destination.</param>
    private static void AddNotifyDataErrors(INotifyDataErrorInfo source, string propertyName, List<object?> destination)
    {
        if (!source.HasErrors)
        {
            return;
        }

        const int retryCount = 3;
        for (var attempt = 0; attempt <= retryCount; attempt++)
        {
            try
            {
                var current = new List<object?>();
                if (source.GetErrors(propertyName) is { } reported)
                {
                    foreach (var error in reported)
                    {
                        current.Add(error);
                    }
                }

                destination.AddRange(current);
                return;
            }
            catch (InvalidOperationException) when (attempt < retryCount)
            {
            }
        }
    }

    /// <summary>Unwraps reflection invocation wrappers before application-exception policy is applied.</summary>
    /// <param name="exception">The captured exception.</param>
    /// <returns>The innermost reflected application exception.</returns>
    private static Exception UnwrapException(Exception exception)
    {
        while (exception is TargetInvocationException { InnerException: { } inner })
        {
            exception = inner;
        }

        return exception;
    }

    /// <summary>Clears one subscription slot only while it still owns the proposed replacement.</summary>
    /// <param name="subscription">The subscription slot.</param>
    /// <param name="replacement">The replacement whose registration failed.</param>
    private static void ClearNotifyDataErrorSubscription(
        ref NotifyDataErrorSubscription? subscription,
        NotifyDataErrorSubscription replacement)
    {
        if (!ReferenceEquals(subscription, replacement))
        {
            return;
        }

        subscription = null;
    }

    /// <summary>Retires a failed registration while retaining both application failures when cleanup also fails.</summary>
    /// <param name="subscription">The failed subscription.</param>
    /// <param name="registrationFailure">The original event-add failure.</param>
    /// <returns>The failure to throw.</returns>
    private static Exception RetireFailedNotifyDataErrorSubscription(
        NotifyDataErrorSubscription subscription,
        Exception registrationFailure)
    {
        try
        {
            subscription.Dispose();
            return registrationFailure;
        }
        catch (Exception cleanupFailure)
        {
            return new AggregateException(registrationFailure, cleanupFailure);
        }
    }

    /// <summary>Checks whether initial source notification resolution has activated target writes.</summary>
    /// <returns>Whether a proposal may update the source before target storage.</returns>
    private bool CanAcceptInitialTargetProposal() =>
        _readingInitialSource && _initialSourceNotified && !_source.IsReadingSourceNotification &&
        _mode == BindingMode.TwoWay && UsesImmediateSourceUpdate &&
        _priorityOwner is null && !IsDetached && !_updating &&
        !(BindingGroup is not null && ParentBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default);

    /// <summary>Begins a scoped provisional default for a visual binding attachment.</summary>
    /// <param name="request">The current attachment authority.</param>
    /// <param name="initialized">Whether the expression was already initialized.</param>
    /// <returns>The provisional scope lease.</returns>
    private SourceOnlyActivationLease BeginSourceOnlyActivation(ulong request, bool initialized)
    {
        if (initialized || _mode is not (BindingMode.OneWayToSource or BindingMode.OneWay or BindingMode.TwoWay) ||
            _priorityOwner is not null || TargetProperty is null || UsesRawLocalStorage || _template)
        {
            return default;
        }

        var scope = new SourceOnlyActivationScope(this, request);
        _sourceOnlyActivationScope = scope;
        return new(scope);
    }

    /// <summary>Configures source-only bindings to commit pending edits before currency moves.</summary>
    private void ConfigureSourceOnlyCurrency() =>
        _source.CurrencyChanging = _mode == BindingMode.OneWayToSource ? CommitSourceOnlyCurrencyChange : null;

    /// <summary>Commits a pending edit while the old current item is still selected.</summary>
    private void CommitSourceOnlyCurrencyChange()
    {
        if (!_isDirty || IsDetached || _updating || _updatingSource || !IsPriorityActive)
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Determines the ordinary expression's latest transfer status.</summary>
    /// <returns>The current binding status.</returns>
    private BindingStatus GetBindingStatus()
    {
        if (!_initialized)
        {
            return BindingStatus.Unattached;
        }

        if (_source.IsAsyncPending)
        {
            return BindingStatus.AsyncRequestPending;
        }

        return _mode == BindingMode.OneWayToSource && _source.HasPathError
            ? BindingStatus.PathError
            : _transferStatus;
    }

    /// <summary>Starts an ordinary observer only after attachment, then refreshes subsequent requests.</summary>
    /// <param name="initialized">Whether target initialization had already completed.</param>
    private void RefreshSourceObserver(bool initialized)
    {
        if (!initialized && _priorityOwner is null && !UsesRawLocalStorage)
        {
            var transferringTarget = _transferringTarget;
            _transferringTarget = true;
            _readingInitialSource = true;
            _initialSourceNotified = false;
            try
            {
                _source.Initialize(failOnRetiredRegistration: true, preserveCriticalGetterFailure: CanRetainInitialGetterFailure(), preserveConverterSetupFailure: CanRetainInitialConverterFailure());
            }
            finally
            {
                _transferringTarget = transferringTarget;
                _readingInitialSource = false;
                _initialSourceNotified = false;
            }

            if (IsDetached)
            {
                throw new InvalidOperationException("Internal error: internal WPF code tried to reactivate a BindingExpression that was already marked as detached.");
            }
        }
        else
        {
            _source.Refresh();
        }
    }

    /// <summary>Completes the requested refresh in the binding's transfer direction.</summary>
    /// <param name="request">The current value request.</param>
    /// <param name="sourceRead">The publication authority captured around source resolution.</param>
    /// <param name="initialized">Whether this expression had already initialized.</param>
    private void CompleteRefresh(ulong request, (bool Current, ulong Revision) sourceRead, bool initialized)
    {
        if (_mode == BindingMode.OneWayToSource)
        {
            CompleteSourceOnlyRefresh(request, initialized);
        }
        else
        {
            TransferTargetValue(false, request, sourceRead);
        }
    }

    /// <summary>Releases the already claimed expression resources while preserving the first error.</summary>
    private void ReleaseBindingResources()
    {
        CancelDelayedSourceUpdate();
        _sourceTransferPending = false;
        _localBaseValue = null;
        var targetSubscription = _targetSubscription;
        _targetSubscription = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ReleaseSubscription(_source, ref failure);
        ReleaseSubscription(targetSubscription, ref failure);
        ReleaseNotifyDataErrors(ref failure);
        try
        {
            SetTargetLostFocusSubscription(false);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Acquires each target resource once even when initialization reenters this expression.</summary>
    /// <param name="request">The captured initialization request.</param>
    /// <returns>Whether the expression still owns its target resources.</returns>
    private bool InitializeTargetObservers(ulong request)
    {
        ValidateNonvisualFocusTrigger();
        if ((UsesRawLocalStorage && !WritesSource) || _priorityOwner is not null)
        {
            _initialized = true;
            return IsValueRequestCurrent(request);
        }

        if (WritesSource && TargetProperty is { } property && _targetSubscription is null && !TryAcquireTargetSubscription(property, request))
        {
            return false;
        }

        if (_initialized)
        {
            return !IsDetached;
        }

        _initialized = true;
        SetTargetLostFocusSubscription(true);
        if (!IsDetached)
        {
            return true;
        }

        SetTargetLostFocusSubscription(false);
        return false;
    }

    /// <summary>Starts raw target observations before evaluating an application source.</summary>
    private void RefreshRawSource()
    {
        var request = BeginValueRequest();
        if (!_initialized && !InitializeTargetObservers(request))
        {
            return;
        }

        TransferTargetValue(true, request);
    }

    /// <summary>Rejects a source-writing focus trigger after its nonframework identity has attached.</summary>
    private void ValidateNonvisualFocusTrigger()
    {
        if (Target is FrameworkContentElement || !UsesRawLocalStorage || !WritesSource || _trigger != UpdateSourceTrigger.LostFocus)
        {
            return;
        }

        _invalidNonvisualFocusTrigger = true;
        throw new InvalidOperationException($"'{Target.GetType()}' type must derive from FrameworkElement or FrameworkContentElement.");
    }

    /// <summary>Updates the logical focus handler for visual or nonvisual framework targets.</summary>
    /// <param name="subscribe">Whether to acquire the handler instead of retiring it.</param>
    private void SetTargetLostFocusSubscription(bool subscribe)
    {
        if (Target is FrameworkElement element)
        {
            if (subscribe)
            {
                element.LostFocus += TargetLostFocus;
            }
            else
            {
                element.LostFocus -= TargetLostFocus;
            }
        }
        else if (Target is FrameworkContentElement content)
        {
            if (subscribe)
            {
                content.LostFocus += TargetLostFocus;
            }
            else
            {
                content.LostFocus -= TargetLostFocus;
            }
        }
    }

    /// <summary>Retires a temporary target subscription when initialization already replaced its owner.</summary>
    /// <param name="property">The observed property.</param>
    /// <param name="request">The captured initialization request.</param>
    /// <returns>Whether the expression remains attached.</returns>
    private bool TryAcquireTargetSubscription(DependencyProperty property, ulong request)
    {
        var changes = Target.ObserveExpressionChanges(property, this, request);
        if (changes is null || IsDetached)
        {
            return false;
        }

        if (_initialized)
        {
            return true;
        }

        var subscription = changes.Subscribe(new TargetObserver(this));
        if (IsDetached || _initialized)
        {
            subscription.Dispose();
            return !IsDetached;
        }

        _targetSubscription = subscription;
        return true;
    }

    /// <summary>Publishes the value through the target's property layer.</summary>
    /// <param name="value">The resolved source value.</param>
    /// <param name="request">The captured owner request.</param>
    private void PublishTargetValue(object? value, ulong request)
    {
        _hasSourceOnlyActivationValue = false;
        if (TargetProperty is not { } property)
        {
            GetClrProperty().SetValue(TargetElement, value);
            TargetElement.InvalidateVisual();
            return;
        }

        if (_priorityOwner is not null)
        {
            return;
        }

        _sourceOnlyActivationScope?.Hide(request);
        Target.SetExpressionValue(property, value, this, request, _template);
    }

    /// <summary>Gets the target's current raw property value.</summary>
    /// <returns>The current target value.</returns>
    private object? GetTargetValue() => TargetProperty is { } dependencyProperty
        ? Target.GetValue(dependencyProperty)
        : GetClrProperty().GetValue(TargetElement);

    /// <summary>Gets the current source-write proposal, including a source-only activation snapshot.</summary>
    /// <returns>The proposal used for validation and source updates.</returns>
    private object? GetSourceWriteProposal() => NormalizeRawTargetNull(_hasSourceOnlyActivationValue ? _sourceOnlyActivationValue : GetTargetValue());

    /// <summary>Gets the CLR metadata for a target without a dependency property.</summary>
    /// <returns>The target CLR property.</returns>
    private PropertyInfo GetClrProperty() => _property ?? throw new InvalidOperationException("The binding target has no CLR property.");

    /// <summary>Gets the source value, resolving the path when requested.</summary>
    /// <param name="refreshSource">Whether to resolve the source.</param>
    /// <returns>The current source value.</returns>
    private object? GetSourceValue(bool refreshSource)
    {
        if (refreshSource)
        {
            _source.Refresh(readSourceOnlyLeaf: _mode == BindingMode.OneWayToSource);
        }

        return _source.Value;
    }

    /// <summary>Scopes initial OneTime conversion while completing the source refresh.</summary>
    /// <param name="request">The captured value request.</param>
    /// <param name="sourceRead">The captured source read authority.</param>
    /// <param name="initialized">Whether the expression had already initialized.</param>
    private void CompleteInitialAwareRefresh(ulong request, (bool Current, ulong Revision) sourceRead, bool initialized)
    {
        var previousInitialOneTimeTransfer = _initialOneTimeTransfer;
        var previousUnwindDoNothing = _initialOneTimeUnwindDoNothing;
        _initialOneTimeTransfer = !initialized && _mode == BindingMode.OneTime && _priorityOwner is null && !UsesRawLocalStorage;
        if (_initialOneTimeTransfer)
        {
            _initialOneTimeUnwindDoNothing = false;
        }

        try
        {
            CompleteRefresh(request, sourceRead, initialized);
        }
        finally
        {
            _initialOneTimeTransfer = previousInitialOneTimeTransfer;
            _initialOneTimeUnwindDoNothing = previousUnwindDoNothing;
        }
    }

    /// <summary>Processes binding property synchronization.</summary>
    private void TransferSourceChange()
    {
        if (_source.IsAsyncCompletion)
        {
            TransferAsyncSourceCompletion();
            return;
        }

        if (_readingInitialSource && IsDynamicBinding)
        {
            _initialSourceNotified = true;
            ConvertInitialSourceNotification();
            return;
        }

        if (_updating)
        {
            if (HandleInitialOneTimeContextChange())
            {
                return;
            }

            DeferSourceTransfer();
            return;
        }

        if (TryTransferOneTimeSourceChange())
        {
            return;
        }

        TransferSettledSourceChange();
    }

    /// <summary>Transfers an admitted source change after initial and reentrant handling.</summary>
    private void TransferSettledSourceChange()
    {
        if (_mode == BindingMode.OneWayToSource && _source.IsCurrencyChange)
        {
            TransferTargetValue(allowSourceOnly: true);
            return;
        }

        if (_mode == BindingMode.OneWayToSource && !_source.IsDirectSourceChange && !ReferenceEquals(_oneTimeSource, _source.Root))
        {
            _oneTimeSource = _source.Root;
            CompleteRefresh(BeginValueRequest(), (true, CaptureValueRequestState().EffectiveRevision), initialized: true);
            return;
        }

        if (_priorityOwner is not null && _mode == BindingMode.OneWayToSource)
        {
            Refresh();
            return;
        }

        if (_mode is not (BindingMode.OneWay or BindingMode.TwoWay))
        {
            return;
        }

        TransferTargetValue(Target is not FrameworkElement);
    }

    /// <summary>Handles the distinct initial conversion and publication reentry phases.</summary>
    /// <returns>Whether the context notification was handled.</returns>
    private bool HandleInitialOneTimeContextChange() =>
        ConvertInitialOneTimeContextChange() || StageInitialOneTimeValidatedContext() || TransferInitialOneTimePublishedContext();

    /// <summary>Evaluates a replacement context while the initial target rule is running.</summary>
    /// <returns>Whether the context notification was handled.</returns>
    private bool StageInitialOneTimeValidatedContext()
    {
        if (!_validatingInitialOneTime || _source.IsDirectSourceChange || ReferenceEquals(_oneTimeSource, _source.Root))
        {
            return false;
        }

        _oneTimeSource = _source.Root;
        var previous = _stagingInitialOneTime;
        _stagingInitialOneTime = true;
        try
        {
            TransferCurrentTargetValue(false, BeginValueRequest(), false, null);
        }
        finally
        {
            _stagingInitialOneTime = previous;
        }

        return true;
    }

    /// <summary>Transfers a replacement context synchronously during initial target publication.</summary>
    /// <returns>Whether the context notification was handled.</returns>
    private bool TransferInitialOneTimePublishedContext()
    {
        if (!_publishingInitialOneTime || _source.IsDirectSourceChange || ReferenceEquals(_oneTimeSource, _source.Root))
        {
            return false;
        }

        _oneTimeSource = _source.Root;
        _initialOneTimeContextRevision++;
        var previousTransferring = _transferringTarget;
        var previousPending = _sourceTransferPending;
        try
        {
            TransferTargetValueCore(false, BeginValueRequest(), false);
        }
        finally
        {
            _transferringTarget = previousTransferring;
            _sourceTransferPending = previousPending;
        }

        return true;
    }

    /// <summary>Evaluates a nested initial OneTime context without replacing its outer target proposal.</summary>
    /// <returns>Whether the context notification was handled.</returns>
    private bool ConvertInitialOneTimeContextChange()
    {
        if (!_convertingInitialOneTime || _source.IsDirectSourceChange ||
            ReferenceEquals(_oneTimeSource, _source.Root))
        {
            return false;
        }

        var sourceRoot = _source.Root;
        _oneTimeSource = sourceRoot;
        var request = CaptureValueRequestState().ValueRequest;
        if (!PrepareNotificationValidation(request) || !ReferenceEquals(sourceRoot, _source.Root))
        {
            return true;
        }

        // WPF checks the replacement source again before entering its nested converter.
        if (!PrepareNotificationValidation(request) || !ReferenceEquals(sourceRoot, _source.Root))
        {
            return true;
        }

        _ = ConvertSourceValue(_source.Value);
        return true;
    }

    /// <summary>Transfers a changed OneTime context or current item from the already refreshed observer.</summary>
    /// <returns>Whether the OneTime notification was handled.</returns>
    private bool TryTransferOneTimeSourceChange()
    {
        if (_mode != BindingMode.OneTime)
        {
            return false;
        }

        if (_priorityOwner is null && !UsesRawLocalStorage &&
            (_source.IsDirectSourceChange || !ReferenceEquals(_oneTimeSource, _source.Root)))
        {
            _oneTimeSource = _source.Root;
            TransferTargetValue();
            return true;
        }

        if (ReferenceEquals(_oneTimeSource, _source.Root))
        {
            return false;
        }

        Refresh();
        return true;
    }

    /// <summary>Retires a captured target value when application conversion selects a newer source.</summary>
    private void DeferSourceTransfer()
    {
        if (!_transferringTarget ||
            (_mode == BindingMode.OneTime && ReferenceEquals(_oneTimeSource, _source.Root) &&
             !(_priorityOwner is null && !UsesRawLocalStorage && _source.IsDirectSourceChange)))
        {
            return;
        }

        InvalidateValueRequest();
        _sourceTransferPending = true;
    }

    /// <summary>Routes actual source notifications through the common listener contract.</summary>
    private void SourceChanged() => _ = ((IWeakEventListener)this).ReceiveWeakEvent(typeof(BindingValueObserver), _source, EventArgs.Empty);

    /// <summary>Converts a resolved value while preserving the engine's transfer sentinels.</summary>
    /// <param name="value">The resolved source value.</param>
    /// <returns>The converted value or the unchanged unavailable/do-nothing sentinel.</returns>
    private object? ConvertSourceValue(object? value)
    {
        if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        var targetType = TargetProperty?.PropertyType ?? GetClrProperty().PropertyType;
        var culture = ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        return _priorityOwner is not null
            ? ConvertPrioritySourceValue(value, targetType, culture)
            : ConvertOrdinarySourceValue(value, targetType, culture);
    }

    /// <summary>Converts an ordinary source result while keeping explicit null and DBNull policies ahead of implicit conversion.</summary>
    /// <param name="value">The resolved source value.</param>
    /// <param name="targetType">The receiving property type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <returns>The converted target value or transfer sentinel.</returns>
    private object? ConvertOrdinarySourceValue(object? value, Type targetType, Globalization.CultureInfo culture)
    {
        if (ParentBinding.Converter is { } converter)
        {
            value = ConvertApplicationTargetValue(converter, value, targetType, culture);
        }

        if (!ReferenceEquals(EffectiveTargetNullValue, DependencyProperty.UnsetValue) && BindingNullValue.IsNull(value))
        {
            return null;
        }

        if (ParentBinding.StringFormat is not null && targetType == typeof(string))
        {
            return value;
        }

        if (ReferenceEquals(value, DBNull.Value))
        {
            return ConvertDatabaseNullTargetValue(targetType, culture);
        }

        return ParentBinding.Converter is null || NeedsDefaultConversion(value, targetType)
            ? ConvertWithDefaultPlan(value, targetType, culture, back: false)
            : value;
    }

    /// <summary>Runs the application converter and initializes any required dynamic converter.</summary>
    /// <param name="converter">The application converter.</param>
    /// <param name="value">The source value.</param>
    /// <param name="targetType">The target property type.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <returns>The converter result or the do-nothing sentinel after detachment.</returns>
    private object? ConvertApplicationTargetValue(IValueConverter converter, object? value, Type targetType, Globalization.CultureInfo culture)
    {
        value = converter.Convert(value, targetType, ParentBinding.ConverterParameter, culture);
        if (IsDetached)
        {
            return Binding.DoNothing;
        }

        if (NeedsDefaultConversion(value, targetType))
        {
            _ = EnsureDynamicConverter();
        }

        return value;
    }

    /// <summary>Applies the explicit null policy before WPF's default-only DBNull compatibility rule.</summary>
    /// <param name="targetType">The receiving property type.</param>
    /// <param name="culture">The binding conversion culture.</param>
    /// <returns>The null replacement input, unavailable sentinel, or application converter's converted result.</returns>
    private object? ConvertDatabaseNullTargetValue(Type targetType, Globalization.CultureInfo culture)
    {
        if (!ReferenceEquals(EffectiveTargetNullValue, DependencyProperty.UnsetValue))
        {
            return null;
        }

        if (ParentBinding.Converter is null)
        {
            return Nullable.GetUnderlyingType(targetType) is not null ? null : DependencyProperty.UnsetValue;
        }

        return NeedsDefaultConversion(DBNull.Value, targetType)
            ? ConvertDynamically(DBNull.Value, targetType, culture, back: false)
            : DBNull.Value;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The args value.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args)
    {
        if (_trigger != UpdateSourceTrigger.LostFocus || IsDetached || !_isDirty || !IsPriorityActive ||
            (BindingGroup is not null && ParentBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default))
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="expression">The expression value.</param>
    private sealed class TargetObserver(BindingExpression expression) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>Processes binding property synchronization.</summary>
        /// <param name="value">The value.</param>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value)
        {
            if (expression._initialTargetPublication is { } publication && expression.TargetProperty is { } property &&
                ReferenceEquals(expression.Target.GetTargetPublicationIdentity(property), publication))
            {
                expression._pendingFailedVisualActivation = expression._retainsDeferredTargetPublication;
                if (expression._sourceOnlyActivationScope is { } activation)
                {
                    activation.Hide(activation.Request);
                }

                expression._initialTargetPublication = null;
                return;
            }

            if (expression._suppressEqualPhysicalTargetNotification && Equals(value.OldValue, value.NewValue))
            {
                return;
            }

            expression.AcceptTargetMutation(value.NewValue);
        }

        /// <summary>Processes binding property synchronization.</summary>
        /// <param name="error">The error value.</param>
        public void OnError(Exception error) { }

        /// <summary>Processes binding property synchronization.</summary>
        public void OnCompleted() { }
    }

    /// <summary>Retires a proposal without suppressing nested target publications.</summary>
    /// <param name="expression">The accepting expression.</param>
    /// <param name="previous">The enclosing proposal identity.</param>
    private sealed class InitialTargetPublicationScope(BindingExpression expression, object? previous) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => expression._initialTargetPublication = previous;
    }
}
