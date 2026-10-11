// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Provides statically typed source fixtures for compiled binding tests.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>The first source value.</summary>
    private const string InitialText = "initial";

    /// <summary>The changed source value.</summary>
    private const string ChangedText = "changed";

    /// <summary>The replacement context value.</summary>
    private const string ReplacementText = "replacement";

    /// <summary>The unavailable route fallback.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The explicit null replacement.</summary>
    private const string NullText = "null";

    /// <summary>The first numeric source value.</summary>
    private const decimal InitialNumber = 12.5M;

    /// <summary>The edited numeric source value.</summary>
    private const decimal ChangedNumber = 23.5M;

    /// <summary>The listener count for two independent expressions.</summary>
    private const int TwoListeners = 2;

    /// <summary>Creates a writable typed leaf definition.</summary>
    /// <returns>The reusable binding.</returns>
    private static CompiledBinding<string?> CreateDefinition() => CompiledBinding.Create<Model, string?>(
        static root => new(root.Text),
        static (root, value) =>
        {
            root.Text = value;
            return true;
        },
        static (root, observer) => observer.Observe(root, nameof(Model.Text)));

    /// <summary>Creates a nullable intermediate route definition.</summary>
    /// <returns>The reusable binding.</returns>
    private static CompiledBinding<string?> CreateNestedDefinition() => CompiledBinding.Create<Model, string?>(
        static root => root.Child is { } child ? new(child.Text) : default,
        static (root, value) =>
        {
            if (root.Child is not { } child)
            {
                return false;
            }

            child.Text = value;
            return true;
        },
        static (root, observer) =>
        {
            observer.Observe(root, nameof(Model.Child));
            observer.Observe(root.Child, nameof(Model.Text));
        });

    /// <summary>Counts real notification subscriptions and exposes generated source members.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <summary>The underlying property notification handlers.</summary>
        private PropertyChangedEventHandler? _propertyChanged;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _propertyChanged += value;
                ListenerCount++;
            }

            remove
            {
                _propertyChanged -= value;
                ListenerCount--;
            }
        }

        /// <summary>Gets the number of retained property-change handlers.</summary>
        public int ListenerCount { get; private set; }

        /// <summary>Gets or sets the nullable text leaf.</summary>
        public string? Text
        {
            get;
            set
            {
                field = value;
                _propertyChanged?.Invoke(this, new(nameof(Text)));
            }
        }

        /// <summary>Gets or sets the intermediate source owner.</summary>
        public Model? Child
        {
            get;
            set
            {
                field = value;
                _propertyChanged?.Invoke(this, new(nameof(Child)));
            }
        }

        /// <summary>Gets or sets a scalar source value.</summary>
        public decimal Number
        {
            get;
            set
            {
                field = value;
                _propertyChanged?.Invoke(this, new(nameof(Number)));
            }
        }
    }
}
