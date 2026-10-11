// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Names a string property of a print queue and the text to look for when print queues are searched.</summary>
public class PrintQueueStringProperty
{
    /// <summary>Gets or sets the text of the property.</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets which string property of the print queue is meant.</summary>
    public PrintQueueStringPropertyType Type { get; set; }
}
