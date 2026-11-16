// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Threading;

namespace System.Windows.Data;

#nullable disable

/// <summary>Creates an object, or calls a method on an object, to supply the data of a binding source.</summary>
/// <remarks>Method lookup and construction use reflection, so this provider is not Native AOT compatible.</remarks>
public class ObjectDataProvider : DataSourceProvider
{
    /// <summary>Stores the constructor arguments used when the provider creates the object.</summary>
    private readonly ObservableCollection<object> _constructorParameters = new();

    /// <summary>Stores the arguments passed to the method.</summary>
    private readonly ObservableCollection<object> _methodParameters = new();

    /// <summary>Stores the object the method is called on.</summary>
    private object _objectInstance;

    /// <summary>Stores the type the provider creates when no object instance is set.</summary>
    private Type _objectType;

    /// <summary>Stores the method to call, or null to publish the object itself.</summary>
    private string _methodName;

    /// <summary>Stores whether the query runs on a thread-pool thread.</summary>
    private bool _isAsynchronous;

    /// <summary>Gets the arguments used to construct the object when <see cref="ObjectType"/> is used.</summary>
    public IList ConstructorParameters => _constructorParameters;

    /// <summary>Gets or sets a value that indicates whether the query runs asynchronously.</summary>
    [DefaultValue(false)]
    public bool IsAsynchronous
    {
        get => _isAsynchronous;
        set
        {
            if (_isAsynchronous == value)
            {
                return;
            }

            _isAsynchronous = value;
            OnPropertyChanged(new(nameof(IsAsynchronous)));
        }
    }

    /// <summary>Gets or sets the name of the method to call.</summary>
    [DefaultValue(null)]
    public string MethodName
    {
        get => _methodName;
        set
        {
            if (_methodName == value)
            {
                return;
            }

            _methodName = value;
            OnPropertyChanged(new(nameof(MethodName)));
        }
    }

    /// <summary>Gets the arguments passed to the method.</summary>
    public IList MethodParameters => _methodParameters;

    /// <summary>Gets or sets the object the method is called on.</summary>
    public object ObjectInstance
    {
        get => _objectInstance;
        set
        {
            if (ReferenceEquals(_objectInstance, value))
            {
                return;
            }

            _objectInstance = value;
            OnPropertyChanged(new(nameof(ObjectInstance)));
        }
    }

    /// <summary>Gets or sets the type the provider creates when no object instance is set.</summary>
    public Type ObjectType
    {
        get => _objectType;
        set
        {
            if (_objectType == value)
            {
                return;
            }

            _objectType = value;
            OnPropertyChanged(new(nameof(ObjectType)));
        }
    }

    /// <summary>Determines whether the constructor parameters should be serialized.</summary>
    /// <returns>Whether at least one constructor parameter is present.</returns>
    public bool ShouldSerializeConstructorParameters() => _constructorParameters.Count > 0;

    /// <summary>Determines whether the method parameters should be serialized.</summary>
    /// <returns>Whether at least one method parameter is present.</returns>
    public bool ShouldSerializeMethodParameters() => _methodParameters.Count > 0;

    /// <summary>Determines whether the object instance should be serialized.</summary>
    /// <returns>Whether an object instance is set.</returns>
    public bool ShouldSerializeObjectInstance() => _objectInstance is not null;

    /// <summary>Determines whether the object type should be serialized.</summary>
    /// <returns>Whether an object type is set.</returns>
    public bool ShouldSerializeObjectType() => _objectType is not null;

    /// <summary>Starts the query with the current settings.</summary>
    protected override void BeginQuery()
    {
        var query = new QuerySnapshot(_objectInstance, _objectType, _methodName, CopyOf(_constructorParameters), CopyOf(_methodParameters));
        if (_isAsynchronous)
        {
            _ = ThreadPool.QueueUserWorkItem(PublishQuery, (this, query), false);
            return;
        }

        var result = Execute(query);
        OnQueryFinished(result.Data, result.Error, null, null);
    }

