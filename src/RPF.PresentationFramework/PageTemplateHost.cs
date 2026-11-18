// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>
/// The only visual child of a <see cref="Page"/>: a content control that applies the template of the page. WPF applies the template of a
/// page with the template machinery of <see cref="FrameworkElement"/>; RPF has that machinery in <see cref="Control"/> only, so the page
/// lets this control apply it. The template binds the background and the content of the page, which the page gives this control.
/// </summary>
internal sealed class PageTemplateHost : ContentControl
{
    /// <summary>Applies the template of the page, or the default template of a content control while the page has none.</summary>
    /// <param name="template">The template of the page, or null.</param>
    internal void ApplyPageTemplate(ControlTemplate? template)
    {
        if (template is null)
        {
            ClearValue(TemplateProperty);
            return;
        }

        Template = template;
    }
}
