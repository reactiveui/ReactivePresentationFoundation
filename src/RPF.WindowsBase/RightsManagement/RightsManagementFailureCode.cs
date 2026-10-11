// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Security.RightsManagement;

/// <summary>Communicates reasons for failure from a use license binding operation.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1154:Sort enum members", Justification = "Preserves the canonical WPF declaration order and HRESULT values.")]
public enum RightsManagementFailureCode
{
    /// <summary>Specifies the Success result.</summary>
    Success = 0,

    /// <summary>Specifies the InvalidLicense result.</summary>
    InvalidLicense = unchecked((int)0x8004CF00),

    /// <summary>Specifies the InfoNotInLicense result.</summary>
    InfoNotInLicense = unchecked((int)0x8004CF01),

    /// <summary>Specifies the InvalidLicenseSignature result.</summary>
    InvalidLicenseSignature = unchecked((int)0x8004CF02),

    /// <summary>Specifies the EncryptionNotPermitted result.</summary>
    EncryptionNotPermitted = unchecked((int)0x8004CF04),

    /// <summary>Specifies the RightNotGranted result.</summary>
    RightNotGranted = unchecked((int)0x8004CF05),

    /// <summary>Specifies the InvalidVersion result.</summary>
    InvalidVersion = unchecked((int)0x8004CF06),

    /// <summary>Specifies the InvalidEncodingType result.</summary>
    InvalidEncodingType = unchecked((int)0x8004CF07),

    /// <summary>Specifies the InvalidNumericalValue result.</summary>
    InvalidNumericalValue = unchecked((int)0x8004CF08),

    /// <summary>Specifies the InvalidAlgorithmType result.</summary>
    InvalidAlgorithmType = unchecked((int)0x8004CF09),

    /// <summary>Specifies the EnvironmentNotLoaded result.</summary>
    EnvironmentNotLoaded = unchecked((int)0x8004CF0A),

    /// <summary>Specifies the EnvironmentCannotLoad result.</summary>
    EnvironmentCannotLoad = unchecked((int)0x8004CF0B),

    /// <summary>Specifies the TooManyLoadedEnvironments result.</summary>
    TooManyLoadedEnvironments = unchecked((int)0x8004CF0C),

    /// <summary>Specifies the IncompatibleObjects result.</summary>
    IncompatibleObjects = unchecked((int)0x8004CF0E),

    /// <summary>Specifies the LibraryFail result.</summary>
    LibraryFail = unchecked((int)0x8004CF0F),

    /// <summary>Specifies the EnablingPrincipalFailure result.</summary>
    EnablingPrincipalFailure = unchecked((int)0x8004CF10),

    /// <summary>Specifies the InfoNotPresent result.</summary>
    InfoNotPresent = unchecked((int)0x8004CF11),

    /// <summary>Specifies the BadGetInfoQuery result.</summary>
    BadGetInfoQuery = unchecked((int)0x8004CF12),

    /// <summary>Specifies the KeyTypeUnsupported result.</summary>
    KeyTypeUnsupported = unchecked((int)0x8004CF13),

    /// <summary>Specifies the CryptoOperationUnsupported result.</summary>
    CryptoOperationUnsupported = unchecked((int)0x8004CF14),

    /// <summary>Specifies the ClockRollbackDetected result.</summary>
    ClockRollbackDetected = unchecked((int)0x8004CF15),

    /// <summary>Specifies the QueryReportsNoResults result.</summary>
    QueryReportsNoResults = unchecked((int)0x8004CF16),

    /// <summary>Specifies the UnexpectedException result.</summary>
    UnexpectedException = unchecked((int)0x8004CF17),

    /// <summary>Specifies the BindValidityTimeViolated result.</summary>
    BindValidityTimeViolated = unchecked((int)0x8004CF18),

    /// <summary>Specifies the BrokenCertChain result.</summary>
    BrokenCertChain = unchecked((int)0x8004CF19),

    /// <summary>Specifies the BindPolicyViolation result.</summary>
    BindPolicyViolation = unchecked((int)0x8004CF1B),

    /// <summary>Specifies the ManifestPolicyViolation result.</summary>
    ManifestPolicyViolation = unchecked((int)0x8004930C),

    /// <summary>Specifies the BindRevokedLicense result.</summary>
    BindRevokedLicense = unchecked((int)0x8004CF1C),

    /// <summary>Specifies the BindRevokedIssuer result.</summary>
    BindRevokedIssuer = unchecked((int)0x8004CF1D),

    /// <summary>Specifies the BindRevokedPrincipal result.</summary>
    BindRevokedPrincipal = unchecked((int)0x8004CF1E),

