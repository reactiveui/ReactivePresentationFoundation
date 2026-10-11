// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Reflection;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides assembly-aware visibility checks for reflected XAML members.</summary>
public partial class XamlMember
{
    /// <summary>Gets whether the reflected getter is public without applying declaring type visibility.</summary>
    private bool IsReadPublicIgnoringType => IsUnknown || _readPublic.Get(LookupIsReadPublic);

    /// <summary>Gets whether the reflected setter is public without applying declaring type visibility.</summary>
    private bool IsWritePublicIgnoringType => IsUnknown || _writePublic.Get(LookupIsWritePublic);

    /// <summary>Determines whether the member getter is visible to an assembly and optional derived type.</summary>
    /// <param name="accessingAssembly">The assembly reading the XAML.</param>
    /// <param name="accessingType">The derived type receiving protected access.</param>
    /// <returns>True when the getter is visible.</returns>
    internal bool IsReadVisibleTo(Assembly accessingAssembly, Type accessingType)
    {
        if (IsReadPublicIgnoringType)
        {
            return true;
        }

        MethodInfo getter = Getter;
        return getter is not null && GenericArgumentsAreVisibleTo(getter, accessingAssembly) &&
            (IsInternalVisibleTo(getter, accessingAssembly) || IsProtectedVisibleTo(getter, accessingType));
    }

    /// <summary>Determines whether the member setter is visible to an assembly and optional derived type.</summary>
    /// <param name="accessingAssembly">The assembly reading the XAML.</param>
    /// <param name="accessingType">The derived type receiving protected access.</param>
    /// <returns>True when the setter is visible.</returns>
    internal bool IsWriteVisibleTo(Assembly accessingAssembly, Type accessingType)
    {
        if (IsWritePublicIgnoringType)
        {
            return true;
        }

        MethodInfo setter = Setter;
        return setter is not null && GenericArgumentsAreVisibleTo(setter, accessingAssembly) &&
            (IsInternalVisibleTo(setter, accessingAssembly) || IsProtectedVisibleTo(setter, accessingType));
    }

    /// <summary>Checks whether a method's generic arguments are visible to an assembly.</summary>
    /// <param name="method">The reflected accessor.</param>
    /// <param name="accessingAssembly">The assembly reading the XAML.</param>
    /// <returns>True when all generic method arguments are visible.</returns>
    private bool GenericArgumentsAreVisibleTo(MethodInfo method, Assembly accessingAssembly)
    {
        if (!method.IsGenericMethod)
        {
            return true;
        }

        foreach (Type argument in method.GetGenericArguments())
        {
            if (!XamlType.IsClrTypeVisibleTo(argument, accessingAssembly, Context))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether an internal accessor is visible to an assembly.</summary>
    /// <param name="method">The reflected accessor.</param>
    /// <param name="accessingAssembly">The assembly reading the XAML.</param>
    /// <returns>True when the accessor is public to the assembly or its declaring type is already visible internally.</returns>
    private bool IsInternalVisibleTo(MethodInfo method, Assembly accessingAssembly)
    {
        if (accessingAssembly is null)
        {
            return false;
        }

        if (!method.IsAssembly && !method.IsFamilyOrAssembly)
        {
            return false;
        }

        Type declaringType = method.DeclaringType!;
        return XamlType.IsClrTypeInternal(declaringType) || Context.AreInternalsVisibleTo(declaringType.Assembly, accessingAssembly);
    }

    /// <summary>Checks whether a protected accessor is visible from a derived type.</summary>
    /// <param name="method">The reflected accessor.</param>
    /// <param name="accessingType">The derived type receiving protected access.</param>
    /// <returns>True when the accessor is protected and available to that type.</returns>
    private bool IsProtectedVisibleTo(MethodInfo method, Type accessingType)
    {
        if (accessingType is null)
        {
            return false;
        }

        Type declaringType = method.DeclaringType!;
        if (!accessingType.Equals(declaringType) && !accessingType.IsSubclassOf(declaringType))
        {
            return false;
        }

        if (method.IsFamily || method.IsFamilyOrAssembly)
        {
            return true;
        }

        if (!method.IsFamilyAndAssembly)
        {
            return false;
        }

        return XamlType.IsClrTypeInternal(declaringType) || Context.AreInternalsVisibleTo(declaringType.Assembly, accessingType.Assembly);
    }
}
