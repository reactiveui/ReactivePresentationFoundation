// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies real protected application hooks and authorization consumers.</summary>
public sealed partial class DependencyPropertyReadOnlyApplicationTests
{
    /// <summary>Registers through the selected public entry point.</summary>
    /// <param name="name">The property name shared by a registration attempt and its retry.</param>
    /// <param name="attached">Whether to use attached registration.</param>
    /// <param name="metadata">The observed metadata.</param>
    /// <param name="validator">The real default validator.</param>
    /// <returns>The original authorization key.</returns>
    private static DependencyPropertyKey Register(string name, bool attached, PropertyMetadata metadata, ValidateValueCallback validator)
        => attached
            ? DependencyProperty.RegisterAttachedReadOnly(name, typeof(int), typeof(Owner), metadata, validator)
            : DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(Owner), metadata, validator);

    /// <summary>Gets the trace at the selected failure boundary.</summary>
    /// <param name="failValidation">Whether validation is reached.</param>
    /// <returns>The expected completed callback prefix.</returns>
    private static string ExpectedFailureTrace(bool failValidation) => failValidation ? "apply,validate" : "apply";

    /// <summary>Captures the original callback error.</summary>
    /// <param name="action">The registration or write.</param>
    /// <returns>The actual exception, or null.</returns>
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

    /// <summary>Checks an observable registration requirement.</summary>
    /// <param name="condition">Whether the requirement holds.</param>
    /// <param name="message">The failed invariant.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Allows tests to use the actual protected key overload.</summary>
    private class Owner : DependencyObject
    {
        /// <summary>Writes with the returned registration key.</summary>
        /// <param name="key">The real authorization key.</param>
        /// <param name="value">The requested value.</param>
        public void Assign(DependencyPropertyKey key, object value) => SetValue(key, value);
    }

    /// <summary>Receives a key-authorized metadata override.</summary>
    private sealed class DerivedOwner : Owner;

    /// <summary>Observes the protected application point before sealing and registration publication.</summary>
    private sealed class ApplicationMetadata : PropertyMetadata
    {
        /// <summary>Gets the protected metadata sealing state through its real derived observer.</summary>
        public bool Sealed => IsSealed;

        /// <summary>Gets the actual application and validation order.</summary>
        public List<string> Trace { get; } = [];

        /// <summary>Gets or sets a user callback at application.</summary>
        public Action? ApplicationAction { get; set; }

        /// <summary>Gets or sets a user callback during default validation.</summary>
        public Action? ValidationAction { get; set; }

        /// <summary>Gets the property received by application.</summary>
        public DependencyProperty? AppliedProperty { get; private set; }

        /// <summary>Gets the override target received by application.</summary>
        public Type? TargetType { get; private set; }

        /// <summary>Gets the authority observed before application completes.</summary>
        public bool ObservedReadOnly { get; private set; }

        /// <summary>Gets whether application incorrectly ran after sealing.</summary>
        public bool SealedDuringApplication { get; private set; }

        /// <summary>Records the actual validator boundary.</summary>
        /// <param name="value">The proposed default or later assigned value.</param>
        /// <returns>Whether the integer value is accepted.</returns>
        public bool Validate(object? value)
        {
            Trace.Add("validate");
            ValidationAction?.Invoke();
            return value is int;
        }

        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            base.OnApply(dp, targetType);
            AppliedProperty = dp;
            TargetType = targetType;
            ObservedReadOnly = dp.ReadOnly;
            SealedDuringApplication = IsSealed;
            Trace.Add("apply");
            ApplicationAction?.Invoke();
        }
    }
}
