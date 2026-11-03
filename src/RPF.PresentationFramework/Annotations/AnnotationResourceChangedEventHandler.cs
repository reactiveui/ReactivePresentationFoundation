// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Annotations;

/// <summary>Represents the method that handles a change to the anchors or cargo of an annotation.</summary>
/// <param name="sender">The annotation whose resources changed.</param>
/// <param name="e">The details of the change.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "WPF 10.0.13 names this delegate type, so the public contract keeps the name.")]
public delegate void AnnotationResourceChangedEventHandler(object sender, AnnotationResourceChangedEventArgs e);
