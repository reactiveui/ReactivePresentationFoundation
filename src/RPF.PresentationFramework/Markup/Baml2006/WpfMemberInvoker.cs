// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

#nullable disable annotations

using System.Reflection;
using System.Windows.Data;
using System.Xaml.Schema;

namespace System.Windows.Baml2006;

/// <summary>Invokes WPF dependency properties and routed events through their native APIs.</summary>
/// <param name="member">The member to invoke.</param>
internal sealed class WpfMemberInvoker(WpfXamlMember member) : XamlMemberInvoker(member)
{
    /// <summary>The WPF member invoked by this object.</summary>
    private readonly WpfXamlMember _member = member;

    /// <summary>Whether the ShouldSerialize method lookup has completed.</summary>
    private bool _hasShouldSerializeMethodBeenLookedUp;

    /// <summary>The cached ShouldSerialize method, if one exists.</summary>
    private MethodInfo _shouldSerializeMethod;

    /// <summary>Sets a dependency property or registers a routed-event handler.</summary>
    /// <param name="instance">The object that receives the value.</param>
    /// <param name="value">The value to set or handler to register.</param>
    public override void SetValue(object instance, object value)
    {
        if (instance is DependencyObject dependencyObject && _member.DependencyProperty is not null)
        {
            if (value is BindingExpressionBase expression && ReferenceEquals(expression.Target, dependencyObject)
                && ReferenceEquals(expression.TargetProperty, _member.DependencyProperty))
            {
                throw new ArgumentException("A binding expression cannot be assigned as a XAML property value.", nameof(value));
            }

            dependencyObject.SetValue(_member.DependencyProperty, value);
            return;
        }

        if (instance is DependencyObject eventTarget && _member.RoutedEvent is not null && value is Delegate handler && TryAddHandler(eventTarget, handler))
        {
            return;
        }

        base.SetValue(instance, value);
    }

    /// <summary>Gets a dependency property's stored value, with the content getter fallback.</summary>
    /// <param name="instance">The object that supplies the value.</param>
    /// <returns>The value of the member.</returns>
    public override object GetValue(object instance)
    {
        if (instance is DependencyObject dependencyObject && _member.DependencyProperty is not null)
        {
            var value = dependencyObject.GetValue(_member.DependencyProperty);
            if (value is not null || !_member.ApplyGetterFallback || _member.UnderlyingMember is null)
            {
                return value;
            }
        }

        return base.GetValue(instance);
    }

    /// <summary>Determines whether a member should be serialized using WPF rules.</summary>
    /// <param name="instance">The object whose member is checked.</param>
    /// <returns>The serialization decision.</returns>
    public override ShouldSerializeResult ShouldSerializeValue(object instance)
    {
        var shouldSerializeMethod = GetShouldSerializeMethod();
        if (shouldSerializeMethod is not null)
        {
            return InvokeShouldSerialize(shouldSerializeMethod, instance)
                ? ShouldSerializeResult.True
                : ShouldSerializeResult.False;
        }

        return instance is DependencyObject dependencyObject && _member.DependencyProperty is not null
            && !dependencyObject.ShouldSerializeProperty(_member.DependencyProperty)
            ? ShouldSerializeResult.False
            : base.ShouldSerializeValue(instance);
    }

    /// <summary>Registers the routed-event handler on a supported WPF event target.</summary>
    /// <param name="target">The dependency object receiving the handler.</param>
    /// <param name="handler">The event handler to register.</param>
    /// <returns><see langword="true"/> when registration succeeded.</returns>
    private bool TryAddHandler(DependencyObject target, Delegate handler)
    {
        return target switch
        {
            UIElement uiElement => AddHandler(uiElement, handler),
            ContentElement contentElement => AddHandler(contentElement, handler),
            _ => throw new ArgumentException($"The dependency object '{target.GetType()}' is not an input element."),
        };
    }

    /// <summary>Adds the routed-event handler to a UI element.</summary>
    /// <param name="target">The UI element receiving the handler.</param>
    /// <param name="handler">The event handler to register.</param>
    /// <returns><see langword="true"/> after registration.</returns>
    private bool AddHandler(UIElement target, Delegate handler)
    {
        target.AddHandler(_member.RoutedEvent, handler);
        return true;
    }

    /// <summary>Adds the routed-event handler to a content element.</summary>
    /// <param name="target">The content element receiving the handler.</param>
    /// <param name="handler">The event handler to register.</param>
    /// <returns><see langword="true"/> after registration.</returns>
    private bool AddHandler(ContentElement target, Delegate handler)
    {
        target.AddHandler(_member.RoutedEvent, handler);
        return true;
    }

    /// <summary>Finds the WPF ShouldSerialize method for this member once.</summary>
    /// <returns>The matching method, if present.</returns>
    private MethodInfo GetShouldSerializeMethod()
    {
        if (_hasShouldSerializeMethodBeenLookedUp)
        {
            return _shouldSerializeMethod;
        }

        _shouldSerializeMethod = FindShouldSerializeMethod();
        _hasShouldSerializeMethodBeenLookedUp = true;
        return _shouldSerializeMethod;
    }

    /// <summary>Looks up the applicable instance or static ShouldSerialize overload.</summary>
    /// <returns>The matching method, if present.</returns>
    private MethodInfo FindShouldSerializeMethod()
    {
        var declaringType = _member.UnderlyingMember!.DeclaringType!;

        var flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        if (!_member.IsAttachable)
        {
            flags |= BindingFlags.Instance;
        }

        return RPF.XamlShouldSerializeRegistry.GetMethod(declaringType, $"ShouldSerialize{_member.Name}", flags, [typeof(DependencyObject)]);
    }

    /// <summary>Invokes the ShouldSerialize method using the appropriate target.</summary>
    /// <param name="method">The ShouldSerialize method to invoke.</param>
    /// <param name="instance">The object being serialized.</param>
    /// <returns>The method's serialization decision.</returns>
    private bool InvokeShouldSerialize(MethodInfo method, object instance)
    {
        var target = _member.IsAttachable ? null : instance;
        var arguments = new object[] { instance as DependencyObject };
        return (bool)method.Invoke(target, arguments)!;
    }
}
