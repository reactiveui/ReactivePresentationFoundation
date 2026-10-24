// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Borrows navigation buffers only for a synchronous engine submission.</summary>
internal sealed unsafe class TargetNavigationInput
{
    /// <summary>Gets or sets the Url request value.</summary>
    internal byte* Url { get; set; }

    /// <summary>Gets or sets the UrlLength request value.</summary>
    internal nuint UrlLength { get; set; }

    /// <summary>Gets or sets the Target request value.</summary>
    internal byte* Target { get; set; }

    /// <summary>Gets or sets the TargetLength request value.</summary>
    internal nuint TargetLength { get; set; }

    /// <summary>Gets or sets the Headers request value.</summary>
    internal byte* Headers { get; set; }

    /// <summary>Gets or sets the HeadersLength request value.</summary>
    internal nuint HeadersLength { get; set; }

    /// <summary>Gets or sets the Body request value.</summary>
    internal byte* Body { get; set; }

    /// <summary>Gets or sets the BodyLength request value.</summary>
    internal nuint BodyLength { get; set; }

    /// <summary>Gets or sets the BodyPresent request value.</summary>
    internal uint BodyPresent { get; set; }

    /// <summary>Gets or sets the RequestId request value.</summary>
    internal ulong RequestId { get; set; }
}
