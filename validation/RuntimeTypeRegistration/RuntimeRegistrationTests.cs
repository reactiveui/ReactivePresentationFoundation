// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Executes production type registration with reflection fallback disabled, including Native AOT publication.</summary>
public sealed class RuntimeRegistrationTests
{
    /// <summary>Generated owner registration defers the CLR constructor until the first actual lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedOwnerRemainsLazyAndInitializesOnce()
    {
        await Assert.That(InitializationCounts.Get("Generated")).IsEqualTo(0);
        RuntimeTypeRegistry.EnsureInitialized(typeof(GeneratedOwner));
        RuntimeTypeRegistry.EnsureInitialized(typeof(GeneratedOwner));
        await Assert.That(InitializationCounts.Get("Generated")).IsEqualTo(1);
    }

    /// <summary>Static attached owners receive registrations even though static types cannot be generic arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedStaticAttachedOwnerInitializesOnDemand()
    {
        await Assert.That(InitializationCounts.Get("Attached")).IsEqualTo(0);
        RuntimeTypeRegistry.EnsureInitialized(typeof(AttachedOwner));
        await Assert.That(InitializationCounts.Get("Attached")).IsEqualTo(1);
    }

    /// <summary>Generated method metadata is available without eagerly initializing an attached owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedOwnerMethodsRemainLazy()
    {
        const string OwnerCounterName = "Methods";
        await Assert.That(InitializationCounts.Get(OwnerCounterName)).IsEqualTo(0);
        var methods = RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(typeof(MethodOwner));
        var getter = Array.Find(methods, static method => method.Name == nameof(MethodOwner.GetValue));
        await Assert.That(getter).IsNotNull();
        await Assert.That(InitializationCounts.Get(OwnerCounterName)).IsEqualTo(0);
        await Assert.That((bool)getter!.Invoke(null, [new System.Windows.DependencyObject()])!).IsTrue();
        await Assert.That(InitializationCounts.Get(OwnerCounterName)).IsEqualTo(1);
    }

    /// <summary>Concurrent lookups retain CLR once-only initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentLookupUsesClrInitialization()
    {
        var operations = new Task[16];
        for (var index = 0; index < operations.Length; index++)
        {
            operations[index] = Task.Run(static () => RuntimeTypeRegistry.EnsureInitialized(typeof(ConcurrentOwner)));
        }

        await Task.WhenAll(operations);
        await Assert.That(InitializationCounts.Get("Concurrent")).IsEqualTo(1);
    }

    /// <summary>Explicit registration supports inaccessible owners without eagerly running their constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitPrivateOwnerPreservesCachedFailure()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(FailingOwner));
        await Assert.That(InitializationCounts.Get("Failing")).IsEqualTo(0);
        var first = await Assert.That(static () => RuntimeTypeRegistry.EnsureInitialized(typeof(FailingOwner))).Throws<TypeInitializationException>();
        var second = await Assert.That(static () => RuntimeTypeRegistry.EnsureInitialized(typeof(FailingOwner))).Throws<TypeInitializationException>();
        await Assert.That(first!.InnerException!.Message).IsEqualTo(InitializationCounts.FailureMessage);
        await Assert.That(second!.InnerException!.Message).IsEqualTo(InitializationCounts.FailureMessage);
        await Assert.That(InitializationCounts.Get("Failing")).IsEqualTo(1);
    }

    /// <summary>Attributed converter targets discovered in source work with the registered TypeDescriptor path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedCustomConverterPreservesPublicParsingMethods()
    {
        var converter = RuntimeTypeRegistry.GetConverter(typeof(ConvertedValue));
        var converted = converter.ConvertFromInvariantString("custom");
        await Assert.That(converted).IsTypeOf<ConvertedValue>();
        await Assert.That(((ConvertedValue)converted!).Text).IsEqualTo("converter:custom");
        var parsingType = RuntimeTypeRegistry.GetParsingType(typeof(ConvertedValue));
        var parse = parsingType.GetMethod("Parse", [typeof(string)]);
        await Assert.That(parse).IsNotNull();
        await Assert.That(((ConvertedValue)parse!.Invoke(null, ["custom"])!).Text).IsEqualTo("parse:custom");
    }

    /// <summary>Plain source structs with public Parse methods are discovered without a TypeConverter attribute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedPlainParseTypePreservesParsingMethods()
    {
        const int ExpectedValue = 42;
        var parsingType = RuntimeTypeRegistry.GetParsingType(typeof(ParsedValue));
        var parse = parsingType.GetMethod("Parse", [typeof(string)]);
        await Assert.That(parse).IsNotNull();
        await Assert.That(((ParsedValue)parse!.Invoke(null, ["42"])!).Value).IsEqualTo(ExpectedValue);
    }

    /// <summary>Unknown Native AOT conversion types produce an actionable error rather than a missing converter fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingConverterRequestsExplicitRegistration()
    {
        var error = await Assert.That(static () => RuntimeTypeRegistry.GetConverter(typeof(UnregisteredValue))).Throws<RuntimeTypeRegistrationException>();
        await Assert.That(error!.Message).Contains("RuntimeTypeRegistration<T>.RegisterConverter()");
        RuntimeTypeRegistration<UnregisteredValue>.RegisterConverter();
        await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(UnregisteredValue))).IsNotNull();
    }

    /// <summary>Exercises explicit registration of a type hidden from generated assembly-level code.</summary>
    /// <param name="Value">An unused value that distinguishes this conversion type.</param>
    private readonly record struct UnregisteredValue(int Value);

    /// <summary>Throws from static initialization to check the runtime's cached failure behavior.</summary>
    private static class FailingOwner
    {
        /// <summary>Records a single failed CLR initialization attempt.</summary>
        static FailingOwner()
            => InitializationCounts.Fail();
    }
}
