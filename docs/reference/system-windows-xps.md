# System.Windows.Xps

[Docs](../README.md) > [API reference](README.md) > System.Windows.Xps

`System.Windows.Xps` reads and writes [XPS](../documents/fixed-documents-and-xps.md) files and sends pages to printers. XPS is rarely used today. [Member conventions](member-conventions.md) explains the members that follow a naming pattern.

For new files that other people will open, use PDF (Portable Document Format). RPF keeps XPS so that older WPF apps and files keep working. The [Fixed documents and XPS page](../documents/fixed-documents-and-xps.md) teaches how to use it.

`XpsDocumentWriter` is also the way to print without a dialog. See [Printing](../documents/printing.md) for that use.

This page covers `System.Windows.Xps`, `System.Windows.Xps.Packaging` and `System.Windows.Xps.Serialization`. The `ReactiveUI.RPF.Sdk` package adds the assemblies to a `UseWPF` project.

> [!IMPORTANT]
> **Limit: XPS support is a preview feature.** Some members are partial, and files made by other programs can fail to open. Test with the files and printers you support.

## Write pages

To serialize a document is to turn it into file or printer data. These types do that for you.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XpsDocumentWriter` | class | Writes pages to an XPS file or a print queue. `WriteAsync` throws `InvalidOperationException` on a thread other than the writer's. | `Write`, `WriteAsync`, `CancelAsync`, `CreateVisualsCollator`, `WritingProgressChanged`, `WritingCompleted`, `WritingCancelled`, `WritingPrintTicketRequired`. The methods `raise_WritingProgressChanged`, `raise_WritingCompleted`, `raise_WritingCancelled` and `raise_WritingPrintTicketRequired` raise those events. |
| `VisualsToXpsDocument` | class | Writes many visuals as the pages of one document. | `BeginBatchWrite`, `Write`, `WriteAsync`, `EndBatchWrite` |
| `XpsDocumentNotificationLevel` | enum | Says whether copying an XPS file reports progress. | Values: `None`, `ReceiveNotificationEnabled`, `ReceiveNotificationDisabled` |

A visual is anything that draws on screen, including every control. `Write` accepts a `FixedDocumentSequence`, a `FixedDocument`, a `FixedPage`, a `DocumentPaginator` or a visual. It can take a print ticket, a set of print settings.

Create a writer with `PrintQueue.CreateXpsDocumentWriter` or `XpsDocument.CreateXpsDocumentWriter`.

```csharp
using System.IO;
using System.Windows.Controls;
using System.Windows.Xps.Packaging;

// pageOne and pageTwo are elements that you have already measured and arranged.
using var xps = new XpsDocument(path, FileAccess.ReadWrite);
var writer = XpsDocument.CreateXpsDocumentWriter(xps);
var pages = writer.CreateVisualsCollator();
pages.BeginBatchWrite();
pages.Write(pageOne);
pages.Write(pageTwo);
pages.EndBatchWrite();
```

> [!WARNING]
> **Watch out: one kind of write per batch.** Use only `Write` or only `WriteAsync` in one batch. Mixing them throws `XpsWriterException`.

Use the writer on the thread that created it. Another thread gets `InvalidOperationException`.

`Write(documentPath)` copies an existing XPS file. The other notification levels pass the file on unchanged, which only a print queue can do. A writer that writes into a file throws `NotSupportedException` for them.

## Open and create XPS files

An XPS file is a package, a ZIP file with named parts and links between them. These types work with the whole file. They are in `System.Windows.Xps.Packaging`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XpsDocument` | class | An XPS file that you open for reading or writing. | `GetFixedDocumentSequence`, `AddFixedDocumentSequence`, `CreateXpsDocumentWriter`, `CoreDocumentProperties`, `Signatures`, `SignDigitally`, `Close` |
| `XpsPartBase` | class | The base of everything stored in the package. | `Uri` |

Keep an `XpsDocument` open while a viewer shows its pages. Call `Close` or dispose it when you finish. Using a disposed document throws `ObjectDisposedException`.

