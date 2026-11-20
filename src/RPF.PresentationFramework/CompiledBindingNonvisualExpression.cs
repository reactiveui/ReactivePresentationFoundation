// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using RPF.Core.CompiledBindings;

namespace RPF.CompiledBindings;

/// <summary>Composes portable compiled transfer with raw nonvisual local ownership.</summary>
/// <typeparam name="TValue">The statically selected source leaf type.</typeparam>
internal sealed class CompiledBindingNonvisualExpression<TValue> : BindingExpressionBase, ICompiledBindingWriterRegistration
{
    /// <summary>Registers this closed expression type on first use by the writer.</summary>
    private static readonly Lazy<bool> WriterConverterRegistration = new(RegisterWriterConverter);

    /// <summary>The reusable binding definition.</summary>
    private readonly CompiledBinding<TValue> _binding;

    /// <summary>The independently owned transfer coordinator.</summary>
    private readonly CompiledBindingController<TValue> _controller;

    /// <summary>Whether the initial target value must be retained for reverse transfer.</summary>
    private readonly bool _oneWayToSource;

    /// <summary>The accepted or provisional raw base.</summary>
    private object? _localBase;

    /// <summary>Whether a transfer crossed the raw acceptance boundary.</summary>
    private bool _acceptedBase;

    /// <summary>Whether target observations have been acquired.</summary>
    private bool _initialized;

    /// <summary>The effective target edit observation.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>The exact weak context observation for the current mentor.</summary>
    private MentorSubscription? _mentorSubscription;

    /// <summary>Whether the current framework mentor suspended its source observation.</summary>
    private bool _mentorSuspended;

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingNonvisualExpression{TValue}"/> class.</summary>
    /// <param name="target">The receiving nonvisual object.</param>
    /// <param name="property">The receiving property.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="source">The independently owned source route.</param>
    internal CompiledBindingNonvisualExpression(DependencyObject target, DependencyProperty property, CompiledBinding<TValue> binding, ICompiledBindingSource<TValue> source)
        : base(target, property, binding)
    {
        _binding = binding;
        var mode = binding.ResolveMode(target, property);
        _oneWayToSource = mode == BindingMode.OneWayToSource;
        var direction = mode switch
        {
            BindingMode.TwoWay => CompiledBindingDirection.TwoWay,
            BindingMode.OneTime => CompiledBindingDirection.OneTime,
            BindingMode.OneWayToSource => CompiledBindingDirection.OneWayToSource,
            _ => CompiledBindingDirection.OneWay,
        };
        var trigger = binding.UpdateSourceTrigger == UpdateSourceTrigger.Default
            ? (property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata)?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged
            : binding.UpdateSourceTrigger;
        var update = trigger switch
        {
            UpdateSourceTrigger.LostFocus => CompiledBindingUpdateTrigger.LostFocus,
            UpdateSourceTrigger.Explicit => CompiledBindingUpdateTrigger.Explicit,
            _ => CompiledBindingUpdateTrigger.PropertyChanged,
        };
        _controller = new(source, direction, update, PublishTarget, ReadTarget, Dispatch);
    }

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => true;

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _localBase;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _acceptedBase;

    /// <inheritdoc/>
    internal override bool IsDirtyCore => _controller.IsDirty;

    /// <inheritdoc/>
    internal override bool PreservesTargetAssignment => !IsDetached && _controller.WritesSource;

    /// <inheritdoc/>
    public override void UpdateTarget()
    {
        base.UpdateTarget();
        _controller.UpdateTarget();
    }

    /// <inheritdoc/>
    public override void UpdateSource()
    {
        base.UpdateSource();
        _controller.UpdateSource();
    }

    /// <inheritdoc/>
    internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(TargetProperty, property);

    /// <inheritdoc/>
    internal override void PrepareLocalBase(object? value)
    {
        _localBase = value;
        _acceptedBase = false;
    }

    /// <inheritdoc/>
    internal override void AcceptLocalBase(object? value)
    {
        _localBase = value;
        _acceptedBase = true;
    }

    /// <inheritdoc/>
    internal override void ValidateLocalTarget()
    {
        var property = TargetProperty!;
        if (property.ReadOnly || property.GetMetadata(Target.GetType()) is FrameworkPropertyMetadata { IsDataBindingAllowed: false })
        {
            throw new ArgumentException("The target dependency property does not permit data binding.", "dp");
        }

        _binding.ValidateForObject(Target, property);
    }

    /// <inheritdoc/>
    internal override void InitializeLocalSource() => RefreshExpression();

