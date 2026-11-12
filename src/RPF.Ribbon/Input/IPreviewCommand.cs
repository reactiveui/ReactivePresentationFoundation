// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace Microsoft.Windows.Input;

#nullable disable annotations

/// <summary>Defines the i preview command contract.</summary>
public interface IPreviewCommand : ICommand
{
    /// <summary>Performs the cancel preview operation.</summary>
    void CancelPreview();

    /// <summary>Performs the preview operation.</summary>
    /// <param name="parameter">The parameter.</param>
    void Preview(object parameter);
}
