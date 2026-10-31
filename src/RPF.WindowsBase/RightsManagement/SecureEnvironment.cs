// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a client session that activates users and performs Rights Management operations for an application.</summary>
public class SecureEnvironment : IDisposable
{
    /// <summary>The user of the environment.</summary>
    private readonly ContentUser _user;

    /// <summary>The application manifest supplied when the environment was created.</summary>
    private readonly string _applicationManifest;

    /// <summary>Records whether the environment has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SecureEnvironment"/> class from an established user and manifest.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="user">The user of the environment.</param>
    internal SecureEnvironment(string applicationManifest, ContentUser user)
    {
        _applicationManifest = applicationManifest;
        _user = user;
    }

    /// <summary>Gets the user supplied when the environment was created.</summary>
    /// <exception cref="ObjectDisposedException">The environment has been disposed.</exception>
    public ContentUser User
    {
        get
        {
            CheckDisposed();
            return _user;
        }
    }

    /// <summary>Gets the application manifest supplied when the environment was created.</summary>
    /// <exception cref="ObjectDisposedException">The environment has been disposed.</exception>
    public string ApplicationManifest
    {
        get
        {
            CheckDisposed();
            return _applicationManifest;
        }
    }

    /// <summary>Creates a secure environment for a user that is already activated.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="user">The Windows or Passport user that is already activated.</param>
    /// <returns>The secure environment.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="applicationManifest"/> or <paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="user"/> is neither Windows nor Passport authenticated.</exception>
    /// <exception cref="PlatformNotSupportedException">Activation checks need the Windows Rights Management service, which RPF does not implement.</exception>
    public static SecureEnvironment Create(string applicationManifest, ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(applicationManifest);
        ArgumentNullException.ThrowIfNull(user);

        // Only identified users can be activated, so internal and mixed authentication types are rejected here.
        if (!IsActivatableUser(user))
        {
            throw new ArgumentOutOfRangeException(nameof(user));
        }

        throw RightsManagementPlatform.Unsupported("SecureEnvironment.Create(string, ContentUser)");
    }

    /// <summary>Activates a user and creates a secure environment for it.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="authentication">The Windows or Passport authentication type to activate.</param>
    /// <param name="userActivationMode">Whether the activation is permanent or temporary.</param>
    /// <returns>The secure environment.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="applicationManifest"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="authentication"/> is not Windows or Passport, or <paramref name="userActivationMode"/> is not supported.
    /// </exception>
    /// <exception cref="PlatformNotSupportedException">Activation needs the Windows Rights Management service, which RPF does not implement.</exception>
    public static SecureEnvironment Create(string applicationManifest, AuthenticationType authentication, UserActivationMode userActivationMode)
    {
        ArgumentNullException.ThrowIfNull(applicationManifest);

        if (authentication is not (AuthenticationType.Windows or AuthenticationType.Passport))
        {
            throw new ArgumentOutOfRangeException(nameof(authentication));
        }

        if (userActivationMode is not (UserActivationMode.Permanent or UserActivationMode.Temporary))
        {
            throw new ArgumentOutOfRangeException(nameof(userActivationMode));
        }

        throw RightsManagementPlatform.Unsupported("SecureEnvironment.Create(string, AuthenticationType, UserActivationMode)");
    }

    /// <summary>Reports whether a user is activated on this machine. Only Windows and Passport users can be activated.</summary>
    /// <param name="user">The Windows or Passport user to check.</param>
    /// <returns><see langword="true"/> when the user is activated on this machine; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="user"/> is neither Windows nor Passport authenticated.</exception>
    /// <exception cref="PlatformNotSupportedException">
    /// <paramref name="user"/> is Windows or Passport authenticated, and the activation check needs the Windows Rights Management service, which RPF does not implement.
    /// </exception>
    public static bool IsUserActivated(ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!IsActivatableUser(user))
        {
            throw new ArgumentOutOfRangeException(nameof(user), RightsManagementMessages.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed);
        }

        throw RightsManagementPlatform.Unsupported("SecureEnvironment.IsUserActivated");
    }

    /// <summary>Removes the activation of a user, including its licensor and group identity certificates.</summary>
    /// <param name="user">The Windows or Passport user whose activation is removed.</param>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="user"/> is neither Windows nor Passport authenticated.</exception>
    /// <exception cref="PlatformNotSupportedException">Removing activation needs the Windows Rights Management service, which RPF does not implement.</exception>
    public static void RemoveActivatedUser(ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!IsActivatableUser(user))
        {
            throw new ArgumentOutOfRangeException(nameof(user), RightsManagementMessages.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed);
        }

        throw RightsManagementPlatform.Unsupported("SecureEnvironment.RemoveActivatedUser");
    }

    /// <summary>Gets the users that are activated on this machine.</summary>
    /// <returns>A read-only collection of the activated users.</returns>
    /// <exception cref="PlatformNotSupportedException">Enumerating activations needs the Windows Rights Management service, which RPF does not implement.</exception>
    public static ReadOnlyCollection<ContentUser> GetActivatedUsers() =>
        throw RightsManagementPlatform.Unsupported("SecureEnvironment.GetActivatedUsers");

    /// <summary>Releases the secure environment and any activation it holds.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Throws when the environment has been disposed.</summary>
    /// <exception cref="ObjectDisposedException">The environment has been disposed.</exception>
    internal void CheckDisposed() => ObjectDisposedException.ThrowIf(_disposed, typeof(SecureEnvironment));

    /// <summary>Releases the resources held by the secure environment.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> otherwise.</param>
    protected virtual void Dispose(bool disposing)
    {
        // WPF releases the native client session here; RPF never creates one, so only the disposed state changes.
        _disposed = true;
    }

    /// <summary>Reports whether a user can be activated, which means it is Windows or Passport authenticated.</summary>
    /// <param name="user">The user to check.</param>
    /// <returns><see langword="true"/> when the user is Windows or Passport authenticated; otherwise <see langword="false"/>.</returns>
    private static bool IsActivatableUser(ContentUser user) => user.AuthenticationType is AuthenticationType.Windows or AuthenticationType.Passport;
}
