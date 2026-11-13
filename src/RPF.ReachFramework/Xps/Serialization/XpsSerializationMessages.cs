// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Serialization;

/// <summary>Holds the messages of the XPS serialization failures. The wording follows the WPF resources.</summary>
internal static class XpsSerializationMessages
{
    /// <summary>A writer or a resource stream was released more often than it was acquired.</summary>
    internal const string CannotReleaseXmlWriter = "Cannot release XmlWriter because it was already released.";

    /// <summary>A page resource was requested while no page is being written.</summary>
    internal const string NoFixedPageWriter = "No fixed page is being written to.";

    /// <summary>A page writer was requested while no page is being written.</summary>
    internal const string CurrentFixedPageWriterUninitialized = "CurrentFixedPageWriter uninitialized";
}
