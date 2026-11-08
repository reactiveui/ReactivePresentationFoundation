// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Reflection;
using System.Security.RightsManagement;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes license-free native rights-management metadata behavior.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>A metadata-only user that requires no RMS activation.</summary>
    private const string OracleRightsUser = "oracle@example.invalid";

    /// <summary>Empty metadata supports reads and deletion without an RMS service.</summary>
    /// <param name="writable">Whether the native storage permits writes.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyRightsMetadataSupportsReadsAndAbsentDeletion(bool writable)
    {
        await using var stream = new MemoryStream(CreateOpenFixture(RootStream, [FirstTransform]), writable);
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var rights = envelope.RightsManagementInformation;
        var user = new ContentUser(OracleRightsUser, AuthenticationType.Windows);
        await Assert.That(ReferenceEquals(rights, envelope.RightsManagementInformation)).IsTrue();
        await Assert.That(rights.CryptoProvider).IsNull();
        await Assert.That(rights.LoadPublishLicense()).IsNull();
        await Assert.That(rights.LoadUseLicense(user)).IsNull();
        var licenses = rights.GetEmbeddedUseLicenses();
        await Assert.That(licenses.Count).IsEqualTo(0);
        await Assert.That(licenses.IsReadOnly).IsTrue();
        await Assert.That(ReferenceEquals(licenses, rights.GetEmbeddedUseLicenses())).IsFalse();
        await Assert.That(licenses.Clear).ThrowsExactly<NotSupportedException>();
        rights.DeleteUseLicense(user);
        rights.DeleteUseLicense(ContentUser.AnyoneUser);
        await Assert.That(rights.GetEmbeddedUseLicenses().Count).IsEqualTo(0);
        envelope.Flush();
    }

    /// <summary>Native argument validation persists on a cached wrapper after envelope close.</summary>
    /// <param name="closed">Whether the envelope has been closed.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RightsMetadataValidatesArgumentsBeforeStorage(bool closed)
    {
        await using var stream = new MemoryStream(CreateOpenFixture(RootStream, [FirstTransform]));
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var rights = envelope.RightsManagementInformation;
        var user = new ContentUser(OracleRightsUser, AuthenticationType.Windows);
        if (closed)
        {
            envelope.Close();
        }

        var provider = await Assert.That(() => rights.CryptoProvider = null!).ThrowsExactly<ArgumentNullException>();
        await Assert.That(provider!.ParamName).IsEqualTo("value");
        await Assert.That(rights.CryptoProvider).IsNull();
        var publish = await Assert.That(() => rights.SavePublishLicense(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(publish!.ParamName).IsEqualTo("publishLicense");
        var load = await Assert.That(() => rights.LoadUseLicense(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(load!.ParamName).IsEqualTo("user");
        var delete = await Assert.That(() => rights.DeleteUseLicense(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(delete!.ParamName).IsEqualTo("user");
        var saveUser = await Assert.That(() => rights.SaveUseLicense(null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(saveUser!.ParamName).IsEqualTo("user");
        var saveLicense = await Assert.That(() => rights.SaveUseLicense(user, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(saveLicense!.ParamName).IsEqualTo("useLicense");
    }

    /// <summary>Cached metadata reads preserve an empty publish stream while use-license operations consult disposed storage.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task ClosedRightsMetadataRetainsProviderButRejectsStorageOperations()
    {
        await using var stream = new MemoryStream(CreateOpenFixture(RootStream, [FirstTransform]));
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var rights = envelope.RightsManagementInformation;
        var user = new ContentUser(OracleRightsUser, AuthenticationType.Windows);
        var snapshot = rights.GetEmbeddedUseLicenses();
        envelope.Close();
        await Assert.That(rights.CryptoProvider).IsNull();
        await Assert.That(rights.LoadPublishLicense()).IsNull();
        await Assert.That(() => rights.LoadUseLicense(user)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => rights.DeleteUseLicense(user)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(rights.GetEmbeddedUseLicenses).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(snapshot.Count).IsEqualTo(0);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Native publish-license parsing validates the instance header without contacting RMS.</summary>
    /// <param name="header">The declared publish-license header length.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(3)]
    [Arguments(8)]
    [Arguments(4097)]
    public async Task RightsMetadataRejectsMalformedPublishHeader(int header)
    {
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        stream.Position = 0;
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var rights = envelope.RightsManagementInformation;
        var transform = typeof(RightsManagementInformation).GetField("_rmet", fields)!.GetValue(rights)!;
        var publish = (Stream)transform.GetType().GetField("_publishLicenseStream", fields)!.GetValue(transform)!;
        await using (var writer = new BinaryWriter(publish, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(header);
        }

        await Assert.That(rights.LoadPublishLicense).ThrowsExactly<FileFormatException>();
        await Assert.That(rights.CryptoProvider).IsNull();
        await Assert.That(rights.GetEmbeddedUseLicenses().Count).IsEqualTo(0);
        envelope.Flush();
    }
}
