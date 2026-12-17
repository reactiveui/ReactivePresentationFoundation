// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the query lifecycle of <see cref="ObjectDataProvider"/>.</summary>
[NotInParallel]
public sealed class ObjectDataProviderTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The name the default constructor of the test source assigns.</summary>
    private const string DefaultName = "default";

    /// <summary>The left operand of the static addition.</summary>
    private const int LeftOperand = 2;

    /// <summary>The right operand of the static addition.</summary>
    private const int RightOperand = 3;

    /// <summary>The expected sum of the operands.</summary>
    private const int ExpectedSum = 5;

    /// <summary>An object without a method name publishes the object instance itself.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ObjectInstanceWithoutMethodPublishesTheInstance()
    {
        var source = new ObjectDataSource();
        var provider = new ObjectDataProvider { ObjectInstance = source };

        provider.Refresh();

        await Assert.That(provider.Data).IsSameReferenceAs(source);
        await Assert.That(provider.Error).IsNull();
    }

    /// <summary>The result of the named method, called with the method parameters, is published.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MethodResultIsPublished()
    {
        var provider = new ObjectDataProvider
        {
            ObjectInstance = new ObjectDataSource(),
            MethodName = nameof(ObjectDataSource.Echo),
        };
        _ = provider.MethodParameters.Add("hello");

        provider.Refresh();

        await Assert.That(provider.Data).IsEqualTo("hello");
    }

    /// <summary>The object type is created with the constructor parameters before the method is called.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorParametersCreateTheObject()
    {
        var provider = new ObjectDataProvider
        {
            ObjectType = typeof(ObjectDataSource),
            MethodName = nameof(ObjectDataSource.GetName),
        };
        _ = provider.ConstructorParameters.Add("created");

        provider.Refresh();

        await Assert.That(provider.Data).IsEqualTo("created");
    }

    /// <summary>A static method runs on the object type without an object instance.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StaticMethodRunsForTheObjectType()
    {
        var provider = new ObjectDataProvider
        {
            ObjectType = typeof(ObjectDataSource),
            MethodName = nameof(ObjectDataSource.Add),
        };
        _ = provider.MethodParameters.Add(LeftOperand);
        _ = provider.MethodParameters.Add(RightOperand);

        provider.Refresh();

        await Assert.That(provider.Data).IsEqualTo(ExpectedSum);
    }

    /// <summary>A method that does not exist publishes a missing-method error and no data.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MissingMethodPublishesAnError()
    {
        var provider = new ObjectDataProvider
        {
            ObjectInstance = new ObjectDataSource(),
            MethodName = "Missing",
        };

        provider.Refresh();

        await Assert.That(provider.Data).IsNull();
        await Assert.That(provider.Error).IsTypeOf<MissingMethodException>();
    }

    /// <summary>An exception thrown by the method of a synchronous provider reaches the caller of Refresh, as ObjectDataProvider.InvokeMethodOnInstance does for unknown failures.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MethodFailureOfASynchronousProviderReachesTheCaller()
    {
        var provider = new ObjectDataProvider
        {
            IsInitialLoadEnabled = false,
            ObjectInstance = new ObjectDataSource(),
            MethodName = nameof(ObjectDataSource.Fail),
        };

        await Assert.That(() => provider.Refresh()).Throws<TargetInvocationException>();
        await Assert.That(provider.Data).IsNull();
    }

    /// <summary>The initial load runs the query once, however often it is requested.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InitialLoadRunsTheQueryOnce()
    {
        var source = new ObjectDataSource();
        var provider = new ObjectDataProvider
        {
            ObjectInstance = source,
            MethodName = nameof(ObjectDataSource.GetName),
        };

        provider.InitialLoad();
        provider.InitialLoad();

        await Assert.That(source.Calls).IsEqualTo(1);
        await Assert.That(provider.Data).IsEqualTo(DefaultName);
    }

    /// <summary>Ending initialization runs the query that was deferred while the provider was initializing.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EndInitRunsTheDeferredQuery()
    {
        var source = new ObjectDataSource();
        var provider = new ObjectDataProvider();
        var initialization = (ISupportInitialize)provider;

        initialization.BeginInit();
        provider.ObjectInstance = source;
        provider.MethodName = nameof(ObjectDataSource.GetName);
        await Assert.That(provider.Data).IsNull();

        initialization.EndInit();

        await Assert.That(provider.Data).IsEqualTo(DefaultName);
    }

    /// <summary>With reflection discovery off, an object instance is published but its type is unknown, so no method is called on it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ObjectInstanceNeedsReflectionDiscoveryToCallMethods()
    {
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var source = new ObjectDataSource();
            var plain = new ObjectDataProvider { IsInitialLoadEnabled = false, ObjectInstance = source };
            plain.Refresh();
            var withMethod = new ObjectDataProvider { IsInitialLoadEnabled = false, ObjectInstance = source, MethodName = nameof(ObjectDataSource.GetName) };

            await Assert.That(plain.Data).IsSameReferenceAs(source);
            await Assert.That(plain.Error).IsNull();
            await Assert.That(plain.ObjectType).IsNull();
            await Assert.That(() => withMethod.Refresh()).Throws<NotSupportedException>();
            await Assert.That(source.Calls).IsEqualTo(0);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery on, an object instance reports its own type as the object type.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ObjectInstanceReportsItsTypeWhenReflectionDiscoveryIsOn()
    {
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var provider = new ObjectDataProvider { IsInitialLoadEnabled = false, ObjectInstance = new ObjectDataSource(), MethodName = nameof(ObjectDataSource.GetName) };
            provider.Refresh();

            await Assert.That(provider.ObjectType).IsEqualTo(typeof(ObjectDataSource));
            await Assert.That(provider.Data).IsEqualTo(DefaultName);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Serialization is requested only for the members that have values.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ShouldSerializeReportsOnlySetMembers()
    {
        var provider = new ObjectDataProvider();

        await Assert.That(provider.ShouldSerializeConstructorParameters()).IsFalse();
        await Assert.That(provider.ShouldSerializeMethodParameters()).IsFalse();
        await Assert.That(provider.ShouldSerializeObjectInstance()).IsFalse();
        await Assert.That(provider.ShouldSerializeObjectType()).IsFalse();

        _ = provider.ConstructorParameters.Add("value");
        provider.ObjectType = typeof(ObjectDataSource);

        await Assert.That(provider.ShouldSerializeConstructorParameters()).IsTrue();
        await Assert.That(provider.ShouldSerializeObjectType()).IsTrue();
    }

    /// <summary>The source object that the query tests call.</summary>
    private sealed class ObjectDataSource
    {
        /// <summary>Initializes a new instance of the <see cref="ObjectDataSource"/> class with the default name.</summary>
        public ObjectDataSource()
            : this(DefaultName)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ObjectDataSource"/> class with a name.</summary>
        /// <param name="name">The name.</param>
        public ObjectDataSource(string name) => Name = name;

        /// <summary>Gets the name the instance was created with.</summary>
        public string Name { get; }

        /// <summary>Gets the number of times <see cref="GetName"/> has run.</summary>
        public int Calls { get; private set; }

        /// <summary>Adds two numbers.</summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>The sum.</returns>
        public static int Add(int left, int right) => left + right;

        /// <summary>Returns the value passed to it.</summary>
        /// <param name="value">The value to return.</param>
        /// <returns>The same value.</returns>
        public string Echo(string value) => value;

        /// <summary>Counts the call and returns the name.</summary>
        /// <returns>The name.</returns>
        public string GetName()
        {
            Calls++;
            return Name;
        }

        /// <summary>Always fails.</summary>
        /// <exception cref="InvalidOperationException">Always thrown.</exception>
        public void Fail() => throw new InvalidOperationException("The query failed.");
    }
}
