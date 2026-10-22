// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks property path construction, mutation and text conversion contracts.</summary>
public sealed class PropertyPathContractTests
{
    /// <summary>The invariant typed indexer value.</summary>
    private const double IndexerNumber = 1.5;

    /// <summary>Checks that current-item paths preserve their assigned text.</summary>
    /// <returns>The test completion.</returns>
    [Test]
    public async Task NullAndEmptyPathsAreRetained()
    {
        var path = new PropertyPath((string)null!, (object[])null!);
        await Assert.That(path.Path).IsNull();
        await Assert.That(path.PathParameters.Count).IsEqualTo(0);
        path.Path = string.Empty;
        await Assert.That(path.Path).IsEqualTo(string.Empty);
        await Assert.That(new PropertyPath("Text").Path).IsEqualTo("Text");
    }

    /// <summary>Checks the supported accessor identities and rejected object parameter.</summary>
    /// <returns>The test completion.</returns>
    [Test]
    public async Task AccessorConstructorValidatesReferencedParameter()
    {
        var property = typeof(TextBlock).GetProperty(nameof(TextBlock.Text))!;
        var descriptor = TypeDescriptor.GetProperties(typeof(TextBlock))[nameof(TextBlock.Text)]!;
        foreach (var accessor in new object[] { TextBlock.TextProperty, property, descriptor })
        {
            var path = new PropertyPath(accessor);
            await Assert.That(path.Path).IsEqualTo("(0)");
            await Assert.That(ReferenceEquals(path.PathParameters[0], accessor)).IsTrue();
        }

        await Assert.That(static () => new PropertyPath((object)"Text")).Throws<InvalidOperationException>();
        await Assert.That(static () => new PropertyPath((object)null!)).Throws<InvalidOperationException>();
        await Assert.That(new PropertyPath("Text", new object()).PathParameters.Count).IsEqualTo(1);
    }

    /// <summary>Checks defensive copying, stable collection identity and failed mutation retention.</summary>
    /// <returns>The test completion.</returns>
    [Test]
    public async Task PathAndParameterMutationsRetainAssignedState()
    {
        object[] arguments = [TextBlock.TextProperty];
        var path = new PropertyPath("(0)", arguments);
        var parameters = path.PathParameters;
        arguments[0] = new();
        path.Path = "Other";
        await Assert.That(ReferenceEquals(parameters, path.PathParameters)).IsTrue();
        await Assert.That(ReferenceEquals(parameters[0], TextBlock.TextProperty)).IsTrue();
        path.Path = "(0)";
        await Assert.That(() => parameters[0] = new()).Throws<InvalidOperationException>();
        await Assert.That(parameters[0].GetType()).IsEqualTo(typeof(object));
        await Assert.That(() => path.Path = "(").Throws<InvalidOperationException>();
        await Assert.That(path.Path).IsEqualTo("(");
    }

    /// <summary>Checks the strict converter capability and exception types.</summary>
    /// <returns>The test completion.</returns>
    [Test]
    public async Task ConverterRejectsUnsupportedInputs()
    {
        var converter = new PropertyPathConverter();
        await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertTo(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(typeof(int))).IsFalse();
        await Assert.That(() => converter.ConvertFrom(null!, CultureInfo.InvariantCulture, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => converter.ConvertFrom(1)).Throws<ArgumentException>();
        await Assert.That(() => converter.ConvertTo(null!, typeof(string))).Throws<ArgumentNullException>();
        await Assert.That(() => converter.ConvertTo(new(), typeof(string))).Throws<ArgumentException>();
        await Assert.That(() => converter.ConvertTo(new PropertyPath("Text"), typeof(int))).Throws<ArgumentException>();
        await Assert.That(TypeDescriptor.GetConverter(typeof(PropertyPath)).GetType()).IsEqualTo(typeof(PropertyPathConverter));
    }

    /// <summary>Checks preservation of unnormalized escaped strings and accessor expansion.</summary>
    /// <returns>The test completion.</returns>
    [Test]
    public async Task ConverterPreservesEscapedTextAndExpandsParameters()
    {
        var converter = new PropertyPathConverter();
        const string text = "Items[a^,b^]c^^d].Text";
        var path = (PropertyPath)converter.ConvertFrom(null!, CultureInfo.GetCultureInfo("fr-FR"), text)!;
        await Assert.That(converter.ConvertToString(path)).IsEqualTo(text);
        var parameterized = new PropertyPath("(0).Length", typeof(TextBlock).GetProperty(nameof(TextBlock.Text))!);
        await Assert.That(converter.ConvertToString(parameterized)).IsEqualTo("(TextBlock.Text).Length");
        var indexer = new PropertyPath("[(0)]", "a,b");

        // WPF writes the parameter value verbatim, including delimiters, without re-escaping.
        await Assert.That(converter.ConvertToString(indexer)).IsEqualTo("[(String)a,b]");
    }

    /// <summary>Checks context resolution and invariant parsing of typed indexer values.</summary>
    /// <returns>The test completion.</returns>
    [Test]
    public async Task ConverterUsesContextForAccessorAndTypedIndexerResolution()
    {
        var converter = new PropertyPathConverter();
        var context = new ResolverContext();
        var path = (PropertyPath)converter.ConvertFrom(context, CultureInfo.GetCultureInfo("fr-FR"), "(Owner.Text)[(Number)1.5]")!;
        await Assert.That(path.Path).IsEqualTo("(0)[(1)]");
        await Assert.That(ReferenceEquals(path.PathParameters[0], TextBlock.TextProperty)).IsTrue();
        await Assert.That(path.PathParameters[1]).IsEqualTo((object)IndexerNumber);
        await Assert.That(() => converter.ConvertFrom(context, CultureInfo.InvariantCulture, "(2)")).Throws<InvalidOperationException>();
        await Assert.That(() => converter.ConvertFrom(context, CultureInfo.InvariantCulture, "(Unknown.Text)")).Throws<InvalidOperationException>();
    }

    /// <summary>Provides deterministic property and indexer type lookup.</summary>
    private sealed class ResolverContext : ITypeDescriptorContext, IXamlTypeResolver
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
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName switch
        {
            "Owner" => typeof(TextBlock),
            "Number" => typeof(double),
            _ => null!,
        };

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
