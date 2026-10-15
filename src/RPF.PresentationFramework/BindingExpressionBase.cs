// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Owns a binding expression's identity, update dispatch and attachment lifetime.</summary>
public abstract class BindingExpressionBase : Expression, IWeakEventListener, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="BindingExpressionBase"/> class.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="property">The target dependency property, or null for the CLR-property extension.</param>
    /// <param name="binding">The retained binding definition.</param>
    internal BindingExpressionBase(FrameworkElement target, DependencyProperty? property, BindingBase binding)
        : base(target)
    {
        TargetProperty = property;
        ParentBindingBase = binding;
    }

    /// <summary>Gets the definition that created this expression.</summary>
    public BindingBase ParentBindingBase { get; }

    /// <summary>Gets the object receiving this expression's values.</summary>
    public DependencyObject Target => ExpressionTarget;

    /// <summary>Gets the target dependency property, or null for the CLR-property extension.</summary>
    public DependencyProperty? TargetProperty { get; }

    /// <summary>Gets the target element supplying the source-resolution context.</summary>
    internal FrameworkElement TargetElement => (FrameworkElement)ExpressionTarget;

    /// <summary>Copies the current target value to a supported source-writing binding.</summary>
    public virtual void UpdateSource()
    {
        VerifyAttached();
    }

    /// <summary>Refreshes the source and transfers its value to the target.</summary>
    public virtual void UpdateTarget()
    {
        VerifyAttached();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Target.VerifyAccess();
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) =>
        managerType == typeof(BindingValueObserver) && sender is BindingValueObserver observer && !IsDetached && ReceiveSourceChange(observer);

    /// <summary>Routes a notification from this expression's retained source observer.</summary>
    /// <param name="observer">The observer forwarding an already resolved source change.</param>
    /// <returns>Whether this expression owns and handled the notification.</returns>
    internal abstract bool ReceiveSourceChange(BindingValueObserver observer);

    /// <summary>Retires managed subscriptions on the owning thread.</summary>
    /// <param name="disposing">Whether to retire the managed expression lifetime.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _ = DetachExpression();
    }

    /// <summary>Rejects explicit updates after retirement or from a foreign thread.</summary>
    private void VerifyAttached()
    {
        Target.VerifyAccess();
        if (!IsDetached)
        {
            return;
        }

        throw new InvalidOperationException("The binding expression has been detached from its target.");
    }
}
