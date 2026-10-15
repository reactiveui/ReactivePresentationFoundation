// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace SeparatorGeometry;

/// <summary>Provides the same ordinary WPF window source to both source-SDK backend builds.</summary>
public partial class MainWindow : Window
{
    /// <summary>Initializes the real generated shared page.</summary>
    public MainWindow() => InitializeComponent();
}
