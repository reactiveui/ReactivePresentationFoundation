// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a user that can be granted rights, activated, or enumerated in Rights Management scenarios.</summary>
public class ContentUser
{
    /// <summary>The name of the built-in owner persona.</summary>
    private const string OwnerUserName = "Owner";

    /// <summary>The name of the built-in anyone persona.</summary>
    private const string AnyoneUserName = "Anyone";

    /// <summary>The identity provider type that the AD RMS client uses for Windows users.</summary>
    private const string WindowsAuthProvider = "WindowsAuthProvider";

    /// <summary>The identity provider type that the AD RMS client uses for Passport users.</summary>
    private const string PassportAuthProvider = "PassportAuthProvider";

    /// <summary>The fully qualified name or persona name of the user.</summary>
    private readonly string _name;

    /// <summary>The authentication type of the user.</summary>
    private readonly AuthenticationType _authenticationType;

    /// <summary>Initializes a new instance of the <see cref="ContentUser"/> class.</summary>
    /// <param name="name">The fully qualified SMTP address, or the name of a built-in persona for internal users.</param>
    /// <param name="authenticationType">The authentication type of the user.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="name"/> is empty or white space, <paramref name="authenticationType"/> is not supported, or an
    /// internal user has a name other than "Anyone" or "Owner".
    /// </exception>
    public ContentUser(string name, AuthenticationType authenticationType)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentOutOfRangeException(nameof(name));
        }

        if (authenticationType is not (AuthenticationType.Windows or AuthenticationType.Passport or AuthenticationType.WindowsPassport or AuthenticationType.Internal))
        {
            throw new ArgumentOutOfRangeException(nameof(authenticationType));
        }

        // Only the Anyone and Owner personas are supported for internal users.
        if (authenticationType == AuthenticationType.Internal && !CompareToAnyone(name) && !CompareToOwner(name))
        {
            throw new ArgumentOutOfRangeException(nameof(name));
        }

        _name = name;
        _authenticationType = authenticationType;
    }

    /// <summary>Gets the built-in persona that identifies anyone, with internal authentication and the name "Anyone".</summary>
    /// <remarks>Rights granted to this user let the server issue a use license to anyone who requests one.</remarks>
    public static ContentUser AnyoneUser { get; } = new(AnyoneUserName, AuthenticationType.Internal);

    /// <summary>Gets the built-in persona that identifies the owner, with internal authentication and the name "Owner".</summary>
    public static ContentUser OwnerUser { get; } = new(OwnerUserName, AuthenticationType.Internal);

    /// <summary>Gets the authentication type of the user.</summary>
    public AuthenticationType AuthenticationType => _authenticationType;

    /// <summary>Gets the fully qualified SMTP address, or the persona name for internal users.</summary>
    public string Name => _name;

    /// <summary>Gets the identity provider type that the AD RMS client expects for the user.</summary>
    internal string AuthenticationProviderType => _authenticationType switch
    {
        AuthenticationType.Windows => WindowsAuthProvider,
        AuthenticationType.Passport => PassportAuthProvider,
        _ => throw new InvalidOperationException("The provider type can only be queried for Windows or Passport users."),
    };

    /// <summary>Reports whether the user is activated on this machine. Only Windows and Passport users can be activated.</summary>
    /// <returns><see langword="false"/> when the user is neither Windows nor Passport authenticated.</returns>
    /// <exception cref="PlatformNotSupportedException">The user is Windows or Passport authenticated, and the Windows Rights Management client is not available.</exception>
    /// <exception cref="RightsManagementException">The client reported a failure.</exception>
    public bool IsAuthenticated()
    {
        // Only Windows and Passport users can be activated; other types always report false without a service call.
        if (_authenticationType is not (AuthenticationType.Windows or AuthenticationType.Passport))
        {
            return false;
        }

        using var session = RightsManagementPlatform.GetClient("ContentUser.IsAuthenticated").CreateSession(this, UserActivationMode.Permanent);
        return session.IsMachineActivated() && session.IsUserActivated();
    }

    /// <summary>Determines whether the specified object is an equal <see cref="ContentUser"/>.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><see langword="true"/> when the object has the same type, name (ignoring case), and authentication type; otherwise <see langword="false"/>.</returns>
    public override bool Equals(object obj)
    {
        if (obj is not ContentUser other || GetType() != obj.GetType())
        {
            return false;
        }

        return string.Equals(_name, other._name, StringComparison.OrdinalIgnoreCase) &&
               _authenticationType == other._authenticationType;
    }

    /// <summary>Gets a hash code that is consistent with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(_name), _authenticationType);

    /// <summary>Reports whether a persona name refers to the built-in anyone persona.</summary>
    /// <param name="name">The name to check.</param>
    /// <returns><see langword="true"/> when the name is "Anyone" (ignoring case); otherwise <see langword="false"/>.</returns>
    internal static bool CompareToAnyone(string name) => string.Equals(AnyoneUserName, name, StringComparison.OrdinalIgnoreCase);

    /// <summary>Reports whether a persona name refers to the built-in owner persona.</summary>
    /// <param name="name">The name to check.</param>
    /// <returns><see langword="true"/> when the name is "Owner" (ignoring case); otherwise <see langword="false"/>.</returns>
    internal static bool CompareToOwner(string name) => string.Equals(OwnerUserName, name, StringComparison.OrdinalIgnoreCase);
}
