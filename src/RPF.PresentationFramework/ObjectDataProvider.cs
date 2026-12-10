// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/ObjectDataProvider.cs.
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace System.Windows.Data;

#nullable disable

/// <summary>Creates an object, or calls a method on an object, to supply the data of a binding source.</summary>
/// <remarks>Construction and method lookup use reflection, as in WPF; <see cref="ObjectType"/> keeps the constructors and public methods of its type when trimming.</remarks>
[Localizability(LocalizationCategory.NeverLocalize)]
public class ObjectDataProvider : DataSourceProvider
{
    /// <summary>The message of the exception that refuses a second kind of source.</summary>
    private const string OnlyOneSourceMessage = "ObjectDataProvider can only be assigned an ObjectType or an ObjectInstance, not both.";

    /// <summary>The message of the error that a query without a source reports.</summary>
    private const string HasNoSourceMessage = "ObjectDataProvider needs either an ObjectType or ObjectInstance.";

    /// <summary>The trace event identifier of a failed construction.</summary>
    private const int CreateFailedEventId = 1;

    /// <summary>The trace event identifier of a failed method call.</summary>
    private const int InvokeFailedEventId = 2;

    /// <summary>The trace event identifier of a query without a source.</summary>
    private const int NoSourceEventId = 3;

    /// <summary>The binding flags that WPF passes to <see cref="Type.InvokeMember(string, BindingFlags, Binder, object, object[], CultureInfo)"/>.</summary>
    private const BindingFlags InvokeMethodFlags =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.InvokeMethod | BindingFlags.FlattenHierarchy | BindingFlags.OptionalParamBinding;

    /// <summary>The members of the object type that construction and method calls reach.</summary>
    private const DynamicallyAccessedMemberTypes ObjectTypeMembers =
        DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors |
        DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods |
        DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields |
        DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties;

    /// <summary>Holds the constructor arguments.</summary>
    private readonly ObjectDataProviderParameters _constructorParameters;

    /// <summary>Holds the method arguments.</summary>
    private readonly ObjectDataProviderParameters _methodParameters;

    /// <summary>Handles the data change of the provider that is used as the object instance.</summary>
    private readonly EventHandler _sourceDataChangedHandler;

    /// <summary>Stores the type of the object instance.</summary>
    [DynamicallyAccessedMembers(ObjectTypeMembers)]
    private Type _objectType;

    /// <summary>Stores the effective object instance.</summary>
    private object _objectInstance;

    /// <summary>Stores the provider whose data is the object instance, if one was assigned.</summary>
    private DataSourceProvider _instanceProvider;

    /// <summary>Stores which kind of source the user assigned.</summary>
    private SourceMode _mode;

    /// <summary>Stores whether the object must be created again, which is true after the type or the constructor arguments changed.</summary>
    private bool _needNewInstance = true;

    /// <summary>Initializes a new instance of the <see cref="ObjectDataProvider"/> class.</summary>
    public ObjectDataProvider()
    {
        _constructorParameters = new(OnParametersChanged);
        _methodParameters = new(OnParametersChanged);
        _sourceDataChangedHandler = OnSourceDataChanged;
    }

    /// <summary>Identifies which kind of source the user assigned.</summary>
    private enum SourceMode
    {
        /// <summary>Either an object type or an object instance can be assigned.</summary>
        NoSource,

        /// <summary>Only the object type can be assigned.</summary>
        FromType,

        /// <summary>Only the object instance can be assigned.</summary>
        FromInstance,
    }

    /// <summary>Gets or sets the type to create for the object instance.</summary>
    /// <exception cref="InvalidOperationException">An object instance was assigned.</exception>
    [DynamicallyAccessedMembers(ObjectTypeMembers)]
    public Type ObjectType
    {
        get => _objectType;
        set
        {
            if (_mode == SourceMode.FromInstance)
            {
                throw new InvalidOperationException(OnlyOneSourceMessage);
            }

            _mode = value is null ? SourceMode.NoSource : SourceMode.FromType;
            _constructorParameters.SetReadOnly(false);
            _needNewInstance = SetObjectType(value);
            if (!_needNewInstance)
            {
                return;
            }

            RefreshUnlessDeferred();
        }
    }

    /// <summary>Gets or sets the object, or the provider whose data is the object, that the method is called on.</summary>
    /// <exception cref="InvalidOperationException">An object type was assigned.</exception>
    public object ObjectInstance
    {
        get => _instanceProvider ?? _objectInstance;
        set => AssignObjectInstance(value);
    }

