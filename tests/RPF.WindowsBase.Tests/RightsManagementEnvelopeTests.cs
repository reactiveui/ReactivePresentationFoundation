// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks creating, saving licenses into and reopening a rights managed envelope against a fake rights management client.</summary>
[NotInParallel]
public sealed class RightsManagementEnvelopeTests
{
    /// <summary>The length of the long text that crosses several cipher windows.</summary>
    private const int LongTextLength = 5000;

    /// <summary>The number of use licenses that are embedded before one is deleted.</summary>
    private const int ExpectedLicenseCount = 2;

    /// <summary>The part name of the test content.</summary>
    private static readonly Uri PartUri = new("/content.txt", UriKind.Relative);

    /// <summary>Signs, acquires, embeds and rebinds a license across independent sessions with the offline client.</summary>
    /// <param name="silent">Whether to acquire without a user interface.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SignedEnvelopeReopensWithEmbeddedLicense(bool silent)
    {
        const string Content = "Licensed content";
        await using var storage = new MemoryStream();
        var user = RightsManagementParityHelpers.WindowsUser();
        const string Manifest = RightsManagementParityHelpers.ApplicationManifest;
        var contentId = Guid.Parse(RightsManagementFakeClient.ContentIdText);
        RightsManagementFakeClient? recorded = null;
        string? restored = null;
        Guid? restoredId = null;
        var removed = false;
        WithClient(client =>
        {
            recorded = client;
            client.Activated = false;
            WriteLicensedContent(storage, user, contentId, Content);

            using (var reader = SecureEnvironment.Create(Manifest, user))
            using (var envelope = EncryptedPackageEnvelope.Open(storage))
            {
                var info = envelope.RightsManagementInformation;
                var publish = info.LoadPublishLicense();
                restoredId = publish.ContentId;
                var acquired = silent ? publish.AcquireUseLicenseNoUI(reader) : publish.AcquireUseLicense(reader);
                info.SaveUseLicense(user, acquired);
            }

            using (var reader = SecureEnvironment.Create(Manifest, user))
            using (var envelope = EncryptedPackageEnvelope.Open(storage))
            {
                var info = envelope.RightsManagementInformation;
                using var provider = info.LoadUseLicense(user).Bind(reader);
                info.CryptoProvider = provider;
                restored = ReadPart(envelope.GetPackage());
                info.DeleteUseLicense(user);

                // The package of .NET 10 reads its parts again while it closes, so the provider outlives it.
                envelope.Close();
            }

            using var reopened = EncryptedPackageEnvelope.Open(storage);
            removed = reopened.RightsManagementInformation.LoadUseLicense(user) is null;
        });

        await Assert.That(restored).IsEqualTo(Content);
        await Assert.That(restoredId).IsEqualTo(contentId);
        await Assert.That(removed).IsTrue();
        await Assert.That(recorded!.Calls).Contains(silent ? "AcquireNoUI" : "Acquire");
        await Assert.That(recorded.Calls).DoesNotContain(silent ? "Acquire" : "AcquireNoUI");
        await Assert.That(recorded.Providers.Count).IsEqualTo(ExpectedLicenseCount);
        await Assert.That(recorded.Providers.TrueForAll(static provider => provider.Disposed)).IsTrue();
        await Assert.That(recorded.Sessions.TrueForAll(static session => session.Disposed)).IsTrue();
    }

    /// <summary>A created envelope stores the package encrypted and reopens with a crypto provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatedEnvelopeRoundTrips()
    {
        var storage = new MemoryStream();
        var text = $"{new string('x', LongTextLength)}end";
        string? back = null;
        PublishLicense? publish = null;
        var detected = false;
        WithClient(_ =>
        {
            var (provider, license) = CreateLicenses();
            using (provider)
            using (var envelope = EncryptedPackageEnvelope.Create(storage, license, provider))
            {
                WritePart(envelope.GetPackage(), text);
            }

            detected = EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(storage);
            using var reopenProvider = CreateLicenses().Provider;
            using var reopened = EncryptedPackageEnvelope.Open(storage);
            reopened.RightsManagementInformation.CryptoProvider = reopenProvider;
            publish = reopened.RightsManagementInformation.LoadPublishLicense();
            back = ReadPart(reopened.GetPackage());
        });

        await Assert.That(back).IsEqualTo(text);
        await Assert.That(detected).IsTrue();
        await Assert.That(publish!.ContentId).IsEqualTo(Guid.Parse(RightsManagementFakeClient.ContentIdText));
    }

