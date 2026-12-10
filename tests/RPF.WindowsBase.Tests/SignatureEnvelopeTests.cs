// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Compares the managed signature envelope with the System.Security.Cryptography.Xml classes it replaces.</summary>
public sealed class SignatureEnvelopeTests
{
    /// <summary>The RSA test key size.</summary>
    private const int KeySize = 2048;

    /// <summary>The length of the test values written into the envelope.</summary>
    private const int ValueLength = 16;

    /// <summary>The identifier of the test signature.</summary>
    private const string TestSignatureId = "envelopeSignature";

    /// <summary>The number of references that System.Security.Cryptography.Xml accepts in one SignedInfo.</summary>
    private const int MaxReferences = 100;

    /// <summary>The number of references of the signature the loaders are compared on.</summary>
    private const int ExistingReferences = 2;

    /// <summary>The number of transforms that System.Security.Cryptography.Xml accepts in one reference.</summary>
    private const int MaxTransforms = 10;

    /// <summary>The XML signature namespace.</summary>
    private const string Ns = SignatureManifest.Namespace;

    /// <summary>The name of the SignedInfo element.</summary>
    private const string SignedInfoName = nameof(SignedInfo);

    /// <summary>The name of the Reference element.</summary>
    private const string ReferenceName = nameof(Reference);

    /// <summary>The name of the KeyInfo element.</summary>
    private const string KeyInfoName = nameof(KeyInfo);

    /// <summary>The name of the Object element.</summary>
    private const string ObjectName = nameof(Object);

    /// <summary>The name of the Transform element.</summary>
    private const string TransformName = nameof(Transform);

    /// <summary>The name of the Transforms element.</summary>
    private const string TransformsName = "Transforms";

    /// <summary>The name of the SignatureValue element.</summary>
    private const string SignatureValueName = "SignatureValue";

    /// <summary>The name of the SignatureMethod element.</summary>
    private const string SignatureMethodName = "SignatureMethod";

    /// <summary>The name of the CanonicalizationMethod element.</summary>
    private const string CanonicalizationMethodName = "CanonicalizationMethod";

    /// <summary>The name of the DigestValue element.</summary>
    private const string DigestValueName = "DigestValue";

    /// <summary>The name of the DigestMethod element.</summary>
    private const string DigestMethodName = "DigestMethod";

    /// <summary>The name of the X509Data element.</summary>
    private const string X509DataName = "X509Data";

    /// <summary>The name of an element that no signature has.</summary>
    private const string ExtraName = "Extra";

    /// <summary>The name of the Algorithm attribute.</summary>
    private const string AlgorithmAttribute = "Algorithm";

    /// <summary>The name of the Id attribute.</summary>
    private const string IdAttribute = "Id";

    /// <summary>The name of an attribute that no signature element has.</summary>
    private const string FooAttribute = "Foo";

