// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Exercises explicit accessor identities through actual public binding transfers.</summary>
public sealed partial class BindingPathParameterTests
{
    /// <summary>The original exact source value.</summary>
    private const int Initial = 7;

    /// <summary>The later exact source value.</summary>
    private const int Changed = 19;

    /// <summary>The explicitly written source value.</summary>
    private const int Edited = 23;

    /// <summary>Checks all supported parameter identities supply reads, writes, types and resolved metadata.</summary>
    /// <param name="kind">The exact accessor kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("dependency")]
    [Arguments("property")]
    [Arguments("descriptor")]
    public async Task ExactAccessorIdentityControlsTwoWayTransfer(string kind)
    {
        var source = CreateSource(kind);
        var converter = new NumberConverter();
        var target = new TextBox();
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = source,
            Path = new(source.Accessor),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = converter,
        });
        var initial = target.Text;
        var owner = expression.ResolvedSource;
        var name = expression.ResolvedSourcePropertyName;
        source.Actual = Changed;
        var changed = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, Edited.ToString(CultureInfo.InvariantCulture));
        var beforeUpdate = source.Actual;
        expression.UpdateSource();
        var afterUpdate = source.Actual;
        var reverseType = converter.ReverseType;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        await Assert.That(initial).IsEqualTo(Initial.ToString(CultureInfo.InvariantCulture));
        await Assert.That(changed).IsEqualTo(Changed.ToString(CultureInfo.InvariantCulture));
        await Assert.That(owner).IsSameReferenceAs(source);
        await Assert.That(name).IsEqualTo("Number");
        await Assert.That(beforeUpdate).IsEqualTo(Changed);
        await Assert.That(afterUpdate).IsEqualTo(Edited);
        await Assert.That(reverseType).IsEqualTo(typeof(int));
        await Assert.That(source.DecoyWrites).IsEqualTo(0);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Automatic reverse transfers use an injected dependency property without a CLR wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DependencyPropertyWithoutWrapperSupportsAutomaticSourceUpdate()
    {
        var source = new DependencySource();
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = source,
            Path = new(DependencySource.ExactProperty),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        target.SetCurrentValue(TextBox.TextProperty, Edited.ToString(CultureInfo.InvariantCulture));
        await Assert.That(source.GetValue(DependencySource.ExactProperty)).IsEqualTo(Edited);
        await Assert.That(source.Number).IsEqualTo("shadow");
        await Assert.That(source.DecoyWrites).IsEqualTo(0);
    }

    /// <summary>OneWay permits readonly accessors while reflective directions reject genuine readonly leaves.</summary>
    /// <param name="kind">The exact readonly accessor kind.</param>
    /// <param name="defaultMode">Whether target metadata selects the reflective direction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("dependency", false)]
    [Arguments("dependency", true)]
    [Arguments("property", false)]
    [Arguments("descriptor", false)]
    public async Task ReadOnlyLeavesRemainReadableAndRejectReflectiveModes(string kind, bool defaultMode)
    {
        var source = new ReadOnlySource();
        source.Assign(Initial);
        object accessor = kind switch
        {
            "dependency" => ReadOnlySource.ReadOnlyProperty,
            "property" => typeof(ReadOnlySource).GetProperty(nameof(ReadOnlySource.Number))!,
            _ => new NumberDescriptor(true),
        };
        object owner = kind == "descriptor" ? new DescriptorSource() : source;
        var target = new TextBox();
        _ = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding { Source = owner, Path = new(accessor), Mode = BindingMode.OneWay });
        var initial = target.Text;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        await Assert.That(initial).IsEqualTo(Initial.ToString(CultureInfo.InvariantCulture));
        await Assert.That(() => BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = owner,
            Path = new(accessor),
            Mode = defaultMode ? BindingMode.Default : BindingMode.TwoWay,
        })).Throws<InvalidOperationException>();
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
    }

    /// <summary>Selects a fixture with a real, conflicting property of the same public name.</summary>
    /// <param name="kind">The requested accessor mechanism.</param>
    /// <returns>The exact source fixture.</returns>
    private static IExactSource CreateSource(string kind) => kind switch
    {
        "dependency" => new DependencySource(),
        "property" => new ShadowSource(),
        _ => new DescriptorSource(),
    };

    /// <summary>Captures the reverse-transfer type supplied by the resolved accessor.</summary>
    private sealed class NumberConverter : IValueConverter
    {
        /// <summary>Gets the actual requested source type.</summary>
        internal Type? ReverseType { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is int number ? number.ToString(CultureInfo.InvariantCulture) : value;

        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            ReverseType = targetType;
            return int.Parse((string)value!, CultureInfo.InvariantCulture);
        }
    }
}
