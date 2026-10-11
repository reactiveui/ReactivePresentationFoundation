// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Routes markup content through the existing content property and virtual hooks.</summary>
public partial class ContentControl
{
    /// <summary>Gets whether the content should be serialized rather than re-created from a source.</summary>
    /// <returns><see langword="true"/> when content is present.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public virtual bool ShouldSerializeContent() => Content is not null;

    /// <summary>Adds one content object or clears the current content with null.</summary>
    /// <param name="value">The content object, or null to clear content.</param>
#nullable disable annotations
    protected virtual void AddChild(object value)
#nullable restore annotations
    {
        VerifyAccess();
        if (value is not null && Content is not null)
        {
            throw new InvalidOperationException("ContentControl already contains content.");
        }

        Content = value;
    }

    /// <summary>Adds the exact text through the virtual child hook.</summary>
    /// <param name="text">The text content, or null to clear content.</param>
#nullable disable annotations
    protected virtual void AddText(string text)
#nullable restore annotations
    {
        VerifyAccess();
        AddChild(text);
    }

    /// <summary>Dispatches markup child input through the actual protected override.</summary>
    /// <param name="value">The content object.</param>
#nullable disable annotations
    void Markup.IAddChild.AddChild(object value)
#nullable restore annotations
    {
        VerifyAccess();
        AddChild(value);
    }

    /// <summary>Dispatches markup text input through the actual protected override.</summary>
    /// <param name="text">The text content.</param>
#nullable disable annotations
    void Markup.IAddChild.AddText(string text)
#nullable restore annotations
    {
        VerifyAccess();
        AddText(text);
    }
}