<details>
<summary><code>XpsDocument</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CoreDocumentProperties` | property | `PackageProperties`, get | The title, author and other package details. Throws `ObjectDisposedException` after `Close`. |
| `FixedDocumentSequenceReader` | property | `IXpsFixedDocumentSequenceReader`, get | A reader for the documents, or `null` when the file cannot be read or has none. Throws `ObjectDisposedException` after `Close`. |
| `GetFixedDocumentSequence` | method | `()` → `FixedDocumentSequence` | Loads the pages so a viewer can show them. Throws `ObjectDisposedException` after `Close`. |
| `AddFixedDocumentSequence` | method | `()` → `IXpsFixedDocumentSequenceWriter` | Starts writing the list of documents. Throws `ObjectDisposedException` after `Close`, and `XpsPackagingException` when the package already has a root. |
| `Thumbnail` | property | `XpsThumbnail`, get and set | The preview picture of the package. Throws `ObjectDisposedException` after `Close`. |
| `AddThumbnail` | method | `(XpsImageType imageType)` → `XpsThumbnail` | Adds a preview picture. Throws `ObjectDisposedException` after `Close`. |
| `IsReader` | property | `bool`, get | Whether the package can be read. Throws `ObjectDisposedException` after `Close`. |
| `IsWriter` | property | `bool`, get | Whether the package can be written. Throws `ObjectDisposedException` after `Close`. |
| `IsSignable` | property | `bool`, get | Whether you may sign it. It is `false` when a page uses markup compatibility. Throws `ObjectDisposedException` after `Close`. |
| `Signatures` | property | `ReadOnlyCollection<XpsDigitalSignature>`, get | The signatures on the file. Throws `ObjectDisposedException` after `Close`. |
| `SignDigitally` | method | `(X509Certificate certificate, bool embedCertificate, XpsDigSigPartAlteringRestrictions restrictions)` → `XpsDigitalSignature`<br>`(X509Certificate certificate, bool embedCertificate, XpsDigSigPartAlteringRestrictions restrictions, Guid id)` → `XpsDigitalSignature`<br>`(X509Certificate certificate, bool embedCertificate, XpsDigSigPartAlteringRestrictions restrictions, Guid id, bool testIsSignable)` → `XpsDigitalSignature` | Signs the file with a certificate and returns the signature. Throws `ObjectDisposedException` after `Close`, and `InvalidOperationException` when the file is not signable and the check is on. |
| `RemoveSignature` | method | `(XpsDigitalSignature signature)` → `void` | Removes a signature. Throws `ArgumentNullException` for `null` and `ArgumentException` when it has no signature part. Throws `ObjectDisposedException` after `Close`. |
| `CreateXpsDocumentWriter` | method | static `(XpsDocument xpsDocument)` → `XpsDocumentWriter` | Creates a writer for the document. |
| `Close` | method | `()` → `void` | Flushes and closes the file. A package you supplied is only flushed. |
| `Dispose` | method | protected `(bool disposing)` → `void` | Releases the package. `Dispose` throws `InvalidOperationException` when `Close` is called again while the package is being flushed, for example from a custom package's `FlushCore`. |

</details>

## Walk through the parts

A part is one item inside the package, such as a page or a font. A reader opens parts, and a writer adds them. Use these only when the writer above does not give enough control.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IXpsFixedDocumentSequenceReader` | interface | Reads the list of documents in the file. | `FixedDocuments`, `GetFixedDocument`, `PrintTicket`, `Thumbnail` |
| `IXpsFixedDocumentReader` | interface | Reads one document and its pages. | `FixedPages`, `GetFixedPage`, `DocumentNumber`, `DocumentStructure`, `SignatureDefinitions`, `AddSignatureDefinition`, `RemoveSignatureDefinition`, `CommitSignatureDefinition` (saves the changes) |
| `IXpsFixedPageReader` | interface | Reads one page, its fonts and its images. | `XmlReader`, `Fonts`, `Images`, `ColorContexts`, `ResourceDictionaries`, `StoryFragment`, `GetFont`, `GetImage`, `GetColorContext`, `GetResourceDictionary`, `GetResource`, `PageNumber` |
| `IXpsFixedDocumentSequenceWriter` | interface | Adds documents to a new file. | `AddFixedDocument`, `AddThumbnail`, `Commit` |
| `IXpsFixedDocumentWriter` | interface | Adds pages to a document. | `AddFixedPage`, `AddThumbnail`, `Commit` |
| `IXpsFixedPageWriter` | interface | Writes the content of one page. | `XmlWriter`, `AddFont`, `AddImage`, `AddColorContext`, `AddResource`, `AddResourceDictionary`, `LinkTargetStream` (the link target names), `Commit` |
| `IDocumentStructureProvider` | interface | Adds the outline of a document. | `AddDocumentStructure` |
| `IStoryFragmentProvider` | interface | Adds the reading order of part of a page. | `AddStoryFragment` |

