// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.Frozen;

namespace System.Security.RightsManagement;

/// <summary>Supplies the English diagnostic messages used by Rights Management exceptions and unsupported operations.</summary>
internal static class RightsManagementMessages
{
    /// <summary>The message used when a failure code has no specific description.</summary>
    internal const string GenericMessage = "Rights management operation failed.";

    /// <summary>The message thrown when a disposed CryptoProvider is used.</summary>
    internal const string CryptoProviderDisposed = "CryptoProvider object was disposed.";

    /// <summary>The message thrown when a user is neither Windows nor Passport authenticated.</summary>
    internal const string OnlyPassportOrWindowsAuthenticatedUsersAreAllowed = "User must be either Windows or Passport authenticated. Other authentication types are not allowed in this context.";

    /// <summary>The specific descriptions for each failure code that WPF describes.</summary>
    private static readonly FrozenDictionary<RightsManagementFailureCode, string> _failureMessages = new Dictionary<RightsManagementFailureCode, string>
    {
        [RightsManagementFailureCode.InvalidLicense] = "License is not valid.",
        [RightsManagementFailureCode.InfoNotInLicense] = "Information not found.",
        [RightsManagementFailureCode.InvalidLicenseSignature] = "License signature is not valid.",
        [RightsManagementFailureCode.EncryptionNotPermitted] = "Encryption not permitted.",
        [RightsManagementFailureCode.RightNotGranted] = "Right not granted.",
        [RightsManagementFailureCode.InvalidVersion] = "Version is not valid.",
        [RightsManagementFailureCode.InvalidEncodingType] = "Encoding type is not valid.",
        [RightsManagementFailureCode.InvalidNumericalValue] = "Numerical value is not valid.",
        [RightsManagementFailureCode.InvalidAlgorithmType] = "Algorithm type is not valid.",
        [RightsManagementFailureCode.EnvironmentNotLoaded] = "Environment not loaded.",
        [RightsManagementFailureCode.EnvironmentCannotLoad] = "Cannot load environment.",
        [RightsManagementFailureCode.TooManyLoadedEnvironments] = "Cannot load more than one environment.",
        [RightsManagementFailureCode.IncompatibleObjects] = "Incompatible objects.",
        [RightsManagementFailureCode.LibraryFail] = "Library fail.",
        [RightsManagementFailureCode.EnablingPrincipalFailure] = "Enabling principal failure.",
        [RightsManagementFailureCode.InfoNotPresent] = "Information not found.",
        [RightsManagementFailureCode.BadGetInfoQuery] = "Get information query is not valid.",
        [RightsManagementFailureCode.KeyTypeUnsupported] = "Key type not supported.",
        [RightsManagementFailureCode.CryptoOperationUnsupported] = "Crypto operation not supported.",
        [RightsManagementFailureCode.ClockRollbackDetected] = "Clock rollback detected.",
        [RightsManagementFailureCode.QueryReportsNoResults] = "Query reports no results.",
        [RightsManagementFailureCode.UnexpectedException] = "Unexpected exception.",
        [RightsManagementFailureCode.BindValidityTimeViolated] = "Binding validity time violated.",
        [RightsManagementFailureCode.BrokenCertChain] = "Broken certificate chain.",
        [RightsManagementFailureCode.BindPolicyViolation] = "Binding policy violation.",
        [RightsManagementFailureCode.ManifestPolicyViolation] = "Manifest policy violation.",
        [RightsManagementFailureCode.BindRevokedLicense] = "License has been revoked.",
        [RightsManagementFailureCode.BindRevokedIssuer] = "Issuer has been revoked.",
        [RightsManagementFailureCode.BindRevokedPrincipal] = "Principal has been revoked.",
        [RightsManagementFailureCode.BindRevokedResource] = "Resource has been revoked.",
        [RightsManagementFailureCode.BindRevokedModule] = "Module has been revoked.",
        [RightsManagementFailureCode.BindContentNotInEndUseLicense] = "Binding content not in the End Use License.",
        [RightsManagementFailureCode.BindAccessPrincipalNotEnabling] = "Binding access principal is not enabling.",
        [RightsManagementFailureCode.BindAccessUnsatisfied] = "Binding access unsatisfied.",
        [RightsManagementFailureCode.BindIndicatedPrincipalMissing] = "Principal provided for binding is missing.",
        [RightsManagementFailureCode.BindMachineNotFoundInGroupIdentity] = "Machine is not found in group identity certificate.",
        [RightsManagementFailureCode.LibraryUnsupportedPlugIn] = "Unsupported library plug-in.",
        [RightsManagementFailureCode.BindRevocationListStale] = "Binding revocation list is stale.",
        [RightsManagementFailureCode.BindNoApplicableRevocationList] = "Binding missing application revocation list.",
        [RightsManagementFailureCode.InvalidHandle] = "Handle is not valid.",
        [RightsManagementFailureCode.BindIntervalTimeViolated] = "Binding time interval is violated.",
        [RightsManagementFailureCode.BindNoSatisfiedRightsGroup] = "Binding cannot find a satisfied rights group.",
        [RightsManagementFailureCode.BindSpecifiedWorkMissing] = "Cannot find content specified for binding.",
        [RightsManagementFailureCode.NoMoreData] = "No more data.",
        [RightsManagementFailureCode.LicenseAcquisitionFailed] = "License acquisition failed.",
        [RightsManagementFailureCode.IdMismatch] = "ID mismatch.",
        [RightsManagementFailureCode.TooManyCertificates] = "Cannot have more than one certificate.",
        [RightsManagementFailureCode.NoDistributionPointUrlFound] = "Distribution Point URL was not set.",
        [RightsManagementFailureCode.AlreadyInProgress] = "Rights management server transaction already in progress.",
        [RightsManagementFailureCode.GroupIdentityNotSet] = "Group identity not set.",
        [RightsManagementFailureCode.RecordNotFound] = "Record not found.",
        [RightsManagementFailureCode.NoConnect] = "Connection failed.",
        [RightsManagementFailureCode.NoLicense] = "License not found.",
        [RightsManagementFailureCode.NeedsMachineActivation] = "Machine must be activated.",
        [RightsManagementFailureCode.NeedsGroupIdentityActivation] = "User identity must be activated.",
        [RightsManagementFailureCode.ActivationFailed] = "Activation failed.",
        [RightsManagementFailureCode.Aborted] = "Command interrupted.",
        [RightsManagementFailureCode.OutOfQuota] = "Transaction quota exceeded.",
        [RightsManagementFailureCode.AuthenticationFailed] = "Authentication failed.",
        [RightsManagementFailureCode.ServerError] = "Server side error.",
        [RightsManagementFailureCode.InstallationFailed] = "Installation failed.",
        [RightsManagementFailureCode.HidCorrupted] = "Hardware ID corrupted.",
        [RightsManagementFailureCode.InvalidServerResponse] = "Server response is not valid.",
        [RightsManagementFailureCode.ServiceNotFound] = "Service not found.",
        [RightsManagementFailureCode.UseDefault] = "Use default.",
        [RightsManagementFailureCode.ServerNotFound] = "Server not found.",
        [RightsManagementFailureCode.InvalidEmail] = "E-mail address is not valid.",
        [RightsManagementFailureCode.ValidityTimeViolation] = "License validity time violation.",
        [RightsManagementFailureCode.OutdatedModule] = "Outdated module.",
        [RightsManagementFailureCode.ServiceMoved] = "Service moved.",
        [RightsManagementFailureCode.ServiceGone] = "Service gone.",
        [RightsManagementFailureCode.AdEntryNotFound] = "Ad entry not found.",
        [RightsManagementFailureCode.NotAChain] = "Not a certificate chain.",
        [RightsManagementFailureCode.RequestDenied] = "Rights management server denied request.",
        [RightsManagementFailureCode.NotSet] = "Not set.",
        [RightsManagementFailureCode.MetadataNotSet] = "Metadata not set.",
        [RightsManagementFailureCode.RevocationInfoNotSet] = "Revocation information not set.",
        [RightsManagementFailureCode.InvalidTimeInfo] = "Time information is not valid.",
        [RightsManagementFailureCode.RightNotSet] = "Right not set.",
        [RightsManagementFailureCode.LicenseBindingToWindowsIdentityFailed] = "License binding to Windows Identity failed (NTLM bind failure).",
        [RightsManagementFailureCode.InvalidIssuanceLicenseTemplate] = "Issuance license template is not valid because of incorrectly formatted string.",
        [RightsManagementFailureCode.InvalidKeyLength] = "Key size length is not valid.",
        [RightsManagementFailureCode.ExpiredOfficialIssuanceLicenseTemplate] = "Expired official Publish License template.",
        [RightsManagementFailureCode.InvalidClientLicensorCertificate] = "Client Licensor Certificate is not valid.",
        [RightsManagementFailureCode.HidInvalid] = "Hardware ID is not valid.",
        [RightsManagementFailureCode.EmailNotVerified] = "E-mail not verified.",
        [RightsManagementFailureCode.DebuggerDetected] = "Debugger detected.",
        [RightsManagementFailureCode.InvalidLockboxType] = "Lockbox type is not valid.",
        [RightsManagementFailureCode.InvalidLockboxPath] = "Lockbox path is not valid.",
        [RightsManagementFailureCode.InvalidRegistryPath] = "Registry path is not valid.",
        [RightsManagementFailureCode.NoAesCryptoProvider] = "No AES Crypto provider found.",
        [RightsManagementFailureCode.GlobalOptionAlreadySet] = "Global option is already set.",
        [RightsManagementFailureCode.OwnerLicenseNotFound] = "Owner's license not found.",
    }.ToFrozenDictionary();

    /// <summary>Gets the specific description for a failure code.</summary>
    /// <param name="failureCode">The failure code.</param>
    /// <returns>The description, or <see langword="null"/> when the code has no specific description.</returns>
    internal static string? ForFailureCode(RightsManagementFailureCode failureCode) => _failureMessages.GetValueOrDefault(failureCode);
}
