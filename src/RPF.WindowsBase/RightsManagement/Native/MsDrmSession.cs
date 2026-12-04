// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/ClientSession.cs.

using System.Runtime.Versioning;
using System.Security.RightsManagement;
using Microsoft.Win32;

namespace MS.Internal.Security.RightsManagement;

/// <summary>One user session of the AD RMS client: activation, certificates, environment, signing, acquisition and binding.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe partial class MsDrmSession : IRightsManagementSession
{
    /// <summary>The initial capacity of the list of crypto providers that the session owns.</summary>
    private const int InitialProviderCapacity = 5;

    /// <summary>The user of the session.</summary>
    private readonly ContentUser _user;

    /// <summary>Whether the certificates of the session are removed on disposal.</summary>
    private readonly UserActivationMode _activationMode;

    /// <summary>Receives the status callbacks of the operations of the session.</summary>
    private DrmCallbackHandler? _callbackHandler;

    /// <summary>The session handle, or <see langword="null"/> after disposal.</summary>
    private DrmSafeHandle? _session;

    /// <summary>The secure environment, or <see langword="null"/> before <see cref="BuildSecureEnvironment"/>.</summary>
    private DrmSafeHandle? _environment;

    /// <summary>The default library that came with the environment.</summary>
    private DrmSafeHandle? _defaultLibrary;

    /// <summary>The crypto providers that were created for the session.</summary>
    private List<MsDrmCryptoProvider>? _providers;

    /// <summary>Initializes a new instance of the <see cref="MsDrmSession"/> class.</summary>
    /// <param name="user">The Windows or Passport user.</param>
    /// <param name="activationMode">Whether the certificates of the session are removed on disposal.</param>
    internal MsDrmSession(ContentUser user, UserActivationMode activationMode)
    {
        _user = user;
        _activationMode = activationMode;
        _callbackHandler = new();
        var hr = NativeMethods.DRMCreateClientSession(DrmCallbackHandler.CallbackPointer, DrmConstants.CallbackVersion, user.AuthenticationProviderType, user.Name, out var session);
        if (hr < 0)
        {
            _callbackHandler.Dispose();
        }

        DrmErrors.ThrowOnErrorCode(hr);
        _session = DrmSafeHandle.Wrap(DrmHandleKind.Session, session) ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidHandle);
    }

    /// <summary>Gets the session handle.</summary>
    private DrmSafeHandle Session => _session ?? throw new ObjectDisposedException(nameof(SecureEnvironment));

    /// <summary>Gets the callback handler.</summary>
    private DrmCallbackHandler CallbackHandler => _callbackHandler ?? throw new ObjectDisposedException(nameof(SecureEnvironment));

    /// <summary>Gets the crypto providers list, creating it on first use.</summary>
    private List<MsDrmCryptoProvider> Providers => _providers ??= [with(capacity: InitialProviderCapacity)];

    /// <summary>Tests whether the machine is activated.</summary>
    /// <returns><see langword="true"/> when the machine certificate is present.</returns>
    public bool IsMachineActivated() => IsActivated(ActivationFlags.Machine) && EnumerateLicense(EnumerateLicenseFlags.Machine, 0) is not null;

    /// <summary>Activates the machine without user interface.</summary>
    public void ActivateMachine() => _ = Activate(ActivationFlags.Machine | ActivationFlags.Silent, null);

    /// <summary>Tests whether the user of the session is activated.</summary>
    /// <returns><see langword="true"/> when a group identity certificate of the user is present.</returns>
    public bool IsUserActivated()
    {
        if (!IsActivated(ActivationFlags.GroupIdentity))
        {
            return false;
        }

        var chain = GetLatestCertificate(EnumerateLicenseFlags.SpecifiedGroupIdentity);
        return chain is not null && _user.Equals(DrmLicenseQueries.ExtractUserFromChain(chain));
    }

    /// <summary>Activates the user.</summary>
    /// <param name="authentication">The authentication type.</param>
    /// <param name="activationMode">Whether the certificate is temporary.</param>
    /// <returns>The activated user.</returns>
    public ContentUser ActivateUser(AuthenticationType authentication, UserActivationMode activationMode)
    {
        var flags = ActivationFlags.GroupIdentity;
        if (_user.AuthenticationType == AuthenticationType.Windows)
        {
            flags |= ActivationFlags.Silent;
        }

        if (activationMode == UserActivationMode.Temporary)
        {
            flags |= ActivationFlags.Temporary;
        }

        var certificate = Activate(flags, GetCertificationUrl(authentication));
        return DrmLicenseQueries.ExtractUser(certificate!);
    }

    /// <summary>Acquires the client licensor certificate that offline publishing needs.</summary>
    public void AcquireClientLicensorCertificate()
    {
        var url = GetClientLicensorUrl();
        var identity = GetLatestCertificate(EnumerateLicenseFlags.SpecifiedGroupIdentity);
        var handler = CallbackHandler;
        var context = DrmCallbackHandler.CreateContext(handler);
        try
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMAcquireLicense(Session.Value, 0, identity, null, null, url?.AbsoluteUri, context));
            handler.WaitForCompletion();
        }
        finally
        {
            DrmCallbackHandler.FreeContext(context);
        }
    }

    /// <summary>Loads the secure environment for an application manifest.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    public void BuildSecureEnvironment(string applicationManifest)
    {
        var providerPath = GetSecurityProviderPath();
        var machineCertificate = EnumerateLicense(EnumerateLicenseFlags.Machine, 0);
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMInitEnvironment(
            (uint)DrmSecurityProviderType.SoftwareSecRep,
            (uint)DrmSpecType.FileName,
            providerPath,
            applicationManifest,
            machineCertificate,
            out var environment,
            out var library));
        _environment = DrmSafeHandle.Wrap(DrmHandleKind.Environment, environment);
        _defaultLibrary = DrmSafeHandle.Wrap(DrmHandleKind.General, library);
    }

    /// <summary>Lists the certificates of a user.</summary>
    /// <param name="user">The user.</param>
    /// <param name="certificateKind">The kind of certificate.</param>
    /// <returns>The identifiers of the certificates that were issued to the user.</returns>
    public List<string> EnumerateUsersCertificateIds(ContentUser user, EnumerateLicenseFlags certificateKind)
    {
        var ids = new List<string>();
        for (var index = 0; EnumerateLicense(certificateKind, index) is { } chain; index++)
        {
            if (user.Equals(DrmLicenseQueries.ExtractUserFromChain(chain)))
            {
                ids.Add(DrmLicenseQueries.ExtractCertificateIdFromChain(chain)!);
            }
        }

        return ids;
    }

    /// <summary>Lists the users of all group identity certificates on the machine.</summary>
    /// <returns>The users, in the order of the certificates.</returns>
    public List<ContentUser> EnumerateGroupIdentityUsers()
    {
        var users = new List<ContentUser>();
        for (var index = 0; EnumerateLicense(EnumerateLicenseFlags.GroupIdentity, index) is { } chain; index++)
        {
            users.Add(DrmLicenseQueries.ExtractUserFromChain(chain));
        }

        return users;
    }

    /// <summary>Deletes a license from the store.</summary>
    /// <param name="licenseId">The license identifier.</param>
    public void DeleteLicense(string licenseId) => DrmErrors.ThrowOnErrorCode(NativeMethods.DRMDeleteLicense(Session.Value, licenseId));

    /// <summary>Closes the session, the providers it created and, for a temporary activation, its certificates.</summary>
    public void Dispose()
    {
        try
        {
            DisposeProviders();
        }
        finally
        {
            _providers = null;
            try
            {
                if (_session is not null && !_session.IsInvalid)
                {
                    if (_activationMode == UserActivationMode.Temporary)
                    {
                        RemoveUsersCertificates(EnumerateLicenseFlags.SpecifiedClientLicensor);
                        RemoveUsersCertificates(EnumerateLicenseFlags.SpecifiedGroupIdentity);
                    }

                    _session.Dispose();
                }
            }
            finally
            {
                _session = null;
                _defaultLibrary?.Dispose();
                _defaultLibrary = null;
                _environment?.Dispose();
                _environment = null;
                _callbackHandler?.Dispose();
                _callbackHandler = null;
            }
        }
    }

    /// <summary>Reads one license of a session handle.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="kind">The license kind.</param>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The license, or <see langword="null"/> when there is no further one.</returns>
    private static string? GetLicenseOnSession(DrmSafeHandle session, EnumerateLicenseFlags kind, int index)
    {
        var shared = false;
        uint length = 0;
        var hr = NativeMethods.DRMEnumerateLicense(session.Value, (uint)kind, (uint)index, ref shared, ref length, null);
        if (hr == (int)RightsManagementFailureCode.NoMoreData)
        {
            return null;
        }

        DrmErrors.ThrowOnErrorCode(hr);
        if (length > int.MaxValue)
        {
            return null;
        }

        var buffer = new char[length];
        fixed (char* data = buffer)
        {
            hr = NativeMethods.DRMEnumerateLicense(session.Value, (uint)kind, (uint)index, ref shared, ref length, data);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return DrmText.FromBuffer(buffer);
    }

    /// <summary>Lists all licenses of a kind on a session handle.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="kind">The license kind.</param>
    /// <returns>The licenses.</returns>
    private static List<string> EnumerateAll(DrmSafeHandle session, EnumerateLicenseFlags kind)
    {
        var result = new List<string>(InitialProviderCapacity);
        for (var index = 0; GetLicenseOnSession(session, kind, index) is { } license; index++)
        {
            result.Add(license);
        }

        return result;
    }

    /// <summary>Returns the path of the security provider.</summary>
    /// <returns>The path.</returns>
    private static string GetSecurityProviderPath()
    {
        uint typeLength = 0;
        uint pathLength = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetSecurityProvider(0, ref typeLength, null, ref pathLength, null));
        var type = new char[typeLength];
        var path = new char[pathLength];
        fixed (char* typeData = type)
        fixed (char* pathData = path)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetSecurityProvider(0, ref typeLength, typeData, ref pathLength, pathData));
        }

        return DrmText.FromBuffer(path);
    }

    /// <summary>Reads the Passport certification URL from the registry.</summary>
    /// <returns>The URL, or <see langword="null"/> when the registry has none.</returns>
    private static Uri? GetRegistryPassportCertificationUrl()
    {
        using var key = Registry.LocalMachine.OpenSubKey(DrmConstants.PassportActivationRegistryKey);
        return key?.GetValue(null) is string value ? new Uri(value) : null;
    }

    /// <summary>Tests whether a kind of activation is present.</summary>
    /// <param name="flags">The activation kind.</param>
    /// <returns><see langword="true"/> when activated.</returns>
    private bool IsActivated(ActivationFlags flags) => NativeMethods.DRMIsActivated(Session.Value, (uint)flags, null) == 0;

    /// <summary>Reads one license of the session.</summary>
    /// <param name="kind">The license kind.</param>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The license, or <see langword="null"/>.</returns>
    private string? EnumerateLicense(EnumerateLicenseFlags kind, int index) => GetLicenseOnSession(Session, kind, index);

    /// <summary>Reads the most recently issued certificate of a kind.</summary>
    /// <param name="kind">The license kind.</param>
    /// <returns>The certificate chain, or <see langword="null"/> when there is none.</returns>
    private string? GetLatestCertificate(EnumerateLicenseFlags kind)
    {
        var current = EnumerateLicense(kind, 0);
        if (current is null)
        {
            return null;
        }

        var currentTime = DrmLicenseQueries.ExtractIssuedTimeFromChain(current, DateTime.MinValue);
        for (var index = 1; EnumerateLicense(kind, index) is { } next; index++)
        {
            var nextTime = DrmLicenseQueries.ExtractIssuedTimeFromChain(next, DateTime.MinValue);
            if (currentTime < nextTime)
            {
                current = next;
                currentTime = nextTime;
            }
        }

        return current;
    }

    /// <summary>Deletes all certificates of the session user of a kind.</summary>
    /// <param name="kind">The kind: specified client licensor or specified group identity.</param>
    private void RemoveUsersCertificates(EnumerateLicenseFlags kind)
    {
        var certificates = EnumerateAll(Session, kind);
        for (var i = 0; i < certificates.Count; i++)
        {
            DeleteLicense(DrmLicenseQueries.ExtractCertificateIdFromChain(certificates[i])!);
        }
    }

    /// <summary>Disposes the crypto providers of the session.</summary>
    private void DisposeProviders()
    {
        if (_providers is null)
        {
            return;
        }

        for (var i = 0; i < _providers.Count; i++)
        {
            _providers[i].Dispose();
        }
    }

    /// <summary>Runs an activation and waits for it.</summary>
    /// <param name="flags">The activation kind.</param>
    /// <param name="url">The activation server, or <see langword="null"/>.</param>
    /// <returns>The certificate that the service returned.</returns>
    private string? Activate(ActivationFlags flags, Uri? url)
    {
        var handler = CallbackHandler;
        var context = DrmCallbackHandler.CreateContext(handler);
        try
        {
            var address = url?.AbsoluteUri;
            fixed (char* addressData = address)
            {
                var server = new DrmActivationServerInfo { Version = DrmConstants.CallbackVersion, PublicKey = 0, Url = (nint)addressData };
                DrmErrors.ThrowOnErrorCode(NativeMethods.DRMActivate(Session.Value, (uint)flags, 0, address is null ? null : &server, context, IntPtr.Zero));
                handler.WaitForCompletion();
            }
        }
        finally
        {
            DrmCallbackHandler.FreeContext(context);
        }

        return handler.CallbackData;
    }

    /// <summary>Finds the certification service of an authentication type.</summary>
    /// <param name="authentication">The authentication type.</param>
    /// <returns>The URL, or <see langword="null"/> for the library default.</returns>
    private Uri? GetCertificationUrl(AuthenticationType authentication) =>
        (authentication == AuthenticationType.Windows
            ? GetServiceLocation(DrmServiceType.Certification, DrmServiceLocation.Enterprise)
            : GetRegistryPassportCertificationUrl())
        ?? GetServiceLocation(DrmServiceType.Certification, DrmServiceLocation.Internet);

    /// <summary>Finds the client licensor service.</summary>
    /// <returns>The URL, or <see langword="null"/> for the library default.</returns>
    private Uri? GetClientLicensorUrl() =>
        GetServiceLocation(DrmServiceType.ClientLicensor, DrmServiceLocation.Enterprise)
            ?? GetServiceLocation(DrmServiceType.ClientLicensor, DrmServiceLocation.Internet);

    /// <summary>Asks the client library for the location of a service.</summary>
    /// <param name="serviceType">The kind of service.</param>
    /// <param name="serviceLocation">Where to look.</param>
    /// <returns>The URL, or <see langword="null"/> when the library reports to use its default.</returns>
    private Uri? GetServiceLocation(DrmServiceType serviceType, DrmServiceLocation serviceLocation)
    {
        uint length = 0;
        var hr = NativeMethods.DRMGetServiceLocation(Session.Value, (uint)serviceType, (uint)serviceLocation, null, ref length, null);
        if (hr == (int)RightsManagementFailureCode.UseDefault)
        {
            return null;
        }

        DrmErrors.ThrowOnErrorCode(hr);
        var buffer = new char[length];
        fixed (char* data = buffer)
        {
            hr = NativeMethods.DRMGetServiceLocation(Session.Value, (uint)serviceType, (uint)serviceLocation, null, ref length, data);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return new(DrmText.FromBuffer(buffer));
    }
}
