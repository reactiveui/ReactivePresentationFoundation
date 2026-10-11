// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Generators.Tests;

/// <summary>Checks that enums register with a typed value table instead of the conversion registration that reports <c>IL3050</c>.</summary>
public sealed class EnumRegistrationTests
{
    /// <summary>The contracts of a WindowsBase that has the typed enum registration.</summary>
    private const string TypedContracts = """
        namespace RPF
        {
            public static class RuntimeTypeRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterInitializer(System.Type type) { }
                public static void RegisterPropertyLookup(System.Type type) { }
                public static void RegisterPublicMethodLookup(System.Type type) { }
                public static void RegisterTypeName(System.Type type) { }
            }
            public static class RuntimeTypeRegistration<T>
            {
                public static void RegisterConverter() { }
            }
            public static class RuntimeEnumRegistration<TEnum> where TEnum : struct, System.Enum
            {
                public static void Register() { }
                public static void Register(System.Func<TEnum[]> createValues) { }
            }
        }
        """;

    /// <summary>The contracts of a WindowsBase that predates the typed enum registration.</summary>
    private const string UntypedContracts = """
        namespace RPF
        {
            public static class RuntimeTypeRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void RegisterInitializer(System.Type type) { }
                public static void RegisterPropertyLookup(System.Type type) { }
                public static void RegisterPublicMethodLookup(System.Type type) { }
                public static void RegisterTypeName(System.Type type) { }
            }
            public static class RuntimeTypeRegistration<T>
            {
                public static void RegisterConverter() { }
            }
        }
        """;

    /// <summary>Enums whose tables differ: unsorted declarations, a signed underlying type, a keyword member, an alias and no member.</summary>
    private const string EnumSource = """
        public enum Plain { Second = 2, First = 1, Third = 3 }
        public enum Signed : sbyte { Positive = 1, Negative = -1, Zero = 0 }
        public enum Wide : ulong { Big = 18446744073709551615, Small = 1 }
        public enum Keyword { @class = 1, @string = 0 }
        public enum Aliased { First = 1, Other = 2, Same = 1 }
        public enum Empty { }
        public class Holder
        {
            public Plain Plain { get; set; }
            public Signed Signed { get; set; }
            public Wide Wide { get; set; }
            public Keyword Keyword { get; set; }
            public Aliased Aliased { get; set; }
            public Empty Empty { get; set; }
        }
        """;

    /// <summary>The table of an enum is written in the order of <c>Enum.GetValues</c>, by underlying type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TablesAreSortedByValue()
    {
        var result = GeneratorRun.Generate(EnumSource, TypedContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source).Contains(
            "RuntimeEnumRegistration<global::Plain>.Register(static () => new global::Plain[] { global::Plain.First, global::Plain.Second, global::Plain.Third });");
        await Assert.That(result.Source).Contains(
            "RuntimeEnumRegistration<global::Signed>.Register(static () => new global::Signed[] { global::Signed.Negative, global::Signed.Zero, global::Signed.Positive });");
        await Assert.That(result.Source).Contains("RuntimeEnumRegistration<global::Wide>.Register(static () => new global::Wide[] { global::Wide.Small, global::Wide.Big });");
        await Assert.That(result.Source).Contains(
            "RuntimeEnumRegistration<global::Keyword>.Register(static () => new global::Keyword[] { global::Keyword.@string, global::Keyword.@class });");
        await Assert.That(result.Source).Contains("RuntimeEnumRegistration<global::Empty>.Register(static () => new global::Empty[0]);");
    }

    /// <summary>An enum is not registered through the conversion registration, which a Native AOT publish reports for every enum.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumsAreNotRegisteredAsConverters()
    {
        var result = GeneratorRun.Generate(EnumSource, TypedContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source).DoesNotContain("RuntimeTypeRegistration<global::Plain>");
        await Assert.That(result.Source).DoesNotContain("RuntimeTypeRegistration<global::Signed>");
        await Assert.That(result.Source).DoesNotContain("RuntimeTypeRegistration<global::Aliased>");
        await Assert.That(result.Source).DoesNotContain("GetValues");
    }

    /// <summary>Equal values leave the order to the runtime, so the enum is registered without a table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumsWithEqualValuesKeepTheRuntimeOrder()
    {
        var result = GeneratorRun.Generate(EnumSource, TypedContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source).Contains("RuntimeEnumRegistration<global::Aliased>.Register();");
    }

    /// <summary>A WindowsBase without the typed registration keeps the conversion registration of every enum.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContractsWithoutTheTypedRegistrationKeepTheConversionRegistration()
    {
        var result = GeneratorRun.Generate(EnumSource, UntypedContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source).Contains("RuntimeTypeRegistration<global::Plain>.RegisterConverter();");
        await Assert.That(result.Source).DoesNotContain("RuntimeEnumRegistration");
    }

    /// <summary>The output does not change between runs, so that a build is reproducible.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputIsDeterministic()
    {
        var first = GeneratorRun.Generate(EnumSource, TypedContracts);
        var second = GeneratorRun.Generate(EnumSource, TypedContracts);
        await Assert.That(second.Source).IsEqualTo(first.Source);
    }
}
