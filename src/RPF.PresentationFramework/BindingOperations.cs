// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Attaches, retrieves and retires real dependency-property binding expressions.</summary>
public static partial class BindingOperations
{
    /// <summary>Attaches a supported binding to a dependency-property target.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public static BindingExpressionBase SetBinding(DependencyObject target, DependencyProperty dp, BindingBase binding)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        ArgumentNullException.ThrowIfNull(binding);
        binding.SealDefinition();
        var owner = GetTarget(target);
        return owner is FrameworkElement element ? element.SetBinding(dp, binding) : SetNonvisualBinding(owner, dp, binding);
    }

    /// <summary>Attaches a binding using the named-property RPF extension.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="property">The target CLR property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active single-source expression.</returns>
    public static BindingExpression SetBinding(FrameworkElement target, string property, Binding binding)
    {
        ArgumentNullException.ThrowIfNull(target);
        return target.SetBinding(property, binding);
    }

    /// <summary>Gets the single-source expression installed on a dependency property.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed expression, if present.</returns>
    public static BindingExpression? GetBindingExpression(DependencyObject target, DependencyProperty dp) =>
        GetBindingExpressionBase(target, dp) switch
        {
            PriorityBindingExpression priority => priority.ActiveBindingExpression as BindingExpression,
            BindingExpression single => single,
            _ => null,
        };

    /// <summary>Clears the local values of all dependency properties bound when this call begins.</summary>
    /// <param name="target">The target object.</param>
#nullable disable annotations
    public static void ClearAllBindings(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var properties = target is FrameworkElement element ? element.GetLocalBindingProperties() : new List<DependencyProperty>();
        var values = target.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            var entry = values.Current;
            if (target.GetLocalExpression(entry.Property) is BindingExpressionBase { IsDetached: false } && !properties.Contains(entry.Property))
            {
                properties.Add(entry.Property);
            }
        }

        foreach (var property in properties)
        {
            target.ClearValue(property);
        }
    }
#nullable restore annotations

    /// <summary>Detaches an expression from a dependency-property target.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    public static void ClearBinding(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        if (GetTarget(target) is FrameworkElement element)
        {
            var expression = element.GetBindingExpressionBase(dp);
            if (expression is { IsTemplate: true })
            {
                if (!expression.IsTemplateBinding && !target.HasLocalValue(dp))
                {
                    target.ClearValue(dp);
                }

                return;
            }

            // This path also cancels an unpublished reservation and preserves reentrant retirement winners.
            element.ClearBinding(dp);
        }
        else if (target.GetLocalExpression(dp) is BindingExpressionBase)
        {
            target.ClearLocalExpression(dp);
        }
    }

    /// <summary>Gets the installed expression through its common contract.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed expression, if present.</returns>
    public static BindingExpressionBase? GetBindingExpressionBase(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        if (target is FrameworkContentElement)
        {
            return target.PeekLocalExpression(dp) as BindingExpressionBase;
        }

        var expression = GetTarget(target) is FrameworkElement element ? element.GetBindingExpressionBase(dp) : target.GetLocalExpression(dp) as BindingExpressionBase;
        return expression is { IsTemplateBinding: false } &&
            (!expression.IsTemplate || !target.HasLocalValue(dp))
            ? expression
            : null;
    }

    /// <summary>Gets the definition retained by an installed expression.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed definition, if present.</returns>
    public static BindingBase? GetBindingBase(DependencyObject target, DependencyProperty dp) => GetBindingExpressionBase(target, dp)?.ParentBindingBase;

    /// <summary>Gets the single-source definition retained by an installed expression.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed single-source definition, if present.</returns>
    public static Binding? GetBinding(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        return GetBindingBase(target, dp) as Binding;
    }

    /// <summary>Gets the multi-source definition retained by an installed expression.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed multi-source definition, if present.</returns>
    public static MultiBinding? GetMultiBinding(DependencyObject target, DependencyProperty dp) => GetBindingBase(target, dp) as MultiBinding;

    /// <summary>Gets the multi-source expression installed on a dependency property.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed multi-source expression, if present.</returns>
    public static MultiBindingExpression? GetMultiBindingExpression(DependencyObject target, DependencyProperty dp) => GetBindingExpressionBase(target, dp) as MultiBindingExpression;

    /// <summary>Gets the priority definition retained by an installed expression.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed priority definition, if present.</returns>
#nullable disable annotations
    public static PriorityBinding GetPriorityBinding(DependencyObject target, DependencyProperty dp) => GetBindingBase(target, dp) as PriorityBinding;
#nullable restore annotations

    /// <summary>Gets the priority expression installed on a dependency property.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>The installed priority expression, if present.</returns>
#nullable disable annotations
    public static PriorityBindingExpression GetPriorityBindingExpression(DependencyObject target, DependencyProperty dp) => GetBindingExpressionBase(target, dp) as PriorityBindingExpression;
#nullable restore annotations

    /// <summary>Determines whether a dependency property has an installed binding.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="dp">The target property.</param>
    /// <returns>Whether an installed binding definition is present.</returns>
    public static bool IsDataBound(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        return GetBindingBase(target, dp) is not null;
    }

    /// <summary>Registers a callback that synchronizes access to a collection on the calling thread.</summary>
    /// <param name="collection">The collection requiring synchronized access.</param>
    /// <param name="context">The arbitrary context passed back to the callback.</param>
    /// <param name="synchronizationCallback">The callback controlling access to the collection.</param>
