// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>The status codes of IPP responses that the print system tells apart.</summary>
internal static class IppStatus
{
    /// <summary>The operation succeeded.</summary>
    internal const int Ok = 0x0000;

    /// <summary>The lowest status code that reports an error.</summary>
    internal const int FirstError = 0x0100;

    /// <summary>The request is malformed.</summary>
    internal const int BadRequest = 0x0400;

    /// <summary>The caller may not do this.</summary>
    internal const int Forbidden = 0x0401;

    /// <summary>The caller has to authenticate.</summary>
    internal const int NotAuthenticated = 0x0402;

    /// <summary>The caller is not authorized.</summary>
    internal const int NotAuthorized = 0x0403;

    /// <summary>The operation is not possible in the current state.</summary>
    internal const int NotPossible = 0x0404;

    /// <summary>The printer or the job does not exist.</summary>
    internal const int NotFound = 0x0406;

    /// <summary>The server does not support the operation.</summary>
    internal const int OperationNotSupported = 0x0501;
}
