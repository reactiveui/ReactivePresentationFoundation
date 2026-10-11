// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Identifies the kind of node in a XAML node stream.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2313", Justification = "The canonical System.Xaml public reference contract requires byte enum storage.")]
public enum XamlNodeType : byte
{
    /// <summary>No node is selected.</summary>
    None = 0,

    /// <summary>An object begins.</summary>
    StartObject = 1,

    /// <summary>An existing object is obtained.</summary>
    GetObject = 2,

    /// <summary>An object ends.</summary>
    EndObject = 3,

    /// <summary>A member begins.</summary>
    StartMember = 4,

    /// <summary>A member ends.</summary>
    EndMember = 5,

    /// <summary>A value is supplied.</summary>
    Value = 6,

    /// <summary>A namespace is declared.</summary>
    NamespaceDeclaration = 7,
}