    /// <summary>The XML the managed envelope writes is the XML that Signature.GetXml writes for the same content.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CreatedEnvelopeHasTheXmlOfTheLibrarySignature()
    {
        using var key = RSA.Create(KeySize);
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var content = new XmlDocument { PreserveWhitespace = true };
        content.LoadXml("<root xmlns:ds='http://www.w3.org/2000/09/xmldsig#'><ds:Manifest/><ds:SignatureProperties/></root>");
        var manifest = (XmlElement)content.DocumentElement!.FirstChild!;
        var properties = (XmlElement)content.DocumentElement.LastChild!;
        var custom = new XmlDocument { PreserveWhitespace = true };
        custom.LoadXml("<extra Id='extra'>text<!--comment--></extra>");
        var reference = new Reference("#custom") { Id = "customReference", Type = "urn:rpf:type", DigestMethod = SignatureAlgorithms.Sha384 };
        reference.AddTransform(new XmlDsigC14NWithCommentsTransform());
        var data = new DataObject { Id = "custom", MimeType = "text/xml", Encoding = "urn:rpf:encoding", Data = custom.ChildNodes };
        var envelope = SignatureEnvelope.Create(TestSignatureId, manifest, properties, SignatureAlgorithms.Sha512, [data], [reference, new("#customReference")], certificate);
        envelope.SetSignatureMethod(SignatureAlgorithms.RsaSha512);
        SignatureXmlCodec.Sign(envelope, key);

        var native = new Signature { Id = TestSignatureId, SignatureValue = envelope.SignatureValue };
        native.SignedInfo = new SignedInfo { CanonicalizationMethod = SignatureManifest.Canonicalization, SignatureMethod = SignatureAlgorithms.RsaSha512 };
        _ = native.ObjectList.Add(SignaturePackageTestSupport.CreatePackageObject(manifest, properties));
        _ = native.ObjectList.Add(data);
        var packageReference = new Reference("#idPackageObject") { Type = $"{Ns}Object", DigestMethod = SignatureAlgorithms.Sha512 };
        Reference[] references = [packageReference, reference, new("#customReference")];
        for (var index = 0; index < references.Length; index++)
        {
            references[index].DigestValue = envelope.References[index].DigestValue;
            native.SignedInfo.AddReference(references[index]);
        }

        native.KeyInfo.AddClause(new KeyInfoX509Data(certificate));
        await Assert.That(envelope.Root.OuterXml).IsEqualTo(native.GetXml().OuterXml);
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsTrue();
    }

