// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native WPF equality according to the property's declared type.</summary>
public sealed class DependencyObjectEqualityTests
{
    /// <summary>The independently chosen string length.</summary>
    private const int TextLength = 3;

    /// <summary>The independently chosen scalar value.</summary>
    private const int Scalar = 42;

    /// <summary>Equal reference values still publish when their identities differ.</summary>
    /// <param name="declaredObject">Whether the property is declared as object.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DistinctEqualReferencesPublish(bool declaredObject)
    {
        var changes = 0;
        var property = DependencyProperty.Register(
            $"Reference{Guid.NewGuid():N}",
            declaredObject ? typeof(object) : typeof(EqualBox),
            typeof(Owner),
            new(null, (_, _) => changes++));
        var owner = new Owner();
        var first = new EqualBox();
        var second = new EqualBox();
        owner.SetValue(property, first);
        var observed = 0;
        using var subscription = owner.ObserveChanges(property).Subscribe(new Observer(_ => observed++));
        changes = 0;
        first.Calls = 0;
        owner.SetValue(property, second);
        var actualChanges = changes;
        var calls = first.Calls;
        var storedSecond = ReferenceEquals(owner.GetValue(property), second);

        await Assert.That(actualChanges).IsEqualTo(1);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(storedSecond).IsTrue();
        await Assert.That(observed).IsEqualTo(1);
    }

    /// <summary>Strings and boxed scalars use equality only for a matching declared type.</summary>
    /// <param name="declaredObject">Whether the property is declared as object.</param>
    /// <param name="text">Whether the value is a string rather than an integer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DeclaredTypeControlsEquality(bool declaredObject, bool text)
    {
        var changes = 0;
        var type = text ? typeof(string) : typeof(int);
        object first = text ? new string('x', TextLength) : (object)Scalar;
        object second = text ? new string('x', TextLength) : (object)Scalar;
        var property = DependencyProperty.Register(
            $"Scalar{Guid.NewGuid():N}",
            declaredObject ? typeof(object) : type,
            typeof(Owner),
            new(text || declaredObject ? null : 0, (_, _) => changes++));
        var owner = new Owner();
        owner.SetValue(property, first);
        changes = 0;
        owner.SetValue(property, second);
        var actualChanges = changes;
        var storedSecond = ReferenceEquals(owner.GetValue(property), second);

        await Assert.That(actualChanges).IsEqualTo(declaredObject ? 1 : 0);
        await Assert.That(storedSecond).IsTrue();
    }

    /// <summary>Supplies an independent property owner.</summary>
    private sealed class Owner : DependencyObject;

    /// <summary>Records actual typed property-change delivery.</summary>
    /// <param name="next">The observation callback.</param>
    private sealed class Observer(Action<RPF.Core.ReactivePropertyChange<object?>> next) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => next(value);
    }

    /// <summary>Exposes accidental calls to reference value equality.</summary>
    private sealed class EqualBox
    {
        /// <summary>Gets or sets the actual equality call count.</summary>
        internal int Calls { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            Calls++;
            return obj is EqualBox;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }
}
