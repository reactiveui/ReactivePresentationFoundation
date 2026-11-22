// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace OperationsDashboard.App;

/// <summary>Hosts an image supplied to an application-defined XAML property.</summary>
public sealed class InspectionImageReceiver : Border
{
    /// <summary>Gets or sets the image to inspect.</summary>
    public ImageSource? Picture { get; set; }
}