    /// <summary>Specifies the BindRevokedResource result.</summary>
    BindRevokedResource = unchecked((int)0x8004CF1F),

    /// <summary>Specifies the BindRevokedModule result.</summary>
    BindRevokedModule = unchecked((int)0x8004CF20),

    /// <summary>Specifies the BindContentNotInEndUseLicense result.</summary>
    BindContentNotInEndUseLicense = unchecked((int)0x8004CF21),

    /// <summary>Specifies the BindAccessPrincipalNotEnabling result.</summary>
    BindAccessPrincipalNotEnabling = unchecked((int)0x8004CF22),

    /// <summary>Specifies the BindAccessUnsatisfied result.</summary>
    BindAccessUnsatisfied = unchecked((int)0x8004CF23),

    /// <summary>Specifies the BindIndicatedPrincipalMissing result.</summary>
    BindIndicatedPrincipalMissing = unchecked((int)0x8004CF24),

    /// <summary>Specifies the BindMachineNotFoundInGroupIdentity result.</summary>
    BindMachineNotFoundInGroupIdentity = unchecked((int)0x8004CF25),

    /// <summary>Specifies the LibraryUnsupportedPlugIn result.</summary>
    LibraryUnsupportedPlugIn = unchecked((int)0x8004CF26),

    /// <summary>Specifies the BindRevocationListStale result.</summary>
    BindRevocationListStale = unchecked((int)0x8004CF27),

    /// <summary>Specifies the BindNoApplicableRevocationList result.</summary>
    BindNoApplicableRevocationList = unchecked((int)0x8004CF28),

    /// <summary>Specifies the InvalidHandle result.</summary>
    InvalidHandle = unchecked((int)0x8004CF2C),

    /// <summary>Specifies the BindIntervalTimeViolated result.</summary>
    BindIntervalTimeViolated = unchecked((int)0x8004CF2F),

    /// <summary>Specifies the BindNoSatisfiedRightsGroup result.</summary>
    BindNoSatisfiedRightsGroup = unchecked((int)0x8004CF30),

    /// <summary>Specifies the BindSpecifiedWorkMissing result.</summary>
    BindSpecifiedWorkMissing = unchecked((int)0x8004CF31),

    /// <summary>Specifies the NoMoreData result.</summary>
    NoMoreData = unchecked((int)0x8004CF33),

    /// <summary>Specifies the LicenseAcquisitionFailed result.</summary>
    LicenseAcquisitionFailed = unchecked((int)0x8004CF34),

    /// <summary>Specifies the IdMismatch result.</summary>
    IdMismatch = unchecked((int)0x8004CF35),

    /// <summary>Specifies the TooManyCertificates result.</summary>
    TooManyCertificates = unchecked((int)0x8004CF36),

    /// <summary>Specifies the NoDistributionPointUrlFound result.</summary>
    NoDistributionPointUrlFound = unchecked((int)0x8004CF37),

    /// <summary>Specifies the AlreadyInProgress result.</summary>
    AlreadyInProgress = unchecked((int)0x8004CF38),

    /// <summary>Specifies the GroupIdentityNotSet result.</summary>
    GroupIdentityNotSet = unchecked((int)0x8004CF39),

    /// <summary>Specifies the RecordNotFound result.</summary>
    RecordNotFound = unchecked((int)0x8004CF3A),

    /// <summary>Specifies the NoConnect result.</summary>
    NoConnect = unchecked((int)0x8004CF3B),

    /// <summary>Specifies the NoLicense result.</summary>
    NoLicense = unchecked((int)0x8004CF3C),

    /// <summary>Specifies the NeedsMachineActivation result.</summary>
    NeedsMachineActivation = unchecked((int)0x8004CF3D),

    /// <summary>Specifies the NeedsGroupIdentityActivation result.</summary>
    NeedsGroupIdentityActivation = unchecked((int)0x8004CF3E),

    /// <summary>Specifies the ActivationFailed result.</summary>
    ActivationFailed = unchecked((int)0x8004CF40),

    /// <summary>Specifies the Aborted result.</summary>
    Aborted = unchecked((int)0x8004CF41),

    /// <summary>Specifies the OutOfQuota result.</summary>
    OutOfQuota = unchecked((int)0x8004CF42),

    /// <summary>Specifies the AuthenticationFailed result.</summary>
    AuthenticationFailed = unchecked((int)0x8004CF43),

    /// <summary>Specifies the ServerError result.</summary>
    ServerError = unchecked((int)0x8004CF44),

