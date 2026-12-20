// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ContentPresenter.cs.
using System.Globalization;

namespace System.Windows.Controls;

/// <content>The built-in templates a presenter chooses when no data template applies, and when it keeps its chosen template.</content>
public partial class ContentPresenter
{
    /// <summary>The marker that precedes an access key in string content.</summary>
    private const char AccessKeyMarker = '_';

    /// <summary>The template that shows a string through a text block.</summary>
    private static readonly BuiltInContentTemplate StringTemplate = new(BuiltInContentKind.String);

    /// <summary>The template that shows a formatted string through a text block.</summary>
    private static readonly BuiltInContentTemplate FormattingStringTemplate = new(BuiltInContentKind.String);

    /// <summary>The template that shows a string with an access key through access text.</summary>
    private static readonly BuiltInContentTemplate AccessTextTemplate = new(BuiltInContentKind.AccessText);

    /// <summary>The template that shows a formatted string with an access key through access text.</summary>
    private static readonly BuiltInContentTemplate FormattingAccessTextTemplate = new(BuiltInContentKind.AccessText);

    /// <summary>The template that shows other data as text.</summary>
    private static readonly BuiltInContentTemplate DefaultTemplate = new(BuiltInContentKind.Default);

    /// <summary>The template currently chosen for the content, WPF's internal Template property.</summary>
    private DataTemplate? _chosenTemplate;

    /// <summary>Gets the template that presents an element as the child itself.</summary>
    internal static DataTemplate UIElementContentTemplate { get; } = new BuiltInContentTemplate(BuiltInContentKind.Element);

    /// <summary>Gets the kind of the chosen built-in template, or none for a data template.</summary>
    internal BuiltInContentKind ChosenTemplateKind => (_chosenTemplate as BuiltInContentTemplate)?.Kind ?? BuiltInContentKind.None;

