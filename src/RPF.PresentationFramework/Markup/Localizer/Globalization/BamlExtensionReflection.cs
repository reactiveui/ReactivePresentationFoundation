// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using RPF;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Reads the constructors, properties and static members of the types that a changed markup extension names, through the registered
/// metadata while reflection discovery is off. A type that is not registered has no members for this purpose.
/// </summary>
internal static class BamlExtensionReflection
{
    /// <summary>The flags of the public instance members of a markup extension.</summary>
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;

    /// <summary>The flags of the public static members that a type inherits.</summary>
    private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    /// <summary>The number of parameters of the method that sets an attached property: the element and the value.</summary>
    private const int SetterParameterCount = 2;

    /// <summary>The number of parameters of the method that gets an attached property: the element.</summary>
    private const int GetterParameterCount = 1;

    /// <summary>Gets the public constructors of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The constructors, which are none for a type that is not registered while reflection discovery is off.</returns>
    internal static ConstructorInfo[] GetConstructors(Type type)
    {
        try
        {
            return XamlSchemaMemberRegistry.GetConstructors(type, PublicInstance);
        }
        catch (RuntimeTypeRegistrationException)
        {
            return [];
        }
    }

    /// <summary>Gets the public instance properties of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The properties, which are none for a type that is not registered while reflection discovery is off.</returns>
    internal static PropertyInfo[] GetProperties(Type type)
    {
        try
        {
            return XamlSchemaMemberRegistry.GetProperties(type, PublicInstance);
        }
        catch (RuntimeTypeRegistrationException)
        {
            return [];
        }
    }

    /// <summary>Finds a public instance property that is not an indexer.</summary>
    /// <param name="type">The type that owns the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The property, or null when there is none or the type is not registered.</returns>
    internal static PropertyInfo FindProperty(Type type, string name)
    {
        try
        {
            var property = RuntimeTypeRegistry.GetPublicProperty(type, name);
            return property is not null && property.GetIndexParameters().Length == 0 ? property : null;
        }
        catch (AmbiguousMatchException)
        {
            return FindFirstProperty(type, name);
        }
        catch (RuntimeTypeRegistrationException)
        {
            return null;
        }
    }

    /// <summary>Finds the static method that sets or gets an attached property.</summary>
    /// <param name="type">The type that owns the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The setter with two parameters, or else the getter with one, or null.</returns>
    internal static MethodInfo FindAttachedAccessor(Type type, string name)
    {
        var setter = FindStaticMethod(type, $"Set{name}", SetterParameterCount);
        return setter ?? FindStaticMethod(type, $"Get{name}", GetterParameterCount);
    }

    /// <summary>Finds the member that a static extension names: a public static property or field.</summary>
    /// <param name="type">The type that owns the member.</param>
    /// <param name="name">The name of the member.</param>
    /// <param name="fieldOnly">Whether only a field is accepted.</param>
    /// <param name="verifiable">Receives false when the type is not registered, so that the member cannot be checked.</param>
    /// <returns>The member, or null when the type has none of that name.</returns>
    internal static MemberInfo FindStaticMember(Type type, string name, bool fieldOnly, out bool verifiable)
    {
        verifiable = true;
        try
        {
            MemberInfo member = fieldOnly ? null : RuntimeTypeRegistry.GetPublicStaticProperty(type, name);
            return member ?? RuntimeTypeRegistry.GetPublicStaticField(type, name);
        }
        catch (RuntimeTypeRegistrationException)
        {
            verifiable = false;
            return null;
        }
    }

    /// <summary>Gets the type and the writability of the property that has a name.</summary>
    /// <param name="owner">The type that owns the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="propertyType">Receives the type of the property, or object when the property is not found.</param>
    /// <param name="canWrite">Receives whether the property can be set.</param>
    internal static void GetPropertyType(Type owner, string name, out Type propertyType, out bool canWrite)
    {
        var dependencyProperty = DependencyProperty.FromName(name, owner);
        if (dependencyProperty is not null)
        {
            propertyType = dependencyProperty.PropertyType;
            canWrite = !dependencyProperty.ReadOnly;
            return;
        }

        var property = FindProperty(owner, name);
        propertyType = property?.PropertyType ?? typeof(object);
        canWrite = property?.CanWrite ?? false;
    }

    /// <summary>Finds the first public instance property of a name, which WPF uses when a hiding property makes the name ambiguous.</summary>
    /// <param name="type">The type that owns the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The property, or null.</returns>
    private static PropertyInfo FindFirstProperty(Type type, string name)
    {
        foreach (var property in GetProperties(type))
        {
            if (string.Equals(property.Name, name, StringComparison.Ordinal) && property.GetIndexParameters().Length == 0)
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Finds a public static method with a number of parameters, searching the base types.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="parameterCount">The number of parameters.</param>
    /// <returns>The method, or null.</returns>
    private static MethodInfo FindStaticMethod(Type type, string name, int parameterCount)
    {
        try
        {
            foreach (var member in XamlSchemaMemberRegistry.GetNamedMethods(type, name, PublicStatic))
            {
                if (member is MethodInfo method && method.GetParameters().Length == parameterCount)
                {
                    return method;
                }
            }
        }
        catch (RuntimeTypeRegistrationException)
        {
            return null;
        }

        return null;
    }
}

#nullable restore annotations
