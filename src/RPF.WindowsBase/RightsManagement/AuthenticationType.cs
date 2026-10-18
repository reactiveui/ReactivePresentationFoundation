// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Security.RightsManagement;

/// <summary>Describes the rights management authentication type.</summary>
public enum AuthenticationType
{
    /// <summary>Windows authentication used in corporate domain environments.</summary>
    Windows = 0,

    /// <summary>Passport authentication, usable outside Windows domain environments.</summary>
    Passport = 1,

    /// <summary>
    /// WindowsPassport authentication, can be used in scenarios when the authentication type of the consumer
    /// isn't known or important. Regardless of whether it is Passport or Windows, author wants to enable consumer to
    /// decrypt the document.
    /// </summary>
    WindowsPassport = 2,

    /// <summary>
    /// Internal authentication type can be used to identify users implicitly without using their IDs.
    /// Currently this option only supports "Anyone" persona. So that End Use License will be granted
    /// to anyone who requests one, but it will be attached to the requesting user.
    /// </summary>
    Internal = 3,
}
