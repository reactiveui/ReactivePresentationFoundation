// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Reaches the internal codec types of the Ink Serialized Format, which the tests exercise on their own.</summary>
internal static class InkSerializedFormatInternals
{
    /// <summary>The namespace of the internal types.</summary>
    private const string TypeNamespace = "System.Windows.Ink.Serialization.";

    /// <summary>The binding flags that find internal and private members.</summary>
    private const BindingFlags AnyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    /// <summary>Calls a static method of an internal type.</summary>
    /// <param name="typeName">The name of the type.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments, whose slots for out and ref parameters receive the values on return.</param>
    /// <returns>The result of the method.</returns>
    internal static object? Static(string typeName, string method, params object?[] arguments) => Invoke(TypeOf(typeName), null, method, arguments);

    /// <summary>Calls a method of an instance of an internal type.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments, whose slots for out and ref parameters receive the values on return.</param>
    /// <returns>The result of the method.</returns>
    internal static object? Call(object instance, string method, params object?[] arguments) => Invoke(instance.GetType(), instance, method, arguments);

    /// <summary>Creates an instance of an internal type.</summary>
    /// <param name="typeName">The name of the type.</param>
    /// <param name="arguments">The arguments of the constructor.</param>
    /// <returns>The instance.</returns>
    internal static object Create(string typeName, params object?[] arguments)
    {
        foreach (var constructor in TypeOf(typeName).GetConstructors(AnyMember))
        {
            if (Matches(constructor.GetParameters(), arguments))
            {
                return Run(() => constructor.Invoke(arguments))!;
            }
        }

        throw new MissingMethodException(typeName);
    }

    /// <summary>Reads a constant or static field of an internal type.</summary>
    /// <param name="typeName">The name of the type.</param>
    /// <param name="field">The name of the field.</param>
    /// <returns>The value.</returns>
    internal static object? Field(string typeName, string field) => TypeOf(typeName).GetField(field, AnyMember)!.GetValue(null);

    /// <summary>Finds an internal type.</summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The type.</returns>
    private static Type TypeOf(string typeName) => typeof(StrokeCollection).Assembly.GetType(TypeNamespace + typeName, throwOnError: true)!;

    /// <summary>Calls a method that matches the arguments.</summary>
    /// <param name="type">The type that declares the method.</param>
    /// <param name="instance">The instance, or null for a static method.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result of the method.</returns>
    private static object? Invoke(Type type, object? instance, string method, object?[] arguments)
    {
        foreach (var candidate in type.GetMethods(AnyMember))
        {
            if (candidate.Name == method && Matches(candidate.GetParameters(), arguments))
            {
                return Run(() => candidate.Invoke(instance, arguments));
            }
        }

        throw new MissingMethodException(type.Name, method);
    }

    /// <summary>Reports whether arguments fit the parameters of a method.</summary>
    /// <param name="parameters">The parameters.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>Whether every argument fits its parameter.</returns>
    private static bool Matches(ParameterInfo[] parameters, object?[] arguments)
    {
        if (parameters.Length != arguments.Length)
        {
            return false;
        }

        for (var index = 0; index < parameters.Length; index++)
        {
            var type = parameters[index].ParameterType;
            type = type.IsByRef ? type.GetElementType()! : type;
            var argument = arguments[index];
            if (argument is null ? type.IsValueType && Nullable.GetUnderlyingType(type) is null && !parameters[index].IsOut : !type.IsInstanceOfType(argument))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Runs a reflection call and passes on the exception that the callee threw.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The result of the call.</returns>
    private static object? Run(Func<object?> call)
    {
        try
        {
            return call();
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }
}
