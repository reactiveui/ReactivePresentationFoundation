// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Compares <see cref="ObjectDataProvider"/> with PresentationFramework ObjectDataProvider.cs of dotnet/wpf v11.0.0.</summary>
[NotInParallel]
public sealed class ObjectDataProviderParityTests
{
    /// <summary>The message of the exception that WPF throws when both kinds of source are assigned.</summary>
    private const string OnlyOneSource = "ObjectDataProvider can only be assigned an ObjectType or an ObjectInstance, not both.";

    /// <summary>The message of the error that a query without a source reports.</summary>
    private const string HasNoSource = "ObjectDataProvider needs either an ObjectType or ObjectInstance.";

    /// <summary>The message of the exception that a read-only parameter collection throws.</summary>
    private const string ParametersNotInUse = "ConstructorParameters cannot be changed because ObjectDataProvider is using user-assigned ObjectInstance.";

    /// <summary>The name that a widget has when no name is given.</summary>
    private const string DefaultName = "default";

    /// <summary>The name that the constructor parameters give to a created widget.</summary>
    private const string CreatedName = "named";

    /// <summary>The number of notifications that two assignments of IsAsynchronous raise.</summary>
    private const int TwoNotifications = 2;

    /// <summary>The method that returns the name of a widget.</summary>
    private const string GetNameMethod = nameof(Widget.GetName);

    /// <summary>The finite wait for a background query, in milliseconds.</summary>
    private const int WaitMilliseconds = 10_000;

    /// <summary>The pause between two checks of a background query, in milliseconds.</summary>
    private const int PauseMilliseconds = 5;

    /// <summary>The value that the widening test passes as an integer.</summary>
    private const int WideningInput = 3;

    /// <summary>The value that the widening test expects.</summary>
    private const double WideningResult = 6.0;

    /// <summary>ObjectType after ObjectInstance and ObjectInstance after ObjectType throw until the other is cleared (ObjectDataProvider.ObjectType and ObjectInstance setters).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ObjectTypeAndObjectInstanceAreMutuallyExclusive()
    {
        var withInstance = new ObjectDataProvider { ObjectInstance = new Widget() };
        var withType = new ObjectDataProvider { ObjectType = typeof(Widget) };

        var typeAfterInstance = Capture(() => withInstance.ObjectType = typeof(Widget));
        var instanceAfterType = Capture(() => withType.ObjectInstance = new Widget());
        withInstance.ObjectInstance = null;
        withInstance.ObjectType = typeof(Widget);
        withType.ObjectType = null;
        withType.ObjectInstance = new Widget();

        await Assert.That(typeAfterInstance).IsTypeOf<InvalidOperationException>();
        await Assert.That(typeAfterInstance!.Message).IsEqualTo(OnlyOneSource);
        await Assert.That(instanceAfterType).IsTypeOf<InvalidOperationException>();
        await Assert.That(instanceAfterType!.Message).IsEqualTo(OnlyOneSource);
        await Assert.That(withInstance.ShouldSerializeObjectType()).IsTrue();
        await Assert.That(withType.ShouldSerializeObjectInstance()).IsTrue();
    }

    /// <summary>Assigning an object instance sets ObjectType to its type, and clearing it clears the type (SetObjectInstance).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ObjectInstanceSetsTheObjectType()
    {
        var provider = new ObjectDataProvider { ObjectInstance = new Widget() };
        var assigned = provider.ObjectType;

        provider.ObjectInstance = null;

        await Assert.That(assigned).IsEqualTo(typeof(Widget));
        await Assert.That(provider.ObjectType).IsNull();
    }

    /// <summary>The object is created once and kept until the type or the constructor parameters change (_needNewInstance).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InstanceIsCreatedOnceAndKeptUntilTheSourceChanges()
    {
        var provider = new ObjectDataProvider { ObjectType = typeof(Widget) };
        provider.Refresh();
        var first = provider.Data;
        provider.Refresh();
        var second = provider.Data;
        provider.MethodName = GetNameMethod;
        var afterMethod = provider.ObjectInstance;
        _ = provider.ConstructorParameters.Add(CreatedName);
        var created = provider.ObjectInstance as Widget;

        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(afterMethod).IsSameReferenceAs(first);
        await Assert.That(created).IsNotSameReferenceAs(first);
        await Assert.That(created!.Name).IsEqualTo(CreatedName);
        await Assert.That(provider.Data).IsEqualTo(CreatedName);
    }

