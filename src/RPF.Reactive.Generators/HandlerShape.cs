// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Reactive.Generators;

/// <summary>How a handler delegate forwards its values to an observer.</summary>
/// <param name="handlerType">The handler delegate type.</param>
/// <param name="valueType">The display name of the observed value type.</param>
/// <param name="forward">The handler lambda, written against an observer named <c>o</c>.</param>
internal sealed class HandlerShape(ITypeSymbol handlerType, string valueType, string forward)
{
    /// <summary>The observed value of a handler without parameters.</summary>
    private const string VoidValue = "global::ReactiveUI.Primitives.RxVoid";

    /// <summary>The number of parameters of a sender and arguments handler.</summary>
    private const int SenderAndArguments = 2;

    /// <summary>The prefix of the lambda parameter names of a general handler, which cannot clash with the observer <c>o</c>.</summary>
    private const string ParameterPrefix = "a";

    /// <summary>Gets the handler delegate type.</summary>
    internal string HandlerType { get; } = handlerType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(ObservableSourceWriter.TypeFormat);

    /// <summary>Gets the observed value type.</summary>
    internal string ValueType { get; } = valueType;

    /// <summary>Gets the handler lambda.</summary>
    internal string Forward { get; } = forward;

    /// <summary>Describes how a handler delegate forwards its values.</summary>
    /// <remarks>
    /// A handler that returns nothing and takes at most a sender and an argument by value forwards the argument. Any other handler forwards
    /// all of its parameters, as one value or a tuple named after them, reads <c>ref</c> and <c>in</c> arguments without changing them, and
    /// returns the default value of its return type, so that an observer never handles the event.
    /// </remarks>
    /// <param name="type">The delegate type.</param>
    /// <returns>The shape, or null when a parameter or the return value cannot be carried: a pointer, a ref struct, an <c>out</c> parameter or a by-reference return.</returns>
    internal static HandlerShape? TryCreate(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } invoke } || !CanCarry(invoke))
        {
            return null;
        }

        return invoke.ReturnsVoid && IsByValue(invoke) && invoke.Parameters.Length <= SenderAndArguments
            ? invoke.Parameters.Length switch
            {
                0 => new(type, VoidValue, $"() => o.OnNext({VoidValue}.Default)"),
                1 => new(type, invoke.Parameters[0].Type.ToDisplayString(ObservableSourceWriter.TypeFormat), "e => o.OnNext(e)"),
                _ => new(type, invoke.Parameters[1].Type.ToDisplayString(ObservableSourceWriter.TypeFormat), "(_, e) => o.OnNext(e)"),
            }
            : CreateGeneral(type, invoke);
    }

    /// <summary>Describes a handler that forwards all of its parameters and returns the default value.</summary>
    /// <param name="type">The delegate type.</param>
    /// <param name="invoke">The invoke method of the delegate.</param>
    /// <returns>The shape.</returns>
    private static HandlerShape CreateGeneral(ITypeSymbol type, IMethodSymbol invoke)
    {
        var parameters = invoke.Parameters;
        var lambda = new StringBuilder("(");
        var value = new StringBuilder();
        var names = TupleNames(parameters);
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var typeName = parameter.Type.ToDisplayString(ObservableSourceWriter.TypeFormat);
            _ = lambda.Append(index == 0 ? string.Empty : ", ").Append(Modifier(parameter.RefKind)).Append(typeName).Append(' ').Append(ParameterPrefix).Append(index);
            _ = value.Append(index == 0 ? string.Empty : ", ").Append(typeName);
            if (names is not null)
            {
                _ = value.Append(' ').Append(names[index]);
            }
        }

        var valueType = parameters.Length switch
        {
            0 => VoidValue,
            1 => value.ToString(),
            _ => $"({value})",
        };
        var argument = parameters.Length switch
        {
            0 => $"{VoidValue}.Default",
            1 => $"{ParameterPrefix}0",
            _ => $"({Arguments(parameters.Length)})",
        };
        _ = lambda.Append(") => ");
        _ = invoke.ReturnsVoid
            ? lambda.Append("o.OnNext(").Append(argument).Append(')')
            : lambda.Append("{ o.OnNext(").Append(argument).Append("); return default!; }");
        return new(type, valueType, lambda.ToString());
    }

    /// <summary>Lists the lambda parameter names as tuple arguments.</summary>
    /// <param name="count">The number of parameters.</param>
    /// <returns>The arguments, separated by commas.</returns>
    private static string Arguments(int count)
    {
        var text = new StringBuilder();
        for (var index = 0; index < count; index++)
        {
            _ = text.Append(index == 0 ? string.Empty : ", ").Append(ParameterPrefix).Append(index);
        }

        return text.ToString();
    }

    /// <summary>Names the tuple elements after the parameters, in Pascal case.</summary>
    /// <param name="parameters">The parameters.</param>
    /// <returns>The names, or null when two would be equal or one is a reserved tuple element name.</returns>
    private static string[]? TupleNames(IReadOnlyList<IParameterSymbol> parameters)
    {
        var names = new string[parameters.Count];
        var used = new HashSet<string>(System.StringComparer.Ordinal);
        for (var index = 0; index < names.Length; index++)
        {
            var name = parameters[index].Name;
            if (name.Length == 0)
            {
                return null;
            }

            var chars = name.ToCharArray();
            chars[0] = char.ToUpperInvariant(chars[0]);
            name = new(chars);
            if (!used.Add(name) || IsReservedTupleName(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
            {
                return null;
            }

            names[index] = name;
        }

        return names;
    }

    /// <summary>Gets whether a name is reserved for tuple elements or tuple members.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether the name cannot be a tuple element name.</returns>
    private static bool IsReservedTupleName(string name) =>
        name is "Rest" or "ToString" or "GetHashCode" or "Equals" or "CompareTo" or "GetType"
        || (name.Length > 4 && name.StartsWith("Item", System.StringComparison.Ordinal) && char.IsDigit(name[4]));

    /// <summary>Writes the lambda modifier of a parameter.</summary>
    /// <param name="kind">The parameter's reference kind.</param>
    /// <returns>The modifier and a space, or nothing.</returns>
    private static string Modifier(RefKind kind) => kind switch
    {
        RefKind.Ref => "ref ",
        RefKind.In => "in ",
        RefKind.RefReadOnlyParameter => "ref readonly ",
        _ => string.Empty,
    };

    /// <summary>Gets whether every parameter and the return value can be carried by an observer.</summary>
    /// <param name="invoke">The invoke method of the delegate.</param>
    /// <returns>Whether the handler can be written.</returns>
    private static bool CanCarry(IMethodSymbol invoke)
    {
        if (invoke.ReturnsByRef || invoke.ReturnsByRefReadonly || (!invoke.ReturnsVoid && !CanCarry(invoke.ReturnType)))
        {
            return false;
        }

        foreach (var parameter in invoke.Parameters)
        {
            if (parameter.RefKind == RefKind.Out || !CanCarry(parameter.Type))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether a value of a type can be a type argument.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether the type can be carried.</returns>
    private static bool CanCarry(ITypeSymbol type) => !type.IsRefLikeType && type.TypeKind is not (TypeKind.Pointer or TypeKind.FunctionPointer);

    /// <summary>Gets whether every parameter is passed by value.</summary>
    /// <param name="invoke">The invoke method of the delegate.</param>
    /// <returns>Whether the parameters are passed by value.</returns>
    private static bool IsByValue(IMethodSymbol invoke)
    {
        foreach (var parameter in invoke.Parameters)
        {
            if (parameter.RefKind != RefKind.None)
            {
                return false;
            }
        }

        return true;
    }
}
