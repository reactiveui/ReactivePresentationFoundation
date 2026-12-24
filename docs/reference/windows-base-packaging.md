# WindowsBase: package file members

[Docs](../README.md) > [API reference](README.md) > WindowsBase package file members

These are the full member lists for the [package file types](windows-base.md#package-files-systemiopackaging). For members that follow a naming pattern, see [member conventions](member-conventions.md).

## Members by type

<details>
<summary><code>EncryptedPackageEnvelope</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FileOpenAccess` | property | `FileAccess (get only)` | Whether the file was opened to read, write or both. After `Dispose` it throws `ObjectDisposedException`. |
| `PackageProperties` | property | `PackageProperties (get only)` | Title, author and similar data kept outside the encrypted part. Disposed use throws `ObjectDisposedException`. |
| `RightsManagementInformation` | property | `RightsManagementInformation (get only)` | The licenses stored in the file. After `Dispose` it throws `ObjectDisposedException`. |
| `StorageInfo` | property | `StorageInfo (get only)` | The root folder of the compound file. After `Dispose` it throws `ObjectDisposedException`. |
| `Close` | method | `() → void` | Closes the file. |
| `Dispose` | method | `() → void`<br>`(bool disposing) → void` | Closes the file. |
| `Flush` | method | `() → void` | Writes pending changes to disk. After `Dispose` it throws `ObjectDisposedException`. |
| `GetPackage` | method | `() → Package` | Opens the package inside. A damaged file throws `FileFormatException`. After `Dispose` it throws `ObjectDisposedException`. |
| `Create` | static method | `(Stream envelopeStream, PublishLicense publishLicense, CryptoProvider cryptoProvider) → EncryptedPackageEnvelope`<br>`(string envelopeFileName, PublishLicense publishLicense, CryptoProvider cryptoProvider) → EncryptedPackageEnvelope` | Makes a new envelope. A `null` argument throws `ArgumentNullException`. `Create` throws `ArgumentException` for an empty path or a stream it cannot read or write, and `NotSupportedException` for a stream that cannot seek or lacks read and write access. With a file path, `Create` throws `IOException` when the file cannot be created, for example in a missing folder. |
| `CreateFromPackage` | static method | `(Stream envelopeStream, Stream packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider) → EncryptedPackageEnvelope`<br>`(string envelopeFileName, Stream packageStream, PublishLicense publishLicense, CryptoProvider cryptoProvider) → EncryptedPackageEnvelope` | Makes an envelope around an existing package. A `null` argument throws `ArgumentNullException`. An empty path or an unusable stream throws `ArgumentException`. A stream that cannot seek, or lacks read and write access, throws `NotSupportedException`. With a file path, `CreateFromPackage` throws `IOException` when the file cannot be created, for example in a missing folder. |
| `IsEncryptedPackageEnvelope` | static method | `(Stream stream) → bool`<br>`(string fileName) → bool` | `true` when a file or stream is an envelope. A `null` or empty argument throws `ArgumentException` or `ArgumentNullException`, and a missing file throws `FileNotFoundException`. A stream that cannot seek throws `NotSupportedException`. A damaged compound file header makes `IsEncryptedPackageEnvelope` throw `IOException`. |
| `Open` | static method | `(Stream envelopeStream) → EncryptedPackageEnvelope`<br>`(string envelopeFileName) → EncryptedPackageEnvelope`<br>`(string envelopeFileName, FileAccess access) → EncryptedPackageEnvelope`<br>`(string envelopeFileName, FileAccess access, FileShare sharing) → EncryptedPackageEnvelope` | Opens an existing envelope. A file that is not one throws `FileFormatException`. A `null` or empty argument throws `ArgumentException` or `ArgumentNullException`, and a missing file throws `FileNotFoundException`. A stream that cannot seek throws `NotSupportedException`. A damaged compound file header makes `Open` throw `IOException`. |

</details>

<details>
<summary><code>PackageDigitalSignature</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CertificateEmbeddingOption` | property | `CertificateEmbeddingOption (get only)` | Where the certificate is stored. A removed signature throws `InvalidOperationException`. A damaged certificate link or part makes `CertificateEmbeddingOption` throw `FileFormatException`. |
| `Signature` | property | `Signature` | The XML signature. Setting it saves it at once. A removed signature throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `SignaturePart` | property | `PackagePart (get only)` | The package part that holds the signature. A removed signature throws `InvalidOperationException`. |
| `SignatureType` | property | `string (get only)` | The content type of the signature. A removed signature throws `InvalidOperationException`. |
| `SignatureValue` | property | `byte[] (get only)` | The signature bytes. |
| `SignedParts` | property | `ReadOnlyCollection<Uri> (get only)` | The parts that were signed. |
| `SignedRelationshipSelectors` | property | `ReadOnlyCollection<PackageRelationshipSelector> (get only)` | The relationships that were signed. |
| `Signer` | property | `X509Certificate? (get only)` | The certificate, or `null` when not stored. A removed signature throws `InvalidOperationException`. A stored certificate that is too large makes `Signer` throw `FileFormatException`. |
| `SigningTime` | property | `DateTime (get only)` | The time the signer wrote. It is not a trusted timestamp. Damaged signature XML throws `XmlException`. `SigningTime` throws `FormatException` for an unknown time format or a time that does not match it. |
| `TimeFormat` | property | `string (get only)` | The format of that time. Damaged signature XML throws `XmlException`. |
| `GetPartTransformList` | method | `(Uri partName) → List<string>` | The transforms used on one part. A removed signature throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `Verify` | method | `() → VerifyResult`<br>`(X509Certificate signingCertificate) → VerifyResult` | Checks the signature. It does not check that the certificate is trusted. A removed signature throws `InvalidOperationException`. Damaged signature data can make `Verify` throw `XmlException`. A missing digest method makes `Verify` throw `CryptographicException`. |

</details>

<details>
<summary><code>PackageDigitalSignatureManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CertificateOption` | property | `CertificateEmbeddingOption` | Where new signatures store the certificate. A bad value throws `ArgumentOutOfRangeException`. |
| `CertificateSelector` | property | `Func<nint, X509Certificate?>?` | Your function that picks a certificate for a window handle. |
| `HashAlgorithm` | property | `string` | The hash used for new signatures. The default is `DefaultHashAlgorithm`. An empty value throws `ArgumentException`. A `null` value throws `ArgumentNullException`. |
| `IsSigned` | property | `bool (get only)` | `true` when the package has a signature. Damaged signature links make `IsSigned` throw `FileFormatException`. |
| `ParentWindow` | property | `nint` | The window handle for the certificate picker. |
| `SignatureOrigin` | property | `Uri (get only)` | The address of the signature start part. Damaged signature links make `SignatureOrigin` throw `FileFormatException`. |
| `Signatures` | property | `ReadOnlyCollection<PackageDigitalSignature> (get only)` | The signatures. Damaged signature links make `Signatures` throw `FileFormatException`. |
| `TimeFormat` | property | `string` | The signing time format. A bad format throws `FormatException`. A `null` value throws `ArgumentNullException`. The default is the OPC default format. |
| `TransformMapping` | property | `Dictionary<string, string> (get only)` | The transform used for each content type. |
| `DefaultHashAlgorithm` | static property | `string (get only)` | The default hash address. |
| `SignatureOriginRelationshipType` | static property | `string (get only)` | The relationship that marks the signature start. |
| `InvalidSignatureEvent` | event | `InvalidSignatureEventHandler?` | Raised for each signature that fails. |
| `Countersign` | method | `() → PackageDigitalSignature?`<br>`(X509Certificate certificate) → PackageDigitalSignature`<br>`(X509Certificate certificate, IEnumerable<Uri> signatures) → PackageDigitalSignature` | Signs the existing signatures. It throws `InvalidOperationException` when there are none. It throws `ArgumentException` for an empty list or a part that is not a signature. Damaged signature links make `Countersign` throw `FileFormatException`. Outside Windows, `Countersign` with no certificate throws `PlatformNotSupportedException` unless you set `CertificateSelector`. |
| `GetSignature` | method | `(Uri signatureUri) → PackageDigitalSignature?` | Finds a signature by address. A `null` value throws `ArgumentNullException`. Damaged signature links make `GetSignature` throw `FileFormatException`. |
| `RemoveAllSignatures` | method | `() → void` | Removes all signatures. A read-only package throws `InvalidOperationException`. Damaged signature links make `RemoveAllSignatures` throw `FileFormatException`. |
| `RemoveSignature` | method | `(Uri signatureUri) → void` | Removes one signature. A read-only package throws `InvalidOperationException`. A `null` address throws `ArgumentNullException`. Damaged signature links make `RemoveSignature` throw `FileFormatException`. |
| `Sign` | method | `(IEnumerable<Uri> parts) → PackageDigitalSignature?`<br>`(IEnumerable<Uri>? parts, X509Certificate certificate) → PackageDigitalSignature`<br>`(IEnumerable<Uri>? parts, X509Certificate certificate, IEnumerable<PackageRelationshipSelector>? relationshipSelectors) → PackageDigitalSignature`<br>`(IEnumerable<Uri>? parts, X509Certificate certificate, IEnumerable<PackageRelationshipSelector>? relationshipSelectors, string? signatureId) → PackageDigitalSignature`<br>`(IEnumerable<Uri>? parts, X509Certificate certificate, IEnumerable<PackageRelationshipSelector>? relationshipSelectors, string? signatureId, IEnumerable<DataObject>? signatureObjects, IEnumerable<Reference>? objectReferences) → PackageDigitalSignature` | Signs parts. Without a certificate it opens a picker. A read-only package throws `InvalidOperationException`. A `null` or bad argument throws `ArgumentNullException` or `ArgumentException`. Outside Windows, `Sign` with no certificate throws `PlatformNotSupportedException` unless you set `CertificateSelector`. Damaged signature links make `Sign` throw `FileFormatException`. |
| `VerifySignatures` | method | `(bool exitOnFailure) → VerifyResult` | Checks all signatures. Pass `true` to stop at the first failure. Damaged signature links make `VerifySignatures` throw `FileFormatException`. |
| `VerifyCertificate` | static method | `(X509Certificate certificate) → X509ChainStatusFlags` | Checks the certificate chain and returns the errors. `null` throws `ArgumentNullException`. |

</details>

<details>
<summary><code>RightsManagementInformation</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CryptoProvider` | property | `CryptoProvider` | The provider that decides what you can do with the content. A `null`, unready or second provider throws `ArgumentNullException`, `ArgumentException` or `InvalidOperationException`. |
| `DeleteUseLicense` | method | `(ContentUser userKey) → void` | Removes the license of a user. A `null` user throws `ArgumentNullException`, and damaged data throws `FileFormatException`. |
| `GetEmbeddedUseLicenses` | method | `() → IDictionary<ContentUser, UseLicense>` | Returns the licenses stored for users. Damaged data throws `FileFormatException`. |
| `LoadPublishLicense` | method | `() → PublishLicense` | Returns the publish license, or `null`. Damaged data throws `FileFormatException`. A negative version number in the stored data makes `LoadPublishLicense` throw `ArgumentOutOfRangeException`. |
| `LoadUseLicense` | method | `(ContentUser userKey) → UseLicense` | Returns a user's license. A `null` user throws `ArgumentNullException`, and damaged data throws `FileFormatException`. |
| `SavePublishLicense` | method | `(PublishLicense publishLicense) → void` | Stores the publish license. A `null` license throws `ArgumentNullException`. A saved license cannot change (`InvalidOperationException`), and damaged data throws `FileFormatException`. A negative version number in the stored data makes `SavePublishLicense` throw `ArgumentOutOfRangeException`. |
| `SaveUseLicense` | method | `(ContentUser userKey, UseLicense useLicense) → void` | Stores a user's license. A `null` argument throws `ArgumentNullException`. A user without Windows or Passport sign-in throws `ArgumentException`. Damaged stored data throws `FileFormatException`. |

</details>

<details>
<summary><code>StorageInfo</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | property | `string (get only)` | The folder name. The root has none. After deletion or closing it throws `ObjectDisposedException`. |
| `CreateStream` | method | `(string name) → StreamInfo`<br>`(string name, CompressionOption compressionOption, EncryptionOption encryptionOption) → StreamInfo` | Creates a file in the folder. It throws `ArgumentException` or `ArgumentNullException` for a bad name, `IOException` for a duplicate, and `NotSupportedException` for unsupported options. After deletion or closing it throws `ObjectDisposedException`. |
| `CreateSubStorage` | method | `(string name) → StorageInfo` | Creates a child folder. A `null` argument throws `ArgumentNullException`. A bad or duplicate name throws `IOException`, a read-only file throws `UnauthorizedAccessException`, and a deleted or closed folder throws `ObjectDisposedException`. `CreateSubStorage` throws `DirectoryNotFoundException` when this folder does not exist. |
| `DeleteStream` | method | `(string name) → void` | Deletes a file. Nothing happens when it is missing. A `null` argument throws `ArgumentNullException`. A deleted or closed folder throws `ObjectDisposedException`. |
| `DeleteSubStorage` | method | `(string name) → void` | Deletes a folder and its contents. A `null` argument throws `ArgumentNullException`. A read-only file throws `UnauthorizedAccessException`, and a deleted or closed folder throws `ObjectDisposedException`. |
| `GetStreamInfo` | method | `(string name) → StreamInfo` | Returns a handle to a file. A missing one throws `IOException`. A `null` argument throws `ArgumentNullException`. A deleted or closed folder throws `ObjectDisposedException`. |
| `GetStreams` | method | `() → StreamInfo[]` | Lists the files. A deleted or closed folder throws `ObjectDisposedException`. `GetStreams` throws `DirectoryNotFoundException` when the folder does not exist, and `IOException` when its name is not a valid element name. |
| `GetSubStorageInfo` | method | `(string name) → StorageInfo` | Returns a handle to a folder. A missing one throws `IOException`. |
| `GetSubStorages` | method | `() → StorageInfo[]` | Lists the folders. A deleted or closed folder throws `ObjectDisposedException`. `GetSubStorages` throws `DirectoryNotFoundException` when the folder does not exist, and `IOException` when its name is not a valid element name. |
| `StreamExists` | method | `(string name) → bool` | `true` when the file exists. A deleted or closed folder throws `ObjectDisposedException`. |
| `SubStorageExists` | method | `(string name) → bool` | `true` when the folder exists. |

</details>

<details>
<summary><code>StreamInfo</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CompressionOption` | property | `CompressionOption (get only)` | How the file is compressed. |
| `EncryptionOption` | property | `EncryptionOption (get only)` | Whether the file is encrypted. |
| `Name` | property | `string (get only)` | The file name, empty after deletion. |
| `GetStream` | method | `() → Stream`<br>`(FileMode mode) → Stream`<br>`(FileMode mode, FileAccess access) → Stream` | Opens the file as a stream. An unsupported file mode throws `ArgumentException`. A deleted or closed file throws `ObjectDisposedException`. A protected or transformed file that cannot be read throws `NotSupportedException` or `InvalidOperationException`. `GetStream` throws `IOException` when the file cannot be created or opened as asked. |

</details>

## See also

- [WindowsBase reference](windows-base.md)
- [Rights management members](windows-base-rights-management.md)
