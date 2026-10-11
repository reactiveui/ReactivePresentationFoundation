// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Reflection;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides assembly-aware visibility checks for XAML type descriptors.</summary>
public partial class XamlType
{
    /// <summary>Classifies whether a CLR type is public, internal, or unavailable.</summary>
    private enum TypeVisibility
    {
        /// <summary>The type is private, protected, or otherwise inaccessible.</summary>
        NotVisible,

        /// <summary>The type is internal or protected internal.</summary>
        Internal,

        /// <summary>The type is publicly visible.</summary>
        Public
    }

    /// <summary>Determines whether a CLR type and its type arguments are visible to an assembly.</summary>
    /// <param name="type">The CLR type to inspect.</param>
    /// <param name="localAssembly">The assembly reading the XAML.</param>
    /// <param name="schemaContext">The schema context that supplies friend-assembly rules.</param>
    /// <returns>True when every CLR type component is visible.</returns>
    internal static bool IsClrTypeVisibleTo(Type type, Assembly localAssembly, XamlSchemaContext schemaContext)
    {
        TypeVisibility visibility = GetVisibility(type);
        if (visibility == TypeVisibility.NotVisible ||
            (visibility == TypeVisibility.Internal && !schemaContext.AreInternalsVisibleTo(type.Assembly, localAssembly)))
        {
            return false;
        }

        if (type.IsGenericType)
        {
            foreach (Type argument in type.GetGenericArguments())
            {
                if (!IsClrTypeVisibleTo(argument, localAssembly, schemaContext))
                {
                    return false;
                }
            }
        }
        else if (type.HasElementType)
        {
            return IsClrTypeVisibleTo(type.GetElementType()!, localAssembly, schemaContext);
        }

        return true;
    }

    /// <summary>Determines whether a CLR type has assembly-level visibility.</summary>
    /// <param name="type">The CLR type to inspect.</param>
    /// <returns>True when the type is internal or protected internal.</returns>
    internal static bool IsClrTypeInternal(Type type) => GetVisibility(type) == TypeVisibility.Internal;

    /// <summary>Determines whether this type descriptor is visible to an assembly.</summary>
    /// <param name="localAssembly">The assembly reading the XAML.</param>
    /// <returns>True when the descriptor and all of its CLR type components are visible.</returns>
    internal bool IsVisibleTo(Assembly localAssembly)
    {
        if (IsPublic)
        {
            return true;
        }

        Type underlyingType = UnderlyingType;
        return localAssembly is not null && underlyingType is not null && IsClrTypeVisibleTo(underlyingType, localAssembly, _schemaContext);
    }

    /// <summary>Classifies visibility using every enclosing nested type.</summary>
    /// <param name="type">The CLR type to classify.</param>
    /// <returns>The effective visibility of the type.</returns>
    private static TypeVisibility GetVisibility(Type type)
    {
        bool nestedTypeIsInternal = false;
        while (type.IsNested)
        {
            if (type.IsNestedAssembly || type.IsNestedFamORAssem)
            {
                nestedTypeIsInternal = true;
            }
            else if (!type.IsNestedPublic)
            {
                return TypeVisibility.NotVisible;
            }

            type = type.DeclaringType!;
        }

        bool outerTypeIsInternal = type.IsNotPublic;
        return (outerTypeIsInternal || nestedTypeIsInternal) ? TypeVisibility.Internal : TypeVisibility.Public;
    }
}