    /// <summary>Gets or sets the name of the method to call.</summary>
    [DefaultValue(null)]
    public string MethodName
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(MethodName)));
            RefreshUnlessDeferred();
        }
    }

    /// <summary>Gets the arguments of the constructor.</summary>
    public IList ConstructorParameters => _constructorParameters;

    /// <summary>Gets the arguments of the method.</summary>
    public IList MethodParameters => _methodParameters;

    /// <summary>Gets or sets a value that indicates whether the query runs on a thread-pool thread.</summary>
    [DefaultValue(false)]
    public bool IsAsynchronous
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(IsAsynchronous)));
        }
    }

    /// <summary>Determines whether the object type should be serialized.</summary>
    /// <returns>Whether the user assigned an object type.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeObjectType() => _mode == SourceMode.FromType && ObjectType is not null;

    /// <summary>Determines whether the object instance should be serialized.</summary>
    /// <returns>Whether the user assigned an object instance.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeObjectInstance() => _mode == SourceMode.FromInstance && ObjectInstance is not null;

    /// <summary>Determines whether the constructor parameters should be serialized.</summary>
    /// <returns>Whether an object type is assigned and has constructor arguments.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeConstructorParameters() => _mode == SourceMode.FromType && _constructorParameters.Count > 0;

    /// <summary>Determines whether the method parameters should be serialized.</summary>
    /// <returns>Whether at least one method argument is present.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeMethodParameters() => _methodParameters.Count > 0;

    /// <summary>Starts the query, on a thread-pool thread when <see cref="IsAsynchronous"/> is set.</summary>
    protected override void BeginQuery()
    {
        if (IsAsynchronous)
        {
            _ = ThreadPool.QueueUserWorkItem(static provider => provider.QueryWorker(), this, false);
        }
        else
        {
            QueryWorker();
        }
    }

    /// <summary>Determines whether an exception must not be turned into a query error.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether the exception is critical.</returns>
    private static bool IsCritical(Exception exception) =>
        exception is OutOfMemoryException or StackOverflowException or System.Security.SecurityException;

    /// <summary>Determines whether an exception from a method call is one that WPF reports through the trace and the error without rethrowing.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether the exception is a known failure.</returns>
    private static bool IsKnownInvokeFailure(Exception exception) =>
        exception is ArgumentException or MethodAccessException or MissingMethodException or TargetException or AmbiguousMatchException;

    /// <summary>Determines whether an exception from a construction is one that WPF reports through the trace and the error without rethrowing.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether the exception is a known failure.</returns>
    private static bool IsKnownCreateFailure(Exception exception) =>
        exception is ArgumentException or System.Runtime.InteropServices.COMException or MissingMethodException;

    /// <summary>Writes an error to the data binding trace source.</summary>
    /// <param name="eventId">The identifier of the event.</param>
    /// <param name="message">The message.</param>
    private static void TraceError(int eventId, string message) =>
        PresentationTraceSources.DataBindingSource.TraceEvent(TraceEventType.Error, eventId, message);

    /// <summary>Stops listening to the previous provider and starts listening to the new one, if the value is a provider.</summary>
    /// <param name="value">The assigned value.</param>
    /// <returns>The data of the provider, or the value when it is not a provider.</returns>
    private object TryInstanceProvider(object value)
    {
        if (_instanceProvider is not null)
        {
            _instanceProvider.DataChanged -= _sourceDataChangedHandler;
        }

        _instanceProvider = value as DataSourceProvider;
        if (_instanceProvider is null)
        {
            return value;
        }

        _instanceProvider.DataChanged += _sourceDataChangedHandler;
        return _instanceProvider.Data;
    }

    /// <summary>Stores the object instance and the type of it, and raises the change notification.</summary>
    /// <param name="value">The new object instance.</param>
    /// <returns>Whether the object instance changed.</returns>
    private bool SetObjectInstance(object value)
    {
        if (ReferenceEquals(_objectInstance, value))
        {
            return false;
        }

        _objectInstance = value;
        if (value is not null && RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            _ = SetObjectType(value.GetType());
        }
        else
        {
            _ = SetObjectType(null);
        }

        OnPropertyChanged(new(nameof(ObjectInstance)));
        return true;
    }

    /// <summary>Stores the object type and raises the change notification.</summary>
    /// <param name="newType">The new object type.</param>
    /// <returns>Whether the object type changed.</returns>
    private bool SetObjectType([DynamicallyAccessedMembers(ObjectTypeMembers)] Type newType)
    {
        if (_objectType == newType)
        {
            return false;
        }

        _objectType = newType;
        OnPropertyChanged(new(nameof(ObjectType)));
        return true;
    }

    /// <summary>Runs the query and reports its result to the provider.</summary>
    private void QueryWorker()
    {
        object data = null;
        Exception error = null;
        if (_mode == SourceMode.NoSource || (_objectType is null && _objectInstance is null))
        {
            TraceError(NoSourceEventId, HasNoSourceMessage);
            error = new InvalidOperationException(HasNoSourceMessage);
        }
        else
        {
            data = QueryObject(out error);
        }

        OnQueryFinished(data, error, null, null);
    }

    /// <summary>Creates the object when needed, then publishes it or the result of the method.</summary>
    /// <param name="error">Receives the failure of the method call, or of the construction when the method call failed too.</param>
    /// <returns>The data.</returns>
    private object QueryObject(out Exception error)
    {
        error = null;
        Exception creationError = null;
        if (_needNewInstance && _mode == SourceMode.FromType)
        {
            if (_objectType.GetConstructors().Length != 0)
            {
                _objectInstance = CreateObjectInstance(out creationError);
            }

            _needNewInstance = false;
        }

        if (string.IsNullOrEmpty(MethodName))
        {
            return _objectInstance;
        }

        var data = InvokeMethodOnInstance(out error);
        if (error is not null && creationError is not null)
        {
            error = creationError;
        }

        return data;
    }

    /// <summary>Creates the object with the constructor that best matches the constructor arguments.</summary>
    /// <param name="error">Receives the failure, or null.</param>
    /// <returns>The new object, or null when the construction failed.</returns>
    private object CreateObjectInstance(out Exception error)
    {
        object instance = null;
        error = null;
        var known = false;
        try
        {
            var parameters = new object[_constructorParameters.Count];
            _constructorParameters.CopyTo(parameters, 0);
            instance = Activator.CreateInstance(_objectType, 0, null, parameters, CultureInfo.InvariantCulture);
            OnPropertyChanged(new(nameof(ObjectInstance)));
        }
        catch (Exception exception) when (!IsCritical(exception))
        {
            error = exception;
            known = IsKnownCreateFailure(exception);
        }

        if (error is not null)
        {
            TraceError(CreateFailedEventId, $"Cannot create an object of type '{_objectType.Name}': {error.Message}");
            if (!IsAsynchronous && !known)
            {
                ExceptionDispatchInfo.Throw(error);
            }
        }

        return instance;
    }

    /// <summary>Reports that a method cannot be called on an object instance, because its type is unknown while reflection discovery is disabled.</summary>
    /// <param name="error">Receives the failure.</param>
    /// <returns>Null, as no method was called.</returns>
    private object ReportInstanceReflectionRequired(out Exception error)
    {
        error = new NotSupportedException(
            $"Cannot call method '{MethodName}' on an object instance: it needs RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled, " +
            "because the type of an instance cannot be preserved for trimming.");
        TraceError(InvokeFailedEventId, error.Message);
        if (!IsAsynchronous)
        {
            ExceptionDispatchInfo.Throw(error);
        }

        return null;
    }

    /// <summary>Calls the method with the method arguments, using the same binding rules as WPF.</summary>
    /// <param name="error">Receives the failure, or null.</param>
    /// <returns>The result of the method, or null when the call failed.</returns>
    private object InvokeMethodOnInstance(out Exception error)
    {
        object data = null;
        error = null;
        if (_objectType is null)
        {
            return ReportInstanceReflectionRequired(out error);
        }

        var known = false;
        var parameters = new object[_methodParameters.Count];
        _methodParameters.CopyTo(parameters, 0);
        try
        {
            data = _objectType.InvokeMember(MethodName, InvokeMethodFlags, null, _objectInstance, parameters, CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (!IsCritical(exception))
        {
            error = exception;
            known = IsKnownInvokeFailure(exception);
        }

        if (error is not null)
        {
            TraceError(InvokeFailedEventId, $"Cannot call method '{MethodName}' of type '{_objectType.Name}': {error.Message}");
            if (!IsAsynchronous && !known)
            {
                ExceptionDispatchInfo.Throw(error);
            }
        }

        return data;
    }

    /// <summary>Refreshes after an argument collection changed, and creates the object again when the constructor arguments changed.</summary>
    /// <param name="sender">The collection that changed.</param>
    private void OnParametersChanged(ObjectDataProviderParameters sender)
    {
        if (ReferenceEquals(sender, _constructorParameters))
        {
            _needNewInstance = true;
        }

        RefreshUnlessDeferred();
    }

    /// <summary>Uses the new data of the provider that is the object instance.</summary>
    /// <param name="sender">The provider.</param>
    /// <param name="args">The event data.</param>
    private void OnSourceDataChanged(object sender, EventArgs args)
    {
        if (!SetObjectInstance(_instanceProvider.Data))
        {
            return;
        }

        RefreshUnlessDeferred();
    }

    /// <summary>Assigns the object instance, or the provider whose data is the object instance.</summary>
    /// <param name="value">The assigned value.</param>
    /// <exception cref="InvalidOperationException">An object type was assigned.</exception>
    private void AssignObjectInstance(object value)
    {
        if (_mode == SourceMode.FromType)
        {
            throw new InvalidOperationException(OnlyOneSourceMessage);
        }

        _mode = value is null ? SourceMode.NoSource : SourceMode.FromInstance;
        if (ReferenceEquals(ObjectInstance, value))
        {
            return;
        }

        _constructorParameters.SetReadOnly(value is not null);
        if (value is not null)
        {
            _constructorParameters.ClearInternal();
        }

        if (!SetObjectInstance(TryInstanceProvider(value)))
        {
            return;
        }

        RefreshUnlessDeferred();
    }

    /// <summary>Refreshes the provider unless the refresh is deferred.</summary>
    private void RefreshUnlessDeferred()
    {
        if (IsRefreshDeferred)
        {
            return;
        }

        Refresh();
    }
}

#nullable restore
