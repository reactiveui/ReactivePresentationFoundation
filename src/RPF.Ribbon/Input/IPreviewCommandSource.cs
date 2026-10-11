// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace Microsoft.Windows.Input;

#nullable disable annotations

/// <summary>Defines the i preview command source contract.</summary>
public interface IPreviewCommandSource : ICommandSource
{
    /// <summary>Gets the preview command parameter.</summary>
    object PreviewCommandParameter { get; }
}
