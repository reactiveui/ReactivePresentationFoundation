// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Finds and calls the ShouldSerialize methods that decide whether a property is written.</summary>
internal sealed partial class ElementMarkupObject
{
    /// <summary>The binding flags of the lookup of static methods.</summary>
    private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>The binding flags of the lookup of instance and static methods.</summary>
    private const BindingFlags InstanceFlags = BindingFlags.Instance | StaticFlags;

    /// <summary>The prefix of the names of the ShouldSerialize methods.</summary>
    private const string ShouldSerializePrefix = "ShouldSerialize";

    /// <summary>The parameter lists a ShouldSerialize method may have, in lookup order.</summary>
    private static readonly Type[][] ShouldSerializeSignatures =
    [
        [typeof(DependencyObject)],
        [typeof(XamlDesignerSerializationManager)],
        [typeof(XamlWriterMode)],
        [typeof(DependencyObject), typeof(XamlDesignerSerializationManager)],
    ];

    /// <summary>The ShouldSerialize method of each type and property name, with null for types that have none.</summary>
    private static readonly ConcurrentDictionary<(Type Type, string Name), MethodInfo> ShouldSerializeCache = new();

    /// <summary>Gets a value indicating whether a property has to be written, as decided by its ShouldSerialize method or its descriptor.</summary>
    /// <param name="pd">The property descriptor.</param>
    /// <param name="instance">The object that owns the property.</param>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>True when the property is written.</returns>
    private static bool ShouldSerialize(PropertyDescriptor pd, object instance, XamlDesignerSerializationManager manager)
    {
        MethodInfo shouldSerializeMethod;
        var invokeInstance = instance;
        var dpd = DependencyPropertyDescriptor.FromProperty(pd);
        if (dpd is { IsAttached: true })
        {
            // The ShouldSerialize method of an attached property is a static method of its owner.
            var ownerType = dpd.DependencyProperty.OwnerType;
            shouldSerializeMethod = FindShouldSerializeMethod(ownerType, dpd.DependencyProperty.Name, $"{dpd.DependencyProperty.Name}!", StaticFlags);
            invokeInstance = null;
        }
        else
        {
            shouldSerializeMethod = FindShouldSerializeMethod(instance.GetType(), pd.Name, pd.Name, InstanceFlags);
        }

        return shouldSerializeMethod is not null
            ? InvokeShouldSerialize(shouldSerializeMethod, invokeInstance, instance, manager)
            : pd.ShouldSerializeValue(instance);
    }

    /// <summary>Finds the ShouldSerialize method of a property, using a cache.</summary>
    /// <param name="type">The type that declares the method.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="cacheName">The name that identifies the property in the cache.</param>
    /// <param name="flags">The binding flags of the lookup.</param>
    /// <returns>The method, or null when there is none.</returns>
    private static MethodInfo FindShouldSerializeMethod(Type type, string propertyName, string cacheName, BindingFlags flags)
    {
        if (ShouldSerializeCache.TryGetValue((type, cacheName), out var cached))
        {
            return cached;
        }

        var methodName = ShouldSerializePrefix + propertyName;
        MethodInfo method = null;
        foreach (var signature in ShouldSerializeSignatures)
        {
            method = RPF.XamlShouldSerializeRegistry.GetMethod(type, methodName, flags, signature);
            if (method is not null)
            {
                break;
            }
        }

        method = method?.ReturnType == typeof(bool) ? method : null;
        ShouldSerializeCache[(type, cacheName)] = method;
        return method;
    }

    /// <summary>Calls a ShouldSerialize method with the arguments its signature asks for.</summary>
    /// <param name="method">The method.</param>
    /// <param name="invokeInstance">The object to call it on, or null for a static call.</param>
    /// <param name="instance">The object that owns the property.</param>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>The result of the method.</returns>
    private static bool InvokeShouldSerialize(MethodInfo method, object invokeInstance, object instance, XamlDesignerSerializationManager manager) =>
        method.Invoke(invokeInstance, CreateShouldSerializeArguments(method.GetParameters(), instance, manager)) is true;

    /// <summary>Creates the arguments that the signature of a ShouldSerialize method asks for.</summary>
    /// <param name="parameters">The parameters of the method.</param>
    /// <param name="instance">The object that owns the property.</param>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>The arguments.</returns>
    private static object[] CreateShouldSerializeArguments(ParameterInfo[] parameters, object instance, XamlDesignerSerializationManager manager)
    {
        if (parameters.Length != 1)
        {
            return [instance as DependencyObject, manager];
        }

        var parameterType = parameters[0].ParameterType;
        if (parameterType == typeof(DependencyObject))
        {
            return [instance as DependencyObject];
        }

        return parameterType == typeof(XamlWriterMode) ? [manager.XamlWriterMode] : [manager];
    }
}
