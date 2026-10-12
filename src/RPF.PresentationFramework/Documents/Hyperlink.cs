// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups inline content with a navigation destination.</summary>
public partial class Hyperlink : Span
{
    /// <summary>Identifies the navigation destination.</summary>
    public static readonly DependencyProperty NavigateUriProperty = DependencyProperty.Register(nameof(NavigateUri), typeof(Uri), typeof(Hyperlink));

    /// <summary>Initializes a new instance of the <see cref = "Hyperlink"/> class.</summary>
    public Hyperlink()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Hyperlink"/> class.</summary>
    /// <param name = "childInline">The childInline value.</param>
    public Hyperlink(Inline childInline)
        : base(childInline)
    {
    }

    /// <summary>Gets or sets the destination.</summary>
    public Uri? NavigateUri { get => (Uri?)GetValue(NavigateUriProperty); set => SetValue(NavigateUriProperty, value); }

    /// <summary>Gets or sets the navigation target name.</summary>
    public string TargetName { get; set; } = string.Empty;

    /// <summary>Requests navigation through the application's handler.</summary>
    public void DoClick()
    {
        if (NavigateUri is not { } uri)
        {
            return;
        }

        RequestNavigate?.Invoke(this, new(uri, TargetName));
    }

    /// <summary>Copies navigation metadata and subscriptions to an editor snapshot.</summary>
    /// <param name = "target">The snapshot hyperlink.</param>
    internal void CopyNavigationTo(Hyperlink target)
    {
        target.NavigateUri = NavigateUri;
        target.TargetName = TargetName;
        target.RequestNavigate = RequestNavigate;
    }
}
