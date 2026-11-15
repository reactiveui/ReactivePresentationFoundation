// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Reads a property from inside its own coerce callback after the callback wrote the property again.</summary>
[NotInParallel]
public sealed class CoerceCallbackNestedWriteTests
{
    /// <summary>The value the property starts with.</summary>
    private const string Old = "old";

    /// <summary>How the callback writes the property before it reads it.</summary>
    private enum Write
    {
        /// <summary>The callback sets the property as a local value.</summary>
        Local,

        /// <summary>The callback sets the current value of the property.</summary>
        Current,
    }

    /// <summary>Verifies a local write of null inside the coerce callback of the same property is read back as null in the callback.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LocalWriteInsideTheCallbackIsReadBack()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Old);

        owner.Run(Write.Local);

        await Assert.That(owner.ReadInCallback).IsNull();
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsNull();
    }

    /// <summary>Verifies a current value write of null inside the coerce callback of the same property is read back as null in the callback.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CurrentWriteInsideTheCallbackIsReadBack()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Old);

        owner.Run(Write.Current);

        await Assert.That(owner.ReadInCallback).IsNull();
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsNull();
    }

    /// <summary>Owns a property whose coerce callback writes the property and reads it.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "NestedValue",
            typeof(string),
            typeof(Owner),
            new(null, null, static (owner, value) => ((Owner)owner).Coerce(value)));

        /// <summary>Gets the value the callback read after it wrote.</summary>
        internal object? ReadInCallback { get; private set; } = Old;

        /// <summary>Gets or sets how the callback writes the property.</summary>
        private Write? Mode { get; set; }

        /// <summary>Sets the property to null while the callback writes the property in the given way.</summary>
        /// <param name="mode">How the callback writes.</param>
        internal void Run(Write mode)
        {
            Mode = mode;
            SetValue(ValueProperty, null);
        }

        /// <summary>Writes the property again, once, and reads it.</summary>
        /// <param name="value">The value being set.</param>
        /// <returns>The value.</returns>
        private object? Coerce(object? value)
        {
            var mode = Mode;
            if (mode is null)
            {
                return value;
            }

            Mode = null;
            WriteAgain(mode.Value);
            ReadInCallback = GetValue(ValueProperty);
            return value;
        }

        /// <summary>Writes the property in the given way.</summary>
        /// <param name="mode">How the callback writes.</param>
        private void WriteAgain(Write mode)
        {
            if (mode == Write.Local)
            {
                SetValue(ValueProperty, null);
                return;
            }

            SetCurrentValue(ValueProperty, null);
        }
    }
}
