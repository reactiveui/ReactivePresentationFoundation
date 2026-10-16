// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides real binding/style sources with observable external transfer counts.</summary>
public sealed partial class InvalidatePropertyIntegrationTests
{
    /// <summary>The original accepted source value.</summary>
    private const int Raw = 40;

    /// <summary>The independently accepted later source.</summary>
    private const int Nested = 60;

    /// <summary>The obsolete enclosing candidate.</summary>
    private const int Outer = 25;

    /// <summary>The external coercion constraint.</summary>
    private const int Constraint = 20;

    /// <summary>The untouched metadata value.</summary>
    private const int Default = 10;

    /// <summary>The raw brush base.</summary>
    private const double RawOpacity = .4;

    /// <summary>The accepted current modifier.</summary>
    private const double CurrentOpacity = .3;

    /// <summary>The existing animation's constant output.</summary>
    private const double AnimatedOpacity = .8;

    /// <summary>Checks an operational source-preservation requirement.</summary>
    /// <param name="condition">Whether it holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exposes a canonical binding property without inventing an external provider refresh policy.</summary>
    private sealed class Source
    {
        /// <summary>The unnotified external storage.</summary>
        private int _value;

        /// <summary>Gets or sets the real external binding value.</summary>
        public int Value
        {
            get
            {
                Reads++;
                return _value;
            }

            set
            {
                Writes++;
                _value = value;
            }
        }

        /// <summary>Gets the actual binding getter count.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets the actual binding setter count.</summary>
        internal int Writes { get; private set; }

        /// <summary>Changes unnotified external state without a binding transfer request.</summary>
        /// <param name="value">The external value.</param>
        internal void AssignSilently(int value) => _value = value;
    }

    /// <summary>Owns actual FrameworkElement sources and one callback-bearing metadata constraint.</summary>
    private sealed class Element : FrameworkElement
    {
        /// <summary>Identifies the actual bound/styled value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "InvalidateIntegrationValue",
            typeof(int),
            typeof(Element),
            new(Default, null, static (owner, value) => ((Element)owner).Coerce((int)value)));

        /// <summary>Gets or sets the current external constraint.</summary>
        internal int Ceiling { get; set; } = Nested;

        /// <summary>Gets or sets a callback consumed before running nested application work.</summary>
        internal Func<int, int>? Coercing { get; set; }

        /// <summary>Evaluates the current metadata constraint.</summary>
        /// <param name="value">The preserved raw value.</param>
        /// <returns>The candidate effective result.</returns>
        private int Coerce(int value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? Math.Min(value, Ceiling) : callback(value);
        }
    }
}
