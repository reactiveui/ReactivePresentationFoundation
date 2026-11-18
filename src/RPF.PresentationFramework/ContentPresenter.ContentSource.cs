// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/TemplateContent.cs.
namespace System.Windows.Controls;

/// <content>Takes the content of the templated control by the <see cref="ContentSource"/> of the presenter.</content>
public partial class ContentPresenter
{
    /// <summary>The content source that names the content properties of a content control.</summary>
    private const string ContentSourceContent = "Content";

    /// <summary>The content source that names the header properties of a headered control.</summary>
    private const string ContentSourceHeader = "Header";

    /// <summary>The content source that names the icon of a menu item.</summary>
    private const string ContentSourceIcon = "Icon";

    /// <summary>The content source that names the selected content of a tab control.</summary>
    private const string ContentSourceSelectedContent = "SelectedContent";

    /// <summary>
    /// Reads the content, template, template selector and string format that the templated control has for a content source. WPF binds the
    /// four properties of a presenter to the properties of the control that have the source as their prefix when it loads a template; a
    /// code-built template relies on this instead.
    /// </summary>
    /// <param name="owner">The templated control.</param>
    /// <param name="source">The content source of the presenter, null for Content.</param>
    /// <returns>The content, or null when the control has no properties for the source.</returns>
    private static OwnerContent? ReadOwnerContent(Control owner, string? source) => owner switch
    {
        HeaderedContentControl headered when source == ContentSourceHeader =>
            new(headered.Header, headered.HeaderTemplate, headered.HeaderTemplateSelector, headered.HeaderStringFormat),
        HeaderedItemsControl headeredItems when source == ContentSourceHeader =>
            new(headeredItems.Header, headeredItems.HeaderTemplate, headeredItems.HeaderTemplateSelector, headeredItems.HeaderStringFormat),
        MenuItem menuItem when source == ContentSourceIcon => new(menuItem.Icon, null, null, null),
        TabControl tabs when source == ContentSourceSelectedContent => tabs.RetainsContent
            ? new(tabs.RetainedContentHost, null, null, null)
            : new(tabs.SelectedContent, tabs.SelectedContentTemplate, tabs.SelectedContentTemplateSelector, tabs.SelectedContentStringFormat),
        ContentControl contentControl when string.IsNullOrEmpty(source) || source == ContentSourceContent =>
            new(contentControl.Content, contentControl.ContentTemplate, contentControl.ContentTemplateSelector, contentControl.ContentStringFormat),
        _ => null,
    };

    /// <summary>The four values a content presenter takes from its templated control.</summary>
    /// <param name="Content">The content.</param>
    /// <param name="Template">The template of the content.</param>
    /// <param name="TemplateSelector">The selector of the template of the content.</param>
    /// <param name="StringFormat">The string format of the content.</param>
    private sealed record OwnerContent(object? Content, DataTemplate? Template, DataTemplateSelector? TemplateSelector, string? StringFormat);
}
