// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks converter-backed property-group indexers.</summary>
[NotInParallel]
public sealed class PropertyGroupIndexerConverterTests
{
    /// <summary>Grouping observes the current index converter and retains its unset result on failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupIndexerUsesCurrentConverter()
    {
        var group = new PropertyGroupDescription("[token]");
        var item = new IndexedItem();
        await Assert.That(group.GroupNameFromItem(item, 0, CultureInfo.InvariantCulture)).IsEqualTo((object)"token");
        var provider = TypeDescriptor.AddAttributes(typeof(string), new TypeConverterAttribute(typeof(OverrideConverter)));
        try
        {
            await Assert.That(group.GroupNameFromItem(item, 0, CultureInfo.InvariantCulture)).IsEqualTo((object)"override:token");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(string));
            TypeDescriptor.Refresh(typeof(string));
        }

        await Assert.That(group.GroupNameFromItem(item, 0, CultureInfo.InvariantCulture)).IsEqualTo((object)"token");
        var missing = new PropertyGroupDescription("[invalid]");
        await Assert.That(ReferenceEquals(missing.GroupNameFromItem(new IntegerIndexedItem(), 0, CultureInfo.InvariantCulture), DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>An object with a converter-backed indexer.</summary>
    public sealed class IndexedItem
    {
        /// <summary>Returns the converted index text.</summary>
        /// <param name="key">The converted key.</param>
        /// <returns>The key text.</returns>
        public string this[string key] => key;
    }

    /// <summary>An object with a numeric indexer.</summary>
    public sealed class IntegerIndexedItem
    {
        /// <summary>Returns the supplied index.</summary>
        /// <param name="index">The numeric index.</param>
        /// <returns>The provided value.</returns>
        public int this[int index] => index;
    }

    /// <summary>Identifies a dynamically installed converter.</summary>
    public sealed class OverrideConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc />
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => $"override:{(string)value}";
    }
}
