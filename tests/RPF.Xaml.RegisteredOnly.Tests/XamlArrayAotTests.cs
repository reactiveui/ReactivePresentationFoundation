// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.XamlArrayAot.Tests;

/// <summary>Exercises registered XAML array creation with dynamic fallback disabled.</summary>
public sealed class XamlArrayAotTests
{
    /// <summary>The sample numeric value.</summary>
    private const int Sample = 42;

    /// <summary>The number of items in two-element cases.</summary>
    private const int PairCount = 2;

    /// <summary>The concurrent registration count.</summary>
    private const int RegistrationCount = 32;

    /// <summary>Empty registered arrays have the requested type and are freshly allocated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyArraysAreFresh()
    {
        XamlArrayRegistration<ReferenceItem>.Register();
        XamlArrayRegistration<ValueItem>.Register();
        var references = new ArrayExtension(typeof(ReferenceItem));
        var values = new ArrayExtension(typeof(ValueItem));
        var first = references.ProvideValue(null!);
        var second = references.ProvideValue(null!);
        await Assert.That(first is ReferenceItem[] { Length: 0 }).IsTrue();
        await Assert.That(second is ReferenceItem[] { Length: 0 }).IsTrue();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        var firstValues = values.ProvideValue(null!);
        var secondValues = values.ProvideValue(null!);
        await Assert.That(firstValues is ValueItem[] { Length: 0 }).IsTrue();
        await Assert.That(secondValues is ValueItem[] { Length: 0 }).IsTrue();
        await Assert.That(ReferenceEquals(firstValues, secondValues)).IsFalse();
    }

    /// <summary>Populated arrays retain references, null values and custom value-type contents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredCustomTypesAreCopied()
    {
        XamlArrayRegistration<ReferenceItem>.Register();
        XamlArrayRegistration<ValueItem>.Register();
        var item = new ReferenceItem(Sample);
        var references = new ArrayExtension(typeof(ReferenceItem));
        references.AddChild(item);
        references.AddChild(null!);
        var first = (ReferenceItem?[])references.ProvideValue(null!);
        var second = (ReferenceItem?[])references.ProvideValue(null!);
        await Assert.That(first.Length).IsEqualTo(PairCount);
        await Assert.That(ReferenceEquals(first[0], item)).IsTrue();
        await Assert.That(first[0]!.Number).IsEqualTo(Sample);
        await Assert.That(first[1]).IsNull();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(second[0], item)).IsTrue();