    /// <summary>The stored package is not readable without the key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StoredPackageIsEncrypted()
    {
        var storage = new MemoryStream();
        WithClient(_ =>
        {
            var (provider, license) = CreateLicenses();
            using (provider)
            using (var envelope = EncryptedPackageEnvelope.Create(storage, license, provider))
            {
                WritePart(envelope.GetPackage(), "plain text marker");
            }
        });

        var bytes = storage.ToArray();
        await Assert.That(bytes.AsSpan().IndexOf("PK\u0003\u0004"u8)).IsEqualTo(-1);
        await Assert.That(bytes.AsSpan().IndexOf("plain text marker"u8)).IsEqualTo(-1);
        await Assert.That(bytes.AsSpan().IndexOf("Microsoft.Metadata.DRMTransform"u8)).IsEqualTo(-1);
    }

    /// <summary>Creating from an existing package encrypts a copy of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateFromPackageEncryptsTheGivenPackage()
    {
        var source = new MemoryStream();
        using (var package = Package.Open(source, FileMode.Create, FileAccess.ReadWrite))
        {
            WritePart(package, "from package");
        }

        var storage = new MemoryStream();
        string? back = null;
        WithClient(_ =>
        {
            var (provider, license) = CreateLicenses();
            using (provider)
            {
                source.Position = 0;
                EncryptedPackageEnvelope.CreateFromPackage(storage, source, license, provider).Dispose();

                using var reopenProvider = CreateLicenses().Provider;
                using var reopened = EncryptedPackageEnvelope.Open(storage);
                reopened.RightsManagementInformation.CryptoProvider = reopenProvider;
                back = ReadPart(reopened.GetPackage());
            }
        });

        await Assert.That(back).IsEqualTo("from package");
    }

    /// <summary>A file envelope is created and opened with the same data layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileEnvelopeRoundTrips()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.xps");
        string? back = null;
        try
        {
            WithClient(_ =>
            {
                var (provider, license) = CreateLicenses();
                using (provider)
                using (var envelope = EncryptedPackageEnvelope.Create(path, license, provider))
                {
                    WritePart(envelope.GetPackage(), "file text");
                }

                using var reopenProvider = CreateLicenses().Provider;
                using var reopened = EncryptedPackageEnvelope.Open(path, FileAccess.Read);
                reopened.RightsManagementInformation.CryptoProvider = reopenProvider;
                back = ReadPart(reopened.GetPackage());
            });
        }
        finally
        {
            File.Delete(path);
        }

