// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Builds signed packages and edits their signature parts for the package signature tests.</summary>
internal static class SignaturePackageTestSupport
{
    /// <summary>The part the tests sign.</summary>
    internal const string PayloadPath = "/payload.txt";

    /// <summary>The text of the signed part.</summary>
    internal const string PayloadText = "signed payload";

    /// <summary>The content type of the signed part.</summary>
    internal const string PayloadContentType = "text/plain";

    /// <summary>The identifier of the signature written by SignedXml fixtures.</summary>
    internal const string FixtureSignatureId = "SignatureIdValue";

    /// <summary>The size in bits of the test signing keys.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>The XML namespace prefix used when selecting signature elements.</summary>
    private const string DsPrefix = "ds";

    /// <summary>The OPC format of the signing time written by SignedXml fixtures.</summary>
    private const string FixtureTimeFormat = "YYYY-MM-DDThh:mm:ss.sTZD";

    /// <summary>The signing time written by SignedXml fixtures.</summary>
    private const string FixtureTimeValue = "2026-01-02T03:04:05.0+00:00";

    /// <summary>Gets the URI of the signed part.</summary>
    internal static Uri PayloadUri { get; } = new(PayloadPath, UriKind.Relative);

    /// <summary>Creates a self-signed RSA certificate that owns its key.</summary>
    /// <returns>The certificate.</returns>
    internal static X509Certificate2 CreateCertificate()
    {
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=Signature test fixture", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var created = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        return X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pfx), null);
    }

