// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the observed public array markup state, BCL conversion and callback policies.</summary>
[NotInParallel]
public sealed partial class ArrayExtensionTests
{
    /// <summary>The first copied numeric value.</summary>
    private const int FirstNumber = 31;

    /// <summary>The second copied numeric value.</summary>
    private const int SecondNumber = 47;

    /// <summary>A source value assigned after constructor snapshotting.</summary>
    private const int ChangedNumber = 61;

    /// <summary>The copied vector length.</summary>
    private const int PairCount = 2;

    /// <summary>The explicit lower bound.</summary>
    private const int LowerBound = 3;

    /// <summary>The second explicit source index.</summary>
    private const int NextIndex = 4;

    /// <summary>Validates the default state and stable mutable list without extra interfaces.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DefaultStateAndMutableItems()
    {
        var extension = new ArrayExtension();
        Require(
            extension.Type is null,
            "Default type remains unset.");
        var items = extension.Items;
        Require(
            items is ArrayList && ReferenceEquals(items, extension.Items),
            "One actual stable ArrayList backs Items.");
        Require(
            !items.IsReadOnly && !items.IsFixedSize && items.Count == 0,
            "Empty list is mutable.");
        var first = new object();
        var second = new object();
        extension.AddChild(first);
        _ = items.Add(second);
        Require(
            ReferenceEquals(items[0], first) && ReferenceEquals(items[1], second),
            "Both public mutation routes retain order and identity.");
        extension.Type = typeof(object);
        extension.Type = null!;
        Require(
            extension.Type is null && items.Count == 2,
            "Type reset does not clear items.");
        return Task.CompletedTask;
    }

    /// <summary>Rejects null constructor arguments using the genuine parameter names.</summary>
    /// <param name="array">Whether the array constructor is selected.</param>
    /// <param name="parameter">The expected public parameter name.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(true, "elements")]
    [Arguments(false, "arrayType")]
    public Task ConstructorNull(bool array, string parameter)
    {
        var error = Capture(() => _ = array ? new ArrayExtension((Array)null!) : new ArrayExtension((Type)null!));
        Require(
            error is ArgumentNullException argument && argument.ParamName == parameter,
            "Null constructor preserves exact public parameter identity.");
        return Task.CompletedTask;
    }

    /// <summary>Array construction snapshots slots and preserves reference element identity.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConstructorSnapshots()
    {
        var source = new[] { FirstNumber, SecondNumber };
        var extension = new ArrayExtension(source);
        source[0] = ChangedNumber;
        Require(
            extension.Type == typeof(int) && extension.ProvideValue(null!) is int[] values
            && values[0] == FirstNumber && values[1] == SecondNumber,
            "Source mutation does not change copied slots.");
        var item = new object();
        var references = new ArrayExtension(new[] { item });
        Require(
            references.ProvideValue(null!) is object[] copied && ReferenceEquals(copied[0], item),
            "Reference elements are not cloned.");
        return Task.CompletedTask;
    }

    /// <summary>Rank and nonzero-lower-bound inputs retain BCL construction behavior.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "The negative rank control deliberately supplies a real rectangular array.")]
    public Task ConstructorArrayShapes()
    {
        Require(
            Capture(static () => _ = new ArrayExtension(new[,] { { FirstNumber, SecondNumber } })) is RankException,
            "Rectangular constructor rejects rank.");
        var source = Array.CreateInstance(typeof(int), [PairCount], [LowerBound]);
        source.SetValue(FirstNumber, LowerBound);
        source.SetValue(SecondNumber, NextIndex);
        var extension = new ArrayExtension(source);
        Require(
            extension.ProvideValue(null!) is int[] values && values.Length == PairCount
            && values[0] == FirstNumber && values[1] == SecondNumber,
            "Nonzero lower bound is copied into a zero-based vector.");
        return Task.CompletedTask;
    }

