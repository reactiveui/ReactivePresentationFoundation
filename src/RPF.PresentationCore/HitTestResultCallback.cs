// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Receives an intersection and chooses whether enumeration continues.</summary>
/// <param name="result">The intersection to inspect.</param>
/// <returns>Whether enumeration should continue.</returns>
public delegate HitTestResultBehavior HitTestResultCallback(HitTestResult result);
