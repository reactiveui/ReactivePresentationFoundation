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

## Files and streams of an envelope

`EncryptedPackageEnvelope.Create` and `CreateFromPackage` check their arguments in the order of WPF: the file name (`ArgumentNullException`), the licenses,
then the empty path (`ArgumentException`); the stream overloads check the licenses, then that the stream is readable, that it is writable (the
read-only error message of the container) and that it is seekable. `Open` and `IsEncryptedPackageEnvelope` translate a missing directory,
a missing file, a refused access, a file held without sharing and a file that is not a compound file into the `IOException` that the system structured
storage raises (HRESULTs `0x80030003`, `0x80030005`, `0x80030020` and `0x80030050`). `Create` opens the file with `FileMode.Create` and `FileShare.None`,
so a file that another handle holds reports the share violation.

Using an envelope read-only, or changing nothing before the flush, close or dispose, does not rewrite the file: the container writes only when
there are pending changes. A commit writes the new image beside the file (in the directory the file or its symbolic link points to), gives it the Unix permissions
of the replaced file and renames it over the file. On Linux and macOS the image is opened with the share of the container and that handle becomes the container handle, so the exclusive share
is held across the rename and no other opener can take the file in between; on Windows the old handle is closed, the file is replaced and the container
reopens it (a sharing violation of the reopen raises the `ContainerReopenFailed` error and leaves the new file in place), because a file that is open
without delete sharing cannot be replaced. The Windows sequence is written and compiled but has not run on Windows.

Verified on Linux. Not verified on Windows or macOS.

## Verification on Windows

`RightsNativeTests` (tests/RPF.Platform.Windows.Tests) runs the scenario of `RightsScenarios` against the real `msdrm.dll` and compares it with the lines that genuine WPF 11 wrote on Windows 11 for the same source. It covers the parts that need no licensing server: users, grants, name pairs, the XrML template of an unsigned license, `SecureEnvironment` queries on a machine with no activated user, the failure of `Create` for a user that is not activated, and the failures of parsing invalid licenses. Signing, binding, encryption and the envelope need an activated machine and an AD RMS server and are not verified.

`msdrm.dll` terminates a process whose executable is an unsigned application host (exit code 127 at `DRMIsActivated`); genuine WPF behaves the same. The test therefore runs the scenario in a child process started as `dotnet <assembly>`.
