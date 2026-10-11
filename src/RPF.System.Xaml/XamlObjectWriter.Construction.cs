// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Construction context transitions adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace System.Xaml;

/// <summary>Constructs instances and coordinates their initialization callbacks.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Exact fixed value types whose original boxes can use native unboxing before factory invocation.</summary>
    private static readonly Dictionary<Type, Action<object>> FactoryValueArgumentValidators = new()
    {
        [typeof(bool)] = static argument => _ = (bool)argument,
        [typeof(bool?)] = static argument => _ = (bool?)argument,
        [typeof(byte)] = static argument => _ = (byte)argument,
        [typeof(byte?)] = static argument => _ = (byte?)argument,
        [typeof(sbyte)] = static argument => _ = (sbyte)argument,
        [typeof(sbyte?)] = static argument => _ = (sbyte?)argument,
        [typeof(short)] = static argument => _ = (short)argument,
        [typeof(short?)] = static argument => _ = (short?)argument,
        [typeof(ushort)] = static argument => _ = (ushort)argument,
        [typeof(ushort?)] = static argument => _ = (ushort?)argument,
        [typeof(int)] = static argument => _ = (int)argument,
        [typeof(int?)] = static argument => _ = (int?)argument,
        [typeof(uint)] = static argument => _ = (uint)argument,
        [typeof(uint?)] = static argument => _ = (uint?)argument,
        [typeof(long)] = static argument => _ = (long)argument,
        [typeof(long?)] = static argument => _ = (long?)argument,
        [typeof(ulong)] = static argument => _ = (ulong)argument,
        [typeof(ulong?)] = static argument => _ = (ulong?)argument,
        [typeof(char)] = static argument => _ = (char)argument,
        [typeof(char?)] = static argument => _ = (char?)argument,
        [typeof(float)] = static argument => _ = (float)argument,
        [typeof(float?)] = static argument => _ = (float?)argument,
        [typeof(double)] = static argument => _ = (double)argument,
        [typeof(double?)] = static argument => _ = (double?)argument,
        [typeof(IntPtr)] = static argument => _ = (IntPtr)argument,
        [typeof(IntPtr?)] = static argument => _ = (IntPtr?)argument,
        [typeof(UIntPtr)] = static argument => _ = (UIntPtr)argument,
        [typeof(UIntPtr?)] = static argument => _ = (UIntPtr?)argument,
        [typeof(decimal)] = static argument => _ = (decimal)argument,
        [typeof(decimal?)] = static argument => _ = (decimal?)argument,
        [typeof(DateTime)] = static argument => _ = (DateTime)argument,
        [typeof(DateTime?)] = static argument => _ = (DateTime?)argument,
        [typeof(TimeSpan)] = static argument => _ = (TimeSpan)argument,
        [typeof(TimeSpan?)] = static argument => _ = (TimeSpan?)argument,
        [typeof(Guid)] = static argument => _ = (Guid)argument,
        [typeof(Guid?)] = static argument => _ = (Guid?)argument,
    };

    /// <summary>The lazily loaded assembly permitted to access qualified factory owners.</summary>
    private Assembly _factoryAccessAssembly;

    /// <summary>Whether transparent access has failed with a member-access denial.</summary>
    private bool _memberAccessPermissionDenied;

    /// <summary>The successfully initialized authorized factory runtime.</summary>
    private FactoryAccessRuntime _factoryAccessRuntime;

    /// <summary>Removes the reflection wrapper around a user exception.</summary>
    /// <param name="error">The captured invocation failure.</param>
    /// <returns>The original inner error when reflection wrapped it.</returns>
    private static Exception Unwrap(Exception error) => error is TargetInvocationException { InnerException: not null } invocation ? invocation.InnerException : error;

    /// <summary>Formats a schema name after forcing namespace initialization for all generic arguments.</summary>
    /// <param name="type">The schema type to format.</param>
    /// <returns>The qualified schema type name.</returns>
    private static string ConstructionTypeName(XamlType type)
    {
        var xamlNamespace = type.PreferredXamlNamespace;
        var prefix = string.Empty;
        if (!string.IsNullOrEmpty(xamlNamespace))
        {
            prefix = $"{{{xamlNamespace}}}";
        }
        else if (type.UnderlyingType is { } underlyingType)
        {
            prefix = $"{underlyingType.Namespace}.";
        }

        var name = $"{prefix}{type.Name}";
        if (!type.IsGeneric)
        {
            return name;
        }

        List<string> arguments = new();
        foreach (var argument in type.TypeArguments)
        {
            arguments.Add(ConstructionTypeName(argument));
        }

        return $"{name}({string.Join(", ", arguments)})";
    }

    /// <summary>Checks one character using the native qualified-name grammar.</summary>
    /// <param name="character">The character to inspect.</param>
    /// <param name="allowPlus">Whether nested CLR type separators are permitted.</param>
    /// <returns>Whether the character is permitted after the first character.</returns>
    private static bool IsFactoryNameCharacter(char character, bool allowPlus) =>
        char.IsLetterOrDigit(character) || character is '_' or '.' || (allowPlus && character == '+') ||
        char.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    /// <summary>Checks a native qualified-name component without accepting generic type syntax.</summary>
    /// <param name="name">The component to inspect.</param>
    /// <param name="allowPlus">Whether nested CLR type separators are permitted.</param>
    /// <returns>Whether the component is a valid native qualified name.</returns>
    private static bool IsFactoryNameValid(string name, bool allowPlus)
    {
        if (string.IsNullOrEmpty(name) || (!char.IsLetter(name[0]) && name[0] != '_'))
        {
            return false;
        }

        foreach (var character in name.AsSpan(1))
        {
            if (!IsFactoryNameCharacter(character, allowPlus))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Selects and authorizes a supported reference-type constructor.</summary>
    /// <param name="owner">The constructor's declaring type.</param>
    /// <param name="arguments">The original constructor arguments.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>The selected and authorized constructor.</returns>
    private static ConstructorInfo GetAuthorizedConstructor(Type owner, object[] arguments, Assembly accessAssembly, Type privateAccessType)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        ConstructorInfo constructor = null;
        if (arguments is null || arguments.Length == 0)
        {
            constructor = RPF.XamlSchemaMemberRegistry.GetParameterlessConstructor(owner, flags);
        }

        constructor ??= BindConstructor(owner, flags, arguments);

        if (!IsAuthorizedConstructorSignature(constructor, accessAssembly, privateAccessType) || !IsFactoryMethodAuthorized(constructor, accessAssembly, privateAccessType))
        {
            throw new MethodAccessException($"The constructor on '{owner}' is outside the supported authorized constructor scope.");
        }

        return constructor;
    }

    /// <summary>Binds constructors using an independent candidate array and local arguments.</summary>
    /// <param name="owner">The constructor's declaring type.</param>
    /// <param name="flags">The candidate binding flags.</param>
    /// <param name="arguments">The original constructor arguments.</param>
    /// <returns>The selected constructor.</returns>
    private static ConstructorInfo BindConstructor(Type owner, BindingFlags flags, object[] arguments)
    {
        var constructors = RPF.XamlSchemaMemberRegistry.GetConstructors(owner, flags);
        var candidates = new MethodBase[constructors.Length];
        Array.Copy(constructors, candidates, constructors.Length);
        return (ConstructorInfo)Type.DefaultBinder.BindToMethod(flags, candidates, ref arguments, null, null, null, out _);
    }

    /// <summary>Checks the bounded reference-type constructor signature.</summary>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the constructor supports bounded invocation.</returns>
    private static bool IsAuthorizedConstructorSignature(ConstructorInfo constructor, Assembly accessAssembly, Type privateAccessType)
    {
        if (!IsAuthorizedConstructorOwner(constructor.DeclaringType, accessAssembly, privateAccessType) || constructor.ContainsGenericParameters ||
            (constructor.CallingConvention & CallingConventions.VarArgs) != 0)
        {
            return false;
        }

        foreach (var parameter in constructor.GetParameters())
        {
            if (!IsAuthorizedFactoryParameter(parameter))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the bounded constructor owner cohorts.</summary>
    /// <param name="owner">The constructor's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the owner supports authorized constructor invocation.</returns>
    private static bool IsAuthorizedConstructorOwner(Type owner, Assembly accessAssembly, Type privateAccessType) =>
        IsAuthorizedFactoryReferenceType(owner) || IsAuthorizedInternalConstructorOwner(owner, accessAssembly) ||
        (!owner.IsAbstract && (IsAuthorizedExactNestedHost(owner, accessAssembly, privateAccessType) ||
            IsAuthorizedAssemblyVisibleNestedOwner(owner, accessAssembly, privateAccessType)));

    /// <summary>Checks a top-level internal non-generic class against the authorized assembly.</summary>
    /// <param name="owner">The constructor's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <returns>Whether the owner belongs to the bounded internal cohort.</returns>
    private static bool IsAuthorizedInternalConstructorOwner(Type owner, Assembly accessAssembly) =>
        owner.IsClass && owner.IsNotPublic && !owner.IsNested && !owner.IsGenericType &&
        !owner.IsAbstract && !owner.ContainsGenericParameters && owner.Assembly == accessAssembly;

    /// <summary>Invokes the constructor with validated original argument slots.</summary>
    /// <param name="constructor">The selected and authorized constructor.</param>
    /// <param name="arguments">The original constructor arguments.</param>
    /// <returns>The constructed instance.</returns>
    private static object InvokeAuthorizedConstructor(ConstructorInfo constructor, object[] arguments)
    {
        var parameters = constructor.GetParameters();
        var hasByRefParameters = ValidateFactoryArguments(parameters, arguments);
        var invoker = ConstructorInvoker.Create(constructor);
        if (parameters.Length == 0)
        {
            return invoker.Invoke();
        }

        if (hasByRefParameters || arguments.Length != parameters.Length || arguments.GetType() != typeof(object[]))
        {
            var invocationArguments = CreateFactoryInvocationArguments(parameters, arguments);
            var result = invoker.Invoke(invocationArguments.AsSpan());
            if (hasByRefParameters)
            {
                CopyFactoryByRefArguments(parameters, invocationArguments, arguments);
            }

            return result;
        }

        return invoker.Invoke(arguments.AsSpan());
    }

    /// <summary>Checks whether transparent member invocation requires elevated access.</summary>
    /// <param name="error">The original transparent invocation failure.</param>
    /// <returns>Whether the failure triggers the elevated runtime.</returns>
    private static bool IsTransparentMemberAccessDenied(Exception error) =>
        error is System.Security.SecurityException ||
        (!IsCriticalUriContextError(error) && Unwrap(error) is MethodAccessException);

    /// <summary>Checks the bounded accessor signature.</summary>
    /// <param name="method">The selected accessor.</param>
    /// <param name="write">Whether the accessor writes a value.</param>
    /// <param name="attachable">Whether the member is attachable.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether its signature is supported.</returns>
    private static bool IsSupportedMemberAccessor(MethodInfo method, bool write, bool attachable, Assembly accessAssembly, Type privateAccessType)
    {
        if (method.IsStatic != attachable || !IsSupportedMemberMethodShape(method, accessAssembly, privateAccessType))
        {
            return false;
        }

        var parameters = method.GetParameters();
        if (attachable)
        {
            return IsSupportedAttachableAccessor(method, write, parameters);
        }

        return write
            ? method.ReturnType == typeof(void) && parameters.Length == 1 && IsSupportedMemberValueType(parameters[0].ParameterType)
            : parameters.Length == 0 && IsSupportedMemberValueType(method.ReturnType);
    }

    /// <summary>Checks the bounded static attachable accessor signature.</summary>
    /// <param name="method">The selected accessor.</param>
    /// <param name="write">Whether the accessor writes a value.</param>
    /// <param name="parameters">The accessor's parameters.</param>
    /// <returns>Whether the static accessor signature is supported.</returns>
    private static bool IsSupportedAttachableAccessor(MethodInfo method, bool write, ParameterInfo[] parameters)
    {
        // An attachable setter receives the target and the value.
        const int attachableSetterParameterCount = 2;
        if (parameters.Length != (write ? attachableSetterParameterCount : 1) || !IsAuthorizedFactoryReferenceType(parameters[0].ParameterType))
        {
            return false;
        }

        return write
            ? method.ReturnType == typeof(void) && IsSupportedMemberValueType(parameters[1].ParameterType)
            : IsSupportedMemberValueType(method.ReturnType);
    }

    /// <summary>Checks the method and declaring type for bounded invocation.</summary>
    /// <param name="method">The selected accessor.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the method shape is supported.</returns>
    private static bool IsSupportedMemberMethodShape(MethodInfo method, Assembly accessAssembly, Type privateAccessType) =>
        !method.IsGenericMethod && !method.ContainsGenericParameters &&
        (method.CallingConvention & CallingConventions.VarArgs) == 0 &&
        method.DeclaringType.IsClass &&
        IsAuthorizedMemberOwner(method.DeclaringType, accessAssembly, privateAccessType);

    /// <summary>Checks the bounded owner cases for an accessor.</summary>
    /// <param name="owner">The accessor's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the owner supports authorized member invocation.</returns>
    private static bool IsAuthorizedMemberOwner(Type owner, Assembly accessAssembly, Type privateAccessType) =>
        IsAuthorizedFactoryReferenceType(owner) || IsAuthorizedInternalFactoryOwner(owner, accessAssembly) ||
        IsAuthorizedExactNestedHost(owner, accessAssembly, privateAccessType) ||
        IsAuthorizedAssemblyVisibleNestedOwner(owner, accessAssembly, privateAccessType);

    /// <summary>Checks an ordinary reference or value type without accepting byrefs.</summary>
    /// <param name="type">The accessor value type.</param>
    /// <returns>Whether the type supports bounded invocation.</returns>
    private static bool IsSupportedMemberValueType(Type type) =>
        IsAuthorizedFactoryReferenceType(type) || IsAuthorizedFactoryValueType(type);

    /// <summary>Checks the handler parameter of a bounded event adder.</summary>
    /// <param name="method">The already shape-checked accessor.</param>
    /// <param name="attachable">Whether the event is attachable.</param>
    /// <returns>Whether the handler parameter is a visible delegate type.</returns>
    private static bool IsSupportedEventAdder(MethodInfo method, bool attachable)
    {
        var handlerType = method.GetParameters()[attachable ? 1 : 0].ParameterType;
        return IsAuthorizedFactoryReferenceType(handlerType) && typeof(Delegate).IsAssignableFrom(handlerType);
    }

    /// <summary>Checks an accessor against the explicitly granted access.</summary>
    /// <param name="method">The selected accessor.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the accessor is authorized.</returns>
    private static bool IsMemberAccessorAuthorized(MethodInfo method, Assembly accessAssembly, Type privateAccessType) =>
        method.IsPublic || method.DeclaringType == privateAccessType ||
        ((method.IsAssembly || method.IsFamilyOrAssembly) && method.DeclaringType.Assembly == accessAssembly);

    /// <summary>Checks an original member target or value using native cast and unbox rules.</summary>
    /// <param name="type">The required CLR type.</param>
    /// <param name="value">The original value to validate.</param>
    private static void ValidateMemberArgument(Type type, object value)
    {
        if (type.IsValueType)
        {
            ValidateFactoryValueArgument(type, value);
        }
        else if (value is not null && !type.IsInstanceOfType(value))
        {
            throw new InvalidCastException();
        }
    }

    /// <summary>Invokes an authorized static attachable accessor.</summary>
    /// <param name="method">The selected and authorized static accessor.</param>
    /// <param name="target">The original target argument.</param>
    /// <param name="value">The original value for a write.</param>
    /// <param name="write">Whether the accessor writes a value.</param>
    /// <returns>The getter result, or null after a write.</returns>
    private static object InvokeAuthorizedAttachableAccessor(MethodInfo method, object target, object value, bool write)
    {
        var parameters = method.GetParameters();
        ValidateMemberArgument(parameters[0].ParameterType, target);
        if (write)
        {
            ValidateMemberArgument(parameters[1].ParameterType, value);
        }

        var invoker = MethodInvoker.Create(method);
        return write ? invoker.Invoke(null, target, value) : invoker.Invoke(null, target);
    }

    /// <summary>Resolves and authorizes a bounded member accessor.</summary>
    /// <param name="member">The member being accessed.</param>
    /// <param name="write">Whether the member is being written.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>The selected and authorized accessor.</returns>
    private static MethodInfo GetAuthorizedMemberAccessor(XamlMember member, bool write, Assembly accessAssembly, Type privateAccessType)
    {
        var method = (write ? member.Invoker.UnderlyingSetter : member.Invoker.UnderlyingGetter)
            ?? throw new NotSupportedException(write ? $"Cannot set read-only property '{member}'." : $"Cannot get write-only property '{member}'.");

        if (member.IsDirective || !IsAuthorizedMemberRequest(member, method, write, accessAssembly, privateAccessType))
        {
            throw new MethodAccessException($"The accessor for '{member}' is outside the supported authorized member scope.");
        }

        return method;
    }

    /// <summary>Checks shape and access for a non-directive member request.</summary>
    /// <param name="member">The member being accessed.</param>
    /// <param name="method">The selected accessor.</param>
    /// <param name="write">Whether the member is being written.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the selected accessor is supported and authorized.</returns>
    private static bool IsAuthorizedMemberRequest(XamlMember member, MethodInfo method, bool write, Assembly accessAssembly, Type privateAccessType)
    {
        if (member.IsEvent && !write)
        {
            return false;
        }

        if (!IsSupportedMemberAccessor(method, write, member.IsAttachable, accessAssembly, privateAccessType) ||
            !IsMemberAccessorAuthorized(method, accessAssembly, privateAccessType))
        {
            return false;
        }

        return !member.IsEvent || IsSupportedEventAdder(method, member.IsAttachable);
    }

    /// <summary>Selects a static factory using the native writer's binding rules.</summary>
    /// <param name="type">The type declaring the factory.</param>
    /// <param name="methodName">The factory method name.</param>
    /// <param name="arguments">The original argument array.</param>
    /// <param name="flags">The candidate visibility and static binding flags.</param>
    /// <returns>The selected factory method.</returns>
    private static MethodInfo GetFactoryMethod(Type type, string methodName, object[] arguments, BindingFlags flags)
    {
        MethodInfo factory = null;
        if (arguments is null || arguments.Length == 0)
        {
            factory = RPF.XamlSchemaMemberRegistry.GetParameterlessMethod(type, methodName, flags);
        }

        if (factory is null)
        {
            var members = RPF.XamlSchemaMemberRegistry.GetNamedMethods(type, methodName, flags);
            if (members is not MethodBase[] methods)
            {
                methods = new MethodBase[members.Length];
                Array.Copy(members, methods, members.Length);
            }

            // WPF binds through a local argument reference and invokes with the original array.
            factory = (MethodInfo)Type.DefaultBinder.BindToMethod(flags, methods, ref arguments, null, null, null, out _);
        }

        return factory;
    }

    /// <summary>Selects and authorizes the supported static factory subset.</summary>
    /// <param name="owner">The resolved factory owner.</param>
    /// <param name="methodName">The unqualified factory name.</param>
    /// <param name="arguments">The original invocation arguments.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>The selected, authorized ordinary factory method.</returns>
    private static MethodInfo GetAuthorizedFactoryMethod(Type owner, string methodName, object[] arguments, Assembly accessAssembly, Type privateAccessType)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        var method = GetFactoryMethod(owner, methodName, arguments, flags);

        // This bounded path deliberately excludes signatures requiring generated invocation code.
        if (!IsAuthorizedFactoryMethodSignature(method, accessAssembly, privateAccessType) ||
            !(IsAuthorizedFactoryReferenceType(method.ReturnType) || IsAuthorizedFactoryValueType(method.ReturnType)))
        {
            throw new MethodAccessException($"The factory method '{owner}.{methodName}' is outside the supported authorized factory signature.");
        }

        if (!IsFactoryMethodAuthorized(method, accessAssembly, privateAccessType))
        {
            throw new MethodAccessException($"The factory method '{owner}.{methodName}' is not accessible to the configured access level.");
        }

        return method;
    }

    /// <summary>Checks the supported method shape and declaring-type visibility.</summary>
    /// <param name="method">The selected factory method.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the method can use the bounded factory invocation path.</returns>
    private static bool IsAuthorizedFactoryMethodSignature(MethodInfo method, Assembly accessAssembly, Type privateAccessType)
    {
        if (method.IsGenericMethod || method.ContainsGenericParameters || method.IsSpecialName ||
            (method.CallingConvention & CallingConventions.VarArgs) != 0 ||
            !IsAuthorizedFactoryDeclaringType(method.DeclaringType, accessAssembly, privateAccessType))
        {
            return false;
        }

        foreach (var parameter in method.GetParameters())
        {
            if (!IsAuthorizedFactoryParameter(parameter))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the bounded factory declaring-type cohorts.</summary>
    /// <param name="owner">The method's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the declaring type supports authorized invocation.</returns>
    private static bool IsAuthorizedFactoryDeclaringType(Type owner, Assembly accessAssembly, Type privateAccessType) =>
        owner?.IsVisible == true || (owner is not null &&
            (IsAuthorizedInternalFactoryOwner(owner, accessAssembly) || IsAuthorizedExactNestedHost(owner, accessAssembly, privateAccessType) ||
                IsAuthorizedAssemblyVisibleNestedOwner(owner, accessAssembly, privateAccessType)));

    /// <summary>Checks a top-level internal non-generic class against the authorized assembly.</summary>
    /// <param name="owner">The method's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <returns>Whether the owner belongs to the bounded internal cohort.</returns>
    private static bool IsAuthorizedInternalFactoryOwner(Type owner, Assembly accessAssembly) =>
        owner.IsClass && owner.IsNotPublic && !owner.IsNested && !owner.IsGenericType &&
        !owner.ContainsGenericParameters && owner.Assembly == accessAssembly;

    /// <summary>Checks the exact nested host allowed by the bounded type-hosted access path.</summary>
    /// <param name="owner">The member's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the owner is the exact supported nested host.</returns>
    /// <remarks>Based on the pinned WPF type-hosted runtime; native partial-trust behavior has not been verified.</remarks>
    private static bool IsAuthorizedExactNestedHost(Type owner, Assembly accessAssembly, Type privateAccessType) =>
        privateAccessType is not null && owner == privateAccessType && owner.IsClass && owner.IsNested && !owner.IsGenericType &&
        !owner.ContainsGenericParameters && owner.Assembly == accessAssembly;

    /// <summary>Checks the bounded assembly-visible nested class cohort.</summary>
    /// <param name="owner">The member's declaring type.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the entire declaring-type chain is supported by the host module.</returns>
    private static bool IsAuthorizedAssemblyVisibleNestedOwner(Type owner, Assembly accessAssembly, Type privateAccessType)
    {
        if (!owner.IsClass || !owner.IsNested || owner.Assembly != accessAssembly ||
            owner.Module != (privateAccessType?.Module ?? accessAssembly.ManifestModule))
        {
            return false;
        }

        for (var current = owner; current is not null; current = current.DeclaringType)
        {
            if (!IsAssemblyVisibleTypeLevel(current))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks one declaring-type level in the bounded assembly-visible cohort.</summary>
    /// <param name="type">The current actual declaring type.</param>
    /// <returns>Whether the type level is closed, non-generic, and assembly-visible.</returns>
    private static bool IsAssemblyVisibleTypeLevel(Type type) =>
        !type.IsGenericType && !type.ContainsGenericParameters &&
        (type.IsNested
            ? type.IsNestedPublic || type.IsNestedAssembly || type.IsNestedFamORAssem
            : type.IsPublic || type.IsNotPublic);

    /// <summary>Checks that one factory parameter uses a supported reference or value type.</summary>
    /// <param name="parameter">The selected factory parameter.</param>
    /// <returns>Whether the parameter supports bounded factory invocation.</returns>
    private static bool IsAuthorizedFactoryParameter(ParameterInfo parameter)
    {
        var parameterType = parameter.ParameterType;
        if (parameterType.IsByRef)
        {
            parameterType = parameterType.GetElementType();
        }

        return IsAuthorizedFactoryReferenceType(parameterType) || IsAuthorizedFactoryValueType(parameterType);
    }

    /// <summary>Checks the visible closed value types that support ordinary unboxing.</summary>
    /// <param name="type">The selected parameter value type.</param>
    /// <returns>Whether the value type supports bounded factory invocation.</returns>
    private static bool IsAuthorizedFactoryValueType(Type type) =>
        FactoryValueArgumentValidators.ContainsKey(type) ||
        (type.IsVisible && type.IsValueType && !type.ContainsGenericParameters && !type.IsByRefLike &&
            type != typeof(void) && type != typeof(TypedReference) &&
            type != typeof(ArgIterator) && type != typeof(RuntimeArgumentHandle));

    /// <summary>Validates the original box against the native unbox.any rules.</summary>
    /// <param name="type">The authorized parameter value type.</param>
    /// <param name="argument">The original argument box.</param>
    private static void ValidateFactoryValueArgument(Type type, object argument)
    {
        if (FactoryValueArgumentValidators.TryGetValue(type, out var validate))
        {
            validate(argument);
            return;
        }

        var nullableType = Nullable.GetUnderlyingType(type);
        if (argument is null && nullableType is not null)
        {
            return;
        }

        var argumentType = argument.GetType();
        if (type.IsEnum)
        {
            FactoryValueArgumentValidators[Enum.GetUnderlyingType(type)](argument);
            return;
        }

        var unboxedType = nullableType ?? type;
        if (unboxedType.IsEquivalentTo(argumentType) || type.IsEquivalentTo(argumentType))
        {
            return;
        }

        throw new InvalidCastException();
    }

    /// <summary>Checks that a factory signature uses an ordinary visible reference type.</summary>
    /// <param name="type">The selected factory's return or parameter type.</param>
    /// <returns>Whether the type supports bounded factory invocation.</returns>
    private static bool IsAuthorizedFactoryReferenceType(Type type) =>
        type.IsVisible && !type.IsValueType && !type.IsByRef && !type.IsPointer &&
        !type.IsFunctionPointer && !type.ContainsGenericParameters;

    /// <summary>Invokes an authorized factory after casting or unboxing the original arguments.</summary>
    /// <param name="method">The selected and authorized factory method.</param>
    /// <param name="arguments">The original invocation arguments.</param>
    /// <returns>The factory result without an invocation exception wrapper.</returns>
    private static object InvokeAuthorizedFactoryMethod(MethodInfo method, object[] arguments)
    {
        var parameters = method.GetParameters();
        var hasByRefParameters = ValidateFactoryArguments(parameters, arguments);
        if (parameters.Length == 0)
        {
            return method.ReturnType.IsValueType
                ? MethodInvoker.Create(method).Invoke(null)
                : method.CreateDelegate<Func<object>>()();
        }

        if (hasByRefParameters || arguments.Length != parameters.Length || arguments.GetType() != typeof(object[]))
        {
            var invocationArguments = CreateFactoryInvocationArguments(parameters, arguments);
            var result = MethodInvoker.Create(method).Invoke(null, invocationArguments.AsSpan());
            if (hasByRefParameters)
            {
                CopyFactoryByRefArguments(parameters, invocationArguments, arguments);
            }

            return result;
        }

        return MethodInvoker.Create(method).Invoke(null, arguments.AsSpan());
    }

    /// <summary>Validates original arguments from left to right without binder conversions.</summary>
    /// <param name="parameters">The selected factory parameters.</param>
    /// <param name="arguments">The original invocation arguments.</param>
    /// <returns>Whether any parameter requires isolated byref invocation storage.</returns>
    private static bool ValidateFactoryArguments(ParameterInfo[] parameters, object[] arguments)
    {
        var hasByRefParameters = false;
        for (var index = 0; index < parameters.Length; index++)
        {
            // WPF's elevated invoker casts or unboxes the original arguments without binder conversions.
            var argument = arguments[index];
            var parameterType = parameters[index].ParameterType;
            if (parameterType.IsByRef)
            {
                hasByRefParameters = true;
                parameterType = parameterType.GetElementType();
            }

            if (parameterType.IsValueType)
            {
                ValidateFactoryValueArgument(parameterType, argument);
            }
            else if (argument is not null && !parameterType.IsInstanceOfType(argument))
            {
                throw new InvalidCastException();
            }
        }

        return hasByRefParameters;
    }

    /// <summary>Copies the consumed argument prefix into isolated storage and normalizes validated byref enum boxes.</summary>
    /// <param name="parameters">The selected factory parameters.</param>
    /// <param name="arguments">The original, already validated arguments.</param>
    /// <returns>A true object array for the isolated invocation.</returns>
    private static object[] CreateFactoryInvocationArguments(ParameterInfo[] parameters, object[] arguments)
    {
        // A true object array avoids retaining a covariant argument array's element restrictions.
        // MethodInvoker isolates byref value boxes; copy back only after the factory returns.
        var invocationArguments = new object[parameters.Length];
        Array.Copy(arguments, invocationArguments, parameters.Length);
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameterType = parameters[index].ParameterType;
            if (!parameterType.IsByRef)
            {
                continue;
            }

            parameterType = parameterType.GetElementType();

            var argument = invocationArguments[index];
            if (parameterType.IsEnum && argument is not null && argument.GetType() != parameterType)
            {
                // Validation already proved that the original box has the same unboxed storage type.
                // MethodInvoker needs an exact enum box for byref inputs; retain original byvalue slots.
                invocationArguments[index] = Enum.ToObject(parameterType, argument);
            }
        }

        return invocationArguments;
    }

    /// <summary>Copies byref slots back after successful factory invocation.</summary>
    /// <param name="parameters">The selected factory parameters.</param>
    /// <param name="invocationArguments">The isolated invocation arguments.</param>
    /// <param name="arguments">The original argument array receiving byref results.</param>
    private static void CopyFactoryByRefArguments(ParameterInfo[] parameters, object[] invocationArguments, object[] arguments)
    {
        for (var index = 0; index < parameters.Length; index++)
        {
            if (parameters[index].ParameterType.IsByRef)
            {
                arguments[index] = invocationArguments[index];
            }
        }
    }

    /// <summary>Checks public visibility or the exact configured nonpublic access grant.</summary>
    /// <param name="method">The selected factory method.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the selected method is accessible under the configured grant.</returns>
    private static bool IsFactoryMethodAuthorized(MethodBase method, Assembly accessAssembly, Type privateAccessType) =>
        method.IsPublic || method.DeclaringType == privateAccessType ||
        ((method.IsAssembly || method.IsFamilyOrAssembly) && method.DeclaringType.Assembly == accessAssembly) ||
        (method is MethodInfo && IsAuthorizedDerivedFactoryMethod(method, accessAssembly, privateAccessType));

    /// <summary>Checks protected static access from a non-generic derived private-access host.</summary>
    /// <param name="method">The selected factory method.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <param name="privateAccessType">The explicitly authorized private-access type, if any.</param>
    /// <returns>Whether the host derives from the method owner and can access the member.</returns>
    private static bool IsAuthorizedDerivedFactoryMethod(MethodBase method, Assembly accessAssembly, Type privateAccessType)
    {
        var owner = method.DeclaringType;
        if (!IsSupportedDerivedFactoryHost(privateAccessType, owner) || !IsProtectedFactoryMethod(method, accessAssembly))
        {
            return false;
        }

        for (var baseType = privateAccessType.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType == owner)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the bounded host and owner types for derived factory access.</summary>
    /// <param name="host">The configured private-access host.</param>
    /// <param name="owner">The selected method declaring type.</param>
    /// <returns>Whether both types are non-generic classes.</returns>
    private static bool IsSupportedDerivedFactoryHost(Type host, Type owner) =>
        host?.IsClass == true && !host.IsGenericType && owner.IsClass && !owner.IsGenericType;

    /// <summary>Checks protected visibility and any required assembly grant.</summary>
    /// <param name="method">The selected factory method.</param>
    /// <param name="accessAssembly">The explicitly authorized assembly.</param>
    /// <returns>Whether the member may be accessed by a derived host.</returns>
    private static bool IsProtectedFactoryMethod(MethodBase method, Assembly accessAssembly) =>
        method.IsFamily || method.IsFamilyOrAssembly ||
        (method.IsFamilyAndAssembly && method.DeclaringType.Assembly == accessAssembly);

    /// <summary>Constructs an instance in the scope active after the constructor returns.</summary>
    /// <param name="frame">The frame supplying construction inputs.</param>
    private void EnsureInstance(ObjectFrame frame)
    {
        if (frame.Instance is not null)
        {
            return;
        }

        var suppliedRoot = _scopeDepth == 1 && _settings.RootObjectInstance is not null;
        var instance = CreateInstance(frame);

        // User construction can clear, replace or push scopes before returning.
        var target = Current ?? _emptyFrame;
        target.ConstructorArguments = null;
        target.Instance = instance;
        BeginInitialization(target);
        if (suppliedRoot)
        {
            return;
        }

        AssignConstructedInstanceToParent(instance);

        // Initialization callbacks can replace the active instance again.
        OnBeforeProperties(instance);
    }

    /// <summary>Attaches an initialization-usable instance using the live scope after callbacks.</summary>
    /// <param name="instance">The constructor result used by the native markup-extension guard.</param>
    private void AssignConstructedInstanceToParent(object instance)
    {
        if (_scopeDepth <= 1 || instance is System.Windows.Markup.MarkupExtension)
        {
            return;
        }

        var target = Current ?? _emptyFrame;
        var parent = ReadParentFrame();
        var inDictionary = parent.Member == XamlLanguage.Items && parent.Type.IsDictionary;
        target.AssignedAtCreation = target.Type.IsUsableDuringInitialization && !inDictionary;
        if (!target.AssignedAtCreation)
        {
            return;
        }

        AttachObject(parent, target, target.Instance);
    }

    /// <summary>Uses the existing root, factory method or constructor for an object.</summary>
    /// <param name="frame">The frame containing construction inputs.</param>
    /// <returns>The constructed or supplied instance.</returns>
    private object CreateInstance(ObjectFrame frame)
    {
        if (_scopeDepth == 1 && _settings.RootObjectInstance is not null)
        {
            return ExistingRoot(frame.Type);
        }

        var type = frame.Type;
        if (type.IsUnknown)
        {
            throw WriterError($"Cannot create unknown type '{type}'.");
        }

        UnpackConstructorExtensions(frame);
        var constructionFrame = Current ?? _emptyFrame;
        var arguments = constructionFrame.ConstructorArguments;
        return constructionFrame.FactoryMethod is not null
            ? CreateWithFactoryMethod(type, constructionFrame.FactoryMethod, arguments)
            : CreateWithConstructor(type, arguments);
    }

    /// <summary>Constructs an instance through the transparent or authorized runtime.</summary>
    /// <param name="type">The requested schema type.</param>
    /// <param name="arguments">The original constructor arguments.</param>
    /// <returns>The constructed instance.</returns>
    private object CreateWithConstructor(XamlType type, object[] arguments)
    {
        if (_settings.AccessLevel is not null && _memberAccessPermissionDenied &&
            !type.IsPublic && type.Invoker.GetType() == typeof(Schema.XamlTypeInvoker))
        {
            return InvokeElevatedConstructor(type, arguments, _factoryAccessRuntime);
        }

        try
        {
            return type.Invoker.CreateInstance(arguments);
        }
        catch (Exception error) when (_settings.AccessLevel is not null &&
            Unwrap(error) is MissingMethodException or MethodAccessException)
        {
            if (Unwrap(error) is MethodAccessException)
            {
                _memberAccessPermissionDenied = true;
            }

            EnsureFactoryAccessRuntime();
            return InvokeElevatedConstructor(type, arguments, _factoryAccessRuntime);
        }
        catch (MissingMethodException error)
        {
            throw NoConstructorError(type, error);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw ConstructorInvocationError(type, Unwrap(error));
        }
    }

    /// <summary>Invokes an authorized reference-type constructor.</summary>
    /// <param name="type">The requested schema type.</param>
    /// <param name="arguments">The original constructor arguments.</param>
    /// <param name="runtime">The successfully initialized authorized runtime.</param>
    /// <returns>The constructed instance.</returns>
    private object InvokeElevatedConstructor(XamlType type, object[] arguments, FactoryAccessRuntime runtime)
    {
        var (accessAssembly, privateAccessType) = runtime;
        try
        {
            var constructor = GetAuthorizedConstructor(type.UnderlyingType, arguments, accessAssembly, privateAccessType);
            return InvokeAuthorizedConstructor(constructor, arguments);
        }
        catch (MissingMethodException error)
        {
            throw NoConstructorError(type, error);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw ConstructorInvocationError(type, Unwrap(error));
        }
    }

    /// <summary>Creates the native missing-constructor error.</summary>
    /// <param name="type">The requested schema type.</param>
    /// <param name="error">The constructor selection failure.</param>
    /// <returns>The wrapped writer error.</returns>
    private XamlObjectWriterException NoConstructorError(XamlType type, MissingMethodException error) =>
        WriterError($"No matching constructor found on type '{type.UnderlyingType}'. You can use the Arguments or FactoryMethod directives to construct this type.", error);

    /// <summary>Creates the native constructor invocation error.</summary>
    /// <param name="type">The requested schema type.</param>
    /// <param name="error">The constructor invocation failure.</param>
    /// <returns>The wrapped writer error.</returns>
    private XamlObjectWriterException ConstructorInvocationError(XamlType type, Exception error) =>
        WriterError($"The invocation of the constructor on type '{type.UnderlyingType}' that matches the specified binding constraints threw an exception.", error);

    /// <summary>Converts only positional value nodes using the schema-selected parameter types.</summary>
    /// <param name="frame">The markup extension whose positional member is completing.</param>
    private void ConvertPositionalArguments(ObjectFrame frame)
    {
        var rawArguments = frame.Arguments;
        var type = frame.Type;
        var arguments = new object[rawArguments.Count];
        var parameterTypes = type.GetPositionalParameters(rawArguments.Count)
            ?? throw WriterError($"No constructor with '{rawArguments.Count}' arguments for '{type.Name}'.");

        for (var index = 0; index < parameterTypes.Count; index++)
        {
            if (index >= rawArguments.Count)
            {
                var error = new XamlInternalException("GetPositionalParameters returned the wrong length vector.");
                SetExceptionCoordinates(error);
                throw error;
            }

            arguments[index] = rawArguments[index] is PositionalArgument argument
                ? ConvertPositionalValue(frame, parameterTypes[index], argument.Value)
                : rawArguments[index];
            (Current ?? _emptyFrame).ConstructorArguments = arguments;
        }
    }

    /// <summary>Evaluates constructor argument extensions in temporary native-style value scopes.</summary>
    /// <param name="frame">The object being constructed.</param>
    private void UnpackConstructorExtensions(ObjectFrame frame)
    {
        if (!frame.Type.IsMarkupExtension || frame.ConstructorArguments is not { } arguments)
        {
            return;
        }

        for (var index = 0; index < arguments.Length; index++)
        {
            if (arguments[index] is not System.Windows.Markup.MarkupExtension extension)
            {
                continue;
            }

            var target = Current ?? _emptyFrame;
            var savedMember = target.Member;
            target.Member = XamlLanguage.PositionalParameters;
            PushFrame(new(null)
            {
                Instance = extension,
                NamespaceRestore = new(_namespaces, StringComparer.Ordinal),
            });
            var provider = WriterServiceProvider.Create(this, target, XamlLanguage.PositionalParameters, useLiveParent: true);
            arguments[index] = _initializationRuntime.ProvideValue(this, extension, provider);
            PopCurrentFrame();
            (Current ?? _emptyFrame).Member = savedMember;
        }
    }

    /// <summary>Invokes a factory and validates its result before changing the live scope.</summary>
    /// <param name="type">The declared type captured before invoking user code.</param>
    /// <param name="methodName">The factory name captured before invoking user code.</param>
    /// <param name="arguments">The captured factory arguments.</param>
    /// <returns>The compatible, non-null factory result.</returns>
    private object CreateWithFactoryMethod(XamlType type, string methodName, object[] arguments)
    {
        var factory = ResolveFactoryMethod(type, methodName);
        if (factory.Owner.UnderlyingType is null)
        {
            throw WriterError($"Cannot resolve type '{factory.Owner}' for method '{factory.Method}'.");
        }

        var qualifiedMethodName = $"{factory.Owner.UnderlyingType}.{factory.Method}";
        var instance = InvokeFactoryWithAccess(factory.Owner, factory.Method, arguments, qualifiedMethodName)
            ?? throw WriterError($"The factory method '{qualifiedMethodName}' that matches the specified binding constraints returned null.");

        var instanceType = GetConstructionXamlType(instance.GetType());

        if (!instanceType.CanAssignTo(type))
        {
            throw WriterError($"The type '{ConstructionTypeName(type)}' is not assignable from the type '{ConstructionTypeName(instanceType)}'.");
        }

        return instance;
    }

    /// <summary>Selects the transparent or authorized factory runtime for the resolved owner.</summary>
    /// <param name="owner">The resolved factory owner.</param>
    /// <param name="methodName">The unqualified method name.</param>
    /// <param name="arguments">The original invocation arguments.</param>
    /// <param name="qualifiedMethodName">The qualified method name for errors.</param>
    /// <returns>The factory result.</returns>
    private object InvokeFactoryWithAccess(XamlType owner, string methodName, object[] arguments, string qualifiedMethodName)
    {
        if (_settings.AccessLevel is not null && _memberAccessPermissionDenied && !owner.IsPublic)
        {
            return InvokeElevatedFactory(owner.UnderlyingType, methodName, arguments, qualifiedMethodName, _factoryAccessRuntime);
        }

        try
        {
            var method = GetFactoryMethod(owner.UnderlyingType, methodName, arguments, BindingFlags.Public | BindingFlags.Static);
            return method.Invoke(null, arguments);
        }
        catch (Exception error) when (_settings.AccessLevel is not null &&
            Unwrap(error) is MissingMethodException or MethodAccessException)
        {
            if (Unwrap(error) is MethodAccessException)
            {
                _memberAccessPermissionDenied = true;
            }

            EnsureFactoryAccessRuntime();
            return InvokeElevatedFactory(owner.UnderlyingType, methodName, arguments, qualifiedMethodName, _factoryAccessRuntime);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"The invocation of a method '{qualifiedMethodName}' that matches the specified binding constraints threw an exception.", Unwrap(error));
        }
    }

    /// <summary>Reads a member through the transparent or authorized runtime.</summary>
    /// <param name="member">The member being read.</param>
    /// <param name="target">The captured target instance.</param>
    /// <returns>The member value.</returns>
    private object GetMemberWithAccess(XamlMember member, object target) =>
        InvokeMemberWithAccess(member, target, null, false);

    /// <summary>Writes a member through the transparent or authorized runtime.</summary>
    /// <param name="member">The member being written.</param>
    /// <param name="target">The captured target instance.</param>
    /// <param name="value">The captured value.</param>
    private void SetMemberWithAccess(XamlMember member, object target, object value) =>
        _ = InvokeMemberWithAccess(member, target, value, true);

    /// <summary>Selects the transparent or authorized runtime for a member.</summary>
    /// <param name="member">The member being accessed.</param>
    /// <param name="target">The captured target instance.</param>
    /// <param name="value">The captured value for a write.</param>
    /// <param name="write">Whether the member is being written.</param>
    /// <returns>The value read, or null after a write.</returns>
    private object InvokeMemberWithAccess(XamlMember member, object target, object value, bool write)
    {
        if (_settings.AccessLevel is not null && _memberAccessPermissionDenied &&
            !(write ? member.IsWritePublic : member.IsReadPublic) &&
            member.Invoker.GetType() == typeof(Schema.XamlMemberInvoker))
        {
            return InvokeElevatedMember(member, target, value, write, _factoryAccessRuntime);
        }

        try
        {
            if (!write)
            {
                return member.Invoker.GetValue(target);
            }

            member.Invoker.SetValue(target, value);
            return null;
        }
        catch (Exception error) when (_settings.AccessLevel is not null && IsTransparentMemberAccessDenied(error))
        {
            _memberAccessPermissionDenied = true;
            EnsureFactoryAccessRuntime();
            return InvokeElevatedMember(member, target, value, write, _factoryAccessRuntime);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw MemberInvocationError(member, write, Unwrap(error));
        }
    }

    /// <summary>Invokes a bounded, authorized member accessor.</summary>
    /// <param name="member">The member being accessed.</param>
    /// <param name="target">The captured target instance.</param>
    /// <param name="value">The captured value for a write.</param>
    /// <param name="write">Whether the member is being written.</param>
    /// <param name="runtime">The successfully initialized authorized runtime.</param>
    /// <returns>The value read, or null after a write.</returns>
    private object InvokeElevatedMember(XamlMember member, object target, object value, bool write, FactoryAccessRuntime runtime)
    {
        var (accessAssembly, privateAccessType) = runtime;
        try
        {
            var method = GetAuthorizedMemberAccessor(member, write, accessAssembly, privateAccessType);
            if (method.IsStatic)
            {
                return InvokeAuthorizedAttachableAccessor(method, target, value, write);
            }

            ValidateMemberArgument(method.DeclaringType, target);
            if (write)
            {
                ValidateMemberArgument(method.GetParameters()[0].ParameterType, value);
            }

            _ = target.GetType();
            var invoker = MethodInvoker.Create(method);
            return write ? invoker.Invoke(target, value) : invoker.Invoke(target);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw MemberInvocationError(member, write, Unwrap(error));
        }
    }

    /// <summary>Creates the native member invocation error.</summary>
    /// <param name="member">The member being accessed.</param>
    /// <param name="write">Whether the member is being written.</param>
    /// <param name="error">The member invocation failure.</param>
    /// <returns>The wrapped writer error.</returns>
    private XamlObjectWriterException MemberInvocationError(XamlMember member, bool write, Exception error) =>
        WriterError(write ? $"Set property '{member}' threw an exception." : $"Get property '{member}' threw an exception.", error);

    /// <summary>Initializes authorized access only after a transparent invocation needs it.</summary>
    private void EnsureFactoryAccessRuntime()
    {
        if (_factoryAccessRuntime is not null)
        {
            return;
        }

        var assembly = GetFactoryAccessAssembly();
        _factoryAccessRuntime = new(assembly, GetFactoryPrivateAccessType(assembly));
    }

    /// <summary>Invokes a factory with an initialized authorized runtime.</summary>
    /// <param name="owner">The resolved factory owner.</param>
    /// <param name="methodName">The unqualified method name.</param>
    /// <param name="arguments">The original invocation arguments.</param>
    /// <param name="qualifiedMethodName">The qualified method name for errors.</param>
    /// <param name="runtime">The successfully initialized authorized runtime.</param>
    /// <returns>The factory result.</returns>
    private object InvokeElevatedFactory(Type owner, string methodName, object[] arguments, string qualifiedMethodName, FactoryAccessRuntime runtime)
    {
        var (accessAssembly, privateAccessType) = runtime;
        try
        {
            var method = GetAuthorizedFactoryMethod(owner, methodName, arguments, accessAssembly, privateAccessType);
            return InvokeAuthorizedFactoryMethod(method, arguments);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"The invocation of a method '{qualifiedMethodName}' that matches the specified binding constraints threw an exception.", Unwrap(error));
        }
    }

    /// <summary>Gets a schema type or reports that the schema context blocked the CLR type.</summary>
    /// <param name="clrType">The CLR type to resolve.</param>
    /// <returns>The resolved schema type.</returns>
    private XamlType GetConstructionXamlType(Type clrType) =>
        _schemaContext.GetXamlType(clrType)
            ?? throw new InvalidOperationException(
                $"'{_schemaContext.GetType()}' blocked the use of type '{clrType}' in XAML. " +
                $"If you want to load this type, change '{_schemaContext.GetType()}'.GetXamlType to return a non-null value for this type, " +
                "or pass a different value in the schemaContext parameter of the XamlObjectWriter constructor.");

    /// <summary>Loads the explicitly authorized private-access type only when fallback is needed.</summary>
    /// <param name="accessAssembly">The assembly from the configured access level.</param>
    /// <returns>The exact private-access type, or null for an assembly-only grant.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Interoperability",
        "CA1416",
        Justification = "RPF distributes the pinned official Windows implementation on every platform; this XamlAccessLevel getter only returns its stored type name.")]
    private Type GetFactoryPrivateAccessType(Assembly accessAssembly) =>
        _settings.AccessLevel.PrivateAccessToTypeName is { } typeName
            ? RPF.XamlPrivateAccessTypeRegistry.Resolve(accessAssembly, typeName)
            : null;

    /// <summary>Resolves the optional owner of a factory method using the current namespaces.</summary>
    /// <param name="type">The originally declared construction type.</param>
    /// <param name="factoryName">The configured qualified factory expression.</param>
    /// <returns>The resolved owner and unqualified method name.</returns>
    private (XamlType Owner, string Method) ResolveFactoryMethod(XamlType type, string factoryName)
    {
        var colon = factoryName.IndexOf(':');
        var prefix = colon < 0 ? string.Empty : factoryName[..colon];
        var dottedName = colon < 0 ? factoryName : factoryName[(colon + 1)..];
        if ((colon >= 0 && !IsFactoryNameValid(prefix, false)) || !IsFactoryNameValid(dottedName, true))
        {
            var error = new XamlInternalException($"Invalid expression: '{factoryName}'");
            SetExceptionCoordinates(error);
            throw error;
        }

        var dot = dottedName.IndexOf('.');
        return dot < 0
            ? (type, dottedName)
            : ResolveFactoryOwner(prefix, dottedName[..dot], dottedName[(dot + 1)..]);
    }

    /// <summary>Resolves a factory owner after parsing its qualified expression.</summary>
    /// <param name="prefix">The owner's namespace prefix.</param>
    /// <param name="ownerName">The owner's local schema name.</param>
    /// <param name="methodName">The method on the resolved owner.</param>
    /// <returns>The resolved owner and method.</returns>
    private (XamlType Owner, string Method) ResolveFactoryOwner(string prefix, string ownerName, string methodName)
    {
        _ = _namespaces.TryGetValue(prefix, out var xamlNamespace);
        if (xamlNamespace is null)
        {
            throw new XamlParseException($"Prefix '{prefix}' does not map to a namespace.");
        }

        var name = new Schema.XamlTypeName(xamlNamespace, ownerName);
        var owner = _schemaContext.GetXamlType(name);
        if (owner?.IsVisibleTo(GetFactoryAccessAssembly()) != true)
        {
            throw WriterError($"Cannot resolve type '{name}' for method '{methodName}'.");
        }

        return (owner, methodName);
    }

    /// <summary>Loads the optional assembly that authorizes internal factory-owner visibility.</summary>
    /// <returns>The authorized assembly, or null for ordinary public visibility.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Interoperability",
        "CA1416",
        Justification = "RPF distributes the pinned official Windows implementation on every platform; this XamlAccessLevel getter only constructs an AssemblyName.")]
    private Assembly GetFactoryAccessAssembly() => _settings.AccessLevel is null
        ? null
        : _factoryAccessAssembly ??= Assembly.Load(_settings.AccessLevel.AssemblyAccessToAssemblyName);

    /// <summary>Validates the supplied root instance against the requested type.</summary>
    /// <param name="type">The declared root type.</param>
    /// <returns>The compatible root instance.</returns>
    private object ExistingRoot(XamlType type)
    {
        var instance = _settings.RootObjectInstance;
        var actual = GetConstructionXamlType(instance.GetType());
        if (!actual.CanAssignTo(type))
        {
            throw new XamlParseException($"Cannot assign root instance of type '{ConstructionTypeName(actual)}' to type '{ConstructionTypeName(type)}'.");
        }

        return instance;
    }

    /// <summary>Begins initialization using locals captured before callbacks can change the context.</summary>
    /// <param name="frame">The scope active when initialization begins.</param>
    private void BeginInitialization(ObjectFrame frame)
    {
        var instance = frame.Instance;
        var type = frame.Type;
        _initializationRuntime.Initialize(this, type, instance, true);

        SetInstanceBaseUri(type, instance);
        if (ReferenceEquals(instance, ReadRootObjectContext()) &&
            ReadRootObjectContext() is System.Windows.Markup.IComponentConnector connector)
        {
            ConnectComponent(connector, 0, instance);
        }

        OnAfterBeginInit(instance);
    }

    /// <summary>Ends initialization before raising the completion callback.</summary>
    /// <param name="frame">The object finishing initialization.</param>
    private void EndInitialization(ObjectFrame frame)
    {
        var instance = frame.Instance;
        var type = frame.Type;
        _initializationRuntime.Initialize(this, type, instance, false);

        frame.Initialized = true;
        OnAfterEndInit(instance);
    }

    /// <summary>Composes runtime callbacks separately so successful disposal releases their dispatch.</summary>
    private sealed class InitializationRuntime
    {
        /// <summary>The shared live-instance read guarded by the writer context lifetime.</summary>
        private readonly Func<XamlObjectWriter, object> _readCurrentInstance = static writer => writer.Current.Instance;

        /// <summary>The shared direct markup extension callback.</summary>
        private readonly Func<System.Windows.Markup.MarkupExtension, IServiceProvider, object> _provideValue = static (extension, provider) => extension.ProvideValue(provider);

        /// <summary>The shared direct initialization callback.</summary>
        private readonly Action<ISupportInitialize, bool> _initialize = static (instance, begin) =>
        {
            if (begin)
            {
                instance.BeginInit();
            }
            else
            {
                instance.EndInit();
            }
        };

        /// <summary>The shared direct URI assignment callback.</summary>
        private readonly Action<System.Windows.Markup.IUriContext, Uri> _setBaseUri = static (context, baseUri) => context.BaseUri = baseUri;

        /// <summary>The shared direct component connection callback.</summary>
        private readonly Action<System.Windows.Markup.IComponentConnector, int, object> _connect = static (connector, connectionId, instance) => connector.Connect(connectionId, instance);

        /// <summary>Reads the live instance before completion mutates the published result.</summary>
        /// <param name="writer">The writer whose context remains available.</param>
        /// <returns>The current scope instance.</returns>
        internal object ReadCurrentInstance(XamlObjectWriter writer) => _readCurrentInstance(writer);

        /// <summary>Invokes a markup extension while the writer runtime remains available.</summary>
        /// <param name="writer">The writer supplying runtime diagnostics.</param>
        /// <param name="extension">The captured extension being invoked.</param>
        /// <param name="provider">The live service provider.</param>
        /// <returns>The value returned by the extension.</returns>
        internal object ProvideValue(XamlObjectWriter writer, System.Windows.Markup.MarkupExtension extension, IServiceProvider provider)
        {
            try
            {
                return _provideValue(extension, provider);
            }
            catch (Exception error) when (!IsCriticalUriContextError(error))
            {
                throw writer.RuntimeWriterError($"Provide value on '{extension.GetType()}' threw an exception.", error);
            }
        }

        /// <summary>Calls initialization with the native direct-callback exception wrapper.</summary>
        /// <param name="writer">The writer supplying runtime diagnostics.</param>
        /// <param name="type">The captured schema type.</param>
        /// <param name="instance">The captured object instance.</param>
        /// <param name="begin">Whether initialization is beginning.</param>
        internal void Initialize(XamlObjectWriter writer, XamlType type, object instance, bool begin)
        {
            try
            {
                if (instance is ISupportInitialize initialize)
                {
                    _initialize(initialize, begin);
                }
            }
            catch (Exception error) when (!IsCriticalUriContextError(error))
            {
                throw writer.RuntimeWriterError($"Initialization of '{type}' threw an exception.", error);
            }
        }

        /// <summary>Assigns the base URI with runtime callback exception handling.</summary>
        /// <param name="writer">The writer supplying runtime diagnostics.</param>
        /// <param name="type">The captured schema type.</param>
        /// <param name="context">The captured URI-aware instance.</param>
        /// <param name="baseUri">The live context URI.</param>
        internal void SetBaseUri(XamlObjectWriter writer, XamlType type, System.Windows.Markup.IUriContext context, Uri baseUri)
        {
            try
            {
                _setBaseUri(context, baseUri);
            }
            catch (Exception error) when (!IsCriticalUriContextError(error))
            {
                throw writer.RuntimeWriterError($"Add value to dictionary of type '{type}' threw an exception.", error);
            }
        }

        /// <summary>Calls the root connector with runtime callback exception handling.</summary>
        /// <param name="writer">The writer supplying runtime diagnostics.</param>
        /// <param name="connector">The root connector.</param>
        /// <param name="connectionId">The assigned connection identifier.</param>
        /// <param name="instance">The captured connected instance.</param>
        internal void Connect(XamlObjectWriter writer, System.Windows.Markup.IComponentConnector connector, int connectionId, object instance)
        {
            try
            {
                _connect(connector, connectionId, instance);
            }
            catch (Exception error) when (!IsCriticalUriContextError(error))
            {
                throw writer.RuntimeWriterError("Set connectionId threw an exception.", error);
            }
        }
    }

    /// <summary>The assembly and optional private type held by an authorized runtime.</summary>
    /// <param name="Assembly">The assembly granting access.</param>
    /// <param name="PrivateAccessType">The optional private-access host type.</param>
    private sealed record FactoryAccessRuntime(Assembly Assembly, Type PrivateAccessType)
    {
        /// <summary>Gets the converter instances created by this authorized runtime.</summary>
        internal Dictionary<Type, object> ConverterInstances { get; } = new();
    }

    /// <summary>Distinguishes value nodes from completed objects in positional parameter syntax.</summary>
    /// <param name="Value">The unconverted value supplied by a value node.</param>
    private sealed record PositionalArgument(object Value);
}