    /// <summary>Constructs the reserved package object for a SignedXml fixture.</summary>
    /// <param name="manifest">The package manifest.</param>
    /// <param name="signatureProperties">The signature properties.</param>
    /// <returns>The package object.</returns>
    internal static DataObject CreatePackageObject(XmlElement manifest, XmlElement signatureProperties)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        var root = document.CreateElement(nameof(Object), SignatureManifest.Namespace);
        _ = document.AppendChild(root);
        _ = root.AppendChild(document.ImportNode(manifest, true));
        _ = root.AppendChild(document.ImportNode(signatureProperties, true));
        return new DataObject { Id = SignatureXmlCodec.PackageObjectId, Data = root.ChildNodes };
    }

    /// <summary>Creates a package whose payload part is signed by the package signature manager.</summary>
    /// <param name="certificate">The signing certificate.</param>
    /// <param name="option">Where the certificate is embedded.</param>
    /// <returns>The bytes of the signed package.</returns>
    internal static byte[] CreateManagerSignedPackage(X509Certificate2 certificate, CertificateEmbeddingOption option = CertificateEmbeddingOption.InCertificatePart)
    {
        using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            WritePayload(package);
            _ = new PackageDigitalSignatureManager(package) { CertificateOption = option }.Sign([PayloadUri], certificate);
        }

        return stream.ToArray();
    }

    /// <summary>Creates a package whose payload part is signed by SignedXml, not by the package signature manager.</summary>
    /// <param name="certificate">The signing certificate.</param>
    /// <param name="digestMethod">The digest algorithm URI of the manifest and the package reference.</param>
    /// <param name="signatureMethod">The RSA signature algorithm URI.</param>
    /// <returns>The bytes of the signed package.</returns>
    internal static byte[] CreateSignedXmlPackage(X509Certificate2 certificate, string digestMethod, string signatureMethod)
    {
        using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            WritePayload(package);
            var digest = SignatureAlgorithms.ComputeDigest(digestMethod, "signed payload"u8.ToArray());
            var document = new XmlDocument { PreserveWhitespace = true };
            var manifest = SignatureManifest.Serialize(document, [new(PayloadUri, PayloadContentType, digestMethod, digest, [], [])]);
            var properties = CreateTimeProperties(document);
            using var key = certificate.GetRSAPrivateKey()!;
            var signed = new SignedXml { SigningKey = key };
            signed.Signature.Id = FixtureSignatureId;
            signed.SignedInfo!.SignatureMethod = signatureMethod;
            signed.AddObject(CreatePackageObject(manifest, properties));
            signed.AddReference(new($"#{SignatureXmlCodec.PackageObjectId}") { DigestMethod = digestMethod, Type = $"{SignatureManifest.Namespace}Object" });
            var info = new KeyInfo();
            info.AddClause(new KeyInfoX509Data(certificate));
            signed.KeyInfo = info;
            signed.ComputeSignature();
            AddSignaturePart(package, signed.GetXml().OuterXml);
        }

        return stream.ToArray();
    }

    /// <summary>Reads the XML of the first signature of a package.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The signature document.</returns>
    internal static XmlDocument ReadSignature(Package package)
    {
        var part = new PackageDigitalSignatureManager(package).Signatures[0].SignaturePart;
        using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        var document = new XmlDocument { PreserveWhitespace = true };
        document.Load(stream);
        return document;
    }

    /// <summary>Replaces the XML of the first signature of a package.</summary>
    /// <param name="package">The package.</param>
    /// <param name="document">The new signature document.</param>
    internal static void WriteSignature(Package package, XmlDocument document)
    {
        var part = new PackageDigitalSignatureManager(package).Signatures[0].SignaturePart;
        using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
        stream.Write(new UTF8Encoding(false).GetBytes(document.OuterXml));
    }

    /// <summary>Selects the elements with a name in the XML signature namespace.</summary>
    /// <param name="document">The signature document.</param>
    /// <param name="localName">The element name.</param>
    /// <param name="xmlNamespace">The element namespace.</param>
    /// <returns>The elements in document order.</returns>
    internal static List<XmlElement> Select(XmlDocument document, string localName, string xmlNamespace = SignatureManifest.Namespace)
    {
        var result = new List<XmlElement>();
        foreach (XmlElement element in document.GetElementsByTagName(localName, xmlNamespace))
        {
            result.Add(element);
        }

        return result;
    }

    /// <summary>Applies an edit to the signature of a package and reports how the edited signature verifies.</summary>
    /// <param name="packageBytes">The signed package.</param>
    /// <param name="certificate">The verification certificate.</param>
    /// <param name="edit">The edit of the signature document.</param>
    /// <returns>The verification result, or null when verification rejected the signature with an exception.</returns>
    internal static VerifyResult? VerifyEdited(byte[] packageBytes, X509Certificate2 certificate, Action<XmlDocument> edit)
    {
        using var stream = new MemoryStream();
        stream.Write(packageBytes);
        stream.Position = 0;
        using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        var document = ReadSignature(package);
        edit(document);
        WriteSignature(package, document);
        try
        {
            return new PackageDigitalSignatureManager(package).Signatures[0].Verify(certificate);
        }
        catch (Exception exception) when (exception is XmlException or CryptographicException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Writes the signed part.</summary>
    /// <param name="package">The package.</param>
    private static void WritePayload(Package package)
    {
        using var writer = new StreamWriter(package.CreatePart(PayloadUri, PayloadContentType).GetStream(FileMode.Create, FileAccess.Write), new UTF8Encoding(false));
        writer.Write(PayloadText);
    }

    /// <summary>Creates the signing time properties of a SignedXml fixture.</summary>
    /// <param name="document">The owner document.</param>
    /// <returns>The signature properties element.</returns>
    private static XmlElement CreateTimeProperties(XmlDocument document)
    {
        var holder = document.CreateElement(DsPrefix, "holder", SignatureManifest.Namespace);
        holder.InnerXml = $"<SignatureProperties xmlns=\"{SignatureManifest.Namespace}\"><SignatureProperty Id=\"idSignatureTime\" Target=\"#{FixtureSignatureId}\">"
            + $"<SignatureTime xmlns=\"{SignatureManifest.OpcNamespace}\"><Format>{FixtureTimeFormat}</Format><Value>{FixtureTimeValue}</Value></SignatureTime>"
            + "</SignatureProperty></SignatureProperties>";
        return (XmlElement)holder.FirstChild!;
    }

    /// <summary>Adds the origin, the signature part and their relationships to a package.</summary>
    /// <param name="package">The package.</param>
    /// <param name="xml">The signature XML.</param>
    private static void AddSignaturePart(Package package, string xml)
    {
        var origin = SignaturePackageIndex.EnsureOrigin(package);
        var uri = PackUriHelper.CreatePartUri(new($"/package/services/digital-signature/xml-signature/{Guid.NewGuid():N}.psdsxs", UriKind.Relative));
        _ = origin.CreateRelationship(uri, TargetMode.Internal, SignaturePackageIndex.SignatureRelationshipType);
        var part = package.CreatePart(uri, SignaturePackageIndex.SignatureContentType);
        using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
        stream.Write(new UTF8Encoding(false).GetBytes(xml));
    }
}
