// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks admitted nonvisual source routes retain exact parameterized accessors.</summary>
public sealed partial class BindingPathParameterTests
{
    /// <summary>The independently registered receiving property on a real Freezable.</summary>
    private static readonly DependencyProperty OutputProperty = DependencyProperty.RegisterAttached("ParameterizedOutput", typeof(int), typeof(BindingPathParameterTests), new(0));

    /// <summary>Explicit and inherited Freezable sources use the same exact accessor and live observation.</summary>
    /// <param name="kind">The exact accessor kind.</param>
    /// <param name="inherited">Whether a real Freezable mentor supplies the source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("dependency", false)]
    [Arguments("dependency", true)]
    [Arguments("property", false)]
    [Arguments("property", true)]
    [Arguments("descriptor", false)]
    [Arguments("descriptor", true)]
    public async Task FreezableOneWayRoutesRetainParameterizedAccessors(string kind, bool inherited)
    {
        var source = CreateSource(kind);
        var target = new SolidColorBrush();
        var mentor = new Border { DataContext = source, Background = target };
        var binding = new Binding { Path = new(source.Accessor), Mode = BindingMode.OneWay };
        if (!inherited)
        {
            binding.Source = source;
        }

        var expression = (BindingExpression)BindingOperations.SetBinding(target, OutputProperty, binding);
        var initial = target.GetValue(OutputProperty);
        source.Actual = Changed;
        var changed = target.GetValue(OutputProperty);
        var owner = expression.ResolvedSource;
        var name = expression.ResolvedSourcePropertyName;
        var replacement = CreateSource(kind);
        replacement.Actual = Edited;
        mentor.DataContext = replacement;
        var contextChanged = target.GetValue(OutputProperty);
        source.Actual = Initial;
        var oldNotification = target.GetValue(OutputProperty);
        BindingOperations.ClearBinding(target, OutputProperty);
        mentor.Background = null;
        await Assert.That(initial).IsEqualTo(Initial);
        await Assert.That(changed).IsEqualTo(Changed);
        await Assert.That(owner).IsSameReferenceAs(source);
        await Assert.That(name).IsEqualTo("Number");
        await Assert.That(contextChanged).IsEqualTo(inherited ? Edited : Changed);
        await Assert.That(oldNotification).IsEqualTo(inherited ? Edited : Initial);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>OneTime descriptor paths read and explicitly refresh without introducing a live producer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonvisualOneTimeParameterizedDescriptorRemainsSnapshotOnly()
    {
        var source = new DescriptorSource();
        var target = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(target, OutputProperty, new Binding
        {
            Source = source,
            Path = new(source.Accessor),
            Mode = BindingMode.OneTime,
        });
        var initial = target.GetValue(OutputProperty);
        source.Actual = Changed;
        var ignored = target.GetValue(OutputProperty);
        expression.UpdateTarget();
        var refreshed = target.GetValue(OutputProperty);
        BindingOperations.ClearBinding(target, OutputProperty);
        await Assert.That(initial).IsEqualTo(Initial);
        await Assert.That(ignored).IsEqualTo(Initial);
        await Assert.That(refreshed).IsEqualTo(Changed);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }
}
