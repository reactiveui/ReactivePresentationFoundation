// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the argument validation that precedes Windows Rights Management service calls, and the explicit unsupported paths that follow it.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<UnavailableRightsManagementTestExecutor>]
public sealed class RightsManagementParityUnsupportedTests
{
    /// <summary>The fragment that every unsupported-operation message contains.</summary>
    private const string ServiceMessageFragment = "requires the Windows Rights Management service";

    /// <summary>The application manifest passed to the secure environment factories.</summary>
    private const string Manifest = "manifest";

    /// <summary>An activation mode value that WPF does not define.</summary>
    private const UserActivationMode UnknownActivationMode = (UserActivationMode)7;

    /// <summary>The text of the WPF message for a user that is neither Windows nor Passport authenticated.</summary>
    private const string PassportOrWindowsMessage = "User must be either Windows or Passport authenticated.";

    /// <summary>Parsing a publish license needs the service, after a null check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublishLicenseConstructorValidatesThenReportsUnsupported()
    {
        await Assert.That(static () => _ = new PublishLicense(null)).ThrowsExactly<ArgumentNullException>();

        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(static () => _ = new PublishLicense("<publishLicense/>"));
        await Assert.That(exception.Message).Contains("PublishLicense(string)");
        await Assert.That(exception.Message).Contains(ServiceMessageFragment);
    }

    /// <summary>Parsing a use license needs the service, after a null check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UseLicenseConstructorValidatesThenReportsUnsupported()
    {
        await Assert.That(static () => _ = new UseLicense(null)).ThrowsExactly<ArgumentNullException>();

        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(static () => _ = new UseLicense("<useLicense/>"));
        await Assert.That(exception.Message).Contains("UseLicense(string)");
    }

    /// <summary>Parsing an XrML template needs the service, after a null check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsignedPublishLicenseTemplateConstructorValidatesThenReportsUnsupported()
    {
        await Assert.That(static () => _ = new UnsignedPublishLicense((string?)null)).ThrowsExactly<ArgumentNullException>();

        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(static () => _ = new UnsignedPublishLicense("<template/>"));
        await Assert.That(exception.Message).Contains("UnsignedPublishLicense(string)");
    }

    /// <summary>Serializing an unsigned publish license to XrML needs the service.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsignedPublishLicenseToStringReportsUnsupported()
    {
        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(static () => _ = new UnsignedPublishLicense().ToString());
        await Assert.That(exception.Message).Contains("UnsignedPublishLicense.ToString");
    }