        await Assert.That(back).IsEqualTo("file text");
    }

    /// <summary>After the package stream is opened the publish license and crypto provider are fixed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingsAreFixedAfterCreate()
    {
        var storage = new MemoryStream();
        Exception? license = null;
        Exception? crypto = null;
        WithClient(_ =>
        {
            var (provider, publish) = CreateLicenses();
            using (provider)
            using (var envelope = EncryptedPackageEnvelope.Create(storage, publish, provider))
            {
                var info = envelope.RightsManagementInformation;
                license = RightsManagementParityHelpers.CaptureException<InvalidOperationException>(() => info.SavePublishLicense(publish));
                crypto = RightsManagementParityHelpers.CaptureException<InvalidOperationException>(() => info.CryptoProvider = provider);
            }
        });

        await Assert.That(license).IsNotNull();
        await Assert.That(crypto).IsNotNull();
    }

    /// <summary>Use licenses are saved per user, replace an earlier license of the same user and can be loaded, listed and deleted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UseLicensesAreSavedPerUser()
    {
        var storage = new MemoryStream();
        var first = RightsManagementParityHelpers.WindowsUser();
        var second = new ContentUser("other@example.com", AuthenticationType.Passport);
        var loaded = false;
        var listed = 0;
        var afterDelete = 0;
        WithClient(_ =>
        {
            var (provider, publish) = CreateLicenses();
            using (provider)
            using (var envelope = EncryptedPackageEnvelope.Create(storage, publish, provider))
            {
                var info = envelope.RightsManagementInformation;
                var license = new UseLicense(RightsManagementParityHelpers.UseLicenseXml);
                info.SaveUseLicense(first, license);
                info.SaveUseLicense(first, license);
                info.SaveUseLicense(second, license);
                loaded = info.LoadUseLicense(first) is not null;
                listed = info.GetEmbeddedUseLicenses().Count;
                info.DeleteUseLicense(first);
                afterDelete = info.GetEmbeddedUseLicenses().Count;
            }
        });

        await Assert.That(loaded).IsTrue();
        await Assert.That(listed).IsEqualTo(ExpectedLicenseCount);
        await Assert.That(afterDelete).IsEqualTo(1);
    }

    /// <summary>Saving a use license for a user that is not Windows or Passport authenticated is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SaveUseLicenseRejectsOtherUsers()
    {
        var storage = new MemoryStream();
        ArgumentException? failure = null;
        WithClient(_ =>
        {
            var (provider, publish) = CreateLicenses();
            using (provider)
            using (var envelope = EncryptedPackageEnvelope.Create(storage, publish, provider))
            {
                var info = envelope.RightsManagementInformation;
                var license = new UseLicense(RightsManagementParityHelpers.UseLicenseXml);
                failure = RightsManagementParityHelpers.CaptureException<ArgumentException>(() => info.SaveUseLicense(ContentUser.AnyoneUser, license));
            }
        });

        await Assert.That(failure!.ParamName).IsEqualTo("user");
    }

    /// <summary>Creation checks its license arguments and the access of the stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateChecksArguments()
    {
        await using var storage = new MemoryStream();
        await Assert.That(() => EncryptedPackageEnvelope.Create(storage, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => EncryptedPackageEnvelope.CreateFromPackage(storage, new MemoryStream(), null!, null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Installs a fake client and runs the action.</summary>
    /// <param name="action">The action, which receives the fake.</param>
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

    /// <summary>Signs and writes a package for a reader using a separate author session.</summary>
    /// <param name="storage">The envelope stream.</param>
    /// <param name="user">The user receiving view rights.</param>
    /// <param name="contentId">The license content identifier.</param>
    /// <param name="content">The text of the package part.</param>
    private static void WriteLicensedContent(Stream storage, ContentUser user, Guid contentId, string content)
    {
        using var author = SecureEnvironment.Create(RightsManagementParityHelpers.ApplicationManifest, AuthenticationType.Windows, UserActivationMode.Permanent);
        var template = new UnsignedPublishLicense
        {
            ContentId = contentId,
            ReferralInfoName = RightsManagementParityHelpers.ReferralName,
            ReferralInfoUri = new(RightsManagementParityHelpers.ReferralUri),
        };
        template.Grants.Add(new(user, ContentRight.View));
        var publish = template.Sign(author, out var authorLicense);
        using var writer = authorLicense.Bind(author);
        using var envelope = EncryptedPackageEnvelope.Create(storage, publish, writer);
        WritePart(envelope.GetPackage(), content);
    }

    /// <summary>Creates the provider and publish license that the envelope tests use.</summary>
    /// <returns>The provider and the license.</returns>
    private static (CryptoProvider Provider, PublishLicense License) CreateLicenses()
    {
        using var environment = SecureEnvironment.Create(RightsManagementParityHelpers.ApplicationManifest, RightsManagementParityHelpers.WindowsUser());
        return (new UseLicense(RightsManagementParityHelpers.UseLicenseXml).Bind(environment), new PublishLicense(RightsManagementParityHelpers.PublishLicenseXml));
    }

    /// <summary>Writes a part into the package of an envelope.</summary>
    /// <param name="package">The package.</param>
    /// <param name="text">The text of the part.</param>
    private static void WritePart(Package package, string text)
    {
        var part = package.CreatePart(PartUri, "text/plain");
        using var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write));
        writer.Write(text);
    }

    /// <summary>Reads the part that <see cref="WritePart"/> wrote.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The text of the part.</returns>
    private static string ReadPart(Package package)
    {
        using var reader = new StreamReader(package.GetPart(PartUri).GetStream(FileMode.Open, FileAccess.Read));
        return reader.ReadToEnd();
    }
}
