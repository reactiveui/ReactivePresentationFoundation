// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Owns narrow assertions and public provider/virtual-dispatch controls.</summary>
public sealed partial class ArrayExtensionTests
{
    /// <summary>Captures a real error without altering its identity.</summary>
    /// <param name="action">The public operation.</param>
    /// <returns>The original error, or null when the operation succeeds.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Fails only a concrete required behavior.</summary>
    /// <param name="condition">The required predicate.</param>
    /// <param name="message">The failed behavior.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>A service provider that must never be consulted.</summary>
    private sealed class ThrowingProvider : IServiceProvider
    {
        /// <summary>Gets the actual request count.</summary>
        public int Calls { get; private set; }

        /// <summary>Throws on every actual service request.</summary>
        /// <param name="serviceType">The requested service.</param>
        /// <returns>No value because requests throw.</returns>
        public object? GetService(Type serviceType)
        {
            Calls++;
            throw new InvalidOperationException(serviceType.FullName);
        }
    }

    /// <summary>A derived extension witnesses base-slot dispatch.</summary>
    private sealed class DerivedArray : ArrayExtension
    {
        /// <summary>Returns the derived marker.</summary>
        /// <param name="serviceProvider">The unused provider.</param>
        /// <returns>The distinct derived marker.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => SecondNumber;
    }
}
