// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks default-view indexers, converter normalization, and retained binding arguments.</summary>
[NotInParallel]
public sealed class BindingRegisteredIndexerViewTests
{
    /// <summary>The feature switch for reflection-based CLR lookup.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The text displayed when no indexer matches.</summary>
    private const string FallbackText = "fallback";

    /// <summary>Reports a path error after the list, its default view, and its current item cannot match the indexer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnmatchedListIndexerReportsPathError()
    {
        var source = new List<string> { "first" };
        var target = new TextBlock();
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(List<string>));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(string));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[missing]")
            {
                Source = source,
                FallbackValue = FallbackText,
            });

            await Assert.That(target.Text).IsEqualTo(FallbackText);
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.PathError);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Resolves the current dictionary after the list or enumerable default view has no matching indexer.</summary>
    /// <param name="listSource">Whether the source gets a list view instead of an enumerable view.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task IndexerResolvesAgainstCurrentDictionary(bool listSource)
    {
        const string Key = "key";
        const string Value = "current value";
        var item = new Dictionary<string, string> { [Key] = Value };
        object source = listSource ? new List<Dictionary<string, string>> { item } : new EnumerableSource(item);
        var target = new TextBlock();
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(List<Dictionary<string, string>>));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(EnumerableSource));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Dictionary<string, string>));
        RuntimeTypeRegistration<string>.RegisterConverter();
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding($"[{Key}]")
            {
                Source = source,
                FallbackValue = FallbackText,
            });

            await Assert.That(target.Text).IsEqualTo(Value);
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Normalizes a typed argument without rejecting a property name with a leading dot.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConverterRetainsLeadingDotInPropertyName()
    {
        const int Index = 2;
        var converter = new PropertyPathConverter();
        var result = (PropertyPath)converter.ConvertFrom(new IntegerTypeResolver(), CultureInfo.InvariantCulture, "..Elements[(Int32)2]")!;

        await Assert.That(result.Path).IsEqualTo("..Elements[(0)]");
        await Assert.That(result.PathParameters.Count).IsEqualTo(1);
        await Assert.That(result.PathParameters[0]).IsEqualTo((object)Index);
    }

    /// <summary>Reuses the attached indexer argument when an explicit refresh reads the same owner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UpdateTargetRetainsCachedIndexerArgumentAfterPathParametersAreCleared()
    {
        const string Initial = "first";
        const string Updated = "updated";
        string[] source = [Initial];
        var path = new PropertyPath("[(0)]", 0);
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = source,
            Path = path,
            FallbackValue = FallbackText,
        });
        await Assert.That(target.Text).IsEqualTo(Initial);

        path.PathParameters.Clear();
        source[0] = Updated;
        expression.UpdateTarget();

        await Assert.That(target.Text).IsEqualTo(Updated);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Exposes one dictionary through enumeration without implementing IList.</summary>
    /// <param name="item">The collection's current item.</param>
    private sealed class EnumerableSource(Dictionary<string, string> item) : IEnumerable<Dictionary<string, string>>
    {
        /// <inheritdoc/>
        public IEnumerator<Dictionary<string, string>> GetEnumerator()
        {
            yield return item;
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Resolves the type name in the typed indexer test.</summary>
    private sealed class IntegerTypeResolver : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName == nameof(Int32) ? typeof(int) : null!;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
