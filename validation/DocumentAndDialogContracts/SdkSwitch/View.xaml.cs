// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using Microsoft.Win32;

namespace DocumentAndDialogSdkSwitch;

/// <summary>An ordinary WPF view using document destinations and dialog shortcut descriptors.</summary>
public partial class View : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="View"/> class.</summary>
    public View()
    {
        InitializeComponent();
    }

    /// <summary>Consumes canonical framework types without any platform-specific application code.</summary>
    /// <returns>The view's destination and shortcut identifier.</returns>
    public string Describe()
    {
        var links = new LinkTargetCollection();
        _ = links.Add(new LinkTarget { Name = Destination.Text });
        var path = new FileDialogCustomPlace("/tmp/documents");
        return $"{links[0].Name}:{path.Path}:{FileDialogCustomPlaces.Documents.KnownFolder:D}";
    }
}
