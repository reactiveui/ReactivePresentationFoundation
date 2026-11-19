// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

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

    /// <summary>Gets the handler delegate type.</summary>
    internal string HandlerType { get; } = handlerType.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(ObservableSourceWriter.TypeFormat);

    /// <summary>Gets the observed value type.</summary>
    internal string ValueType { get; } = valueType;

    /// <summary>Gets the handler lambda.</summary>
    internal string Forward { get; } = forward;

    /// <summary>Describes a handler delegate that returns nothing and takes at most a sender and an argument.</summary>
    /// <param name="type">The delegate type.</param>
    /// <returns>The shape, or null when the delegate cannot be observed.</returns>
    internal static HandlerShape? TryCreate(ITypeSymbol type)
    {
        return type is not INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { ReturnsVoid: true } invoke } || !HasPlainParameters(invoke)
            ? null
            : invoke.Parameters.Length switch
            {
                0 => new(type, VoidValue, $"() => o.OnNext({VoidValue}.Default)"),
                1 => new(type, invoke.Parameters[0].Type.ToDisplayString(ObservableSourceWriter.TypeFormat), "e => o.OnNext(e)"),
                SenderAndArguments => new(type, invoke.Parameters[1].Type.ToDisplayString(ObservableSourceWriter.TypeFormat), "(_, e) => o.OnNext(e)"),
                _ => null,
            };
    }

    /// <summary>Gets whether every parameter is passed by value and can be captured.</summary>
    /// <param name="invoke">The invoke method of the delegate.</param>
    /// <returns>Whether the parameters can be forwarded.</returns>
    private static bool HasPlainParameters(IMethodSymbol invoke)
    {
        foreach (var parameter in invoke.Parameters)
        {
            if (parameter.RefKind != RefKind.None || parameter.Type.IsRefLikeType || parameter.Type.TypeKind == TypeKind.Pointer)
            {
                return false;
            }
        }

        return true;
    }
}