Call `Commit` on each writer from the inside out: page, then document, then sequence.

## Resources inside a file

These types hold the fonts, pictures and other data that pages use. All of them are in `System.Windows.Xps.Packaging`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XpsResource` | class | The base of all resource parts. | `GetStream`, `Commit`, `RelativeUri`, `Uri` |
| `XpsFont` | class | A font embedded in the file. | `ObfuscateFontData`, `IsObfuscated`, `IsRestricted` |
| `XpsImage` | class | A picture stored in the file. | `GetStream` |
| `XpsImageType` | enum | The format of a picture. | Values: `PngImageType`, `JpegImageType`, `TiffImageType`, `WdpImageType` |
| `XpsThumbnail` | class | A small preview picture. | `GetStream` |
| `XpsColorContext` | class | A color profile, which describes how colors should look. | `GetStream` |
| `XpsResourceDictionary` | class | Shared styles and objects for pages. | `GetStream` |
| `XpsStructure` | class | The stored outline or reading order. | `GetStream` |

A font is obfuscated when its bytes are scrambled so they cannot be copied out easily. A restricted font may not be embedded in some ways.

## Signatures

A digital signature proves who made a file and that nobody changed it. These types are in `System.Windows.Xps.Packaging`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XpsDigitalSignature` | class | One signature on a file. | `Verify`, `VerifyCertificate`, `SignerCertificate`, `SigningTime`, `IsCertificateAvailable` |
| `XpsSignatureDefinition` | class | A request for someone to sign. | `RequestedSigner`, `Intent`, `SignBy`, `SigningLocale`, `SpotLocation`, `SpotId` (required to save), `Culture`, `HasBeenModified` |
| `SpotLocation` | class | Where on a page a signature line appears. | `PageUri`, `StartX`, `StartY` |
| `XpsDigSigPartAlteringRestrictions` | enum | Which parts a signature also protects. | Values: `None`, `CoreMetadata`, `Annotations`, `SignatureOrigin` |

On Linux and macOS you must supply a certificate, because there is no system certificate picker.

<details>
<summary><code>XpsDigitalSignature</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Verify` | method | `()` → `VerifyResult`<br>`(X509Certificate certificate)` → `VerifyResult` | Checks the signature, with the stored certificate or the one you pass. |
| `VerifyCertificate` | method | `()` → `X509ChainStatusFlags`<br>static `(X509Certificate certificate)` → `X509ChainStatusFlags` | Checks the certificate chain and returns the problems. |
| `SignerCertificate` | property | `X509Certificate`, get | The certificate of the signer. |
| `SigningTime` | property | `DateTime`, get | When it was signed. |
| `IsCertificateAvailable` | property | `bool`, get | Whether the certificate is in the file. |
| `Id` | property | `Guid?`, get | The signature spot it answers, or `null`. |
| `SignatureType` | property | `string`, get | A URI that names the kind of signature. |
| `SignatureValue` | property | `byte[]`, get | The encrypted hash bytes. |
| `DocumentPropertiesRestricted` | property | `bool`, get | Whether changing the document properties breaks the signature. |
| `SignatureOriginRestricted` | property | `bool`, get | Whether adding another signature breaks this one. |
| `SignedDocumentSequence` | property | `IXpsFixedDocumentSequenceReader`, get | The documents, when the signature covers all of them. Else `null`. |

</details>

## Progress and packaging order

These types report how far a write has got and control the order of data in the file.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PackagingAction` | enum | The step that a packaging operation reached. | Values: `None`, `AddingDocumentSequence`, `DocumentSequenceCompleted`, `AddingFixedDocument`, `FixedDocumentCompleted`, `AddingFixedPage`, `FixedPageCompleted`, `ResourceAdded`, `FontAdded`, `ImageAdded`, `XpsDocumentCommitted` |
| `PackagingProgressEventArgs` | class | Reports one packaging step. | `Action`, `NumberCompleted` |
| `PackagingProgressEventHandler` | delegate | Handles a packaging progress report. | Takes the sender and `PackagingProgressEventArgs` |
| `PackageInterleavingOrder` | enum | The order of resources and pages in the file. | Values: `None`, `ResourceFirst`, `ResourceLast`, `ImagesLast` |

