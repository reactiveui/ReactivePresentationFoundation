using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace PackageSignatureOracle;

public sealed class PackageSignatureTests
{
    [Test]
    public async Task VerifyExternalInteropPackageWhenRequested()
    {
        var input = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_INPUT");
        if (string.IsNullOrWhiteSpace(input)) return;

        var expectedText = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_EXPECTED") ?? nameof(VerifyResult.Success);
        var expected = Enum.Parse<VerifyResult>(expectedText, ignoreCase: true);
        using var package = Package.Open(input, FileMode.Open, FileAccess.Read);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(manager.IsSigned).IsTrue();
        await Assert.That(manager.Signatures.Count > 0).IsTrue();
        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(expected);
        await Assert.That(manager.VerifySignatures(true)).IsEqualTo(expected);

        var certificatePath = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_CERTIFICATE");
        if (!string.IsNullOrWhiteSpace(certificatePath))
        {
            using var certificate = certificatePath.EndsWith(".pem", StringComparison.OrdinalIgnoreCase)
                ? X509Certificate2.CreateFromPem(File.ReadAllText(certificatePath))
                : X509CertificateLoader.LoadCertificateFromFile(certificatePath);
            var explicitExpectedText = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_CERTIFICATE_EXPECTED") ?? expectedText;
            var explicitExpected = Enum.Parse<VerifyResult>(explicitExpectedText, ignoreCase: true);
            foreach (var signature in manager.Signatures)
                await Assert.That(signature.Verify(certificate)).IsEqualTo(explicitExpected);
        }
    }

    [Test]
    [Arguments("sha256", "http://www.w3.org/2001/04/xmlenc#sha256")]
    [Arguments("sha1", "http://www.w3.org/2000/09/xmldsig#sha1")]
    [Arguments("sha384", "http://www.w3.org/2001/04/xmldsig-more#sha384")]
    [Arguments("sha512", "http://www.w3.org/2001/04/xmlenc#sha512")]
    public async Task PersistInteropSample(string name, string hash)
    {
        var output = Environment.GetEnvironmentVariable("RPF_SIGNATURE_ORACLE_OUTPUT");
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=Disposable RPF Signature Oracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            var uri = new Uri("/payload.txt", UriKind.Relative);
            using (var writer = new StreamWriter(package.CreatePart(uri, "text/plain").GetStream())) writer.Write("RPF interoperability payload");
            var manager = new PackageDigitalSignatureManager(package) { HashAlgorithm = hash };
            var signature = manager.Sign([uri], certificate);
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            var xml = signature.Signature;
            Console.WriteLine($"Native RSA signature {name}: SignatureMethod={xml.SignedInfo!.SignatureMethod}; DigestMethods={string.Join(",", xml.SignedInfo.References.Cast<System.Security.Cryptography.Xml.Reference>().Select(reference => reference.DigestMethod))}");
            await Assert.That(signature.Signature).IsSameReferenceAs(xml);
            await Assert.That(() => signature.Signature = null!).Throws<ArgumentNullException>();
            signature.Signature = xml;
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            if (output is not null)
            {
                Directory.CreateDirectory(output);
                using var reader = new StreamReader(signature.SignaturePart.GetStream());
                File.WriteAllText(Path.Combine(output, name + "-signature.xml"), reader.ReadToEnd());
                File.WriteAllText(Path.Combine(output, name + "-certificate.pem"), certificate.ExportCertificatePem());
                File.WriteAllText(Path.Combine(output, name + "-private-key.pem"), rsa.ExportPkcs8PrivateKeyPem());
                File.WriteAllBytes(Path.Combine(output, name + "-certificate.pfx"), certificate.Export(X509ContentType.Pfx));
            }
        }