    /// <summary>The embedded certificate is read from the key information, once.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ReadsTheEmbeddedCertificate()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var embedded = CreateEnvelope(certificate);
        var none = CreateEnvelope(null);
        await Assert.That(embedded.ReadEmbeddedCertificate()!.GetRawCertData()).IsEquivalentTo(certificate.GetRawCertData());
        await Assert.That(embedded.ReadEmbeddedCertificate()).IsSameReferenceAs(embedded.ReadEmbeddedCertificate());
        await Assert.That(none.ReadEmbeddedCertificate()).IsNull();
    }

    /// <summary>A parsed envelope has the values of its XML, and the setters keep the XML and the values together.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ValuesFollowTheXml()
    {
        using var key = RSA.Create(KeySize);
        var envelope = CreateEnvelope(null);
        SignatureXmlCodec.Sign(envelope, key);
        var parsed = SignatureEnvelope.Load(ParseElement(envelope.Root.OuterXml));
        await Assert.That(parsed.Id).IsEqualTo(TestSignatureId);
        await Assert.That(parsed.SignatureMethod).IsEqualTo(SignatureAlgorithms.RsaSha256);
        await Assert.That(parsed.CanonicalizationMethod).IsEqualTo(SignatureManifest.Canonicalization);
        await Assert.That(parsed.SignatureValue).IsEquivalentTo(envelope.SignatureValue);
        await Assert.That(parsed.References.Count).IsEqualTo(1);
        await Assert.That(parsed.References[0].DigestValue).IsEquivalentTo(envelope.References[0].DigestValue);
        await Assert.That(parsed.References[0].Uri).IsEqualTo($"#{SignatureXmlCodec.PackageObjectId}");
        await Assert.That(parsed.Objects.Count).IsEqualTo(1);
        var signatureValue = RandomNumberGenerator.GetBytes(ValueLength);
        var digestValue = RandomNumberGenerator.GetBytes(ValueLength);
        parsed.SetSignatureValue(signatureValue);
        parsed.References[0].SetDigestValue(digestValue);
        var reparsed = SignatureEnvelope.Load(ParseElement(parsed.Root.OuterXml));
        await Assert.That(reparsed.SignatureValue).IsEquivalentTo(signatureValue);
        await Assert.That(reparsed.References[0].DigestValue).IsEquivalentTo(digestValue);
    }

    /// <summary>The structure checks of the managed loader accept and reject the same XML as Signature.LoadXml.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task LoadAgreesWithSignatureLoadXml()
    {
        using var key = RSA.Create(KeySize);
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var envelope = CreateEnvelope(certificate);
        SignatureXmlCodec.Sign(envelope, key);
        var xml = envelope.Root.OuterXml;
        var disagreements = new List<string>();
        foreach (var (name, mutate) in Mutations())
        {
            var library = Rejects(() => new Signature().LoadXml(Mutate(xml, mutate)));
            var managed = Rejects(() => SignatureEnvelope.Load(Mutate(xml, mutate)));
            if (library != managed)
            {
                disagreements.Add($"{name}: Signature.LoadXml {(library ? "rejects" : "accepts")}, SignatureEnvelope.Load {(managed ? "rejects" : "accepts")}");
            }
        }

        await Assert.That(disagreements).IsEmpty();
    }

    /// <summary>Gets the changes to a valid signature that the loaders are compared on.</summary>
    /// <returns>The names and the changes.</returns>
    private static List<(string Name, Action<XmlElement> Apply)> Mutations() =>
    [
        ("valid", static _ => { }),
        ("extra element of another namespace", static root => Append(root, "urn:x", ExtraName)),
        ("extra signature element", static root => Append(root, Ns, ExtraName)),
        ("duplicate SignatureValue", static root => Duplicate(Find(root, SignatureValueName))),
        ("duplicate SignedInfo", static root => Duplicate(Find(root, SignedInfoName))),
        ("missing SignedInfo", static root => Remove(Find(root, SignedInfoName))),
        ("missing SignatureValue", static root => Remove(Find(root, SignatureValueName))),
        ("duplicate KeyInfo", static root => Duplicate(Find(root, KeyInfoName))),
        ("missing KeyInfo", static root => Remove(Find(root, KeyInfoName))),
        ("unknown attribute of Signature", static root => root.SetAttribute(FooAttribute, "x")),
        ("xml:lang of Signature", static root => root.SetAttribute("xml:lang", "en")),
        ("namespace declaration of Signature", static root => root.SetAttribute("xmlns:foo", "urn:foo")),
        ("unknown attribute of SignatureValue", static root => Find(root, SignatureValueName).SetAttribute(FooAttribute, "x")),
        ("Id of SignatureValue", static root => Find(root, SignatureValueName).SetAttribute(IdAttribute, "v")),
        ("unknown attribute of SignedInfo", static root => Find(root, SignedInfoName).SetAttribute(FooAttribute, "x")),
        ("Id of SignedInfo", static root => Find(root, SignedInfoName).SetAttribute(IdAttribute, "i")),
        ("bad base64 digest", static root => Find(root, DigestValueName).InnerText = "!!!!"),
        ("bad base64 signature", static root => Find(root, SignatureValueName).InnerText = "abc"),
        ("white space in base64", static root => Find(root, DigestValueName).InnerText = SpaceOut(Find(root, DigestValueName).InnerText)),
        ("missing DigestMethod", static root => Remove(Find(root, DigestMethodName))),
        ("duplicate DigestMethod", static root => Duplicate(Find(root, DigestMethodName))),
        ("DigestMethod without Algorithm", static root => Find(root, DigestMethodName).RemoveAttribute(AlgorithmAttribute)),
        ("unknown attribute of DigestMethod", static root => Find(root, DigestMethodName).SetAttribute(FooAttribute, "x")),
        ("missing DigestValue", static root => Remove(Find(root, DigestValueName))),
        ("duplicate DigestValue", static root => Duplicate(Find(root, DigestValueName))),
        ("attribute of DigestValue", static root => Find(root, DigestValueName).SetAttribute(IdAttribute, "d")),
        ("extra element in Reference", static root => Append(Find(root, ReferenceName), Ns, ExtraName)),
        ("unknown attribute of Reference", static root => Find(root, ReferenceName).SetAttribute(FooAttribute, "x")),
        ("Type of Reference", static root => Find(root, ReferenceName).SetAttribute(nameof(Type), "urn:t")),
        ("missing CanonicalizationMethod", static root => Remove(Find(root, CanonicalizationMethodName))),
        ("duplicate CanonicalizationMethod", static root => Duplicate(Find(root, CanonicalizationMethodName))),
        ("CanonicalizationMethod without Algorithm", static root => Find(root, CanonicalizationMethodName).RemoveAttribute(AlgorithmAttribute)),
        ("text in CanonicalizationMethod", static root => Find(root, CanonicalizationMethodName).InnerText = " "),
        ("element in CanonicalizationMethod", static root => Append(Find(root, CanonicalizationMethodName), Ns, ExtraName)),
        ("missing SignatureMethod", static root => Remove(Find(root, SignatureMethodName))),
        ("duplicate SignatureMethod", static root => Duplicate(Find(root, SignatureMethodName))),
        ("SignatureMethod without Algorithm", static root => Find(root, SignatureMethodName).RemoveAttribute(AlgorithmAttribute)),
        ("extra element in SignedInfo", static root => Append(Find(root, SignedInfoName), Ns, ExtraName)),
        ("empty Transforms", static root => Remove(Find(root, TransformName))),
        ("max transforms", static root => AddTransforms(root, MaxTransforms - 1)),
        ("too many transforms", static root => AddTransforms(root, MaxTransforms)),
        ("extra element in Transforms", static root => Append(Find(root, TransformsName), Ns, ExtraName)),
        ("text in Transform", static root => Find(root, TransformName).InnerText = " "),
        ("element in Transform", static root => Append(Find(root, TransformName), Ns, ExtraName)),
        ("Transform without Algorithm", static root => Find(root, TransformName).RemoveAttribute(AlgorithmAttribute)),
        ("max references", static root => AddReferences(root, MaxReferences - ExistingReferences)),
        ("too many references", static root => AddReferences(root, MaxReferences - ExistingReferences + 1)),
        ("unknown attribute of Object", static root => Find(root, ObjectName).SetAttribute(FooAttribute, "x")),
        ("MimeType of Object", static root => Find(root, ObjectName).SetAttribute("MimeType", "text/xml")),
        ("Encoding of Object", static root => Find(root, ObjectName).SetAttribute("Encoding", "urn:e")),
        ("unknown attribute of KeyInfo", static root => Find(root, KeyInfoName).SetAttribute(FooAttribute, "x")),
        ("Id of KeyInfo", static root => Find(root, KeyInfoName).SetAttribute(IdAttribute, "k")),
        ("empty X509Data", static root => Find(root, X509DataName).InnerXml = string.Empty),
        ("X509Data with another child", static root => Find(root, X509DataName).InnerXml = $"<Other xmlns=\"{Ns}\"/>"),
        ("X509Data with a subject name", static root => Find(root, X509DataName).InnerXml = $"<X509SubjectName xmlns=\"{Ns}\">CN=a</X509SubjectName>"),
        ("KeyName in KeyInfo", static root => Find(root, KeyInfoName).InnerXml = $"<KeyName xmlns=\"{Ns}\">a</KeyName>"),
    ];

    /// <summary>Creates an unsigned envelope; with a certificate it also has a custom object and a reference with a transform.</summary>
    /// <param name="certificate">The certificate to embed, or null.</param>
    /// <returns>The envelope.</returns>
    private static SignatureEnvelope CreateEnvelope(X509Certificate? certificate)
    {
        var content = new XmlDocument { PreserveWhitespace = true };
        content.LoadXml("<root xmlns:ds='http://www.w3.org/2000/09/xmldsig#'><ds:Manifest/><ds:SignatureProperties/></root>");
        var custom = new XmlDocument { PreserveWhitespace = true };
        custom.LoadXml("<extra Id='extra'>text</extra>");
        var reference = new Reference("#custom") { DigestMethod = SignatureAlgorithms.Sha256 };
        reference.AddTransform(new XmlDsigC14NTransform());
        List<DataObject> objects = [];
        List<Reference> references = [];
        if (certificate is not null)
        {
            objects.Add(new() { Id = "custom", Data = custom.ChildNodes });
            references.Add(reference);
        }

        var envelope = SignatureEnvelope.Create(
            TestSignatureId,
            (XmlElement)content.DocumentElement!.FirstChild!,
            (XmlElement)content.DocumentElement.LastChild!,
            SignatureAlgorithms.Sha256,
            objects,
            references,
            certificate);
        envelope.SetSignatureMethod(SignatureAlgorithms.RsaSha256);
        return envelope;
    }

    /// <summary>Parses XML text into the document element of a document that keeps white space.</summary>
    /// <param name="xml">The XML.</param>
    /// <returns>The document element.</returns>
    private static XmlElement ParseElement(string xml)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        return document.DocumentElement!;
    }

    /// <summary>Parses XML text and applies a change to the document element.</summary>
    /// <param name="xml">The XML.</param>
    /// <param name="mutate">The change.</param>
    /// <returns>The changed document element.</returns>
    private static XmlElement Mutate(string xml, Action<XmlElement> mutate)
    {
        var root = ParseElement(xml);
        mutate(root);
        return root;
    }

    /// <summary>Runs a loader and reports whether it rejected the XML.</summary>
    /// <param name="load">The loader.</param>
    /// <returns>Whether the loader threw an exception.</returns>
    private static bool Rejects(Action load)
    {
        try
        {
            load();
            return false;
        }
        catch (Exception exception) when (exception is CryptographicException or XmlException or FormatException or ArgumentException)
        {
            return true;
        }
    }

    /// <summary>Finds the first element with a name in the XML signature namespace.</summary>
    /// <param name="root">The element to search.</param>
    /// <param name="name">The local name.</param>
    /// <returns>The element.</returns>
    private static XmlElement Find(XmlElement root, string name) => (XmlElement)root.GetElementsByTagName(name, Ns)[0]!;

    /// <summary>Appends an empty element.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="namespaceUri">The namespace of the new element.</param>
    /// <param name="name">The local name of the new element.</param>
    private static void Append(XmlElement parent, string namespaceUri, string name) =>
        _ = parent.AppendChild(parent.OwnerDocument.CreateElement(name, namespaceUri));

    /// <summary>Inserts a copy of an element after it.</summary>
    /// <param name="element">The element to copy.</param>
    private static void Duplicate(XmlElement element) => _ = element.ParentNode!.InsertAfter(element.CloneNode(true), element);

    /// <summary>Removes an element from its parent.</summary>
    /// <param name="element">The element to remove.</param>
    private static void Remove(XmlElement element) => _ = element.ParentNode!.RemoveChild(element);

    /// <summary>Adds copies of the first transform of the document to its Transforms element.</summary>
    /// <param name="root">The signature element.</param>
    /// <param name="count">The number of transforms to add.</param>
    private static void AddTransforms(XmlElement root, int count)
    {
        var transform = Find(root, TransformName);
        for (var index = 0; index < count; index++)
        {
            Duplicate(transform);
        }
    }

    /// <summary>Adds copies of the first reference to SignedInfo.</summary>
    /// <param name="root">The signature element.</param>
    /// <param name="count">The number of references to add.</param>
    private static void AddReferences(XmlElement root, int count)
    {
        var reference = Find(root, ReferenceName);
        for (var index = 0; index < count; index++)
        {
            Duplicate(reference);
        }
    }

    /// <summary>Inserts white space inside base64 text.</summary>
    /// <param name="text">The base64 text.</param>
    /// <returns>The text with line breaks and spaces.</returns>
    private static string SpaceOut(string text) => $"{text[..ValueLength]}\n  {text[ValueLength..]}\r\n";
}
