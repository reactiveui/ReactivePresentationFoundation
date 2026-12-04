// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/ClientSession.cs.

using System.Security.RightsManagement;
using MS.Internal.WindowsBase;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Signing, acquisition and binding of licenses.</summary>
internal sealed unsafe partial class MsDrmSession
{
    /// <summary>Signs a publish license offline.</summary>
    /// <param name="data">The content of the license.</param>
    /// <param name="authorUseLicense">Receives the use license of the author.</param>
    /// <returns>The signed publish license.</returns>
    /// <exception cref="RightsManagementException">The user has no client licensor certificate or the service failed.</exception>
    public PublishLicense SignIssuanceLicense(IssuanceLicenseData data, out UseLicense authorUseLicense)
    {
        var environment = _environment ?? throw new ObjectDisposedException(nameof(SecureEnvironment));
        var certificate = GetLatestCertificate(EnumerateLicenseFlags.SpecifiedClientLicensor)?.Trim();
        if (string.IsNullOrEmpty(certificate))
        {
            throw new RightsManagementException(SR.UserHasNoClientLicensorCert);
        }

        using var issuance = new DrmIssuanceLicense(data, null, null);
        using var handler = new DrmCallbackHandler();
        var context = DrmCallbackHandler.CreateContext(handler);
        try
        {
            var flags = SignIssuanceLicenseFlags.Offline | SignIssuanceLicenseFlags.AutoGenerateKey | SignIssuanceLicenseFlags.OwnerLicenseNoPersist;
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetSignedIssuanceLicense(
                environment.Value,
                issuance.Handle.Value,
                (uint)flags,
                null,
                0,
                DrmConstants.AlgorithmAes,
                certificate,
                DrmCallbackHandler.CallbackPointer,
                null,
                context));
            handler.WaitForCompletion();
        }
        finally
        {
            DrmCallbackHandler.FreeContext(context);
        }

