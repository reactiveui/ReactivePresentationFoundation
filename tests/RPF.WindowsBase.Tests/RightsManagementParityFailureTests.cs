// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the RightsManagementException messages, failure codes and serialization against WPF.</summary>
public sealed class RightsManagementParityFailureTests
{
    /// <summary>The generic WPF message used when a failure code has no specific description.</summary>
    private const string GenericMessage = "Rights management operation failed.";

    /// <summary>The message that the message-based constructors keep.</summary>
    private const string CallerMessage = "caller message";

    /// <summary>The inner exception message used by the chaining fixtures.</summary>
    private const string InnerMessage = "inner";

    /// <summary>The unknown HRESULT that the service can report outside the failure code enumeration.</summary>
    private const int UnknownHResult = unchecked((int)0x80004005);

    /// <summary>The WPF description shared by the InfoNotInLicense and InfoNotPresent failure codes.</summary>
    private const string InformationNotFoundMessage = "Information not found.";

    /// <summary>The exact English message that WPF maps to each failure code, copied from Errors.cs and Strings.resx.</summary>
    private static readonly Dictionary<RightsManagementFailureCode, string> WpfMessages = new()
    {
        [RightsManagementFailureCode.InvalidLicense] = "License is not valid.",
        [RightsManagementFailureCode.InfoNotInLicense] = InformationNotFoundMessage,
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
        [RightsManagementFailureCode.InfoNotPresent] = InformationNotFoundMessage,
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
    };

    /// <summary>The parameterless constructor uses the generic WPF message and has no failure code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParameterlessConstructorUsesGenericMessage()
    {
        var exception = new RightsManagementException();
        await Assert.That(exception.Message).IsEqualTo(GenericMessage);
        await Assert.That(exception.FailureCode).IsEqualTo(RightsManagementFailureCode.Success);
        await Assert.That(exception.InnerException).IsNull();
    }

    /// <summary>The message constructors keep the supplied message and inner exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MessageConstructorsKeepSuppliedValues()
    {
        var inner = new InvalidOperationException(InnerMessage);

        var message = new RightsManagementException(CallerMessage);
        await Assert.That(message.Message).IsEqualTo(CallerMessage);
        await Assert.That(message.FailureCode).IsEqualTo(RightsManagementFailureCode.Success);

        var withInner = new RightsManagementException(CallerMessage, inner);
        await Assert.That(withInner.Message).IsEqualTo(CallerMessage);
        await Assert.That(withInner.InnerException).IsSameReferenceAs(inner);
    }

    /// <summary>A failure code constructor uses the WPF description for that code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureCodeConstructorUsesWpfDescription()
    {
        var exception = new RightsManagementException(RightsManagementFailureCode.InvalidLicense);
        await Assert.That(exception.FailureCode).IsEqualTo(RightsManagementFailureCode.InvalidLicense);
        await Assert.That(exception.Message).IsEqualTo("License is not valid.");
        await Assert.That(exception.InnerException).IsNull();
    }

    /// <summary>Codes that WPF describes with a shared message keep that shared message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CodesWithSharedWpfMessageKeepIt()
    {
        var infoNotInLicense = new RightsManagementException(RightsManagementFailureCode.InfoNotInLicense);
        var infoNotPresent = new RightsManagementException(RightsManagementFailureCode.InfoNotPresent);
        await Assert.That(infoNotInLicense.Message).IsEqualTo(InformationNotFoundMessage);
        await Assert.That(infoNotPresent.Message).IsEqualTo(InformationNotFoundMessage);
    }

    /// <summary>Every mapped failure code returns the exact English message of the WPF Errors.cs mapping and Strings.resx.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryMappedFailureCodeHasTheWpfMessage()
    {
        // Success is the only failure code without a message, so the table must list every other enumerated code.
        foreach (var code in Enum.GetValues<RightsManagementFailureCode>())
        {
            if (code != RightsManagementFailureCode.Success)
            {
                await Assert.That(WpfMessages.ContainsKey(code)).IsTrue();
            }
        }

        await Assert.That(WpfMessages.Count).IsEqualTo(Enum.GetValues<RightsManagementFailureCode>().Length - 1);
        foreach (var (code, message) in WpfMessages)
        {
            var exception = new RightsManagementException(code);
            await Assert.That(exception.Message).IsEqualTo(message);
            await Assert.That(exception.FailureCode).IsEqualTo(code);
        }
    }

