// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks collection representative discovery from compile-time constants.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Each non-generic source independently registers the constant's boxed runtime type.</summary>
    /// <param name="expression">The initializer element.</param>
    /// <param name="type">Its expected runtime type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("\"literal\"", "string")]
    [Arguments("(((\"parenthesized\")))", "string")]
    [Arguments("\"joined\" + \"string\"", "string")]
    [Arguments("nameof(Consumer)", "string")]
    [Arguments("Text", "string")]
    [Arguments("42", "int")]
    [Arguments("-42", "int")]
    [Arguments("1 + 2 * 3", "int")]
    [Arguments("default(int)", "int")]
    [Arguments("(byte)42", "byte")]
    [Arguments("42L", "long")]
    [Arguments("42U", "uint")]
    [Arguments("42UL", "ulong")]
    [Arguments("1.5F", "float")]
    [Arguments("1.5D", "double")]
    [Arguments("1.5M", "decimal")]
    [Arguments("'a'", "char")]
    [Arguments("true", "bool")]
    [Arguments("false && true", "bool")]
    [Arguments("true ? 1L : 2", "long")]
    [Arguments("Choice.First", "global::Choice")]
    [Arguments("Choice.First | Choice.Second", "global::Choice")]
    public async Task CollectionViewRegistersConstantRuntimeType(string expression, string type)
    {
        var result = Generate(
            $$"""
            using System.Collections;
            using System.Windows.Data;
            public enum Choice : short { First = 1, Second = 2 }
            public class Consumer
            {
                private const string Text = "constant";
                public void Build() => _ = new ListCollectionView(new ArrayList { {{expression}} });
            }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains($"RegisterItemType(typeof({type}))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterItemType(typeof(object))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>The Add parameter's built-in conversion determines a numeric constant's stored type.</summary>
    /// <param name="parameterType">The collection Add parameter type.</param>
    /// <param name="expression">The initializer element.</param>
    /// <param name="runtimeType">The resulting boxed runtime type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("long", "42", "long")]
    [Arguments("byte", "42", "byte")]
    [Arguments("short", "42", "short")]
    [Arguments("ushort", "42", "ushort")]
    [Arguments("uint", "42", "uint")]
    [Arguments("decimal", "42", "decimal")]
    [Arguments("long?", "42", "long")]
    [Arguments("int?", "42", "int")]
    [Arguments("byte?", "42", "byte")]
    [Arguments("Choice", "0", "global::Choice")]
    [Arguments("Choice?", "0", "global::Choice")]
    [Arguments("object", "42", "int")]
    [Arguments("System.IComparable", "42", "int")]
    [Arguments("object", "\"text\"", "string")]
    public async Task CollectionViewRegistersConvertedConstantRuntimeType(string parameterType, string expression, string runtimeType)
    {
        var result = Generate(
            $$"""
            using System.Collections;
            using System.Windows.Data;
            public enum Choice { Zero }
            public class Values : ArrayList { public void Add({{parameterType}} value) => base.Add(value); }
            public class Consumer { public void Build() => _ = new ListCollectionView(new Values { {{expression}} }); }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains($"RegisterItemType(typeof({runtimeType}))", StringComparison.Ordinal)).IsTrue();
        foreach (var otherType in new[]
        {
            "int", "byte", "short", "ushort", "uint", "long", "decimal", "byte?", "int?", "long?",
            "global::Choice", "global::Choice?", "object", "global::System.IComparable",
        })
        {
            if (otherType != runtimeType)
            {
                await Assert.That(result.Source.Contains($"RegisterItemType(typeof({otherType}))", StringComparison.Ordinal)).IsFalse();
            }
        }
    }

    /// <summary>Null, dynamic and nonconstant values do not identify an exact representative runtime type.</summary>
    /// <param name="expression">The initializer expression to skip.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("null")]
    [Arguments("null!")]
    [Arguments("(string)null!")]
    [Arguments("default(string)")]
    [Arguments("default(int?)")]
    [Arguments("NullText")]
    [Arguments("GetValue()")]
    [Arguments("(dynamic)42")]
    [Arguments("value")]
    public async Task CollectionViewSkipsNonRepresentativeConstantInputs(string expression)
    {
        var result = Generate(
            $$"""
            using System.Collections;
            using System.Windows.Data;
            public class Consumer
            {
                private const string NullText = null;
                private static object GetValue() => 42;
                public void Build(dynamic value) => _ = new ListCollectionView(new ArrayList { {{expression}} });
            }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("CollectionViewTypeRegistry.RegisterItemType(typeof(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>User-defined Add conversions cannot establish either the input or output runtime type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewSkipsUserDefinedConstantConversion()
    {
        var result = Generate(
            """
            using System.Collections;
            using System.Windows.Data;
            public class Stored { public static implicit operator Stored(int value) => new(); }
            public class Values : ArrayList { public void Add(Stored value) => base.Add(value); }
            public class Consumer { public void Build() => _ = new ListCollectionView(new Values { 42 }); }
            """,
            contractSource: CollectionViewContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("CollectionViewTypeRegistry.RegisterItemType(typeof(", StringComparison.Ordinal)).IsFalse();
    }
}
