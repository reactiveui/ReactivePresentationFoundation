// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a client session that activates users and performs Rights Management operations for an application.</summary>
public class SecureEnvironment : IDisposable
{
    /// <summary>The user of the environment.</summary>
    private readonly ContentUser _user;

    /// <summary>The application manifest supplied when the environment was created.</summary>
    private readonly string _applicationManifest;

    /// <summary>The rights management session of the environment.</summary>
    private readonly IRightsManagementSession _session;

    /// <summary>Records whether the environment has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SecureEnvironment"/> class that has no session, for tests of the managed behavior.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="user">The user of the environment.</param>
    internal SecureEnvironment(string applicationManifest, ContentUser user)
        : this(applicationManifest, user, null!)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SecureEnvironment"/> class from an established user, manifest and session.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="user">The user of the environment.</param>
    /// <param name="session">The session of the user, which the environment owns.</param>
    internal SecureEnvironment(string applicationManifest, ContentUser user, IRightsManagementSession session)
    {
        _applicationManifest = applicationManifest;
        _user = user;
        _session = session;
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
    /// <exception cref="RightsManagementException">The user is not activated, or the service failed.</exception>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public static SecureEnvironment Create(string applicationManifest, ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(applicationManifest);
        ArgumentNullException.ThrowIfNull(user);

        // Only identified users can be activated, so internal and mixed authentication types are rejected here.
        if (!IsActivatableUser(user))
        {
            throw new ArgumentOutOfRangeException(nameof(user));
        }

        var client = RightsManagementPlatform.GetClient("SecureEnvironment.Create(string, ContentUser)");
        if (!IsUserActivated(client, user))
        {
            throw new RightsManagementException(RightsManagementFailureCode.NeedsGroupIdentityActivation);
        }

        return CreateEnvironment(client, applicationManifest, user, UserActivationMode.Permanent, acquireClientLicensor: false);
    }

    /// <summary>Activates a user and creates a secure environment for it.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="authentication">The Windows or Passport authentication type to activate.</param>
    /// <param name="userActivationMode">Whether the activation is permanent or temporary.</param>
    /// <returns>The secure environment.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="applicationManifest"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="authentication"/> or <paramref name="userActivationMode"/> is not supported.</exception>
    /// <exception cref="RightsManagementException">The activation or the service failed.</exception>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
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

        var client = RightsManagementPlatform.GetClient("SecureEnvironment.Create(string, AuthenticationType, UserActivationMode)");
        ContentUser user;
        using (var temporary = client.CreateDefaultSession(authentication))
        {
            if (!temporary.IsMachineActivated())
            {
                temporary.ActivateMachine();
            }

            user = temporary.ActivateUser(authentication, userActivationMode);
        }

