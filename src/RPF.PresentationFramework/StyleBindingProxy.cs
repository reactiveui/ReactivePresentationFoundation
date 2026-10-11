// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace System.Windows;

/// <summary>
/// Evaluates the binding of a style setter for one content element. The proxy is an element outside any tree that holds a real
/// binding expression and mirrors the data context of the content element, so a binding to the data context or to a source of its
/// own has the value it would have on the content element. A binding that looks for an element by name or relative to the target
/// finds it from the content element, through its logical tree, because the observer of the binding takes the content element as the
/// target the binding is relative to. A value the content element is given is written to the source through the expression.
/// </summary>
internal sealed class StyleBindingProxy : FrameworkElement, IDisposable
{
    /// <summary>Identifies the property the binding of the setter gives its value.</summary>
    internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(object),
        typeof(StyleBindingProxy),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, null, false, UpdateSourceTrigger.PropertyChanged));

    /// <summary>Identifies the property a binding of a condition of a trigger gives its value, which is read and never written.</summary>
    internal static readonly DependencyProperty ObservedValueProperty = DependencyProperty.Register(
        "ObservedValue",
        typeof(object),
        typeof(StyleBindingProxy),
        new FrameworkPropertyMetadata(null, OnValueChanged));

    /// <summary>The content elements that have a binding which looks for its source in the tree, weakly.</summary>
    private static readonly List<WeakReference<FrameworkContentElement>> TreeOwners = [];

    /// <summary>The binding of the setter.</summary>
    private readonly BindingBase _binding;

    /// <summary>The property the binding gives its value.</summary>
    private readonly DependencyProperty _target;

    /// <summary>The errors that have been added to the content element.</summary>
    private readonly List<ValidationError> _mirrored = [];

    /// <summary>Tells the content element that the value changed.</summary>
    private Action? _changed;

    /// <summary>The validation errors of the proxy, which are mirrored on the content element.</summary>
    private ReadOnlyObservableCollection<ValidationError>? _errors;

    /// <summary>Initializes a new instance of the <see cref="StyleBindingProxy"/> class.</summary>
    /// <param name="owner">The content element the binding is evaluated for.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="observed">Whether the binding is the condition of a trigger, which is read and never written.</param>
    private StyleBindingProxy(FrameworkContentElement owner, BindingBase binding, bool observed)
    {
        Owner = owner;
        _binding = binding;
        _target = observed ? ObservedValueProperty : ValueProperty;
    }

    /// <summary>Gets the content element the binding is evaluated for.</summary>
    internal FrameworkContentElement Owner { get; }

    /// <summary>Gets the value the binding has for the content element.</summary>
    internal object? Value => GetValue(_target);

    /// <summary>Gets a value indicating whether the binding asks for the validation error event to be raised.</summary>
    private bool NotifiesValidationErrors => _binding is Binding { NotifyOnValidationError: true } or MultiBinding { NotifyOnValidationError: true };

    /// <summary>Stops following the binding and the data context of the content element.</summary>
    public void Dispose()
    {
        _changed = null;
        Owner.DataContextChanged -= OnOwnerDataContextChanged;
        BindingOperations.ClearBinding(this, _target);
        MirrorErrors();
        DetachErrors();
    }

    /// <summary>Creates a proxy that follows a binding for a content element.</summary>
    /// <param name="owner">The content element the binding is evaluated for.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="changed">Tells the content element that the value changed.</param>
    /// <param name="observed">Whether the binding is the condition of a trigger, which is read and never written.</param>
    /// <returns>The proxy, with the first value of the binding.</returns>
    internal static StyleBindingProxy Create(FrameworkContentElement owner, BindingBase binding, Action changed, bool observed = false)
    {
        var proxy = new StyleBindingProxy(owner, binding, observed) { DataContext = owner.DataContext };
        owner.DataContextChanged += proxy.OnOwnerDataContextChanged;
        RegisterTreeOwner(owner, binding);
        _ = proxy.SetBinding(proxy._target, binding);

        // The first transfer is read by the content element that is creating the proxy.
        proxy._changed = changed;
        return proxy;
    }

    /// <summary>Finds the sources of the bindings that look for them in the tree again, for the content elements at or below an element that got a new logical parent.</summary>
    /// <param name="moved">The element that got a new logical parent.</param>
    internal static void NotifyParentChanged(FrameworkContentElement moved)
    {
        FrameworkContentElement[] owners;
        lock (TreeOwners)
        {
            if (TreeOwners.Count == 0)
            {
                return;
            }

            owners = PruneTreeOwners();
        }

        foreach (var owner in owners)
        {
            if (!owner.HasTreeStyleBindings)
            {
                ForgetTreeOwner(owner);
            }
            else if (IsAtOrBelow(owner, moved))
            {
                owner.ResolveContentStyleBindingsAgain();
            }
        }
    }

    /// <summary>Tells whether a binding looks for its source by name or in the tree above its target.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>Whether the source of the binding depends on where the content element is.</returns>
    internal static bool UsesTreeSource(BindingBase binding)
    {
        if (binding is Binding single)
        {
            return !string.IsNullOrEmpty(single.ElementName) || single.RelativeSource is not null;
        }

        var children = binding is MultiBinding multi ? multi.Bindings : (binding as PriorityBinding)?.Bindings;
        return children is not null && UsesTreeSource(children);
    }

    /// <summary>Tells whether any of some bindings looks for its source by name or in the tree above its target.</summary>
    /// <param name="bindings">The bindings.</param>
    /// <returns>Whether the source of one of the bindings depends on where the content element is.</returns>
    internal static bool UsesTreeSource(IEnumerable<BindingBase> bindings)
    {
        foreach (var binding in bindings)
        {
            if (UsesTreeSource(binding))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tells how the binding transfers values from the content element to its source.</summary>
    /// <param name="mode">The direction of the binding, or of the child that supplies the value of a PriorityBinding.</param>
    /// <param name="trigger">When the binding writes its source.</param>
    /// <returns>Whether the binding can write its source.</returns>
    internal bool TryGetWriteTransfer(out BindingMode mode, out UpdateSourceTrigger trigger)
    {
        return BindingOperations.GetBindingExpressionBase(this, _target) is PriorityBindingExpression priority
            ? priority.TryGetWriteTransfer(out mode, out trigger)
            : _binding.TryGetSetterTransfer(out mode, out trigger);
    }

    /// <summary>Writes a value of the content element to the source of the binding, through the expression the proxy holds.</summary>
    /// <param name="value">The value of the content element.</param>
    internal void Write(object? value)
    {
        SetValue(_target, value);

        // A content element does not keep the focus, so a source that waits for the focus to be lost is written as the value is given.
        if (!_binding.TryGetSetterTransfer(out _, out var trigger) || trigger != UpdateSourceTrigger.LostFocus)
        {
            return;
        }

        BindingOperations.GetBindingExpressionBase(this, _target)?.UpdateSource();
    }

    /// <summary>Finds the source of the binding again, after the content element moved in the tree.</summary>
    internal void ResolveAgain()
    {
        BindingOperations.ClearBinding(this, _target);
        _ = SetBinding(_target, _binding);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!ReferenceEquals(e.Property, Validation.ErrorsProperty) || ReferenceEquals(_errors, Validation.GetErrors(this)))
        {
            return;
        }

        _errors = Validation.GetErrors(this);
        ((INotifyCollectionChanged)_errors).CollectionChanged += OnErrorsChanged;
        MirrorErrors();
    }

    /// <summary>Tells the content element that the binding has a new value.</summary>
    /// <param name="d">The proxy.</param>
    /// <param name="e">The change.</param>
    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((StyleBindingProxy)d)._changed?.Invoke();

    /// <summary>Remembers a content element that has a binding which looks for its source in the tree.</summary>
    /// <param name="owner">The content element.</param>
    /// <param name="binding">The binding of its setter.</param>
    private static void RegisterTreeOwner(FrameworkContentElement owner, BindingBase binding)
    {
        if (!UsesTreeSource(binding))
        {
            return;
        }

        lock (TreeOwners)
        {
            foreach (var known in TreeOwners)
            {
                if (known.TryGetTarget(out var existing) && ReferenceEquals(existing, owner))
                {
                    return;
                }
            }

            TreeOwners.Add(new(owner));
        }
    }

    /// <summary>Forgets a content element that no longer has a binding which looks for its source in the tree.</summary>
    /// <param name="owner">The content element.</param>
    private static void ForgetTreeOwner(FrameworkContentElement owner)
    {
        lock (TreeOwners)
        {
            _ = TreeOwners.RemoveAll(known => !known.TryGetTarget(out var existing) || ReferenceEquals(existing, owner));
        }
    }

    /// <summary>Forgets the content elements that are gone, and lists the ones of the current thread. The caller holds the lock.</summary>
    /// <returns>The content elements of the current thread that have had a binding which looks for its source in the tree.</returns>
    private static FrameworkContentElement[] PruneTreeOwners()
    {
        var alive = new List<FrameworkContentElement>(TreeOwners.Count);
        for (var index = TreeOwners.Count - 1; index >= 0; index--)
        {
            if (!TreeOwners[index].TryGetTarget(out var owner))
            {
                TreeOwners.RemoveAt(index);
            }
            else if (owner.CheckAccess())
            {
                alive.Add(owner);
            }
        }

        return [.. alive];
    }

    /// <summary>Tells whether an element is another one or below it in the logical tree.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ancestor">The possible ancestor.</param>
    /// <returns>Whether the element is the ancestor or has it above it.</returns>
    private static bool IsAtOrBelow(DependencyObject element, DependencyObject ancestor)
    {
        for (DependencyObject? current = element; current is not null; current = BindingValueObserver.ContentRelativeParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Mirrors the errors of the proxy on the content element: the proxy only holds the expression that validates, the content element is what is invalid.</summary>
    private void MirrorErrors()
    {
        for (var index = _mirrored.Count - 1; index >= 0; index--)
        {
            if (_errors?.Contains(_mirrored[index]) != true)
            {
                Validation.RemoveValidationError(_mirrored[index], Owner, NotifiesValidationErrors);
                _mirrored.RemoveAt(index);
            }
        }

        if (_errors is null)
        {
            return;
        }

        foreach (var error in _errors)
        {
            if (_mirrored.Contains(error))
            {
                continue;
            }

            _mirrored.Add(error);
            Validation.AddValidationError(error, Owner, NotifiesValidationErrors);
        }
    }

    /// <summary>Stops following the errors of the proxy.</summary>
    private void DetachErrors()
    {
        if (_errors is null)
        {
            return;
        }

        ((INotifyCollectionChanged)_errors).CollectionChanged -= OnErrorsChanged;
        _errors = null;
    }

    /// <summary>Mirrors the errors again when they changed.</summary>
    /// <param name="sender">The errors.</param>
    /// <param name="e">The change.</param>
    private void OnErrorsChanged(object? sender, NotifyCollectionChangedEventArgs e) => MirrorErrors();

    /// <summary>Mirrors the data context of the content element.</summary>
    /// <param name="sender">The content element.</param>
    /// <param name="e">The change.</param>
    private void OnOwnerDataContextChanged(object? sender, DependencyPropertyChangedEventArgs e) => DataContext = e.NewValue;
}
