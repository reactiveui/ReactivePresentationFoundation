// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides friend-assembly checks for XAML type visibility.</summary>
public partial class XamlSchemaContext
{
    /// <summary>The context-local friend identities, keyed weakly by their declaring assemblies.</summary>
    private readonly ConditionalWeakTable<Assembly, List<AssemblyName>> _internalsVisibleTo = new();

    /// <summary>Determines whether one assembly can access another assembly's internal types.</summary>
    /// <param name="fromAssembly">The assembly declaring the internal type.</param>
    /// <param name="toAssembly">The assembly reading the XAML.</param>
    /// <returns>True when both assemblies match or the reader is a declared friend.</returns>
    internal bool AreInternalsVisibleTo(Assembly fromAssembly, Assembly toAssembly)
    {
        if (fromAssembly.Equals(toAssembly))
        {
            return true;
        }

        List<AssemblyName> friends = _internalsVisibleTo.GetValue(fromAssembly, ReadFriends);
        if (friends.Count == 0)
        {
            return false;
        }

        AssemblyName readerName = new(toAssembly.FullName!);
        foreach (AssemblyName friendName in friends)
        {
            if (friendName.Name == readerName.Name)
            {
                byte[] expectedToken = friendName.GetPublicKeyToken();
                if (expectedToken is null)
                {
                    return true;
                }

                byte[] actualToken = readerName.GetPublicKeyToken();
                return SameKeyToken(expectedToken, actualToken);
            }
        }

        return false;
    }

    /// <summary>Reads and validates all friend assembly declarations from an assembly.</summary>
    /// <param name="assembly">The assembly declaring its friends.</param>
    /// <returns>The parsed friend assembly identities in declaration order.</returns>
    private static List<AssemblyName> ReadFriends(Assembly assembly)
    {
        List<AssemblyName> result = new();
        foreach (CustomAttributeData attribute in assembly.GetCustomAttributesData())
        {
            if (attribute.AttributeType != typeof(InternalsVisibleToAttribute))
            {
                continue;
            }

            string friendIdentity = (attribute.ConstructorArguments.Count == 0
                ? null
                : attribute.ConstructorArguments[0].Value as string)
                ?? throw new XamlSchemaException($"Assembly '{assembly.FullName}' has an invalid InternalsVisibleTo declaration.");

            try
            {
                result.Add(new(friendIdentity));
            }
            catch (ArgumentException exception)
            {
                throw new XamlSchemaException($"InternalsVisibleTo identity '{friendIdentity}' on assembly '{assembly.FullName}' is invalid.", exception);
            }
            catch (FileLoadException exception)
            {
                throw new XamlSchemaException($"InternalsVisibleTo identity '{friendIdentity}' on assembly '{assembly.FullName}' is invalid.", exception);
            }
        }

        return result;
    }

    /// <summary>Compares two public key tokens without accepting a missing actual token.</summary>
    /// <param name="expected">The token required by the friend declaration.</param>
    /// <param name="actual">The reader assembly token.</param>
    /// <returns>True when both tokens have the same bytes.</returns>
    private static bool SameKeyToken(byte[] expected, byte[] actual)
    {
        if (actual is null || expected.Length != actual.Length)
        {
            return false;
        }

        for (int i = 0; i < expected.Length; i++)
        {
            if (expected[i] != actual[i])
            {
                return false;
            }
        }

        return true;
    }
}