        if (output is not null) File.WriteAllBytes(Path.Combine(output, name + ".zip"), stream.ToArray());
    }

    [Test]
    public async Task EmptyManagerDefaults()
    {
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(manager.IsSigned).IsFalse();
        await Assert.That(manager.Signatures.Count).IsEqualTo(0);
        await Assert.That(manager.CertificateOption).IsEqualTo(CertificateEmbeddingOption.InCertificatePart);
        await Assert.That(manager.HashAlgorithm).IsEqualTo("http://www.w3.org/2001/04/xmlenc#sha256");
        await Assert.That(manager.TimeFormat).IsEqualTo("YYYY-MM-DDThh:mm:ss.sTZD");
        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.NotSigned);
        await Assert.That(manager.VerifySignatures(true)).IsEqualTo(VerifyResult.NotSigned);
        await Assert.That(manager.GetSignature(new Uri("/absent.psdsxs", UriKind.Relative))).IsNull();
        manager.RemoveSignature(new Uri("/absent.psdsxs", UriKind.Relative));
        manager.RemoveAllSignatures();
        await Assert.That(package.GetParts().Count()).IsEqualTo(0);
    }

    [Test]
    public async Task InvalidArguments()
    {
        await Assert.That(() => new PackageDigitalSignatureManager(null!)).Throws<ArgumentNullException>();
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(() => manager.GetSignature(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.RemoveSignature(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.HashAlgorithm = null!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.TimeFormat = null!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.TimeFormat = "invalid").Throws<FormatException>();
        await Assert.That(() => manager.CertificateOption = (CertificateEmbeddingOption)42).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task SignVerifyReopenAndRemove()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=RPF Signature Oracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        using var stream = new MemoryStream();
        Uri signatureUri;
        var partUri = new Uri("/payload.txt", UriKind.Relative);
        byte[] bytes;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            var part = package.CreatePart(partUri, "text/plain");
            using (var writer = new StreamWriter(part.GetStream())) writer.Write("signed payload");
            var manager = new PackageDigitalSignatureManager(package);
            var signature = manager.Sign([partUri], certificate);
            signatureUri = signature.SignaturePart.Uri;
            await Assert.That(manager.IsSigned).IsTrue();
            await Assert.That(manager.Signatures.Count).IsEqualTo(1);
            await Assert.That(manager.GetSignature(signatureUri)).IsSameReferenceAs(signature);
            await Assert.That(signature.SignedParts.Count).IsEqualTo(1);
            await Assert.That(signature.SignedParts[0]).IsEqualTo(partUri);
            await Assert.That(signature.SignedRelationshipSelectors.Count).IsEqualTo(0);
            await Assert.That(signature.CertificateEmbeddingOption).IsEqualTo(CertificateEmbeddingOption.InCertificatePart);
            await Assert.That(signature.Signer!.GetCertHashString()).IsEqualTo(certificate.GetCertHashString());
            await Assert.That(signature.SignatureValue.Length > 0).IsTrue();
            await Assert.That(signature.GetPartTransformList(partUri).Count).IsEqualTo(0);
            await Assert.That(signature.Signature).IsNotNull();
            await Assert.That(() => signature.Verify(null!)).Throws<ArgumentNullException>();
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.Success);
            package.Flush();
        }

        bytes = stream.ToArray();

        using var reopenedStream = new MemoryStream();
        reopenedStream.Write(bytes);
        reopenedStream.Position = 0;
        using var reopened = Package.Open(reopenedStream, FileMode.Open, FileAccess.ReadWrite);
        var reopenedManager = new PackageDigitalSignatureManager(reopened);
        await Assert.That(reopenedManager.IsSigned).IsTrue();
        await Assert.That(reopenedManager.VerifySignatures(false)).IsEqualTo(VerifyResult.Success);
        using (var writer = new StreamWriter(reopened.GetPart(partUri).GetStream(FileMode.Create, FileAccess.Write))) writer.Write("tampered payload");
        SignatureVerificationEventArgs? invalid = null;
        object? sender = null;
        reopenedManager.InvalidSignatureEvent += (source, args) => { sender = source; invalid = args; };
        await Assert.That(reopenedManager.VerifySignatures(false)).IsEqualTo(VerifyResult.InvalidSignature);
        await Assert.That(sender).IsSameReferenceAs(reopenedManager);
        await Assert.That(invalid).IsNotNull();
        await Assert.That(invalid!.VerifyResult).IsEqualTo(VerifyResult.InvalidSignature);
        await Assert.That(invalid.Signature).IsSameReferenceAs(reopenedManager.Signatures[0]);
        reopenedManager.RemoveSignature(signatureUri);
        await Assert.That(reopenedManager.IsSigned).IsFalse();
        await Assert.That(reopenedManager.Signatures.Count).IsEqualTo(0);
        await Assert.That(reopened.PartExists(partUri)).IsTrue();
        await Assert.That(reopened.PartExists(signatureUri)).IsFalse();
    }

    [Test]
    public async Task NativeAssemblyAndEventPayloadContract()
    {
        var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(PackageDigitalSignatureManager).Assembly.Location);
        await Assert.That(info.ProductVersion!.StartsWith("10.0.13", StringComparison.Ordinal)).IsTrue();
        await Assert.That(typeof(SignatureVerificationEventArgs).GetConstructors().Length).IsEqualTo(0);
        await Assert.That(typeof(InvalidSignatureEventHandler).GetMethod("Invoke")!.ReturnType).IsEqualTo(typeof(void));
    }
}
