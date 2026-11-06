using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;
public sealed class NativeCustomObjectTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomObjectOnly(bool nullParts)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=ManifestOracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        var doc = new XmlDocument();
        doc.LoadXml("<payload>custom</payload>");
        var obj = new DataObject { Id = "custom", Data = doc.ChildNodes };
        var reference = new Reference("#custom");
        if (nullParts)
        {
            await Assert.That(() => manager.Sign(null!, cert, Array.Empty<PackageRelationshipSelector>(), "customSignature", [obj], [reference])).Throws<ArgumentException>();
            return;
        }

        var signature = manager.Sign(Array.Empty<Uri>(), cert, Array.Empty<PackageRelationshipSelector>(), "customSignature", [obj], [reference]);
        await Assert.That(() => signature.Verify(cert)).Throws<XmlException>();
        await Assert.That(() => signature.SignedParts).Throws<XmlException>();
    }
}