    /// <summary>Every enumerated failure code other than Success has a specific description, so none falls back to the generic message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryEnumeratedFailureCodeExceptSuccessIsDescribed()
    {
        foreach (var code in Enum.GetValues<RightsManagementFailureCode>())
        {
            var exception = new RightsManagementException(code);
            if (code == RightsManagementFailureCode.Success)
            {
                await Assert.That(exception.Message).IsEqualTo(GenericMessage);
            }
            else
            {
                await Assert.That(exception.Message).IsNotEqualTo(GenericMessage);
            }
        }
    }

    /// <summary>An HRESULT outside the enumeration keeps its value and falls back to the generic WPF message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownHResultFallsBackToGenericMessage()
    {
        const RightsManagementFailureCode code = (RightsManagementFailureCode)UnknownHResult;
        var exception = new RightsManagementException(code);
        await Assert.That(exception.FailureCode).IsEqualTo(code);
        await Assert.That(exception.Message).IsEqualTo(GenericMessage);

        var inner = new InvalidOperationException(InnerMessage);
        var withInner = new RightsManagementException(code, inner);
        await Assert.That(withInner.Message).IsEqualTo(GenericMessage);
        await Assert.That(withInner.InnerException).IsSameReferenceAs(inner);
    }

    /// <summary>The failure code constructors with a message or inner exception keep the caller's message and failure code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureCodeWithMessageOrInnerExceptionKeepsCallerValues()
    {
        var inner = new InvalidOperationException(InnerMessage);

        var withMessage = new RightsManagementException(RightsManagementFailureCode.NoLicense, CallerMessage);
        await Assert.That(withMessage.Message).IsEqualTo(CallerMessage);
        await Assert.That(withMessage.FailureCode).IsEqualTo(RightsManagementFailureCode.NoLicense);
        await Assert.That(withMessage.InnerException).IsNull();

        var withInner = new RightsManagementException(RightsManagementFailureCode.NoLicense, inner);
        await Assert.That(withInner.Message).IsEqualTo("License not found.");
        await Assert.That(withInner.InnerException).IsSameReferenceAs(inner);

        var withBoth = new RightsManagementException(RightsManagementFailureCode.NoLicense, CallerMessage, inner);
        await Assert.That(withBoth.Message).IsEqualTo(CallerMessage);
        await Assert.That(withBoth.FailureCode).IsEqualTo(RightsManagementFailureCode.NoLicense);
        await Assert.That(withBoth.InnerException).IsSameReferenceAs(inner);
    }

    /// <summary>GetObjectData stores the failure code and message, and the protected constructor restores them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization contract is formatter-based, so the tests call it directly.")]
    public async Task SerializationRoundTripPreservesFailureCode()
    {
#pragma warning disable SYSLIB0050, SYSLIB0051 // The canonical WPF serialization contract is formatter-based, so the tests call it directly.
        var original = new RightsManagementException(RightsManagementFailureCode.RightNotGranted, CallerMessage);
        var info = new SerializationInfo(typeof(RightsManagementException), new FormatterConverter());
        original.GetObjectData(info, default);

        await Assert.That(info.GetInt32("FailureCode")).IsEqualTo((int)RightsManagementFailureCode.RightNotGranted);
        await Assert.That(info.GetString("Message")).IsEqualTo(CallerMessage);

        var constructor = typeof(RightsManagementException).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(SerializationInfo), typeof(StreamingContext)],
            null)!;
        var restored = (RightsManagementException)constructor.Invoke([info, default(StreamingContext)]);
#pragma warning restore SYSLIB0050, SYSLIB0051
        await Assert.That(restored.FailureCode).IsEqualTo(RightsManagementFailureCode.RightNotGranted);
        await Assert.That(restored.Message).IsEqualTo(CallerMessage);
    }

    /// <summary>GetObjectData rejects a null SerializationInfo, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization contract is formatter-based, so the tests call it directly.")]
    public async Task GetObjectDataRejectsNullInfo()
    {
        var exception = new RightsManagementException(RightsManagementFailureCode.InvalidLicense);
#pragma warning disable SYSLIB0051 // The canonical WPF GetObjectData override is formatter-based, so the tests call it directly.
        await Assert.That(() => exception.GetObjectData(null, default)).Throws<ArgumentNullException>();
#pragma warning restore SYSLIB0051
    }

    /// <summary>The exception is thrown as a RightsManagementException and keeps its failure code when caught.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrownExceptionKeepsFailureCode()
    {
        var thrown = RightsManagementParityHelpers.CaptureException<RightsManagementException>(
            static () => throw new RightsManagementException(RightsManagementFailureCode.InvalidLicenseSignature));

        await Assert.That(thrown.FailureCode).IsEqualTo(RightsManagementFailureCode.InvalidLicenseSignature);
        await Assert.That(thrown.Message).IsEqualTo("License signature is not valid.");
    }
}
