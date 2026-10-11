// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Indexer matching semantics adapted from MIT-licensed .NET Foundation WPF source.
using System.Dynamic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using RPF;

namespace System.Windows.Data;

/// <summary>Resolves CLR indexers and the WPF dynamic indexer fallback.</summary>
internal static class BindingIndexerResolver
{
    /// <summary>Identifies WPF's legacy IList compatibility switch.</summary>
    private const string IListIndexerHidesCustomIndexer = "Switch.System.Windows.Data.Binding.IListIndexerHidesCustomIndexer";

    /// <summary>Retains the fallback accessor for arrays and lists with explicit indexers.</summary>
    private static readonly PropertyInfo ListIndexer = typeof(IList).GetProperty("Item")!;

    /// <summary>Resolves the first applicable public indexer, then tries IList and dynamic indexers.</summary>
    /// <param name="ownerType">The exact runtime owner type.</param>
    /// <param name="name">The preceding named indexed property, or null for the default member.</param>
    /// <param name="arguments">The parsed indexer arguments.</param>
    /// <returns>The selected accessor and converted arguments, or null if no candidate matches.</returns>
    internal static BindingIndexerAccessor? Resolve(Type ownerType, string? name, ReadOnlySpan<BindingIndexerArgument> arguments)
    {
        var isList = typeof(IList).IsAssignableFrom(ownerType);
        var converted = new object?[arguments.Length];
        if (!ownerType.IsArray)
        {
            foreach (var candidate in RuntimeTypeRegistry.GetBindingIndexerCandidates(ownerType, name))
            {
                var parameters = candidate.GetIndexParameters();
                if (Matches(parameters, arguments, converted))
                {
                    var usesList = isList && parameters is [{ ParameterType: var parameterType }] &&
                        parameterType == typeof(int) && ShouldUseListGetter(candidate.DeclaringType!);
                    return new(candidate, converted, candidate.PropertyType, usesList);
                }
            }
        }

        return isList && Matches(ListIndexer.GetIndexParameters(), arguments, converted)
            ? new(ListIndexer, converted, ownerType.GetElementType() ?? ListIndexer.PropertyType, usesList: true)
            : ResolveDynamic(ownerType, arguments, converted);
    }

    /// <summary>Tries WPF's dynamic fallback after all CLR indexers fail.</summary>
    /// <param name="ownerType">The runtime source type.</param>
    /// <param name="arguments">The parsed arguments.</param>
    /// <param name="converted">Storage for matched arguments.</param>
    /// <returns>The dynamic accessor when available.</returns>
    private static BindingIndexerAccessor? ResolveDynamic(Type ownerType, ReadOnlySpan<BindingIndexerArgument> arguments, object?[] converted)
    {
        if (!RuntimeFeature.IsDynamicCodeSupported || !typeof(IDynamicMetaObjectProvider).IsAssignableFrom(ownerType))
        {
            return null;
        }

        for (var i = 0; i < arguments.Length; i++)
        {
            if (!TryMatch(typeof(object), arguments[i], out converted[i]))
            {
                return null;
            }
        }

        return new(BindingDynamicIndexer.ForRank(arguments.Length), converted);
    }

    /// <summary>Matches arity and converts the arguments for one candidate.</summary>
    /// <param name="parameters">The CLR indexer parameters.</param>
    /// <param name="arguments">The parsed arguments.</param>
    /// <param name="converted">The destination for successfully converted arguments.</param>
    /// <returns>Whether every argument matches its parameter.</returns>
    private static bool Matches(ParameterInfo[] parameters, ReadOnlySpan<BindingIndexerArgument> arguments, object?[] converted)
    {
        if (parameters.Length == 0 || parameters.Length != arguments.Length)
        {
            return false;
        }

        for (var i = 0; i < arguments.Length; i++)
        {
            if (!TryMatch(parameters[i].ParameterType, arguments[i], out converted[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Matches a typed argument by assignability or converts an untyped argument.</summary>
    /// <param name="parameterType">The indexer's parameter type.</param>
    /// <param name="argument">The parsed argument.</param>
    /// <param name="converted">The argument passed to the CLR indexer when matched.</param>
    /// <returns>Whether the argument can be used by this candidate.</returns>
    private static bool TryMatch(Type parameterType, BindingIndexerArgument argument, out object? converted)
    {
        converted = argument.Value;
        if (argument.ExplicitType is { } argumentType)
        {
            return parameterType.IsAssignableFrom(argumentType);
        }

        if (argument.Value is not string text)
        {
            return false;
        }

        if (parameterType == typeof(int))
        {
            var matches = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index);
            converted = matches ? index : null;
            return matches;
        }

        try
        {
            var converter = RuntimeTypeRegistry.GetConverter(parameterType);
            converted = converter.CanConvertFrom(typeof(string))
                ? converter.ConvertFromString(null, CultureInfo.InvariantCulture, text)
                : null;
            if (converted is null && parameterType.IsAssignableFrom(typeof(string)))
            {
                converted = text;
            }

            return converted is not null;
        }
        catch (Exception exception) when (IsCandidateFailure(exception))
        {
            converted = null;
            return false;
        }
    }

    /// <summary>Preserves critical exceptions and actionable missing registrations.</summary>
    /// <param name="exception">The failure produced during argument conversion.</param>
    /// <returns>Whether matching can continue with the next candidate.</returns>
    private static bool IsCandidateFailure(Exception exception)
    {
        while (exception is TargetInvocationException { InnerException: { } inner })
        {
            exception = inner;
        }

        return exception is not (RuntimeTypeRegistrationException or StackOverflowException or OutOfMemoryException or ThreadAbortException or Security.SecurityException);
    }

    /// <summary>Checks whether an integer indexer is interchangeable with IList for reads.</summary>
    /// <param name="declaringType">The type that declares the selected indexer.</param>
    /// <returns>Whether the IList bounds check and getter may be used.</returns>
    private static bool ShouldUseListGetter(Type declaringType)
    {
        if (AppContext.TryGetSwitch(IListIndexerHidesCustomIndexer, out var enabled) && enabled)
        {
            return true;
        }

        var type = declaringType.IsGenericType ? declaringType.GetGenericTypeDefinition() : declaringType;
        return type == typeof(ArrayList) || type == typeof(IList) || type == typeof(List<>) ||
            type == typeof(Collection<>) || type == typeof(ReadOnlyCollection<>) ||
            type == typeof(StringCollection) || type == typeof(LinkTargetCollection);
    }
}