    /// <summary>Text retains null and whitespace instead of applying parser policy.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task TextPreservesValues()
    {
        var extension = new ArrayExtension(typeof(string));
        extension.AddText(null!);
        extension.AddText("  ");
        Require(
            extension.ProvideValue(null!) is string[] values && values.Length == PairCount
            && values[0] is null && values[1] == "  ",
            "Text values are appended unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>Every successful call returns a fresh array while retaining item identities.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task FreshResultsAndIgnoredProvider()
    {
        var extension = new ArrayExtension(typeof(object));
        var item = new object();
        extension.AddChild(item);
        var provider = new ThrowingProvider();
        var first = (object[])extension.ProvideValue(provider);
        var second = (object[])extension.ProvideValue(provider);
        Require(
            !ReferenceEquals(first, second) && ReferenceEquals(first[0], item)
            && ReferenceEquals(second[0], item),
            "Results are fresh and items are shared.");
        Require(
            provider.Calls == 0,
            "Service provider is never requested.");
        var empty = new ArrayExtension(typeof(string));
        Require(
            empty.ProvideValue(null!) is string[] { Length: 0 },
            "Empty typed conversion returns a typed vector.");
        return Task.CompletedTask;
    }

    /// <summary>Distinguishes missing type from null and wrong value-type elements.</summary>
    /// <param name="nullItem">Whether the incompatible item is null.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public Task MismatchErrors(bool nullItem)
    {
        var missing = Capture(static () => new ArrayExtension().ProvideValue(null!));
        Require(
            missing is InvalidOperationException { InnerException: null }
            && missing.Message == "Must set Type before calling ProvideValue on ArrayExtension.",
            "Missing type has its observed error.");
        var extension = new ArrayExtension(typeof(int));
        extension.AddChild(nullItem ? null! : "sample");
        var error = Capture(() => extension.ProvideValue(null!));
        Require(
            error is InvalidOperationException { InnerException: null } && error.Message ==
            "Items in the array must be type 'Int32'. One or more items cannot be cast to this type.",
            "Narrow cast failure becomes observed unwrapped mismatch error.");
        return Task.CompletedTask;
    }

    /// <summary>Ordinary enums and nullable values rely on BCL typed-array behavior.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task OrdinaryEnumAndNullable()
    {
        var enums = new ArrayExtension(typeof(DayOfWeek));
        enums.AddChild(DayOfWeek.Friday);
        Require(
            enums.ProvideValue(null!) is DayOfWeek[] { Length: 1 } days && days[0] == DayOfWeek.Friday,
            "Enum values retain their array element type.");
        var nullable = new ArrayExtension(typeof(int?));
        nullable.AddChild(null!);
        nullable.AddChild(FirstNumber);
        Require(
            nullable.ProvideValue(null!) is int?[] { Length: PairCount } values && values[0] is null
            && values[1] == FirstNumber,
            "Nullable values use ordinary BCL copy semantics.");
        return Task.CompletedTask;
    }

    /// <summary>Metadata remains open and interface-free with the genuine constructor/property naming distinction.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PublicShapeAndConverter()
    {
        var type = typeof(ArrayExtension);
        Require(
            !type.IsSealed && type.BaseType == typeof(MarkupExtension) && type.GetInterfaces().Length == 0,
            "No invented IAddChild edge.");
        var method = type.GetMethod(nameof(ArrayExtension.ProvideValue))!;
        Require(
            method.GetBaseDefinition().DeclaringType == typeof(MarkupExtension) && !method.IsFinal,
            "Public override reuses the base slot.");
        Require(
            type.GetCustomAttribute<ContentPropertyAttribute>()?.Name == "Items",
            "Content property names Items.");
        Require(
            type.GetCustomAttribute<MarkupExtensionReturnTypeAttribute>()?.ReturnType == typeof(Array),
            "Canonical array result attribute.");
        Require(
            type.GetCustomAttribute<TypeForwardedFromAttribute>()?.AssemblyFullName ==
            "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35",
            "Observed runtime forwarding history.");
        Require(
            type.GetProperty(nameof(ArrayExtension.Items))!.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility
            == DesignerSerializationVisibility.Content,
            "Items uses content serialization.");
        Require(
            type.GetProperty(nameof(ArrayExtension.Type))!.GetCustomAttribute<ConstructorArgumentAttribute>()?.ArgumentName == "type",
            "Property attribute is type.");
        Require(
            type.GetConstructor([typeof(Type)])!.GetParameters()[0].Name == "arrayType",
            "Constructor parameter is arrayType.");
        using var scope = System.Runtime.Loader.AssemblyLoadContext.EnterContextualReflection(type.Assembly);
        Require(
            TypeDescriptor.GetConverter(type).GetType() == typeof(TypeConverter),
            "No extension-specific converter is invented.");
        Require(
            ((MarkupExtension)new DerivedArray()).ProvideValue(null!) is SecondNumber,
            "Open virtual dispatch remains operational.");
        return Task.CompletedTask;
    }

    /// <summary>Public converter errors retain BCL base fallback rather than introducing a descriptor writer.</summary>
    /// <param name="kind">The finite observed converter case.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("default")]
    [Arguments("typed")]
    [Arguments("wrong")]
    [Arguments("null-destination")]
    public Task ConverterFallback(string kind)
    {
        using var scope = System.Runtime.Loader.AssemblyLoadContext.EnterContextualReflection(typeof(ArrayExtension).Assembly);
        var converter = TypeDescriptor.GetConverter(typeof(ArrayExtension));
        object value = kind switch
        {
            "default" => new ArrayExtension(),
            "typed" => new ArrayExtension(typeof(object)),
            _ => new object(),
        };
        var destination = kind == "null-destination" ? null : typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor);
        var error = Capture(() => converter.ConvertTo(null, System.Globalization.CultureInfo.InvariantCulture, value, destination!));
        Require(
            kind == "null-destination"
                ? error is ArgumentNullException { ParamName: "destinationType" }
                : error is NotSupportedException,
            "Observed BCL converter fallback error.");
        return Task.CompletedTask;
    }
}
