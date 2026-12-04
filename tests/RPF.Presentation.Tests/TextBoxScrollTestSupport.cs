// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Creates text boxes whose template hosts the text in a scroll viewer of a fixed height.</summary>
internal static class TextBoxScrollTestSupport
{
    /// <summary>The name of the template part that hosts the text.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>Creates a text box that accepts return and shows its text in a scroll viewer.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="hostHeight">The height of the scroll viewer, which is the height of the viewport.</param>
    /// <returns>The text box.</returns>
    internal static TextBox Create(string text, double fontSize, double hostHeight) => new()
    {
        Text = text,
        FontSize = fontSize,
        AcceptsReturn = true,
        Template = new(typeof(TextBox)) { Factory = _ => CreateTree(hostHeight) },
    };

    /// <summary>Gets the view that shows the text inside the scroll viewer of the template.</summary>
    /// <param name="box">The arranged text box.</param>
    /// <returns>The view.</returns>
    internal static UIElement ViewOf(TextBox box) => (UIElement)((ScrollViewer)box.Template!.FindName(ContentHostName, box)!).Content;

    /// <summary>Creates the tree of the template.</summary>
    /// <param name="hostHeight">The height of the scroll viewer.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTree(double hostHeight)
    {
        var host = new ScrollViewer { Name = ContentHostName, Height = hostHeight };
        var root = new Border { Child = host };
        var names = new NameScope();
        NameScope.SetNameScope(root, names);
        names.RegisterName(ContentHostName, host);
        return root;
    }
}