    /// <inheritdoc/>
    internal override Expression CopyForFreezable(DependencyObject target, DependencyProperty property) => _binding.CreateNonvisualExpression(target, property);

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer) => false;

    /// <inheritdoc/>
    internal override void RefreshExpression() => RefreshSource(false);

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources() => ReleaseResources();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || IsDetached)
        {
            return;
        }

        try
        {
            Target.DisposeLocalExpression(TargetProperty!, this);
        }
        finally
        {
            base.Dispose(true);
            ReleaseResources();
        }
    }

    /// <inheritdoc/>
    void ICompiledBindingWriterRegistration.EnsureWriterConverter() => _ = WriterConverterRegistration.Value;

    /// <summary>Registers the converter for this closed expression type.</summary>
    /// <returns>True after registration completes.</returns>
    private static bool RegisterWriterConverter()
    {
        RPF.RuntimeTypeRegistration<CompiledBindingNonvisualExpression<TValue>>.RegisterConverter();
        return true;
    }

    /// <summary>Refreshes the current context and optionally resumes an unloaded mentor.</summary>
    /// <param name="resume">Whether a current mentor has loaded.</param>
    private void RefreshSource(bool resume)
    {
        Target.VerifyAccess();
        if (IsDetached)
        {
            return;
        }

        var request = BeginValueRequest();
        if (!_initialized)
        {
            InitializeObservers(request);
        }

        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        var previousMentor = _mentorSubscription?.Mentor;
        RefreshMentor(request);
        resume |= _mentorSuspended && !ReferenceEquals(previousMentor, _mentorSubscription?.Mentor);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        var source = GetSource();
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        if (resume)
        {
            _mentorSuspended = false;
            _controller.Resume(source);
        }
        else
        {
            _controller.SetSource(source);
        }
    }

    /// <summary>Releases the exact resources captured by this expression.</summary>
    private void ReleaseResources()
    {
        try
        {
            ClearValidationErrors();
            SetBindingGroup(null, false);
            _controller.Dispose();
        }
        finally
        {
            try
            {
                _targetSubscription?.Dispose();
            }
            finally
            {
                _targetSubscription = null;
                _mentorSubscription?.Dispose();
                _mentorSubscription = null;
                Target.InheritanceContextChanged -= TargetContextChanged;
                if (Target is FrameworkContentElement content)
                {
                    content.LostFocus -= TargetLostFocus;
                }
            }
        }
    }

    /// <summary>Acquires target observation after raw ownership is installed.</summary>
    /// <param name="request">The admission request authority.</param>
    private void InitializeObservers(ulong request)
    {
        _initialized = true;
        if (_oneWayToSource)
        {
            Target.SetExpressionValue(TargetProperty!, _localBase, this, request, false);
        }

        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        if (_controller.WritesSource)
        {
            var changes = Target.ObserveExpressionChanges(TargetProperty!, this, request);
            if (changes is null || !IsValueRequestCurrent(request))
            {
                return;
            }

            var subscription = changes.Subscribe(new TargetObserver(this));
            if (!IsValueRequestCurrent(request))
            {
                subscription.Dispose();
                return;
            }

            _targetSubscription = subscription;
        }

        if (!_binding.HasExplicitSource)
        {
            Target.InheritanceContextChanged += TargetContextChanged;
        }

        if (Target is not FrameworkContentElement content)
        {
            return;
        }

        content.LostFocus += TargetLostFocus;
    }

    /// <summary>Switches the exact context handler without retaining a target through its mentor.</summary>
    /// <param name="request">The current refresh request.</param>
    private void RefreshMentor(ulong request)
    {
        if (_binding.HasExplicitSource)
        {
            return;
        }

        var mentor = FrameworkMentorResolver.Find(Target);
        if (ReferenceEquals(_mentorSubscription?.Mentor, mentor))
        {
            return;
        }

        _mentorSubscription?.Dispose();
        _mentorSubscription = null;
        if (mentor is null)
        {
            return;
        }

        var subscription = new MentorSubscription(this, mentor);
        if (!IsValueRequestCurrent(request))
        {
            subscription.Dispose();
            return;
        }

        _mentorSubscription = subscription;
    }

    /// <summary>Resolves explicit null separately from an inherited source context.</summary>
    /// <returns>The current source root.</returns>
    private object? GetSource() => _binding.HasExplicitSource ? _binding.Source : _mentorSubscription?.Mentor switch
    {
        FrameworkElement element => element.DataContext,
        FrameworkContentElement content => content.DataContext,
        _ => null,
    };

    /// <summary>Converts and publishes a source result through guarded raw ownership.</summary>
    /// <param name="source">The typed source result.</param>
    private void PublishTarget(CompiledBindingValue<TValue> source)
    {
        if (IsDetached)
        {
            return;
        }

        var request = BeginValueRequest();
        var property = TargetProperty!;
        var culture = _binding.ConverterCulture ?? CultureInfo.CurrentCulture;
        var value = CompiledBindingValueAdapter<TValue>.ConvertSourceValue(_binding, Target, source, property, culture);
        if (ReferenceEquals(value, Binding.DoNothing) || !IsValueRequestCurrent(request))
        {
            return;
        }

        if (!property.IsValidValue(value))
        {
            value = CompiledBindingValueAdapter<TValue>.ConvertFallback(_binding, Target, property, culture);
        }

        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        Target.SetExpressionValue(property, value, this, request, false);
    }

    /// <summary>Converts a reverse proposal under expression request authority.</summary>
    /// <returns>The accepted typed proposal.</returns>
    private CompiledBindingValue<TValue> ReadTarget()
    {
        var request = BeginValueRequest();
        var value = CompiledBindingValueAdapter<TValue>.ReadTarget(_binding, Target, TargetProperty!);
        return IsValueRequestCurrent(request) ? value : default;
    }

    /// <summary>Marshals source work before typed getters or route rebuilding execute.</summary>
    /// <param name="action">The source work.</param>
    private void Dispatch(Action action)
    {
        if (Target.Dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _ = Target.Dispatcher.BeginInvoke(action);
        }
    }

    /// <summary>Refreshes an implicit source when inheritance context changes.</summary>
    /// <param name="sender">The context owner.</param>
    /// <param name="args">The context notification.</param>
    private void TargetContextChanged(object? sender, EventArgs args) => RefreshExpression();

    /// <summary>Commits a pending source proposal after a content element loses focus.</summary>
    /// <param name="sender">The focus owner.</param>
    /// <param name="args">The focus event.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args) => _controller.LostFocus();

    /// <summary>Forwards effective target edits to the portable coordinator.</summary>
    /// <param name="expression">The owning expression.</param>
    private sealed class TargetObserver(CompiledBindingNonvisualExpression<TValue> expression) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => expression._controller.TargetChanged();

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }
    }

    /// <summary>Observes the exact mentor without letting its event root the expression.</summary>
    private sealed class MentorSubscription : IDisposable
    {
        /// <summary>The weak expression owner.</summary>
        private readonly WeakReference<CompiledBindingNonvisualExpression<TValue>> _owner;

        /// <summary>Initializes a new instance of the <see cref="MentorSubscription"/> class.</summary>
        /// <param name="owner">The expression owner.</param>
        /// <param name="mentor">The exact framework context owner.</param>
        internal MentorSubscription(CompiledBindingNonvisualExpression<TValue> owner, DependencyObject mentor)
        {
            _owner = new(owner);
            Mentor = mentor;
            if (mentor is FrameworkElement element)
            {
                element.DataContextChanged += ContextChanged;
                element.Loaded += MentorLoaded;
                element.Unloaded += MentorUnloaded;
            }
            else if (mentor is FrameworkContentElement content)
            {
                content.DataContextChanged += ContextChanged;
            }
        }

        /// <summary>Gets the exact observed context owner.</summary>
        internal DependencyObject Mentor { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Mentor is FrameworkElement element)
            {
                element.DataContextChanged -= ContextChanged;
                element.Loaded -= MentorLoaded;
                element.Unloaded -= MentorUnloaded;
            }
            else if (Mentor is FrameworkContentElement content)
            {
                content.DataContextChanged -= ContextChanged;
            }
        }

        /// <summary>Resumes only the expression that still owns this exact mentor subscription.</summary>
        /// <param name="sender">The loaded mentor.</param>
        /// <param name="args">The load notification.</param>
        private void MentorLoaded(object? sender, RoutedEventArgs args)
        {
            if (!_owner.TryGetTarget(out var owner))
            {
                Dispose();
                return;
            }

            if (!ReferenceEquals(owner._mentorSubscription, this) || owner.IsDetached)
            {
                return;
            }

            owner.RefreshSource(true);
        }

        /// <summary>Detaches source chains while the current mentor is unloaded.</summary>
        /// <param name="sender">The unloaded mentor.</param>
        /// <param name="args">The unload notification.</param>
        private void MentorUnloaded(object? sender, RoutedEventArgs args)
        {
            if (!_owner.TryGetTarget(out var owner))
            {
                Dispose();
                return;
            }

            if (!ReferenceEquals(owner._mentorSubscription, this) || owner.IsDetached)
            {
                return;
            }

            owner._mentorSuspended = true;
            owner._controller.Suspend();
        }

        /// <summary>Refreshes a live expression or retires an orphaned weak listener.</summary>
        /// <param name="sender">The observed context owner.</param>
        /// <param name="args">The committed context change.</param>
        private void ContextChanged(object? sender, DependencyPropertyChangedEventArgs args)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.RefreshExpression();
            }
            else
            {
                Dispose();
            }
        }
    }
}