        var values = new ArrayExtension(typeof(ValueItem));
        values.AddChild(new ValueItem(Sample));
        var result = (ValueItem[])values.ProvideValue(null!);
        await Assert.That(result.Length).IsEqualTo(1);
        await Assert.That(result[0].Number).IsEqualTo(Sample);
    }

    /// <summary>Nullable elements copy successfully while boxed primitives are not widened.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullableAndBoxedPrimitiveCopySemantics()
    {
        XamlArrayRegistration<int?>.Register();
        XamlArrayRegistration<long>.Register();
        var nullable = new ArrayExtension(typeof(int?));
        nullable.AddChild(null!);
        nullable.AddChild(Sample);
        var nullableValues = (int?[])nullable.ProvideValue(null!);
        await Assert.That(nullableValues.Length).IsEqualTo(PairCount);
        await Assert.That(nullableValues[0]).IsNull();
        await Assert.That(nullableValues[1]).IsEqualTo(Sample);

        var widened = new ArrayExtension(typeof(long));
        widened.AddChild(Sample);
        const string message = "Items in the array must be type 'Int64'. One or more items cannot be cast to this type.";
        await Assert.That(() => widened.ProvideValue(null!)).ThrowsExactly<InvalidOperationException>().WithMessage(message);
    }

    /// <summary>Enum and array element types preserve their exact vector types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumAndArrayElementsAreCopied()
    {
        XamlArrayRegistration<DayOfWeek>.Register();
        XamlArrayRegistration<int[]>.Register();
        var enums = new ArrayExtension(typeof(DayOfWeek));
        enums.AddChild(DayOfWeek.Monday);
        var enumResult = (DayOfWeek[])enums.ProvideValue(null!);
        await Assert.That(enumResult[0]).IsEqualTo(DayOfWeek.Monday);

        var element = new[] { Sample };
        var jagged = new ArrayExtension(typeof(int[]));
        jagged.AddChild(element);
        var jaggedResult = (int[][])jagged.ProvideValue(null!);
        await Assert.That(ReferenceEquals(jaggedResult[0], element)).IsTrue();
    }

    /// <summary>Null and incompatible items fail with the array extension's mismatch error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidItemsFail()
    {
        XamlArrayRegistration<int>.Register();
        var nullItem = new ArrayExtension(typeof(int));
        nullItem.AddChild(null!);
        var wrongItem = new ArrayExtension(typeof(int));
        wrongItem.AddChild("wrong");
        const string message = "Items in the array must be type 'Int32'. One or more items cannot be cast to this type.";
        await Assert.That(() => nullItem.ProvideValue(null!)).ThrowsExactly<InvalidOperationException>().WithMessage(message);
        await Assert.That(() => wrongItem.ProvideValue(null!)).ThrowsExactly<InvalidOperationException>().WithMessage(message);
    }

    /// <summary>Missing registration reports the type and the registration method.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredTypeFailsClearly()
    {
        var extension = new ArrayExtension(typeof(UnregisteredItem));
        extension.AddChild(new UnregisteredItem(Sample));
        await Assert.That(() => extension.ProvideValue(null!))
            .ThrowsExactly<InvalidOperationException>()
            .WithMessage($"Type '{typeof(UnregisteredItem)}' needs RPF.XamlArrayRegistration<T>.Register() before registered-only XAML array creation.");
    }

    /// <summary>A wrapper around a registered type is not treated as the registered runtime type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationUsesTypeIdentity()
    {
        XamlArrayRegistration<int>.Register();
        var wrapper = new AdversarialType();
        var extension = new ArrayExtension(wrapper);
        await Assert.That(() => extension.ProvideValue(null!))
            .ThrowsExactly<InvalidOperationException>()
            .WithMessage($"Type '{wrapper}' needs RPF.XamlArrayRegistration<T>.Register() before registered-only XAML array creation.");
        await Assert.That(wrapper.EqualityCalls).IsEqualTo(0);
    }

    /// <summary>Repeated and concurrent registration remain usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationIsRepeatableAndConcurrent()
    {
        _ = Parallel.For(0, RegistrationCount, static _ => XamlArrayRegistration<ConcurrentItem>.Register());
        XamlArrayRegistration<ConcurrentItem>.Register();
        var extension = new ArrayExtension(typeof(ConcurrentItem));
        var item = new ConcurrentItem(Sample);
        extension.AddChild(item);
        var result = (ConcurrentItem[])extension.ProvideValue(null!);
        await Assert.That(result.Length).IsEqualTo(1);
        await Assert.That(ReferenceEquals(result[0], item)).IsTrue();
        await Assert.That(result[0].Number).IsEqualTo(Sample);
    }

    /// <summary>A custom value element.</summary>
    /// <param name="Number">The sample value.</param>
    private readonly record struct ValueItem(int Number);

    /// <summary>A wrapper that observes user-defined equality calls.</summary>
    private sealed class AdversarialType() : TypeDelegator(typeof(int))
    {
        /// <summary>Gets the equality call count.</summary>
        internal int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? o)
        {
            EqualityCalls++;
            return base.Equals(o);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => typeof(int).GetHashCode();
    }

    /// <summary>A custom reference element.</summary>
    /// <param name="Number">The sample value.</param>
    private sealed record ReferenceItem(int Number);

    /// <summary>A deliberately unregistered element.</summary>
    /// <param name="Number">The sample value.</param>
    private sealed record UnregisteredItem(int Number);

    /// <summary>An element registered concurrently.</summary>
    /// <param name="Number">The sample value.</param>
    private sealed record ConcurrentItem(int Number);
}