    /// <summary>Specifies the InstallationFailed result.</summary>
    InstallationFailed = unchecked((int)0x8004CF45),

    /// <summary>Specifies the HidCorrupted result.</summary>
    HidCorrupted = unchecked((int)0x8004CF46),

    /// <summary>Specifies the InvalidServerResponse result.</summary>
    InvalidServerResponse = unchecked((int)0x8004CF47),

    /// <summary>Specifies the ServiceNotFound result.</summary>
    ServiceNotFound = unchecked((int)0x8004CF48),

    /// <summary>Specifies the UseDefault result.</summary>
    UseDefault = unchecked((int)0x8004CF49),

    /// <summary>Specifies the ServerNotFound result.</summary>
    ServerNotFound = unchecked((int)0x8004CF4A),

    /// <summary>Specifies the InvalidEmail result.</summary>
    InvalidEmail = unchecked((int)0x8004CF4B),

    /// <summary>Specifies the ValidityTimeViolation result.</summary>
    ValidityTimeViolation = unchecked((int)0x8004CF4C),

    /// <summary>Specifies the OutdatedModule result.</summary>
    OutdatedModule = unchecked((int)0x8004CF4D),

    /// <summary>Specifies the ServiceMoved result.</summary>
    ServiceMoved = unchecked((int)0x8004CF5B),

    /// <summary>Specifies the ServiceGone result.</summary>
    ServiceGone = unchecked((int)0x8004CF5C),

    /// <summary>Specifies the AdEntryNotFound result.</summary>
    AdEntryNotFound = unchecked((int)0x8004CF5D),

    /// <summary>Specifies the NotAChain result.</summary>
    NotAChain = unchecked((int)0x8004CF5E),

    /// <summary>Specifies the RequestDenied result.</summary>
    RequestDenied = unchecked((int)0x8004CF5F),

    /// <summary>Specifies the NotSet result.</summary>
    NotSet = unchecked((int)0x8004CF4E),

    /// <summary>Specifies the MetadataNotSet result.</summary>
    MetadataNotSet = unchecked((int)0x8004CF4F),

    /// <summary>Specifies the RevocationInfoNotSet result.</summary>
    RevocationInfoNotSet = unchecked((int)0x8004CF50),

    /// <summary>Specifies the InvalidTimeInfo result.</summary>
    InvalidTimeInfo = unchecked((int)0x8004CF51),

    /// <summary>Specifies the RightNotSet result.</summary>
    RightNotSet = unchecked((int)0x8004CF52),

    /// <summary>Specifies the LicenseBindingToWindowsIdentityFailed result.</summary>
    LicenseBindingToWindowsIdentityFailed = unchecked((int)0x8004CF53),

    /// <summary>Specifies the InvalidIssuanceLicenseTemplate result.</summary>
    InvalidIssuanceLicenseTemplate = unchecked((int)0x8004CF54),

    /// <summary>Specifies the InvalidKeyLength result.</summary>
    InvalidKeyLength = unchecked((int)0x8004CF55),

    /// <summary>Specifies the ExpiredOfficialIssuanceLicenseTemplate result.</summary>
    ExpiredOfficialIssuanceLicenseTemplate = unchecked((int)0x8004CF57),

    /// <summary>Specifies the InvalidClientLicensorCertificate result.</summary>
    InvalidClientLicensorCertificate = unchecked((int)0x8004CF58),

    /// <summary>Specifies the HidInvalid result.</summary>
    HidInvalid = unchecked((int)0x8004CF59),

    /// <summary>Specifies the EmailNotVerified result.</summary>
    EmailNotVerified = unchecked((int)0x8004CF5A),

    /// <summary>Specifies the DebuggerDetected result.</summary>
    DebuggerDetected = unchecked((int)0x8004CF60),

    /// <summary>Specifies the InvalidLockboxType result.</summary>
    InvalidLockboxType = unchecked((int)0x8004CF70),

    /// <summary>Specifies the InvalidLockboxPath result.</summary>
    InvalidLockboxPath = unchecked((int)0x8004CF71),

    /// <summary>Specifies the InvalidRegistryPath result.</summary>
    InvalidRegistryPath = unchecked((int)0x8004CF72),

    /// <summary>Specifies the NoAesCryptoProvider result.</summary>
    NoAesCryptoProvider = unchecked((int)0x8004CF73),

    /// <summary>Specifies the GlobalOptionAlreadySet result.</summary>
    GlobalOptionAlreadySet = unchecked((int)0x8004CF74),

    /// <summary>Specifies the OwnerLicenseNotFound result.</summary>
    OwnerLicenseNotFound = unchecked((int)0x8004CF75),
}