    /// <summary>Formats content as text with a string format the way WPF does: a format without a placeholder formats the whole value.</summary>
    /// <param name="content">The content.</param>
    /// <param name="format">The string format, or null.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The text, or null when the format does not apply.</returns>
    internal static string? TryFormat(object content, string? format, CultureInfo culture)
    {
        if (string.IsNullOrEmpty(format))
        {
            return null;
        }

        try
        {
            return string.Format(culture, GetEffectiveStringFormat(format), content);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>Converts content to text without a format, with the culture for formattable values.</summary>
    /// <param name="content">The content.</param>
    /// <param name="culture">The culture.</param>
    /// <returns>The text.</returns>
    internal static string ConvertToText(object content, CultureInfo culture) =>
        content is IFormattable formattable ? formattable.ToString(null, culture) : content.ToString() ?? string.Empty;

    /// <summary>Chooses the template for the presentation, through the protected choice of a derived presenter.</summary>
    /// <returns>The chosen template.</returns>
    internal DataTemplate? ChooseTemplateForPresentation() => ChooseTemplate();

    /// <summary>Formats string content with the string format of the presenter.</summary>
    /// <param name="content">The string.</param>
    /// <returns>The text to show.</returns>
    internal string FormatString(string content) => TryFormat(content, ContentStringFormat, CultureInfo.CurrentCulture) ?? content;

    /// <summary>Creates the visual of a built-in template.</summary>
    /// <param name="kind">The kind of the template.</param>
    /// <param name="content">The content.</param>
    /// <returns>The visual, or null for absent content.</returns>
    internal UIElement? CreateBuiltInVisual(BuiltInContentKind kind, object? content)
    {
        if (content is null)
        {
            return null;
        }

        if (content is string text)
        {
            var shown = FormatString(text);
            return kind == BuiltInContentKind.AccessText ? new AccessText { Text = shown } : new TextBlock { Text = shown };
        }

        var culture = Language?.GetSpecificCulture() ?? CultureInfo.CurrentCulture;
        return new TextBlock { Text = TryFormat(content, ContentStringFormat, culture) ?? ConvertToText(content, culture) };
    }

    /// <summary>Records the template chosen for the content and reports a change through the template hook, as WPF's internal template property does.</summary>
    /// <param name="template">The chosen template.</param>
    internal void CommitChosenTemplate(DataTemplate? template)
    {
        if (ReferenceEquals(_chosenTemplate, template))
        {
            return;
        }

        ReleaseChosenTemplate();
        if (template is null)
        {
            return;
        }

        _chosenTemplate = template;
        OnTemplateChanged(null, template);
    }

    /// <summary>Releases the chosen template so that the next presentation chooses again, reporting the change through the template hook.</summary>
    internal void ReleaseChosenTemplate()
    {
        if (_chosenTemplate is not { } old)
        {
            return;
        }

        _chosenTemplate = null;
        OnTemplateChanged(old, null);
    }

    /// <summary>Clears the local data context, so that an element shown directly inherits the context of the presenter's parent, as in WPF.</summary>
    internal void ClearDirectContentContext() => ClearValue(DataContextProperty);

    /// <summary>Tells whether the chosen template still presents new content, as WPF decides when the content changes.</summary>
    /// <param name="oldContent">The previous content.</param>
    /// <param name="newContent">The new content.</param>
    /// <returns>Whether the chosen template is kept.</returns>
    internal bool KeepsTemplateFor(object? oldContent, object? newContent)
    {
        if (_chosenTemplate is not { } chosen || ContentTemplateSelector is not null)
        {
            return false;
        }

        if (ContentTemplate is not null)
        {
            return true;
        }

        if (ReferenceEquals(chosen, UIElementContentTemplate) || ReferenceEquals(chosen, DefaultTemplate))
        {
            return false;
        }

        var dataType = DataTypeForItem(newContent);
        if (dataType != DataTypeForItem(oldContent))
        {
            return false;
        }

        if (!RecognizesAccessKey || dataType != typeof(string) || chosen is not BuiltInContentTemplate)
        {
            return true;
        }

        return ((string)oldContent!).Contains(AccessKeyMarker, StringComparison.Ordinal) == ((string)newContent!).Contains(AccessKeyMarker, StringComparison.Ordinal);
    }

    /// <summary>Gets the type a data template is chosen for, or null for absent content and plain objects.</summary>
    /// <param name="item">The content.</param>
    /// <returns>The type.</returns>
    private static Type? DataTypeForItem(object? item) => item?.GetType() is { } type && type != typeof(object) ? type : null;

    /// <summary>Gets the effective form of a string format: a format without a placeholder formats the whole value.</summary>
    /// <param name="format">The string format.</param>
    /// <returns>The composite format.</returns>
    private static string GetEffectiveStringFormat(string format) =>
        format.Contains('{', StringComparison.Ordinal) ? format : $"{{0:{format}}}";

    /// <summary>Chooses the built-in template, or a data template found for the type of the content, as WPF's default selector does.</summary>
    /// <param name="content">The content.</param>
    /// <returns>The template.</returns>
    private DataTemplate SelectDefaultTemplate(object? content)
    {
        if (content is null)
        {
            return DefaultTemplate;
        }

        // As in WPF, data templates never apply to elements.
        if (content is UIElement)
        {
            return UIElementContentTemplate;
        }

        return ContentControl.FindImplicitDataTemplate(this, content) ?? (content is string text ? SelectTemplateForString(text) : DefaultTemplate);
    }

    /// <summary>Chooses the template of string content: access text when access keys are recognized and the string has a marker.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The template.</returns>
    private BuiltInContentTemplate SelectTemplateForString(string text)
    {
        var formatted = !string.IsNullOrEmpty(ContentStringFormat);
        if (RecognizesAccessKey && text.Contains(AccessKeyMarker, StringComparison.Ordinal))
        {
            return formatted ? FormattingAccessTextTemplate : AccessTextTemplate;
        }

        return formatted ? FormattingStringTemplate : StringTemplate;
    }
}
