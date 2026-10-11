// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Windows.Navigation;

/// <summary>Represents an entry in the back or forward navigation history.</summary>
[Serializable]
public partial class JournalEntry : DependencyObject, ISerializable
{
    /// <summary>Identifies the <c>JournalEntry.KeepAlive</c> attached property.</summary>
    public static readonly DependencyProperty KeepAliveProperty = DependencyProperty.RegisterAttached(
        "KeepAlive",
        typeof(bool),
        typeof(JournalEntry),
        new(false));

    /// <summary>Identifies the <c>JournalEntry.Name</c> attached property.</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.RegisterAttached(
        nameof(Name),
        typeof(string),
        typeof(JournalEntry),
        new(string.Empty));

    /// <summary>Initializes a new instance of the <see cref="JournalEntry"/> class.</summary>
    internal JournalEntry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="JournalEntry"/> class from serialized data.</summary>
    /// <param name="info">The serialized data.</param>
    /// <param name="context">The serialization context.</param>
    protected JournalEntry(SerializationInfo info, StreamingContext context)
    {
        ArgumentNullException.ThrowIfNull(info);
        Name = info.GetString(nameof(Name)) ?? string.Empty;
        var source = info.GetString(nameof(Source));
        Source = source is null ? null : new Uri(source, UriKind.RelativeOrAbsolute);
    }

    /// <summary>Gets the application defined state saved with this entry.</summary>
    public CustomContentState? CustomContentState { get; internal set; }

    /// <summary>Gets or sets the display name of the entry.</summary>
    public string Name
    {
        get => GetName(this);
        set => SetName(this, value);
    }

    /// <summary>Gets or sets the URI of the journaled content.</summary>
    public Uri? Source { get; set; }

    /// <summary>Gets or sets the absolute URI of the journaled content, including its fragment, which a journal navigation loads again.</summary>
    internal Uri? ResolvedSource { get; set; }

    /// <summary>Gets or sets the retained content, when the content is journaled by reference.</summary>
    internal object? Content { get; set; }

    /// <summary>Gets or sets the navigation service that recorded the entry.</summary>
    internal NavigationService? Service { get; set; }

    /// <summary>Gets the value of the <c>KeepAlive</c> attached property.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>Whether the element's content is kept alive in the journal.</returns>
    public static bool GetKeepAlive(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(KeepAliveProperty)!;
    }

    /// <summary>Sets the value of the <c>KeepAlive</c> attached property.</summary>
    /// <param name="dependencyObject">The element to change.</param>
    /// <param name="keepAlive">Whether the content is kept alive.</param>
    public static void SetKeepAlive(DependencyObject dependencyObject, bool keepAlive)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        dependencyObject.SetValue(KeepAliveProperty, keepAlive);
    }

    /// <summary>Gets the value of the <c>Name</c> attached property.</summary>
    /// <param name="dependencyObject">The element to read.</param>
    /// <returns>The journal entry name.</returns>
    public static string GetName(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return (string)dependencyObject.GetValue(NameProperty)!;
    }

    /// <summary>Sets the value of the <c>Name</c> attached property.</summary>
    /// <param name="dependencyObject">The element to change.</param>
    /// <param name="name">The journal entry name.</param>
    public static void SetName(DependencyObject dependencyObject, string name)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        dependencyObject.SetValue(NameProperty, name);
    }

    /// <summary>Writes the serializable state of the entry.</summary>
    /// <param name="info">The destination.</param>
    /// <param name="context">The serialization context.</param>
    public virtual void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        ArgumentNullException.ThrowIfNull(info);
        info.AddValue(nameof(Name), Name);
        info.AddValue(nameof(Source), Source?.OriginalString);
    }
}
