// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Linux.AtSpi;

/// <summary>The AT-SPI interfaces a node can offer.</summary>
[Flags]
internal enum AtSpiInterfaces : uint
{
    /// <summary>No interface.</summary>
    None = 0,

    /// <summary>The Accessible interface, which every node has.</summary>
    Accessible = 1,

    /// <summary>The Component interface, which gives position and size.</summary>
    Component = 2,

    /// <summary>The Action interface.</summary>
    Action = 4,

    /// <summary>The Text interface.</summary>
    Text = 8,

    /// <summary>The EditableText interface.</summary>
    EditableText = 16,

    /// <summary>The Value interface.</summary>
    Value = 32,

    /// <summary>The Selection interface.</summary>
    Selection = 64,

    /// <summary>The Application interface, which only the root has.</summary>
    Application = 128,
}
