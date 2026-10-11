# Package digital signatures

`PackageDigitalSignatureManager` and `PackageDigitalSignature` of `System.IO.Packaging` sign and verify package parts and
relationships with the XML signature envelope of ECMA-376 Part 2 ("Digital Signatures"). The signature code is managed and
does not use `SignedXml`, `SignedInfo`, `Signature.LoadXml`, their transforms or their algorithm registry, so signing,
countersigning and verifying work without reflection and without dynamic code, as in a Native AOT application
(`PackageSignatureWithoutReflectionTests` runs the round trip with `RPF.ReflectionFallbackEnabled` off).

## What the managed code does

- `SignatureCanonicalizer` writes Canonical XML 1.0 (`http://www.w3.org/TR/2001/REC-xml-c14n-20010315`, with or without
  comments) over a document or an element subtree. A subtree carries the namespace declarations and `xml:*` attributes it
  inherits. The walk is iterative, so deep nesting cannot overflow the stack. Documents are read with entity expansion limited
  and external entities not resolved.
- `SignatureEnvelope` builds and reads the `ds:Signature` element (`SignedInfo`, `Reference`, `SignatureValue`, `KeyInfo`,
  `Object`) with `System.Xml` only. The XML document is the source of truth, and `SignatureEnvelope.Load` applies the checks of
  `Signature.LoadXml` (required children, 100 references and 10 transforms at most, base64 values, one `SignatureMethod`);
  a test compares the two loaders on about 55 mutated signatures. The XML it creates has the same text as `Signature.GetXml()`
  for the same content, so the wire format is unchanged.
- `SignatureXmlCodec` digests every `Reference` of `SignedInfo`, canonicalizes `SignedInfo` and signs or verifies it.
  References select an element by `#id` (comments dropped before the transform, as XMLDSIG requires for bare names), by
  `#xpointer(id('id'))` (comments kept) or `#xpointer(/)`. A reference that covers another reference is digested after it;
  a reference that covers itself, or a cycle, is rejected.
  Only the C14N and C14N-with-comments transforms are accepted for references and for `SignedInfo`, because WPF accepts nothing else.
  Exclusive canonicalization, the enveloped-signature transform and the base64 transform are rejected as in WPF.
- `SignatureAlgorithms` implements SHA-1, SHA-256, SHA-384 and SHA-512 digests, RSA PKCS#1 v1.5 signatures with the same four
  digests, DSA-SHA1 and, as an RPF addition, ECDSA with `http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha1/256/384/512`
  (fixed-field `r||s` signatures; WPF with `SignedXml` cannot sign with ECDSA keys). Signing picks ECDSA when the certificate
  has an ECDSA key and no RSA or DSA key.
- `SignatureRelationshipTransform` and `SignatureManifest` write and read the OPC relationship transform and manifest.
- `Reference` and `DataObject` of `System.Security.Cryptography.Xml` appear only as the arguments of
  `Sign(..., DataObject, Reference)`; RPF reads their properties and `GetXml()` output and gives each `Reference` its
  `DigestValue` after signing, as `SignedXml` does.
- `PackageDigitalSignature.Signature` is typed `System.Security.Cryptography.Xml.Signature` in WPF, and that type can only be
  filled by `new SignedInfo()` and `Signature.LoadXml`, which are not trim or Native AOT compatible. The getter therefore
  carries `RequiresUnreferencedCode` and `RequiresDynamicCode`. It returns a `Signature` that is loaded from the stored XML
  once; later changes to it are read back by `Verify`, `Signer`, `SignatureValue` and `SigningTime`, and assigning it
  writes it to the signature part. The setter and the rest of RPF never call the loader. `XpsDigitalSignature.Id` reads the
  `Id` attribute from the signature part instead of the getter.
- A reference `#xpointer(/)` is verified, but it cannot be signed: it covers the whole document, including the digest being
  written, so signing it is rejected as a reference that covers itself.

## Security checks

Verification fails (a `VerifyResult` other than `Success`, or an `XmlException`) for a changed part or content type, a wrong key,
a changed or unknown digest or signature method, a removed relationship transform, an unsupported transform, a second element
that carries the package object identifier (also nested in another object), a package object that has been wrapped or replaced,
a package reference that does not select the `Object` child of the signature element, and a signature part that declares a
document type. The tests are in `SignatureForgeryTests`.

## Algorithms RPF does not implement

An algorithm URI that RPF does not implement is looked up in `CryptoConfig` as in WPF (applications can register
`SignatureDescription` and `HashAlgorithm` types). That lookup needs `RPF.ReflectionFallbackEnabled` and dynamic code; with
either off, the call throws `NotSupportedException` that names the algorithm. This is the only place that uses reflection.

## Interoperability

Packages signed by `SignedXml` (RSA with SHA-1, SHA-256, SHA-384, SHA-512) and packages written by the genuine WPF 10.0.13
(`SignatureInteropTests`) verify, and signatures written by RPF verify with `SignedXml` (`SignatureSignedXmlInteropTests`,
including custom objects, comments and XPointer references). The canonicalizer is compared with `XmlDsigC14NTransform`
(`SignatureCanonicalizerTests`).

Verified on Linux. Not verified on Windows or macOS.
