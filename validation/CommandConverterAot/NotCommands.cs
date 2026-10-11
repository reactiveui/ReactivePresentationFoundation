// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace CommandConverterAot;

/// <summary>A static class that owns no command and so is not registered.</summary>
public static class NotCommands
{
    /// <summary>Gets a value that is not a command.</summary>
    public static string Text => "text";
}