    /// <summary>MethodName and MethodParameters changes refresh unless the refresh is deferred (MethodName setter, OnParametersChanged).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MethodNameAndParameterChangesRefreshUnlessDeferred()
    {
        var provider = new ObjectDataProvider { ObjectInstance = new Widget() };
        var changes = 0;
        provider.DataChanged += (_, _) => changes++;

        provider.MethodName = nameof(Widget.Echo);
        var afterMethod = changes;
        _ = provider.MethodParameters.Add("a");
        var afterAdd = changes;
        provider.MethodParameters[0] = "b";
        var afterReplace = changes;
        var dataAfterReplace = provider.Data;
        using (provider.DeferRefresh())
        {
            provider.MethodParameters.Clear();
            provider.MethodName = GetNameMethod;
        }

        await Assert.That(afterMethod).IsGreaterThan(0);
        await Assert.That(afterAdd).IsGreaterThan(afterMethod);
        await Assert.That(afterReplace).IsGreaterThan(afterAdd);
        await Assert.That(dataAfterReplace).IsEqualTo("b");
        await Assert.That(changes).IsEqualTo(afterReplace + 1);
        await Assert.That(provider.Data).IsEqualTo(DefaultName);
    }

    /// <summary>The constructor parameters are cleared and read-only while an instance is assigned (ParameterCollection).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorParametersAreReadOnlyWhileAnInstanceIsAssigned()
    {
        var provider = new ObjectDataProvider();
        _ = provider.ConstructorParameters.Add("before");

        provider.ObjectInstance = new Widget();
        var cleared = provider.ConstructorParameters.Count;
        var readOnly = provider.ConstructorParameters.IsReadOnly;
        var failure = Capture(() => provider.ConstructorParameters.Add("after"));
        provider.ObjectInstance = null;
        _ = provider.ConstructorParameters.Add("again");

        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(readOnly).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo(ParametersNotInUse);
        await Assert.That(provider.ConstructorParameters.IsReadOnly).IsFalse();
        await Assert.That(provider.ConstructorParameters.Count).IsEqualTo(1);
    }

    /// <summary>A provider assigned to ObjectInstance supplies its data, and each data change refreshes (TryInstanceProvider, OnSourceDataChanged).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ProviderAsObjectInstanceChainsItsData()
    {
        var source = new PublishingProvider();
        var provider = new ObjectDataProvider { ObjectInstance = source, MethodName = GetNameMethod };

        var instanceIsProvider = ReferenceEquals(provider.ObjectInstance, source);
        source.Publish(new Widget("one"));
        var first = provider.Data;
        var typeAfterData = provider.ObjectType;
        source.Publish(new Widget("two"));
        var second = provider.Data;
        provider.ObjectInstance = new Widget("direct");
        source.Publish(new Widget("ignored"));

        await Assert.That(instanceIsProvider).IsTrue();
        await Assert.That(first).IsEqualTo("one");
        await Assert.That(typeAfterData).IsEqualTo(typeof(Widget));
        await Assert.That(second).IsEqualTo("two");
        await Assert.That(provider.Data).IsEqualTo("direct");
    }

    /// <summary>The property changes of ObjectType, ObjectInstance, MethodName and IsAsynchronous are raised.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PropertyChangesAreRaised()
    {
        var provider = new ObjectDataProvider { IsAsynchronous = false };
        List<string?> names = [];
        ((INotifyPropertyChanged)provider).PropertyChanged += (_, e) => names.Add(e.PropertyName);

        provider.ObjectType = typeof(Widget);
        provider.MethodName = GetNameMethod;
        provider.IsAsynchronous = true;
        provider.IsAsynchronous = false;

        await Assert.That(names).Contains(nameof(ObjectDataProvider.ObjectType));
        await Assert.That(names).Contains(nameof(ObjectDataProvider.ObjectInstance));
        await Assert.That(names).Contains(nameof(ObjectDataProvider.MethodName));
        await Assert.That(names.FindAll(static name => name == nameof(ObjectDataProvider.IsAsynchronous)).Count).IsEqualTo(TwoNotifications);
    }

