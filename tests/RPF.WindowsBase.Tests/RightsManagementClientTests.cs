// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;
using MS.Internal.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the public Rights Management types against a fake rights management client.</summary>
[NotInParallel]
public sealed class RightsManagementClientTests
{
    /// <summary>The manifest used by the tests.</summary>
    private const string Manifest = RightsManagementParityHelpers.ApplicationManifest;

    /// <summary>The locale of the first localized name.</summary>
    private const int LocaleId = 1033;

    /// <summary>The locale of the template name.</summary>
    private const int TemplateLocaleId = 1031;

    /// <summary>The validity of the template rights in days.</summary>
    private const int ValidityDays = 7;

    /// <summary>The number of activated users that the fake lists.</summary>
    private const int ActivatedUserCount = 2;

    /// <summary>Creating an environment for an activated user builds the environment and keeps the session open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateWithActivatedUserBuildsEnvironment()
    {
        RightsManagementFakeClient? fake = null;
        SecureEnvironment? environment = null;
        WithClient(client =>
        {
            fake = client;
            environment = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
        });

        await Assert.That(fake!.Calls).Contains($"BuildSecureEnvironment:{Manifest}");
        await Assert.That(fake.Calls).DoesNotContain("AcquireClientLicensorCertificate");
        await Assert.That(environment!.ApplicationManifest).IsEqualTo(Manifest);
        await Assert.That(fake.Sessions[^1].Disposed).IsFalse();

        environment.Dispose();
        await Assert.That(fake.Sessions[^1].Disposed).IsTrue();
        await Assert.That(() => _ = environment.User).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Creating an environment for a user that is not activated reports the activation failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateWithInactiveUserFails()
    {
        var failure = RightsManagementParityHelpers.CaptureException<RightsManagementException>(
            static () => WithClient(static client =>
            {
                client.Activated = false;
                _ = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
            }));

        await Assert.That(failure.FailureCode).IsEqualTo(RightsManagementFailureCode.NeedsGroupIdentityActivation);
    }

    /// <summary>Creating an environment with an activation mode activates the machine and user and acquires the licensor certificate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateWithActivationActivatesAndAcquiresLicensorCertificate()
    {
        RightsManagementFakeClient? fake = null;
        SecureEnvironment? environment = null;
        WithClient(client =>
        {
            fake = client;
            client.Activated = false;
            environment = SecureEnvironment.Create(Manifest, AuthenticationType.Windows, UserActivationMode.Permanent);
        });

        await Assert.That(fake!.Calls).Contains("ActivateMachine");
        await Assert.That(fake.Calls).Contains("ActivateUser");
        await Assert.That(fake.Calls).Contains("AcquireClientLicensorCertificate");
        await Assert.That(environment!.User.Name).IsEqualTo("activated@example.com");
        environment.Dispose();
    }

    /// <summary>Activation queries and removals go through the session of the user.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActivationQueriesUseTheClient()
    {
        var activated = false;
        IReadOnlyList<string>? calls = null;
        var users = 0;
        WithClient(client =>
        {
            var user = RightsManagementParityHelpers.WindowsUser();
            activated = SecureEnvironment.IsUserActivated(user);
            users = SecureEnvironment.GetActivatedUsers().Count;
            SecureEnvironment.RemoveActivatedUser(user);
            calls = client.Calls;
        });

        await Assert.That(activated).IsTrue();
        await Assert.That(users).IsEqualTo(ActivatedUserCount);
        await Assert.That(calls!).Contains("DeleteLicense:ClientLicensor-1");
        await Assert.That(calls!).Contains("DeleteLicense:GroupIdentity-2");
    }

    /// <summary>Signing hands the license content to the session, using the environment user when no owner is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignPassesContentToTheSession()
    {
        PublishLicense? publish = null;
        UseLicense? author = null;
        IssuanceLicenseData? data = null;
        WithClient(client =>
        {
            using var environment = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
            var license = new UnsignedPublishLicense { ReferralInfoName = RightsManagementParityHelpers.ReferralName, ReferralInfoUri = new(RightsManagementParityHelpers.ReferralUri) };
            license.Grants.Add(new(RightsManagementParityHelpers.WindowsUser(), ContentRight.View));
            license.LocalizedNameDescriptionDictionary.Add(LocaleId, new("name", "description"));
            publish = license.Sign(environment, out author);
            data = client.SignedData;
        });

        await Assert.That(publish!.ReferralInfoName).IsEqualTo(RightsManagementParityHelpers.ReferralName);
        await Assert.That(author!.Owner.Name).IsEqualTo(RightsManagementParityHelpers.UserAddress);
        await Assert.That(data!.Owner!.Name).IsEqualTo(RightsManagementParityHelpers.UserAddress);
        await Assert.That(data.Grants.Count).IsEqualTo(1);
        await Assert.That(data.LocalizedNames[LocaleId].Name).IsEqualTo("name");
    }

    /// <summary>Acquiring a use license goes through the session with or without the user interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcquireUseLicenseUsesTheSession()
    {
        IReadOnlyList<string>? calls = null;
        WithClient(client =>
        {
            using var environment = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
            var publish = new PublishLicense(RightsManagementParityHelpers.PublishLicenseXml);
            _ = publish.AcquireUseLicense(environment);
            _ = publish.AcquireUseLicenseNoUI(environment);
            calls = client.Calls;
        });

        await Assert.That(calls!).Contains("Acquire");
        await Assert.That(calls!).Contains("AcquireNoUI");
    }

    /// <summary>Parsing a publish license reads the acquisition URI, the content identifier and the referral information.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublishLicenseParsesThroughTheClient()
    {
        PublishLicense? publish = null;
        WithClient(_ => publish = new(RightsManagementParityHelpers.PublishLicenseXml));

        await Assert.That(publish!.ContentId).IsEqualTo(Guid.Parse(RightsManagementFakeClient.ContentIdText));
        await Assert.That(publish.UseLicenseAcquisitionUrl.Host).IsEqualTo("licensing.example.com");
        await Assert.That(publish.ReferralInfoName).IsEqualTo(RightsManagementParityHelpers.ReferralName);

        var failure = RightsManagementParityHelpers.CaptureException<RightsManagementException>(static () => WithClient(ParseEmptyPublishLicense));
        await Assert.That(failure.FailureCode).IsEqualTo(RightsManagementFailureCode.InvalidLicense);
    }

    /// <summary>Parsing a use license reads the content identifier, the owner and the application data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UseLicenseParsesThroughTheClient()
    {
        UseLicense? license = null;
        WithClient(_ => license = new(RightsManagementParityHelpers.UseLicenseXml));

        await Assert.That(license!.ContentId).IsEqualTo(Guid.Parse(RightsManagementFakeClient.ContentIdText));
        await Assert.That(license.Owner.Name).IsEqualTo("owner@example.com");
        await Assert.That(license.ApplicationData["key"]).IsEqualTo("value");

        var failure = RightsManagementParityHelpers.CaptureException<RightsManagementException>(static () => WithClient(ParseEmptyUseLicense));
        await Assert.That(failure.FailureCode).IsEqualTo(RightsManagementFailureCode.InvalidLicense);
    }

    /// <summary>A bound crypto provider encrypts, decrypts and checks the rights before it calls the coder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundCryptoProviderEncryptsAndDecrypts()
    {
        byte[] clear = [1, 2, 3, 4];
        byte[]? crypto = null;
        byte[]? back = null;
        var blockSize = 0;
        var merge = false;
        RightsManagementFakeClient? fake = null;
        CryptoProvider? provider = null;
        WithClient(client =>
        {
            fake = client;
            using var environment = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
            provider = new UseLicense(RightsManagementParityHelpers.UseLicenseXml).Bind(environment);
            crypto = provider.Encrypt(clear);
            back = provider.Decrypt(crypto);
            blockSize = provider.BlockSize;
            merge = provider.CanMergeBlocks;
        });

        await Assert.That(crypto!).IsNotEquivalentTo(clear);
        await Assert.That(back!).IsEquivalentTo(clear);
        await Assert.That(blockSize).IsEqualTo(RightsManagementFakeClient.FakeBlockSize);
        await Assert.That(merge).IsTrue();

        provider!.Dispose();
        await Assert.That(fake!.Providers[0].Disposed).IsTrue();
        await Assert.That(() => _ = provider.BlockSize).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>A provider without an encrypting right refuses to encrypt, and without any right refuses to decrypt.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CryptoProviderChecksRights()
    {
        RightsManagementFailureCode encryptCode = default;
        RightsManagementFailureCode decryptCode = default;
        WithClient(client =>
        {
            using var environment = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
            client.BoundGrants.Clear();
            client.BoundGrants.Add(new(ContentUser.OwnerUser, ContentRight.View));
            using var viewOnly = new UseLicense(RightsManagementParityHelpers.UseLicenseXml).Bind(environment);
            encryptCode = RightsManagementParityHelpers.CaptureException<RightsManagementException>(() => viewOnly.Encrypt([1])).FailureCode;
            client.BoundGrants.Clear();
            using var none = new UseLicense(RightsManagementParityHelpers.UseLicenseXml).Bind(environment);
            decryptCode = RightsManagementParityHelpers.CaptureException<RightsManagementException>(() => none.Decrypt([1])).FailureCode;
        });

        await Assert.That(encryptCode).IsEqualTo(RightsManagementFailureCode.EncryptionNotPermitted);
        await Assert.That(decryptCode).IsEqualTo(RightsManagementFailureCode.RightNotGranted);
    }

    /// <summary>Decrypting a publish license with an owner grant returns the license content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecryptUnsignedPublishLicenseReturnsContent()
    {
        UnsignedPublishLicense? unsigned = null;
        WithClient(_ =>
        {
            using var environment = SecureEnvironment.Create(Manifest, RightsManagementParityHelpers.WindowsUser());
            using var provider = new UseLicense(RightsManagementParityHelpers.UseLicenseXml).Bind(environment);
            unsigned = new PublishLicense(RightsManagementParityHelpers.PublishLicenseXml).DecryptUnsignedPublishLicense(provider);
        });

        await Assert.That(unsigned!.ReferralInfoName).IsEqualTo(RightsManagementParityHelpers.PublishLicenseXml);
    }

    /// <summary>The template constructor takes over the parsed content, and ToString writes the template back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateRoundTripsThroughTheClient()
    {
        UnsignedPublishLicense? license = null;
        string? text = null;
        WithClient(client =>
        {
            client.TemplateData = new() { ReferralInfoName = "Template", RightValidityIntervalDays = ValidityDays };
            client.TemplateData.Grants.Add(new(ContentUser.AnyoneUser, ContentRight.View));
            client.TemplateData.LocalizedNames.Add(TemplateLocaleId, new("n", "d"));
            license = new("<template/>");
            text = license.ToString();
        });

        await Assert.That(license!.ReferralInfoName).IsEqualTo("Template");
        await Assert.That(license.Grants.Count).IsEqualTo(1);
        await Assert.That(license.LocalizedNameDescriptionDictionary[TemplateLocaleId].Description).IsEqualTo("d");
        await Assert.That(text).IsEqualTo("template:Template");
    }

    /// <summary>Without an override the client of a non-Windows system reports that it is unavailable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemClientIsUnavailableWithoutOverride()
    {
        RightsManagementPlatform.ClientOverride = UnavailableRightsManagementClient.Instance;
        try
        {
            var failure = RightsManagementParityHelpers.CaptureException<PlatformNotSupportedException>(static () => RightsManagementPlatform.GetClient("Probe"));
            await Assert.That(failure.Message).Contains("Probe");
            await Assert.That(failure.Message).Contains("Windows");
        }
        finally
        {
            RightsManagementPlatform.ClientOverride = null;
        }
    }

    /// <summary>Installs a fake client, runs the action and removes the fake again.</summary>
    /// <param name="action">The action that receives the fake.</param>
    private static void WithClient(Action<RightsManagementFakeClient> action)
    {
        var client = new RightsManagementFakeClient();
        RightsManagementPlatform.ClientOverride = client;
        try
        {
            action(client);
        }
        finally
        {
            RightsManagementPlatform.ClientOverride = null;
        }
    }

    /// <summary>Parses an empty publish license, which the fake rejects.</summary>
    /// <param name="client">The installed fake, which is not used.</param>
    private static void ParseEmptyPublishLicense(RightsManagementFakeClient client)
    {
        _ = client;
        _ = new PublishLicense(string.Empty);
    }

    /// <summary>Parses an empty use license, which the fake rejects.</summary>
    /// <param name="client">The installed fake, which is not used.</param>
    private static void ParseEmptyUseLicense(RightsManagementFakeClient client)
    {
        _ = client;
        _ = new UseLicense(string.Empty);
    }
}
