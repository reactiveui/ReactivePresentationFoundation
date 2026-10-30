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
        await Assert.That(infoNotInLicense.Message).IsEqualTo("Information not found.");
        await Assert.That(infoNotPresent.Message).IsEqualTo("Information not found.");
    }

    /// <summary>Representative failure codes return the exact WPF English message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepresentativeFailureCodesHaveTheWpfMessage()
    {
        var expected = new Dictionary<RightsManagementFailureCode, string>
        {
            [RightsManagementFailureCode.InvalidLicense] = "License is not valid.",
            [RightsManagementFailureCode.InvalidLicenseSignature] = "License signature is not valid.",
            [RightsManagementFailureCode.EncryptionNotPermitted] = "Encryption not permitted.",
            [RightsManagementFailureCode.RightNotGranted] = "Right not granted.",
            [RightsManagementFailureCode.EnvironmentNotLoaded] = "Environment not loaded.",
            [RightsManagementFailureCode.BindRevokedLicense] = "License has been revoked.",
            [RightsManagementFailureCode.BindNoSatisfiedRightsGroup] = "Binding cannot find a satisfied rights group.",
            [RightsManagementFailureCode.NeedsMachineActivation] = "Machine must be activated.",
            [RightsManagementFailureCode.NeedsGroupIdentityActivation] = "User identity must be activated.",
            [RightsManagementFailureCode.LicenseBindingToWindowsIdentityFailed] = "License binding to Windows Identity failed (NTLM bind failure).",
            [RightsManagementFailureCode.InvalidIssuanceLicenseTemplate] = "Issuance license template is not valid because of incorrectly formatted string.",
            [RightsManagementFailureCode.InvalidEmail] = "E-mail address is not valid.",
            [RightsManagementFailureCode.OwnerLicenseNotFound] = "Owner's license not found.",
        };

        foreach (var (code, message) in expected)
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