        return CreateEnvironment(client, applicationManifest, user, userActivationMode, acquireClientLicensor: true);
    }

    /// <summary>Tests whether a user is activated on this machine.</summary>
    /// <param name="user">The Windows or Passport user.</param>
    /// <returns><see langword="true"/> when the machine and the user are activated.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="user"/> is neither Windows nor Passport authenticated.</exception>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public static bool IsUserActivated(ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!IsActivatableUser(user))
        {
            throw new ArgumentOutOfRangeException(nameof(user), RightsManagementMessages.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed);
        }

        return IsUserActivated(RightsManagementPlatform.GetClient("SecureEnvironment.IsUserActivated"), user);
    }

    /// <summary>Removes the activation certificates of a user from this machine.</summary>
    /// <param name="user">The Windows or Passport user.</param>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="user"/> is neither Windows nor Passport authenticated.</exception>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public static void RemoveActivatedUser(ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!IsActivatableUser(user))
        {
            throw new ArgumentOutOfRangeException(nameof(user), RightsManagementMessages.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed);
        }

        var client = RightsManagementPlatform.GetClient("SecureEnvironment.RemoveActivatedUser");
        using var session = client.CreateSession(user, UserActivationMode.Permanent);
        DeleteCertificates(session, user, EnumerateLicenseFlags.ClientLicensor);
        DeleteCertificates(session, user, EnumerateLicenseFlags.GroupIdentity);
    }

    /// <summary>Lists the users that are activated on this machine.</summary>
    /// <returns>The activated users.</returns>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public static ReadOnlyCollection<ContentUser> GetActivatedUsers()
    {
        var client = RightsManagementPlatform.GetClient("SecureEnvironment.GetActivatedUsers");
        var activated = new List<ContentUser>();
        using var generic = client.CreateDefaultSession(AuthenticationType.Windows);
        if (generic.IsMachineActivated())
        {
            var candidates = generic.EnumerateGroupIdentityUsers();
            for (var i = 0; i < candidates.Count; i++)
            {
                using var userSession = client.CreateSession(candidates[i], UserActivationMode.Permanent);
                if (userSession.IsUserActivated())
                {
                    activated.Add(candidates[i]);
                }
            }
        }

        return new(activated);
    }

    /// <summary>Releases the session of the environment.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Returns the rights management session of the environment.</summary>
    /// <param name="operation">The name of the operation that needs the session, for the exception message.</param>
    /// <returns>The session.</returns>
    /// <exception cref="PlatformNotSupportedException">The environment has no session.</exception>
    internal IRightsManagementSession GetSession(string operation) => _session ?? throw RightsManagementPlatform.Unsupported(operation);

    /// <summary>Throws when the environment has been disposed.</summary>
    /// <exception cref="ObjectDisposedException">The environment has been disposed.</exception>
    internal void CheckDisposed() => ObjectDisposedException.ThrowIf(_disposed, typeof(SecureEnvironment));

    /// <summary>Releases the session of the environment.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !_disposed)
            {
                _session?.Dispose();
            }
        }
        finally
        {
            _disposed = true;
        }
    }

    /// <summary>Reports whether a user is of an authentication type that can be activated.</summary>
    /// <param name="user">The user.</param>
    /// <returns><see langword="true"/> for Windows and Passport users.</returns>
    private static bool IsActivatableUser(ContentUser user) => user.AuthenticationType is AuthenticationType.Windows or AuthenticationType.Passport;

    /// <summary>Tests the activation of the machine and a user.</summary>
    /// <param name="client">The rights management client.</param>
    /// <param name="user">The user.</param>
    /// <returns><see langword="true"/> when both are activated.</returns>
    private static bool IsUserActivated(IRightsManagementClient client, ContentUser user)
    {
        using var session = client.CreateSession(user, UserActivationMode.Permanent);
        return session.IsMachineActivated() && session.IsUserActivated();
    }

    /// <summary>Deletes the certificates of a kind that were issued to a user.</summary>
    /// <param name="session">The session.</param>
    /// <param name="user">The user.</param>
    /// <param name="kind">The kind of certificate.</param>
    private static void DeleteCertificates(IRightsManagementSession session, ContentUser user, EnumerateLicenseFlags kind)
    {
        var ids = session.EnumerateUsersCertificateIds(user, kind);
        for (var i = 0; i < ids.Count; i++)
        {
            session.DeleteLicense(ids[i]);
        }
    }

    /// <summary>Opens a session for an activated user and loads the environment into it.</summary>
    /// <param name="client">The rights management client.</param>
    /// <param name="applicationManifest">The application manifest.</param>
    /// <param name="user">The activated user.</param>
    /// <param name="activationMode">The activation mode of the session.</param>
    /// <param name="acquireClientLicensor">Whether to acquire the client licensor certificate first.</param>
    /// <returns>The secure environment, which owns the session.</returns>
    private static SecureEnvironment CreateEnvironment(IRightsManagementClient client, string applicationManifest, ContentUser user, UserActivationMode activationMode, bool acquireClientLicensor)
    {
        var session = client.CreateSession(user, activationMode);
        try
        {
            if (acquireClientLicensor)
            {
                AcquireClientLicensorCertificate(session);
            }

            session.BuildSecureEnvironment(applicationManifest);
            return new(applicationManifest, user, session);
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    /// <summary>Tries to acquire the client licensor certificate, which only publishing needs.</summary>
    /// <param name="session">The session.</param>
    private static void AcquireClientLicensorCertificate(IRightsManagementSession session)
    {
        try
        {
            session.AcquireClientLicensorCertificate();
        }
        catch (RightsManagementException)
        {
            // WPF ignores a failure here because only publishing needs the certificate; signing reports a missing one later.
        }
    }
}