    /// <summary>A query without a source reports an error and publishes no data (QueryWorker).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task QueryWithoutASourceReportsAnError()
    {
        var provider = new ObjectDataProvider();

        provider.Refresh();

        await Assert.That(provider.Data).IsNull();
        await Assert.That(provider.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(provider.Error!.Message).IsEqualTo(HasNoSource);
    }

    /// <summary>A constructor that throws reaches the caller of a synchronous provider (CreateObjectInstance).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorFailureOfASynchronousProviderReachesTheCaller()
    {
        var provider = new ObjectDataProvider { IsInitialLoadEnabled = false, ObjectType = typeof(Widget) };
        _ = provider.ConstructorParameters.Add(string.Empty);

        await Assert.That(() => provider.Refresh()).Throws<TargetInvocationException>();
    }

    /// <summary>An asynchronous provider runs the method on another thread and publishes on the owner dispatcher (BeginQuery).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AsynchronousQueryRunsOnTheThreadPoolAndPublishesOnTheDispatcher()
    {
        var owner = Environment.CurrentManagedThreadId;
        var provider = new ObjectDataProvider { IsInitialLoadEnabled = false, IsAsynchronous = true, ObjectInstance = new Widget(), MethodName = nameof(Widget.ThreadId) };
        var publishedOn = 0;
        provider.DataChanged += (_, _) => publishedOn = Environment.CurrentManagedThreadId;

        provider.Refresh();
        var beforePump = provider.Data;
        var completed = PumpUntil(() => provider.Data is not null);

        await Assert.That(beforePump).IsNull();
        await Assert.That(completed).IsTrue();
        await Assert.That((int)provider.Data!).IsNotEqualTo(owner);
        await Assert.That(publishedOn).IsEqualTo(owner);
    }

    /// <summary>An asynchronous provider passes the exception of the method to Error instead of throwing (InvokeMethodOnInstance).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AsynchronousMethodFailureLandsInError()
    {
        var provider = new ObjectDataProvider { IsInitialLoadEnabled = false, IsAsynchronous = true, ObjectInstance = new Widget(), MethodName = nameof(Widget.Fail) };

        provider.Refresh();
        var completed = PumpUntil(() => provider.Error is not null);

        await Assert.That(completed).IsTrue();
        await Assert.That(provider.Error).IsTypeOf<TargetInvocationException>();
        await Assert.That(provider.Error!.InnerException).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>The method is found with the default binder: optional parameters, numeric widening and inherited statics (InvokeMember flags).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MethodsAreBoundLikeInvokeMember()
    {
        var optional = new ObjectDataProvider { ObjectInstance = new Widget(), MethodName = nameof(Widget.Optional) };
        _ = optional.MethodParameters.Add("first");
        var widening = new ObjectDataProvider { ObjectInstance = new Widget(), MethodName = nameof(Widget.Twice) };
        _ = widening.MethodParameters.Add(WideningInput);
        var inherited = new ObjectDataProvider { ObjectType = typeof(Derived), MethodName = nameof(Base.BaseStatic) };
        var staticOnly = new ObjectDataProvider { ObjectType = typeof(StaticOnly), MethodName = nameof(StaticOnly.Hello) };

        optional.Refresh();
        widening.Refresh();
        inherited.Refresh();
        staticOnly.Refresh();
        var derivedTag = new Derived().Tag;

        await Assert.That(optional.Data).IsEqualTo("first-optional");
        await Assert.That(widening.Data).IsEqualTo(WideningResult);
        await Assert.That(inherited.Data).IsEqualTo(nameof(Base));
        await Assert.That(staticOnly.Data).IsEqualTo(nameof(StaticOnly));
        await Assert.That(staticOnly.Error).IsNull();
        await Assert.That(derivedTag).IsEqualTo(nameof(Derived));
    }

    /// <summary>ShouldSerialize methods follow the source mode (ShouldSerializeObjectType and the other ShouldSerialize methods).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ShouldSerializeFollowsTheSourceMode()
    {
        var fromType = new ObjectDataProvider { ObjectType = typeof(Widget) };
        _ = fromType.ConstructorParameters.Add("x");
        var fromInstance = new ObjectDataProvider { ObjectInstance = new Widget() };

        await Assert.That(fromType.ShouldSerializeObjectType()).IsTrue();
        await Assert.That(fromType.ShouldSerializeObjectInstance()).IsFalse();
        await Assert.That(fromType.ShouldSerializeConstructorParameters()).IsTrue();
        await Assert.That(fromInstance.ShouldSerializeObjectType()).IsFalse();
        await Assert.That(fromInstance.ShouldSerializeObjectInstance()).IsTrue();
        await Assert.That(fromInstance.ShouldSerializeConstructorParameters()).IsFalse();
    }

    /// <summary>Gets the name of a type, which keeps the test methods from being constant.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private static string NameOf(Type type) => type.Name;

    /// <summary>Runs an action and returns the exception it throws.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Pumps the dispatcher of the current thread until a condition holds.</summary>
    /// <param name="done">The condition.</param>
    /// <returns>Whether the condition held before the wait ended.</returns>
    private static bool PumpUntil(Func<bool> done)
    {
        var deadline = Environment.TickCount64 + WaitMilliseconds;
        while (!done() && Environment.TickCount64 < deadline)
        {
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            Thread.Sleep(PauseMilliseconds);
        }

        return done();
    }

    /// <summary>A class that has only static methods and no constructor.</summary>
    private static class StaticOnly
    {
        /// <summary>Returns the name of the class.</summary>
        /// <returns>The name.</returns>
        public static string Hello() => NameOf(typeof(StaticOnly));
    }

    /// <summary>The base class of the inherited static method.</summary>
    private class Base
    {
        /// <summary>Gets the name of the runtime class.</summary>
        public string Tag => GetType().Name;

        /// <summary>Returns the name of the base class.</summary>
        /// <returns>The name.</returns>
        public static string BaseStatic() => NameOf(typeof(Base));
    }

    /// <summary>Inherits a static method.</summary>
    private sealed class Derived : Base;

    /// <summary>The object that the queries create and call.</summary>
    private sealed class Widget
    {
        /// <summary>Initializes a new instance of the <see cref="Widget"/> class with the default name.</summary>
        public Widget()
            : this(DefaultName)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="Widget"/> class.</summary>
        /// <param name="name">The name.</param>
        public Widget(string name)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            Name = name;
        }

        /// <summary>Gets the name.</summary>
        public string Name { get; }

        /// <summary>Returns the name.</summary>
        /// <returns>The name.</returns>
        public string GetName() => Name;

        /// <summary>Returns the value passed to it.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The same value.</returns>
        public string Echo(string value) => value;

        /// <summary>Appends a suffix that has a default.</summary>
        /// <param name="value">The value.</param>
        /// <param name="suffix">The suffix.</param>
        /// <returns>The joined text.</returns>
        public string Optional(string value, string suffix = "optional") => $"{value}-{suffix}";

        /// <summary>Doubles a number.</summary>
        /// <param name="value">The number.</param>
        /// <returns>The doubled number.</returns>
        public double Twice(double value) => value + value;

        /// <summary>Returns the identifier of the calling thread.</summary>
        /// <returns>The identifier.</returns>
        public int ThreadId() => Environment.CurrentManagedThreadId;

        /// <summary>Always fails.</summary>
        /// <exception cref="InvalidOperationException">Always thrown.</exception>
        public void Fail() => throw new InvalidOperationException("The method failed.");
    }

    /// <summary>A provider that publishes the data it is given.</summary>
    private sealed class PublishingProvider : DataSourceProvider
    {
        /// <summary>Publishes a result.</summary>
        /// <param name="data">The data.</param>
        internal void Publish(object data) => OnQueryFinished(data);
    }
}