        PublishLicense publishLicense = new(handler.CallbackData!);
        authorUseLicense = new(GetOwnerLicense(issuance.Handle));
        return publishLicense;
    }

    /// <summary>Acquires a use license from the service named in a publish license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <param name="noUI">Whether no authentication dialog may be shown.</param>
    /// <returns>The use license.</returns>
    /// <exception cref="RightsManagementException">The acquisition failed or added no license.</exception>
    public UseLicense AcquireUseLicense(string publishLicense, bool noUI)
    {
        var environment = _environment ?? throw new ObjectDisposedException(nameof(SecureEnvironment));
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMCreateLicenseStorageSession(
            environment.Value,
            DrmSafeHandle.ValueOf(_defaultLibrary),
            Session.Value,
            0,
            publishLicense,
            out var storage));
        using var storageSession = DrmSafeHandle.Wrap(DrmHandleKind.Session, storage) ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidHandle);
        var flags = noUI ? (uint)AcquireLicenseFlags.NoUI : 0U;
        var identity = GetLatestCertificate(EnumerateLicenseFlags.SpecifiedGroupIdentity);
        var oldIds = EnumerateAll(storageSession, EnumerateLicenseFlags.EulLid);
        var handler = CallbackHandler;
        var context = DrmCallbackHandler.CreateContext(handler);
        try
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMAcquireLicense(storageSession.Value, flags, identity, null, null, null, context));
            handler.WaitForCompletion();
        }
        finally
        {
            DrmCallbackHandler.FreeContext(context);
        }

        var newIds = EnumerateAll(storageSession, EnumerateLicenseFlags.EulLid);
        var acquired = FindNewEntryIndex(oldIds, newIds);
        if (acquired < 0)
        {
            throw new RightsManagementException(RightsManagementFailureCode.LicenseAcquisitionFailed);
        }

        return new(GetLicenseOnSession(storageSession, EnumerateLicenseFlags.Eul, acquired)!);
    }

    /// <summary>Binds a use license, trying the default certificate and then every group identity certificate of the machine.</summary>
    /// <param name="useLicense">The serialized use license.</param>
    /// <returns>The crypto provider for the rights that bound.</returns>
    /// <exception cref="RightsManagementException">No identity could bind a right; the first failure is reported.</exception>
    public IRightsManagementCryptoProvider BindUseLicense(string useLicense)
    {
        var environment = _environment ?? throw new ObjectDisposedException(nameof(SecureEnvironment));
        var rights = DrmLicenseQueries.GetRights(useLicense, out var rightsGroup);
        DrmLicenseQueries.GetContentId(useLicense, out var contentId, out var contentIdType);
        var identity = GetLatestCertificate(EnumerateLicenseFlags.SpecifiedGroupIdentity);
        var firstFailure = 0;
        BindRequest request = new(environment, useLicense, rights, rightsGroup, contentIdType, contentId);
        var provider = TryBind(in request, identity, ref firstFailure);
        if (provider is not null)
        {
            return provider;
        }

        for (var index = 0; index < int.MaxValue; index++)
        {
            identity = EnumerateLicense(EnumerateLicenseFlags.GroupIdentity, index);
            if (identity is null)
            {
                break;
            }

            provider = TryBind(in request, identity, ref firstFailure);
            if (provider is not null)
            {
                return provider;
            }
        }

        DrmErrors.ThrowOnErrorCode(firstFailure);
        throw new RightsManagementException(RightsManagementFailureCode.BindAccessUnsatisfied);
    }

    /// <summary>Returns the owner license of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <returns>The owner license.</returns>
    private static string GetOwnerLicense(DrmSafeHandle issuanceLicense)
    {
        uint length = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetOwnerLicense(issuanceLicense.Value, ref length, null));
        var buffer = new char[length];
        fixed (char* data = buffer)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetOwnerLicense(issuanceLicense.Value, ref length, data));
        }

        return DrmText.FromBuffer(buffer);
    }

    /// <summary>Finds the first entry of a list that the other list does not contain.</summary>
    /// <param name="oldList">The earlier list.</param>
    /// <param name="newList">The later list.</param>
    /// <returns>The index in <paramref name="newList"/>, or -1.</returns>
    private static int FindNewEntryIndex(List<string> oldList, List<string> newList)
    {
        for (var i = 0; i < newList.Count; i++)
        {
            if (!oldList.Contains(newList[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Binds one right.</summary>
    /// <param name="request">What to bind.</param>
    /// <param name="rightName">The right to bind.</param>
    /// <param name="identity">The group identity certificate chain.</param>
    /// <param name="bound">Receives the bound license handle, or <see langword="null"/>.</param>
    /// <returns>The result code.</returns>
    private static int CreateBoundLicense(in BindRequest request, string? rightName, string? identity, out DrmSafeHandle? bound)
    {
        int hr;
        uint handle;
        fixed (char* right = rightName)
        fixed (char* group = request.RightsGroup)
        fixed (char* idType = request.ContentIdType)
        fixed (char* id = request.ContentId)
        fixed (char* credentials = identity)
        {
            var parameters = new DrmBoundLicenseParams
            {
                RightsRequested = (nint)right,
                RightsGroup = (nint)group,
                ContentIdType = (nint)idType,
                ContentId = (nint)id,
                DefaultEnablingPrincipalCredentials = (nint)credentials,
            };
            hr = NativeMethods.DRMCreateBoundLicense(request.Environment.Value, &parameters, request.UseLicense, out handle, out _);
        }

        bound = DrmSafeHandle.Wrap(DrmHandleKind.General, handle);
        return hr;
    }

    /// <summary>Binds each right of a use license with one identity.</summary>
    /// <param name="request">What to bind.</param>
    /// <param name="identity">The group identity certificate chain of the identity.</param>
    /// <param name="firstFailure">Receives the first failure code when it is still zero.</param>
    /// <returns>A crypto provider when at least one right bound; otherwise <see langword="null"/>.</returns>
    private MsDrmCryptoProvider? TryBind(in BindRequest request, string? identity, ref int firstFailure)
    {
        var rights = request.Rights;
        List<DrmSafeHandle> bound = [with(capacity: rights.Count)];
        List<DrmRightInfo> boundRights = [with(capacity: rights.Count)];
        try
        {
            for (var i = 0; i < rights.Count; i++)
            {
                var hr = CreateBoundLicense(in request, rights[i].RightName, identity, out var handle);
                if (handle is not null && hr == 0)
                {
                    bound.Add(handle);
                    boundRights.Add(rights[i]);
                }
                else
                {
                    handle?.Dispose();
                }

                if (firstFailure == 0 && hr != 0)
                {
                    firstFailure = hr;
                }
            }

            if (bound.Count == 0)
            {
                return null;
            }

            var provider = new MsDrmCryptoProvider(bound, boundRights, DrmLicenseQueries.ExtractUserFromChain(identity!));
            Providers.Add(provider);
            return provider;
        }
        catch
        {
            for (var i = 0; i < bound.Count; i++)
            {
                bound[i].Dispose();
            }

            throw;
        }
    }

    /// <summary>What a bind attempt binds: the rights of a use license for a content identifier.</summary>
    /// <param name="Environment">The environment handle.</param>
    /// <param name="UseLicense">The serialized use license.</param>
    /// <param name="Rights">The rights to bind.</param>
    /// <param name="RightsGroup">The rights group name.</param>
    /// <param name="ContentIdType">The content identifier type.</param>
    /// <param name="ContentId">The content identifier.</param>
    private readonly record struct BindRequest(
        DrmSafeHandle Environment,
        string UseLicense,
        List<DrmRightInfo> Rights,
        string? RightsGroup,
        string? ContentIdType,
        string? ContentId);
}