    /// <summary>Copies a parameter collection so that a query is unaffected by later changes.</summary>
    /// <param name="parameters">The parameters to copy.</param>
    /// <returns>The copied parameters.</returns>
    private static object[] CopyOf(IList parameters)
    {
        var copy = new object[parameters.Count];
        for (var index = 0; index < copy.Length; index++)
        {
            copy[index] = parameters[index];
        }

        return copy;
    }

    /// <summary>Runs a query on a thread-pool thread and publishes its result through the provider.</summary>
    /// <param name="state">The provider and the settings captured when the query started.</param>
    private static void PublishQuery((ObjectDataProvider Provider, QuerySnapshot Snapshot) state)
    {
        var result = Execute(state.Snapshot);
        state.Provider.OnQueryFinished(result.Data, result.Error, null, null);
    }

    /// <summary>Runs a query and captures its result or error. Failures are published through Error, as WPF does.</summary>
    /// <param name="query">The settings captured when the query started.</param>
    /// <returns>The query result.</returns>
    private static QueryResult Execute(QuerySnapshot query)
    {
        try
        {
            var target = query.Instance ?? (query.Type is null ? null : CreateInstance(query.Type, query.ConstructorArguments));
            if (string.IsNullOrEmpty(query.MethodName))
            {
                return new(target, null);
            }

            if (target is null)
            {
                return new(null, null);
            }

            var method = FindMethod(target.GetType(), query.MethodName, query.MethodArguments)
                ?? throw new MissingMethodException(target.GetType().FullName, query.MethodName);
            return new(method.Invoke(method.IsStatic ? null : target, query.MethodArguments), null);
        }
        catch (TargetInvocationException exception)
        {
            return new(null, exception.InnerException ?? exception);
        }
        catch (Exception exception)
        {
            return new(null, exception);
        }
    }

    /// <summary>Creates an object with the public constructor that accepts the arguments.</summary>
    /// <param name="type">The type to create.</param>
    /// <param name="arguments">The constructor arguments.</param>
    /// <returns>The new object.</returns>
    private static object CreateInstance(Type type, object[] arguments)
    {
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        for (var index = 0; index < constructors.Length; index++)
        {
            var constructor = constructors[index];
            var parameters = constructor.GetParameters();
            if (parameters.Length == arguments.Length && ArgumentsMatch(parameters, arguments))
            {
                return constructor.Invoke(arguments);
            }
        }

        throw new MissingMethodException(type.FullName, ".ctor");
    }

    /// <summary>Finds a public method by name whose parameters accept the arguments.</summary>
    /// <param name="type">The type that declares the method.</param>
    /// <param name="name">The method name.</param>
    /// <param name="arguments">The method arguments.</param>
    /// <returns>The method, or null when none matches.</returns>
    private static MethodInfo FindMethod(Type type, string name, object[] arguments)
    {
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
        for (var index = 0; index < methods.Length; index++)
        {
            var method = methods[index];
            var parameters = method.GetParameters();
            if (method.Name == name && parameters.Length == arguments.Length && ArgumentsMatch(parameters, arguments))
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Checks that each argument can be passed to its parameter.</summary>
    /// <param name="parameters">The parameters.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>Whether every argument matches its parameter.</returns>
    private static bool ArgumentsMatch(ParameterInfo[] parameters, object[] arguments)
    {
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameterType = parameters[index].ParameterType;
            var argument = arguments[index];
            if (argument is null)
            {
                if (parameterType.IsValueType && Nullable.GetUnderlyingType(parameterType) is null)
                {
                    return false;
                }
            }
            else if (!parameterType.IsInstanceOfType(argument))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Carries the outcome of one query.</summary>
    /// <param name="Data">The value the query produced.</param>
    /// <param name="Error">The failure, or null.</param>
    private readonly record struct QueryResult(object Data, Exception Error);

    /// <summary>Captures the settings of one query.</summary>
    /// <param name="Instance">The object the method is called on.</param>
    /// <param name="Type">The type to create when no instance is set.</param>
    /// <param name="MethodName">The method name.</param>
    /// <param name="ConstructorArguments">The constructor arguments.</param>
    /// <param name="MethodArguments">The method arguments.</param>
    private sealed record QuerySnapshot(object Instance, Type Type, string MethodName, object[] ConstructorArguments, object[] MethodArguments);
}

#nullable restore
