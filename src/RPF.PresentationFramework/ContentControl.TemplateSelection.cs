// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.

namespace System.Windows.Controls;

/// <summary>The implicit data template lookup of <see cref="ContentControl"/> and <see cref="ContentPresenter"/>.</summary>
public partial class ContentControl
{
    /// <summary>
    /// Finds the implicit data template of content: the template keyed by the type of the content or by its nearest base type below
    /// <see cref="object"/>, from the element up through the application to the theme, as WPF's <c>FindTemplateResourceInternal</c> does.
    /// RPF additionally takes a data template keyed by the type itself.
    /// </summary>
    /// <param name="target">The element that presents the content.</param>
    /// <param name="content">The content.</param>
    /// <returns>The template, or null.</returns>
    internal static DataTemplate? FindImplicitDataTemplate(FrameworkElement target, object content)
    {
        var dataType = content.GetType();
        for (var type = dataType; type is not null && type != typeof(object); type = type.BaseType)
        {
            if (target.TryFindResource(new DataTemplateKey(type)) is DataTemplate template)
            {
                return template;
            }
        }

        return target.TryFindResource(dataType) as DataTemplate;
    }
}