    /// <summary>Signing validates the environment before it reads the owner or contacts the service.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignValidatesEnvironmentThenReportsUnsupported()
    {
        var license = new UnsignedPublishLicense { Owner = RightsManagementParityHelpers.WindowsUser() };
        await Assert.That(() => license.Sign(null, out _)).ThrowsExactly<ArgumentNullException>();

        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.WindowsUser());
        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => license.Sign(environment, out _));
        await Assert.That(exception.Message).Contains("UnsignedPublishLicense.Sign");
    }

    /// <summary>Internal and mixed users report not authenticated without a service call, and Windows or Passport users need the service.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsAuthenticatedReportsUnsupportedOnlyForIdentifiedUsers()
    {
        var mixed = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.WindowsPassport);
        await Assert.That(mixed.IsAuthenticated()).IsFalse();

        var windows = RightsManagementParityHelpers.WindowsUser();
        var windowsException = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => windows.IsAuthenticated());
        await Assert.That(windowsException.Message).Contains("ContentUser.IsAuthenticated");

        var passport = RightsManagementParityHelpers.PassportUser();
        var passportException = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => passport.IsAuthenticated());
        await Assert.That(passportException.Message).Contains("ContentUser.IsAuthenticated");
    }

    /// <summary>Creating a secure environment validates the manifest, the user and its authentication type in that order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateWithUserValidatesArgumentsInWpfOrder()
    {
        var windows = RightsManagementParityHelpers.WindowsUser();
        await Assert.That(() => SecureEnvironment.Create(null, windows)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => SecureEnvironment.Create(Manifest, null)).ThrowsExactly<ArgumentNullException>();

        var internalError = await Assert.That(static () => SecureEnvironment.Create(Manifest, ContentUser.AnyoneUser)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(internalError?.ParamName).IsEqualTo("user");

        var mixed = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.WindowsPassport);
        await Assert.That(() => SecureEnvironment.Create(Manifest, mixed)).ThrowsExactly<ArgumentOutOfRangeException>();

        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(
            () => SecureEnvironment.Create(Manifest, windows));
        await Assert.That(exception.Message).Contains("SecureEnvironment.Create(string, ContentUser)");
    }

    /// <summary>Activating a user validates the manifest, the authentication type and the activation mode, then reports unsupported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateWithActivationValidatesArgumentsThenReportsUnsupported()
    {
        await Assert.That(static () => SecureEnvironment.Create(null, AuthenticationType.Windows, UserActivationMode.Permanent)).ThrowsExactly<ArgumentNullException>();

        var authenticationError = await Assert
            .That(static () => SecureEnvironment.Create(Manifest, AuthenticationType.Internal, UserActivationMode.Permanent))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(authenticationError?.ParamName).IsEqualTo("authentication");

        var modeError = await Assert.That(static () => SecureEnvironment.Create(Manifest, AuthenticationType.Windows, UnknownActivationMode)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(modeError?.ParamName).IsEqualTo("userActivationMode");

        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(
            static () => SecureEnvironment.Create(Manifest, AuthenticationType.Passport, UserActivationMode.Temporary));
        await Assert.That(exception.Message).Contains("SecureEnvironment.Create(string, AuthenticationType, UserActivationMode)");
    }

    /// <summary>Activation status checks and removals accept only Windows or Passport users, with the WPF message, before they report unsupported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActivationChecksRequireIdentifiedUsers()
    {
        await Assert.That(static () => SecureEnvironment.IsUserActivated(null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => SecureEnvironment.RemoveActivatedUser(null)).ThrowsExactly<ArgumentNullException>();

        var internalError = await Assert.That(static () => SecureEnvironment.IsUserActivated(ContentUser.OwnerUser)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(internalError?.ParamName).IsEqualTo("user");
        await Assert.That(internalError?.Message).Contains(PassportOrWindowsMessage);

        var removeError = await Assert.That(static () => SecureEnvironment.RemoveActivatedUser(ContentUser.AnyoneUser)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(removeError?.Message).Contains(PassportOrWindowsMessage);

        var windows = RightsManagementParityHelpers.WindowsUser();
        var activated = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => SecureEnvironment.IsUserActivated(windows));
        await Assert.That(activated.Message).Contains("SecureEnvironment.IsUserActivated");

        var passport = RightsManagementParityHelpers.PassportUser();
        var removed = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => SecureEnvironment.RemoveActivatedUser(passport));
        await Assert.That(removed.Message).Contains("SecureEnvironment.RemoveActivatedUser");
    }

    /// <summary>Enumerating activated users needs the service, and the message names the operation and the limitation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetActivatedUsersReportsUnsupported()
    {
        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(static () => _ = SecureEnvironment.GetActivatedUsers());
        await Assert.That(exception.Message).StartsWith("SecureEnvironment.GetActivatedUsers requires the Windows Rights Management service");
        await Assert.That(exception.Message).EndsWith("which is not available on this system.");
    }

    /// <summary>Binding a use license validates the environment, then reports unsupported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindValidatesEnvironmentThenReportsUnsupported()
    {
        var license = RightsManagementParityHelpers.CreateUseLicense(Guid.NewGuid(), RightsManagementParityHelpers.WindowsUser());
        await Assert.That(() => license.Bind(null)).ThrowsExactly<ArgumentNullException>();

        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.WindowsUser());
        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => license.Bind(environment));
        await Assert.That(exception.Message).Contains("UseLicense.Bind");
    }

    /// <summary>Acquiring a use license validates the environment, then reports unsupported for both overloads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcquireUseLicenseValidatesEnvironmentThenReportsUnsupported()
    {
        var publish = RightsManagementParityHelpers.CreatePublishLicense(Guid.NewGuid());
        await Assert.That(() => publish.AcquireUseLicense(null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => publish.AcquireUseLicenseNoUI(null)).ThrowsExactly<ArgumentNullException>();

        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.WindowsUser());
        var acquire = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => publish.AcquireUseLicense(environment));
        await Assert.That(acquire.Message).Contains("PublishLicense.AcquireUseLicense");

        var noUi = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => publish.AcquireUseLicenseNoUI(environment));
        await Assert.That(noUi.Message).Contains("PublishLicense.AcquireUseLicenseNoUI");
    }

    /// <summary>Operations that need the service reject a disposed secure environment with ObjectDisposedException, after the null check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ServiceOperationsRejectDisposedEnvironment()
    {
        var license = RightsManagementParityHelpers.CreateUseLicense(Guid.NewGuid(), RightsManagementParityHelpers.WindowsUser());
        var publish = RightsManagementParityHelpers.CreatePublishLicense(Guid.NewGuid());
        await Assert.That(() => license.Bind(null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => publish.AcquireUseLicense(null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => publish.AcquireUseLicenseNoUI(null)).ThrowsExactly<ArgumentNullException>();

        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.WindowsUser());
        environment.Dispose();
        await Assert.That(() => license.Bind(environment)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => publish.AcquireUseLicense(environment)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => publish.AcquireUseLicenseNoUI(environment)).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Decrypting a publish license validates the crypto provider, then requires an owner or view-rights-data grant before the service.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecryptUnsignedPublishLicenseChecksGrantsThenReportsUnsupported()
    {
        var publish = RightsManagementParityHelpers.CreatePublishLicense(Guid.NewGuid());
        await Assert.That(() => publish.DecryptUnsignedPublishLicense(null)).ThrowsExactly<ArgumentNullException>();

        using var viewOnly = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.View);
        var notGranted = RightsManagementParityHelpers.CaptureException<RightsManagementException>(() => publish.DecryptUnsignedPublishLicense(viewOnly));
        await Assert.That(notGranted.FailureCode).IsEqualTo(RightsManagementFailureCode.RightNotGranted);

        using var owner = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.Owner);
        var exception = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => publish.DecryptUnsignedPublishLicense(owner));
        await Assert.That(exception.Message).Contains("PublishLicense.DecryptUnsignedPublishLicense");

        using var viewRightsData = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.ViewRightsData);
        var viewRightsException = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => publish.DecryptUnsignedPublishLicense(viewRightsData));
        await Assert.That(viewRightsException.Message).Contains("PublishLicense.DecryptUnsignedPublishLicense");
    }

    /// <summary>A disposed crypto provider is rejected with ObjectDisposedException, like its other members, before the grant check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecryptUnsignedPublishLicenseRejectsDisposedProvider()
    {
        var publish = RightsManagementParityHelpers.CreatePublishLicense(Guid.NewGuid());
        var owner = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.Owner);
        owner.Dispose();
        await Assert.That(() => publish.DecryptUnsignedPublishLicense(owner)).ThrowsExactly<ObjectDisposedException>();

        var viewOnly = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.View);
        viewOnly.Dispose();
        await Assert.That(() => publish.DecryptUnsignedPublishLicense(viewOnly)).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Encryption, decryption and the cipher queries validate their arguments, then report unsupported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CryptoOperationsValidateArgumentsThenReportUnsupported()
    {
        using var provider = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.Edit, ContentRight.View);
        var sample = new byte[] { 1, 2, 3, 4 };

        await Assert.That(() => provider.Encrypt(null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => provider.Decrypt(null)).ThrowsExactly<ArgumentNullException>();

        var encrypt = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => provider.Encrypt(sample));
        await Assert.That(encrypt.Message).Contains("CryptoProvider.Encrypt");

        var decrypt = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => provider.Decrypt(sample));
        await Assert.That(decrypt.Message).Contains("CryptoProvider.Decrypt");

        var blockSize = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => _ = provider.BlockSize);
        await Assert.That(blockSize.Message).Contains("CryptoProvider.BlockSize");

        var mergeBlocks = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => _ = provider.CanMergeBlocks);
        await Assert.That(mergeBlocks.Message).Contains("CryptoProvider.CanMergeBlocks");

        var canEncrypt = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => _ = provider.CanEncrypt);
        await Assert.That(canEncrypt.Message).Contains("CryptoProvider.CanEncrypt");

        var canDecrypt = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(() => _ = provider.CanDecrypt);
        await Assert.That(canDecrypt.Message).Contains("CryptoProvider.CanDecrypt");
    }
}
