// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Conversion semantics adapted from MIT-licensed .NET Foundation WPF source.
using System.Reflection;
using System.Security;

namespace System.Windows;

/// <summary>Resolves CLR property-path accessors, including WPF's indexed-property placeholder.</summary>
internal static class PropertyPathIndexedAccessor
{
    /// <summary>Finds a CLR property or the placeholder for an indexed property.</summary>
    /// <param name="owner">The property owner type.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The resolved property, placeholder, or null.</returns>
    internal static PropertyInfo? Resolve(Type owner, string name)
    {
        PropertyInfo? property;
        try
        {
            property = RPF.RuntimeTypeRegistry.GetPropertyPathProperty(owner, name);
        }
        catch (AmbiguousMatchException)
        {
            return MS.Internal.Data.IndexerPropertyInfo.Instance;
        }

        try
        {
            return property is not null && property.GetIndexParameters().Length != 0
                ? MS.Internal.Data.IndexerPropertyInfo.Instance
                : property;
        }
        catch (Exception exception) when (!IsCritical(exception))
        {
            return property;
        }
    }

    /// <summary>Identifies exceptions WPF treats as critical when inspecting application metadata.</summary>
    /// <param name="exception">The metadata inspection failure.</param>
    /// <returns>Whether the exception must propagate.</returns>
    private static bool IsCritical(Exception exception)
    {
        while (exception is TargetInvocationException { InnerException: { } inner })
        {
            exception = inner;
        }

        return exception is StackOverflowException or OutOfMemoryException or ThreadAbortException or SecurityException;
    }
}