#nullable disable annotations
    public static void EnableCollectionSynchronization(IEnumerable collection, object context, CollectionSynchronizationCallback synchronizationCallback)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(synchronizationCallback);
        CollectionSynchronizationRegistry.Current.Register(collection, context, synchronizationCallback);
    }

    /// <summary>Registers a monitor used to synchronize collection access on the calling thread.</summary>
    /// <param name="collection">The collection requiring synchronized access.</param>
    /// <param name="lockObject">The monitor object acquired while accessing the collection.</param>
    public static void EnableCollectionSynchronization(IEnumerable collection, object lockObject)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(lockObject);
        CollectionSynchronizationRegistry.Current.Register(collection, lockObject, null);
    }

    /// <summary>Removes the calling thread's synchronization policy for a collection.</summary>
    /// <param name="collection">The collection whose registration is removed.</param>
    public static void DisableCollectionSynchronization(IEnumerable collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        CollectionSynchronizationRegistry.Current.Register(collection, null, null);
    }

    /// <summary>Accesses a collection using the synchronization registered on the calling thread.</summary>
    /// <param name="collection">The collection to access.</param>
    /// <param name="accessMethod">The action that accesses the collection.</param>
    /// <param name="writeAccess">Whether the action modifies the collection.</param>
    public static void AccessCollection(IEnumerable collection, Action accessMethod, bool writeAccess) =>
        CollectionSynchronizationRegistry.Current.AccessCollection(collection, accessMethod, writeAccess);
#nullable restore annotations

    /// <summary>Resolves the source-context owner supported by this binding engine.</summary>
    /// <param name="target">The target object.</param>
    /// <returns>The target element.</returns>
    private static DependencyObject GetTarget(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.VerifyAccess();
        return target;
    }

    /// <summary>Validates the nonvisual binding shape independently of source and mode admission.</summary>
    /// <param name="owner">The target object.</param>
    /// <param name="binding">The requested definition.</param>
    /// <returns>The admitted single-source binding.</returns>
    private static Binding GetNonvisualBinding(DependencyObject owner, BindingBase binding)
    {
        if (binding is Binding single && string.IsNullOrEmpty(single.ElementName) &&
            (single.RelativeSource is null || (owner is Freezable && single.RelativeSource.Mode == RelativeSourceMode.Self)))
        {
            return single;
        }

        throw new NotSupportedException("Nonvisual binding targets currently support single-source bindings without ElementName; RelativeSource.Self is supported on Freezable targets.");
    }

    /// <summary>Attaches one admitted nonvisual binding.</summary>
    /// <param name="owner">The verified target.</param>
    /// <param name="dp">The target property.</param>
    /// <param name="binding">The requested binding.</param>
    /// <returns>The active expression.</returns>
    private static BindingExpressionBase SetNonvisualBinding(DependencyObject owner, DependencyProperty dp, BindingBase binding)
    {
        if (binding.CreateNonvisualExpression(owner, dp) is { } compiled)
        {
            owner.AttachLocalExpression(dp, compiled);
            return compiled;
        }

        var single = GetNonvisualBinding(owner, binding);
        var mode = GetNonvisualMode(owner, dp, single);
        ValidateNonvisualSource(owner, single, mode);
        var path = single.Path?.Path ?? string.Empty;
        if (mode is BindingMode.TwoWay or BindingMode.OneWayToSource && path.Length == 0)
        {
            throw new InvalidOperationException("A TwoWay binding requires a nonempty source path.");
        }

        var expression = single.HasExplicitSource
            ? new BindingExpression(owner, dp, single, single.Source, path, mode)
            : new BindingExpression(owner, dp, single, path, mode);
        owner.AttachLocalExpression(dp, expression);
        return expression;
    }

    /// <summary>Resolves the effective mode from the actual content target metadata.</summary>
    /// <param name="owner">The verified target.</param>
    /// <param name="dp">The target property.</param>
    /// <param name="single">The admitted definition.</param>
    /// <returns>The effective source-transfer direction.</returns>
    private static BindingMode GetNonvisualMode(DependencyObject owner, DependencyProperty dp, Binding single)
    {
        var defaultMode = owner is FrameworkContentElement or Freezable && dp.GetMetadata(owner.GetType()) is FrameworkPropertyMetadata { BindsTwoWayByDefault: true }
            ? BindingMode.TwoWay
            : BindingMode.OneWay;
        return single.Mode == BindingMode.Default ? defaultMode : single.Mode;
    }

    /// <summary>Validates the nonvisual source route and effective mode.</summary>
    /// <param name="owner">The target owner.</param>
    /// <param name="binding">The admitted binding.</param>
    /// <param name="mode">The resolved mode.</param>
    private static void ValidateNonvisualSource(DependencyObject owner, Binding binding, BindingMode mode)
    {
        var supportedMode = IsSupportedNonvisualMode(owner, mode);
        if (supportedMode && (binding.HasExplicitSource || owner is Freezable or CollectionViewSource or FrameworkContentElement))
        {
            return;
        }

        throw new NotSupportedException(
            "Nonvisual binding targets require an explicit Source or supported inheritance context and admit OneTime, OneWay, or OneWayToSource mode, " +
            "with TwoWay also supported on framework content and Freezables.");
    }

    /// <summary>Checks whether a nonvisual target admits the requested direction.</summary>
    /// <param name="owner">The target owner.</param>
    /// <param name="mode">The resolved binding mode.</param>
    /// <returns>Whether the mode is supported.</returns>
    private static bool IsSupportedNonvisualMode(DependencyObject owner, BindingMode mode) =>
        mode is BindingMode.OneTime or BindingMode.OneWay or BindingMode.OneWayToSource ||
        (owner is FrameworkContentElement or Freezable && mode == BindingMode.TwoWay);
}
