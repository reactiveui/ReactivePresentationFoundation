// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Answers every message box with its default button, so tests never wait for a native dialog.</summary>
internal sealed class AnsweringMessageBoxService : IMessageBoxService
{
    /// <inheritdoc />
    public MessageBoxResult Show(Window? owner, string text, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options) =>
        defaultResult == MessageBoxResult.None ? MessageBoxResult.OK : defaultResult;
}
