using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
public sealed class NativeAbsentRelationshipTests
{
    [Test]
    public async Task EmptySelectionVerifies()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=ManifestRelationshipOracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri("/payload.xml", UriKind.Relative);
        package.CreatePart(uri, "application/xml");
        var manager = new PackageDigitalSignatureManager(package);
        var selector = new PackageRelationshipSelector(uri, PackageRelationshipSelectorType.Type, "urn:test:absent");
        var signature = manager.Sign([], certificate, [selector]);
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }
}