## Serialization

These types are the machinery under `XpsDocumentWriter`. They are in `System.Windows.Xps.Serialization`. Most apps never use them directly.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PackageSerializationManager` | class | The base of serialization managers. | `SaveAsXaml` |
| `XpsSerializationManager` | class | Turns document objects into XPS parts. | `SaveAsXaml`, `IsBatchMode`, `Commit`, `SetFontSubsettingPolicy`, `SetFontSubsettingCountPolicy` (how many parts before fonts are saved), `XpsSerializationPrintTicketRequired`, `XpsSerializationProgressChanged` |
| `XpsSerializationManagerAsync` | class | The same work in steps, so the window stays responsive. | `SaveAsXaml`, `CancelAsync`, `XpsSerializationCompleted` |
| `BasePackagingPolicy` | class | Decides where each part of the output goes. | `AcquireXmlWriterForFixedPage`, `AcquireResourceStreamForXpsFont`, `PersistPrintTicket`, `PreCommitCurrentPage` |
| `XpsPackagingPolicy` | class | The policy that writes into an `XpsDocument`. | `PackagingProgressEvent` |
| `XpsResourceStream` | class | A stream and the address of the resource it fills. | `Stream`, `Uri`, `Initialize` |
| `XpsSerializerFactory` | class | Lets `SerializerProvider` create XPS writers. | `CreateSerializerWriter`, `DisplayName`, `DefaultFileExtension` (`.xps`), `ManufacturerName`, `ManufacturerWebsite` |
| `ColorTypeConverter` | class | Writes a color profile while saving. `SerializeColorContext` throws `XpsSerializationException` when the context you pass has no XPS serialization manager. | `SerializeColorContext` |
| `FontTypeConverter` | class | Writes a font while saving. | `ConvertTo` |
| `ImageSourceTypeConverter` | class | Writes a picture while saving. | `ConvertTo` |

A font subset holds only the letters a document uses, which makes the file smaller.

<details>
<summary><code>BasePackagingPolicy</code> members</summary>

**Where the XML goes**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AcquireXmlWriterForFixedDocumentSequence` | method | abstract `()` → `XmlWriter` | Gives the writer for the list of documents. |
| `ReleaseXmlWriterForFixedDocumentSequence` | method | abstract `()` → `void` | Ends that part. |
| `AcquireXmlWriterForFixedDocument` | method | abstract `()` → `XmlWriter` | Gives the writer for one document. |
| `ReleaseXmlWriterForFixedDocument` | method | abstract `()` → `void` | Ends that part. |
| `AcquireXmlWriterForFixedPage` | method | abstract `()` → `XmlWriter` | Gives the writer for one page. |
| `ReleaseXmlWriterForFixedPage` | method | abstract `()` → `void` | Ends that part. |
| `AcquireXmlWriterForPage` | method | abstract `()` → `XmlWriter` | Gives the writer for the page content. |
| `AcquireXmlWriterForResourceDictionary` | method | abstract `()` → `XmlWriter` | Gives the writer for a resource dictionary. |

