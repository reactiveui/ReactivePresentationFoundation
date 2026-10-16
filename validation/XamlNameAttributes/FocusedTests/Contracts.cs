// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace XamlNameAttributesFocused;

/// <summary>Checks observable constructor storage on all naming attributes.</summary>
public sealed class Contracts
{
    /// <summary>Discovers inherited and replaced naming metadata using ordinary attribute reflection.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task InheritAndReplace()
    {
        CheckNames(new InheritedMetadata().GetType(), "BaseName", "BaseUid", "BaseKey");
        CheckNames(new ReplacedMetadata().GetType(), "ChildName", "ChildUid", "ChildKey");
        return Task.CompletedTask;
    }

    /// <summary>Preserves arbitrary names, including null and invalid identifiers.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PreserveNames()
    {
        const int LongNameLength = 4096;

        foreach (var value in new string?[] { null, string.Empty, " ", "Name", "a.b", "\0", "😀", new string('x', LongNameLength) })
        {
            Check(new System.Windows.Markup.RuntimeNamePropertyAttribute(value).Name, value);
            Check(new System.Windows.Markup.UidPropertyAttribute(value).Name, value);
            Check(new System.Windows.Markup.DictionaryKeyPropertyAttribute(value).Name, value);
        }

        return Task.CompletedTask;
    }

    /// <summary>Requires exact constructor input storage.</summary>
    /// <param name="actual">The returned property value.</param>
    /// <param name="expected">The constructor argument.</param>
    private static void Check(string? actual, string? expected)
    {
        if (ReferenceEquals(actual, expected))
        {
            return;
        }

        throw new InvalidOperationException("Expected the exact input reference.");
    }

    /// <summary>Checks reflected metadata on a fixture type.</summary>
    /// <param name="type">The fixture type.</param>
    /// <param name="name">The expected runtime name property.</param>
    /// <param name="uid">The expected localization property.</param>
    /// <param name="key">The expected dictionary key property.</param>
    private static void CheckNames(Type type, string name, string uid, string key)
    {
        var actualName = (System.Windows.Markup.RuntimeNamePropertyAttribute)Attribute.GetCustomAttribute(type, typeof(System.Windows.Markup.RuntimeNamePropertyAttribute), true)!;
        var actualUid = (System.Windows.Markup.UidPropertyAttribute)Attribute.GetCustomAttribute(type, typeof(System.Windows.Markup.UidPropertyAttribute), true)!;
        var actualKey = (System.Windows.Markup.DictionaryKeyPropertyAttribute)Attribute.GetCustomAttribute(type, typeof(System.Windows.Markup.DictionaryKeyPropertyAttribute), true)!;
        if (actualName.Name == name && actualUid.Name == uid && actualKey.Name == key)
        {
            return;
        }

        throw new InvalidOperationException("Inherited naming metadata did not resolve correctly.");
    }

    /// <summary>Declares the initial naming metadata.</summary>
    [System.Windows.Markup.RuntimeNameProperty("BaseName")]
    [System.Windows.Markup.UidProperty("BaseUid")]
    [System.Windows.Markup.DictionaryKeyProperty("BaseKey")]
    private class BaseMetadata
    {
        /// <summary>Gets the designated runtime name.</summary>
        public string BaseName => "Example";
    }

    /// <summary>Inherits all naming metadata.</summary>
    private sealed class InheritedMetadata : BaseMetadata;

    /// <summary>Replaces all naming metadata.</summary>
    [System.Windows.Markup.RuntimeNameProperty("ChildName")]
    [System.Windows.Markup.UidProperty("ChildUid")]
    [System.Windows.Markup.DictionaryKeyProperty("ChildKey")]
    private sealed class ReplacedMetadata : BaseMetadata;
}
