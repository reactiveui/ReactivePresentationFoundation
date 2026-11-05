// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF schema access to the dictionary Source member.</summary>
public sealed class ResourceDictionaryXamlSourceMemberTests
{
    /// <summary>The known setter propagates the original source loading failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceMemberPropagatesSetterException()
    {
        var source = new Uri($"source-member-{Guid.NewGuid():N}.xaml", UriKind.Relative);
        var expected = new InvalidOperationException("Source factory failure.");
        ResourceDictionary.RegisterSource(source, () => throw expected);
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(ResourceDictionary)).GetMember(nameof(ResourceDictionary.Source));

        var actual = await Assert.That(() => member.Invoker.SetValue(new ResourceDictionary(), source)).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
    }

    /// <summary>Inherited canonical access uses the same direct setter and getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedSourceMemberUsesCanonicalAccessors()
    {
        var source = new Uri($"source-member-{Guid.NewGuid():N}.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(InheritedDictionary)).GetMember(nameof(ResourceDictionary.Source));
        var dictionary = new InheritedDictionary();

        member.Invoker.SetValue(dictionary, source);

        await Assert.That(member.Invoker.GetValue(dictionary)).IsSameReferenceAs(source);
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(() => member.Invoker.SetValue(dictionary, new())).Throws<InvalidCastException>();
    }

    /// <summary>A hidden property keeps its own type and setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenSourceMemberUsesDerivedProperty()
    {
        var member = XamlReader.GetWpfSchemaContext().GetXamlType(typeof(HiddenSourceDictionary)).GetMember(nameof(ResourceDictionary.Source));
        var dictionary = new HiddenSourceDictionary();
        var source = new object();

        member.Invoker.SetValue(dictionary, source);

        await Assert.That(member.Type.UnderlyingType).IsEqualTo(typeof(object));
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(((ResourceDictionary)dictionary).Source).IsNull();
    }

    /// <summary>Exercises inherited canonical source lookup.</summary>
    public sealed class InheritedDictionary : ResourceDictionary;

    /// <summary>Exercises a custom member hiding the canonical source property.</summary>
    public sealed class HiddenSourceDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets a custom source value.</summary>
        public new object? Source { get; set; }
    }
}