**Where the resources go**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AcquireResourceStreamForXpsFont` | method | abstract `()` → `XpsResourceStream`<br>abstract `(string resourceId)` → `XpsResourceStream` | Gives a stream for a font. |
| `ReleaseResourceStreamForXpsFont` | method | abstract `()` → `void`<br>abstract `(string resourceId)` → `void` | Ends a font stream. |
| `AcquireResourceStreamForXpsImage` | method | abstract `(string resourceId)` → `XpsResourceStream` | Gives a stream for a picture. |
| `ReleaseResourceStreamForXpsImage` | method | abstract `()` → `void` | Ends a picture stream. |
| `AcquireResourceStreamForXpsColorContext` | method | abstract `(string resourceId)` → `XpsResourceStream` | Gives a stream for a color profile. |
| `ReleaseResourceStreamForXpsColorContext` | method | abstract `()` → `void` | Ends that stream. |
| `AcquireResourceStreamForXpsResourceDictionary` | method | abstract `(string resourceId)` → `XpsResourceStream` | Gives a stream for a resource dictionary. |
| `ReleaseResourceStreamForXpsResourceDictionary` | method | abstract `()` → `void` | Ends that stream. |

**Links, tickets and relationships**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AcquireStreamForLinkTargets` | method | abstract `()` → `IList<string>` | Gives the list that collects the link target names of a page. |
| `PersistPrintTicket` | method | abstract `(PrintTicket printTicket)` → `void` | Stores a print ticket with the current part. |
| `PreCommitCurrentPage` | method | abstract `()` → `void` | Finishes work before a page is saved. |
| `CurrentFixedDocumentUri` | property | abstract `Uri`, get | The address of the current document. |
| `CurrentFixedPageUri` | property | abstract `Uri`, get | The address of the current page. |
| `RelateResourceToCurrentPage` | method | abstract `(Uri targetUri, string relationshipName)` → `void` | Links a resource to the current page. |
| `RelateRestrictedFontToCurrentDocument` | method | abstract `(Uri targetUri)` → `void` | Links a restricted font to the current document. |

</details>

### Events and options

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XpsSerializationPrintTicketRequiredEventArgs` | class | Asks you for the print ticket of a part. | `PrintTicketLevel`, `Sequence`, `PrintTicket` |
| `XpsSerializationPrintTicketRequiredEventHandler` | delegate | Handles that request. | Takes the sender and the event arguments |
| `XpsSerializationProgressChangedEventArgs` | class | Reports progress while writing. | `PageNumber`, `WritingLevel`, `ProgressPercentage` |
| `XpsSerializationProgressChangedEventHandler` | delegate | Handles a progress report. | Takes the sender and the event arguments |
| `XpsSerializationCompletedEventArgs` | class | Reports that an asynchronous save finished. | `Cancelled`, `Error` |
| `XpsSerializationCompletedEventHandler` | delegate | Handles the finished report. | Takes the sender and the event arguments |
| `PrintTicketLevel` | enum | The part a print ticket belongs to. | Values: `None`, `FixedDocumentSequencePrintTicket`, `FixedDocumentPrintTicket`, `FixedPagePrintTicket` |
| `XpsWritingProgressChangeLevel` | enum | The size of the step a progress report covers. | Values: `None`, `FixedDocumentSequenceWritingProgress`, `FixedDocumentWritingProgress`, `FixedPageWritingProgress` |
| `FontSubsetterCommitPolicies` | enum | When font subsets are saved. | Values: `None`, `CommitPerPage`, `CommitPerDocument`, `CommitEntireSequence` |
| `XpsResourceSharing` | enum | Whether pages share one copy of a resource. | Values: `ShareResources`, `NoResourceSharing` |
| `SerializationState` | enum | Whether serialization continues or stops. | Values: `Normal`, `Stop` |

## Errors

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `XpsException` | class | The base of XPS errors. | `Message` |
| `XpsPackagingException` | class | The package or one of its parts is wrong. | `Message` |
| `XpsSerializationException` | class | Saving objects failed. | `Message` |
| `XpsWriterException` | class | A writer was used in the wrong order or state. | `Message` |

`XpsWriterException` does not derive from `XpsException`. Catch it separately.

## See also

- [Fixed documents and XPS](../documents/fixed-documents-and-xps.md)
- [Printing](../documents/printing.md)
- [System.Printing](system-printing.md)
