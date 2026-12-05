# Rights management

RPF implements `System.Security.RightsManagement` and the rights managed `EncryptedPackageEnvelope` of `System.IO.Packaging`.
The rights management service itself exists only on Windows, as the AD RMS client `msdrm.dll`.
Every operation that needs the service goes through one internal interface, `IRightsManagementClient`
(`src/RPF.WindowsBase/RightsManagement/IRightsManagementClient.cs`).

## Where the service comes from

| System | Client | Result |
| --- | --- | --- |
| Windows with `msdrm.dll` | `MsDrmClient`, which calls the `DRM*` functions of `msdrm.dll` through source-generated interop (`Native/NativeMethods.cs`) | The public types work as in WPF. |
| Windows without `msdrm.dll`, Linux, macOS | `UnavailableRightsManagementClient` | Members that need the service throw `PlatformNotSupportedException`; the message names the operation and Windows. |

`RightsManagementPlatform.GetClient(operation)` picks the client. Tests replace it with an in-memory fake through
`RightsManagementPlatform.ClientOverride`; production code never sets it.

## Public types

- `SecureEnvironment.Create`, `IsUserActivated`, `RemoveActivatedUser`, `GetActivatedUsers` open sessions through the client.
  The activation overload activates the machine and the user and tries to acquire the client licensor certificate.
- `UnsignedPublishLicense.Sign` hands the grants, names, referral information and application data of the license to the session.
  The constructor that takes a template and `ToString` read and write the XrML template.
- `PublishLicense` and `UseLicense` parse a serialized license through the client; `AcquireUseLicense`, `AcquireUseLicenseNoUI`
  and `UseLicense.Bind` run on the session of the secure environment.
- `CryptoProvider` encrypts and decrypts through the coder of the bound license (`DRMEncrypt`, `DRMDecrypt`) with AES blocks of 16 bytes.
  `Encrypt` needs an Edit or Owner right, and `Decrypt` needs any bound right.
- `DrmCallbackHandler` receives the status callbacks of the asynchronous `DRM*` calls. The callback is an unmanaged-callers-only
  function, so no delegate is marshalled.

Native structures are `DrmSystemTime`, `DrmBoundLicenseParams` and `DrmActivationServerInfo` (one file each under `Native/`).
Failures of `msdrm.dll` become `RightsManagementException` with the matching `RightsManagementFailureCode`.

## Envelope format

`EncryptedPackageEnvelope.Create` and `CreateFromPackage` (four overloads) write a compound file with these parts.

- `\u0006DataSpaces/Version`, `DataSpaceMap` (maps the stream `EncryptedPackage` to the data space `RMEncryptionNoCompression`),
  `DataSpaceInfo/RMEncryptionNoCompression` (the transform `EncryptionTransform`).
- `\u0006DataSpaces/TransformInfo/EncryptionTransform/\u0006Primary`: the transform class `{C73DFACD-061F-43B0-8B64-0C620D2A8B50}`,
  followed by a version header for the feature `Microsoft.Metadata.DRMTransform` (1.0) and the publish license record: the header length
  (4 plus any extra header bytes, at most 4096), the extra bytes, then the UTF-8 license with a length prefix, padded to four bytes.
- `EUL-<base 32 of a guid>` streams in the same storage, one per user: the header length, the length-prefixed UTF-8 Base64 of the
  UTF-16 text `Type:name`, then the length-prefixed UTF-8 use license, all padded to four bytes.
- `EncryptedPackage`: an 8 byte little-endian length of the clear text, then the encrypted blocks.
  `RightsManagementEncryptedStream` decrypts and encrypts a window of blocks at a time (`CanMergeBlocks` is required).

`RightsManagementInformation.SavePublishLicense`, `SaveUseLicense`, `LoadUseLicense`, `DeleteUseLicense` and `GetEmbeddedUseLicenses`
use these layouts. `SaveUseLicense` removes the earlier licenses of the user and accepts only Windows and Passport users.
Once the package stream is open, the publish license and the crypto provider cannot change (`InvalidOperationException`).

To read an envelope, set `RightsManagementInformation.CryptoProvider` and call `GetPackage`. Without a crypto provider `GetPackage` fails as before.

## Selecting a signing certificate

On Windows, `SignatureCertificateSelector` shows the certificate dialog of the system (`X509Certificate2UI`, which calls
`CryptUIDlgSelectCertificateFromStore` in `cryptui.dll`) over the certificates of the current user that are valid, can sign and have a private key.
Other systems need `CertificateSelector` to be set.

## Summary information strings

An envelope's package properties keep their strings in the OLE property sets. A code page 1200 string is read through the system ANSI code page
(the code page 1252 on Linux and macOS). A string whose text needs the best-fit mapping to reach that code page is converted on Windows with
`WideCharToMultiByte` (`kernel32.dll`) and on other systems with the code page tables of the runtime (`System.Text.Encoding.CodePages`, part of
the shared framework and free of reflection), whose best-fit mapping comes from the Windows tables. A character with no best fit (the system
would use its default character) and a surrogate still throw `NotSupportedException`, as do malformed serialized values: which error the
system property storage reports for them is not known.

The code page for the conversion is the system ANSI code page on every Windows code page, where the writes were restricted to 1252 before; that
is not verified against the system on a code page other than 1252.

Changing a property appends a new section to the stream, and a change that keeps the size of a value overwrites it in place. When an appended
section would take the stream beyond 16 MiB, the stream is rewritten with the sections the descriptors refer to laid out one after the other, the
replaced section and the unreferenced bytes dropped, as the system does when it rewrites a property set. A stream whose sections alone exceed
16 MiB still throws `NotSupportedException` before the storage is changed.

Verified on Linux. Not verified on Windows or macOS.
