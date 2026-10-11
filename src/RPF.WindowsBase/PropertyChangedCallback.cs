// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Performs the property changed callback operation.</summary>
/// <param name = "sender">The sender value.</param>
/// <param name = "args">The args value.</param>
public delegate void PropertyChangedCallback(DependencyObject sender, DependencyPropertyChangedEventArgs args);
