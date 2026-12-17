// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary CLR binding paths with and without registered metadata.</summary>
[NotInParallel]
public sealed class BindingRegisteredClrPathTests
{
    /// <summary>The nested CLR path.</summary>
    private const string ChildNamePath = "Child.Name";

    /// <summary>The replacement leaf value.</summary>
    private const string Second = "second";

    /// <summary>Registered nested owners resolve and track replacement and leaf changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredNestedPathTracksChangesAndMissingMembers()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Root));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Leaf));
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, false);
        try
        {
            var first = new Leaf { Name = "first" };
            var root = new Root { Child = first };
            var target = new TextBlock();
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(ChildNamePath) { Source = root });
            await Assert.That(target.Text).IsEqualTo("first");
            first.Name = "updated";
            await Assert.That(target.Text).IsEqualTo("updated");
            var second = new Leaf { Name = Second };
            root.Child = second;
            await Assert.That(target.Text).IsEqualTo(Second);
            first.Name = "stale";
            await Assert.That(target.Text).IsEqualTo(Second);
            second.Name = "new";
            await Assert.That(target.Text).IsEqualTo("new");

            var missingTarget = new TextBlock();
            using var missing = missingTarget.SetBinding(TextBlock.TextProperty, new Binding("Child.Missing") { Source = root, FallbackValue = "fallback" });
            await Assert.That(missingTarget.Text).IsEqualTo("fallback");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>Missing owner metadata fails explicitly and a later registration permits a fresh binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingNestedRegistrationCanBeRetried()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(RetryRoot));
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, false);
        try
        {
            var root = new RetryRoot { Child = new RetryLeaf { Name = "ready" } };
            var target = new TextBlock();
            await Assert.That(() => target.SetBinding(TextBlock.TextProperty, new Binding(ChildNamePath) { Source = root }))
                .Throws<RuntimeTypeRegistrationException>();
            RuntimeTypeRegistry.RegisterPropertyLookup(typeof(RetryLeaf));
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(ChildNamePath) { Source = root });
            await Assert.That(target.Text).IsEqualTo("ready");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>Reflection-enabled binding continues to resolve an unregistered owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionFallbackResolvesUnregisteredOwner()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, true);
        try
        {
            var target = new TextBlock();
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Name") { Source = new ReflectionOnlyLeaf { Name = "reflection" } });
            await Assert.That(target.Text).IsEqualTo("reflection");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>A notifying owner of the nested path.</summary>
    private sealed class Root : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the current nested owner.</summary>
        public Leaf Child
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Child)));
            }
        } = new();
    }

    /// <summary>A notifying leaf of the nested path.</summary>
    private sealed class Leaf : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the displayed name.</summary>
        public string Name
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        } = string.Empty;
    }

    /// <summary>An owner registered before its nested type.</summary>
    private sealed class RetryRoot
    {
        /// <summary>Gets or sets the nested owner.</summary>
        public RetryLeaf Child { get; set; } = new();
    }

    /// <summary>A nested owner registered after a failed lookup.</summary>
    private sealed class RetryLeaf
    {
        /// <summary>Gets or sets its name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>A source used only with reflection fallback.</summary>
    private sealed class ReflectionOnlyLeaf
    {
        /// <summary>Gets or sets its name.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
