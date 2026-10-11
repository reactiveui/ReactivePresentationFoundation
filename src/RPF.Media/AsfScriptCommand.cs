// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>One command of the Script Command Object of an ASF header.</summary>
/// <param name="Ticks">The presentation time of the command in ticks of 100 nanoseconds.</param>
/// <param name="Type">The command type name, such as TEXT or URL.</param>
/// <param name="Parameter">The command name, which WPF reports as the parameter value.</param>
internal readonly record struct AsfScriptCommand(long Ticks, string Type, string Parameter);
