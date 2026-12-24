# WindowsBase: rights management members

[Docs](../README.md) > [API reference](README.md) > WindowsBase rights management members

These are the full member lists for the [rights management types](windows-base.md#rights-management-systemsecurityrightsmanagement). For members that follow a naming pattern, see [member conventions](member-conventions.md).

> [!IMPORTANT]
> **Limit: Windows only.** On Linux and macOS, operations that need the service throw `PlatformNotSupportedException`.

## Members by type

<details>
<summary><code>ContentUser</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AuthenticationType` | property | `AuthenticationType (get only)` | How the user proves who they are. |
| `Name` | property | `string (get only)` | The email address of the user. |
| `AnyoneUser` | static property | `ContentUser (get only)` | The built-in user that means everyone. The default name is `Anyone`, with internal sign-in. |
| `OwnerUser` | static property | `ContentUser (get only)` | The built-in user that means the owner. The default name is `Owner`, with internal sign-in. |
| `IsAuthenticated` | method | `() → bool` | `true` when the user is activated on this computer. It returns `false` for other sign-in types. Without the Windows client it throws `PlatformNotSupportedException`. A client failure throws `RightsManagementException`. |

</details>

<details>
<summary><code>CryptoProvider</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BlockSize` | property | `int (get only)` | The cipher block size. It throws `PlatformNotSupportedException` without the service and `ObjectDisposedException` after `Dispose`. |
| `BoundGrants` | property | `ReadOnlyCollection<ContentGrant> (get only)` | The rights the user holds. After `Dispose` it throws `ObjectDisposedException`. |
| `CanDecrypt` | property | `bool (get only)` | `true` when the user may decrypt. After `Dispose` it throws `ObjectDisposedException`. Without the service it throws `PlatformNotSupportedException`. |
| `CanEncrypt` | property | `bool (get only)` | `true` when the user may encrypt. It needs Edit or Owner. After `Dispose` it throws `ObjectDisposedException`. Without the service it throws `PlatformNotSupportedException`. |
| `CanMergeBlocks` | property | `bool (get only)` | `true` when one call may span several blocks. After `Dispose` it throws `ObjectDisposedException`. Without the service it throws `PlatformNotSupportedException`. |
| `Decrypt` | method | `(byte[] cryptoText) → byte[]` | Decrypts bytes. After `Dispose` it throws `ObjectDisposedException`. A `null` argument throws `ArgumentNullException`. Without the service it throws `PlatformNotSupportedException`. A service failure throws `RightsManagementException`. |
| `Dispose` | method | `() → void`<br>`(bool disposing) → void` | Releases the licenses. |
| `Encrypt` | method | `(byte[] clearText) → byte[]` | Encrypts bytes. After `Dispose` it throws `ObjectDisposedException`. A `null` argument throws `ArgumentNullException`. Without the service it throws `PlatformNotSupportedException`. A service failure throws `RightsManagementException`. |

</details>

<details>
<summary><code>ContentGrant</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ContentGrant` | constructor | `(ContentUser user, ContentRight right)`<br>`(ContentUser user, ContentRight right, DateTime validFrom, DateTime validUntil)` | Grants a right to a user. Throws `ArgumentOutOfRangeException` for a right that cannot be granted, or a start date after the end date. |

</details>

<details>
<summary><code>PublishLicense</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ContentId` | property | `Guid (get only)` | The id that links the license to its document. |
| `ReferralInfoName` | property | `string (get only)` | A contact name set by the publisher. |
| `ReferralInfoUri` | property | `Uri (get only)` | A contact address, often a `mailto:` link. |
| `UseLicenseAcquisitionUrl` | property | `Uri (get only)` | Where use licenses are requested. |
| `AcquireUseLicense` | method | `(SecureEnvironment secureEnvironment) → UseLicense` | Gets a use license. It may show a Windows sign-in box. After `Dispose` it throws `ObjectDisposedException`. A `null` argument throws `ArgumentNullException`. A service failure throws `RightsManagementException`. |
| `AcquireUseLicenseNoUI` | method | `(SecureEnvironment secureEnvironment) → UseLicense` | Gets a use license without a sign-in box. After `Dispose` it throws `ObjectDisposedException`. A `null` argument throws `ArgumentNullException`. A service failure throws `RightsManagementException`. |
| `DecryptUnsignedPublishLicense` | method | `(CryptoProvider cryptoProvider) → UnsignedPublishLicense` | Returns the editable rights inside the license. After `Dispose` it throws `ObjectDisposedException`. A `null` argument throws `ArgumentNullException`. A service failure throws `RightsManagementException`. Without the service it throws `PlatformNotSupportedException`. |

</details>

<details>
<summary><code>SecureEnvironment</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ApplicationManifest` | property | `string (get only)` | The manifest given to `Create`. After `Dispose` it throws `ObjectDisposedException`. |
| `User` | property | `ContentUser (get only)` | The signed-in user. After `Dispose` it throws `ObjectDisposedException`. |
| `Dispose` | method | `() → void`<br>`(bool disposing) → void` | Ends the session. |
| `Create` | static method | `(string applicationManifest, ContentUser user) → SecureEnvironment`<br>`(string applicationManifest, AuthenticationType authentication, UserActivationMode userActivationMode) → SecureEnvironment` | Opens a session. It throws `RightsManagementException` on failure. It throws `ArgumentNullException` for `null`, and `ArgumentOutOfRangeException` for a sign-in type it cannot use. Off Windows it throws `PlatformNotSupportedException`. |
| `GetActivatedUsers` | static method | `() → ReadOnlyCollection<ContentUser>` | Lists the users activated on this computer. Off Windows it throws `PlatformNotSupportedException`. |
| `IsUserActivated` | static method | `(ContentUser user) → bool` | `true` when a user is activated. It throws `ArgumentNullException` for `null`, and `ArgumentOutOfRangeException` for a sign-in type it cannot use. Off Windows it throws `PlatformNotSupportedException`. |
| `RemoveActivatedUser` | static method | `(ContentUser user) → void` | Removes a user's activation. It throws `ArgumentNullException` for `null`, and `ArgumentOutOfRangeException` for a sign-in type it cannot use. Off Windows it throws `PlatformNotSupportedException`. |

</details>

<details>
<summary><code>UnsignedPublishLicense</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ContentId` | property | `Guid` | The document id. The default is a new `Guid`. |
| `Grants` | property | `ICollection<ContentGrant> (get only)` | The rights to give. It starts empty. The default is an empty collection. |
| `LocalizedNameDescriptionDictionary` | property | `IDictionary<int, LocalizedNameDescriptionPair> (get only)` | Names and descriptions per language id. |
| `Owner` | property | `ContentUser` | The owning user. |
| `ReferralInfoName` | property | `string` | A contact name. |
| `ReferralInfoUri` | property | `Uri` | A contact address. |
| `Sign` | method | `(SecureEnvironment secureEnvironment, out UseLicense authorUseLicense) → PublishLicense` | Signs the license and returns it with the author's use license. After `Dispose` it throws `ObjectDisposedException`. A `null` argument throws `ArgumentNullException`. A service failure throws `RightsManagementException`. |

</details>

<details>
<summary><code>RightsManagementFailureCode</code> members</summary>

| Value | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Success` | value | `0` | The call worked. |
| `InvalidLicense` | value | `-2147168512` | The license is not valid. |
| `InfoNotInLicense` | value | `-2147168511` | The license lacks the requested item. |
| `InvalidLicenseSignature` | value | `-2147168510` | The license signature is wrong. |
| `EncryptionNotPermitted` | value | `-2147168508` | The user may not encrypt. |
| `RightNotGranted` | value | `-2147168507` | The user does not have the right. |
| `InvalidVersion` | value | `-2147168506` | The version is not valid. |
| `InvalidEncodingType` | value | `-2147168505` | The encoding type is not valid. |
| `InvalidNumericalValue` | value | `-2147168504` | A number is out of range. |
| `InvalidAlgorithmType` | value | `-2147168503` | The algorithm type is not valid. |
| `EnvironmentNotLoaded` | value | `-2147168502` | The secure environment is not loaded. |
| `EnvironmentCannotLoad` | value | `-2147168501` | The secure environment cannot load. |
| `TooManyLoadedEnvironments` | value | `-2147168500` | Too many environments are loaded. |
| `IncompatibleObjects` | value | `-2147168498` | Two objects cannot be used together. |
| `LibraryFail` | value | `-2147168497` | The client library failed. |
| `EnablingPrincipalFailure` | value | `-2147168496` | The signed-in identity could not be set up. |
| `InfoNotPresent` | value | `-2147168495` | The information is missing. |
| `BadGetInfoQuery` | value | `-2147168494` | The information request is wrong. |
| `KeyTypeUnsupported` | value | `-2147168493` | The key type is not supported. |
| `CryptoOperationUnsupported` | value | `-2147168492` | The operation is not supported. |
| `ClockRollbackDetected` | value | `-2147168491` | The computer clock was moved back. |
| `QueryReportsNoResults` | value | `-2147168490` | The search found nothing. |
| `UnexpectedException` | value | `-2147168489` | An unexpected error happened. |
| `BindValidityTimeViolated` | value | `-2147168488` | The license is not valid at this time. |
| `BrokenCertChain` | value | `-2147168487` | The certificate chain is broken. |
| `BindPolicyViolation` | value | `-2147168485` | A policy blocked the license binding. |
| `ManifestPolicyViolation` | value | `-2147183860` | The application manifest breaks a policy. |
| `BindRevokedLicense` | value | `-2147168484` | The license was revoked. |
| `BindRevokedIssuer` | value | `-2147168483` | The issuer was revoked. |
| `BindRevokedPrincipal` | value | `-2147168482` | The user was revoked. |
| `BindRevokedResource` | value | `-2147168481` | The resource was revoked. |
| `BindRevokedModule` | value | `-2147168480` | A program module was revoked. |
| `BindContentNotInEndUseLicense` | value | `-2147168479` | The use license does not cover this content. |
| `BindAccessPrincipalNotEnabling` | value | `-2147168478` | The signed-in identity does not unlock the content. |
| `BindAccessUnsatisfied` | value | `-2147168477` | The access rules are not met. |
| `BindIndicatedPrincipalMissing` | value | `-2147168476` | The named user is missing. |
| `BindMachineNotFoundInGroupIdentity` | value | `-2147168475` | This computer is not in the user's identity. |
| `LibraryUnsupportedPlugIn` | value | `-2147168474` | The library has an unsupported plug-in. |
| `BindRevocationListStale` | value | `-2147168473` | The revocation list is out of date. |
| `BindNoApplicableRevocationList` | value | `-2147168472` | No revocation list applies. |
| `InvalidHandle` | value | `-2147168468` | A handle is not valid. |
| `BindIntervalTimeViolated` | value | `-2147168465` | The use interval has passed. |
| `BindNoSatisfiedRightsGroup` | value | `-2147168464` | No rights group matches the user. |
| `BindSpecifiedWorkMissing` | value | `-2147168463` | The named item is missing. |
| `NoMoreData` | value | `-2147168461` | There is no more data. |
| `LicenseAcquisitionFailed` | value | `-2147168460` | The server did not give a license. |
| `IdMismatch` | value | `-2147168459` | Two ids do not match. |
| `TooManyCertificates` | value | `-2147168458` | There are too many certificates. |
| `NoDistributionPointUrlFound` | value | `-2147168457` | No server address was found. |
| `AlreadyInProgress` | value | `-2147168456` | The operation is already running. |
| `GroupIdentityNotSet` | value | `-2147168455` | The group identity is not set. |
| `RecordNotFound` | value | `-2147168454` | A record was not found. |
| `NoConnect` | value | `-2147168453` | The server cannot be reached. |
| `NoLicense` | value | `-2147168452` | There is no license. |
| `NeedsMachineActivation` | value | `-2147168451` | The computer must be activated first. |
| `NeedsGroupIdentityActivation` | value | `-2147168450` | The user must be activated first. |
| `ActivationFailed` | value | `-2147168448` | Activation failed. |
| `Aborted` | value | `-2147168447` | The operation was canceled. |
| `OutOfQuota` | value | `-2147168446` | A limit was reached. |
| `AuthenticationFailed` | value | `-2147168445` | Sign-in failed. |
| `ServerError` | value | `-2147168444` | The server reported an error. |
| `InstallationFailed` | value | `-2147168443` | Installation failed. |
| `HidCorrupted` | value | `-2147168442` | The hardware id data is damaged. |
| `InvalidServerResponse` | value | `-2147168441` | The server answer is not valid. |
| `ServiceNotFound` | value | `-2147168440` | The service was not found. |
| `UseDefault` | value | `-2147168439` | Use the default setting. |
| `ServerNotFound` | value | `-2147168438` | The server was not found. |
| `InvalidEmail` | value | `-2147168437` | The email address is not valid. |
| `ValidityTimeViolation` | value | `-2147168436` | The time limit is not met. |
| `OutdatedModule` | value | `-2147168435` | A program module is too old. |
| `ServiceMoved` | value | `-2147168421` | The service has moved. |
| `ServiceGone` | value | `-2147168420` | The service no longer exists. |
| `AdEntryNotFound` | value | `-2147168419` | No directory entry was found. |
| `NotAChain` | value | `-2147168418` | The certificates do not form a chain. |
| `RequestDenied` | value | `-2147168417` | The server refused the request. |
| `NotSet` | value | `-2147168434` | A value is not set. |
| `MetadataNotSet` | value | `-2147168433` | The metadata is not set. |
| `RevocationInfoNotSet` | value | `-2147168432` | The revocation data is not set. |
| `InvalidTimeInfo` | value | `-2147168431` | The time data is not valid. |
| `RightNotSet` | value | `-2147168430` | No right is set. |
| `LicenseBindingToWindowsIdentityFailed` | value | `-2147168429` | The license could not bind to the Windows account. |
| `InvalidIssuanceLicenseTemplate` | value | `-2147168428` | The license template is not valid. |
| `InvalidKeyLength` | value | `-2147168427` | The key length is not valid. |
| `ExpiredOfficialIssuanceLicenseTemplate` | value | `-2147168425` | The official template has expired. |
| `InvalidClientLicensorCertificate` | value | `-2147168424` | The client licensor certificate is not valid. |
| `HidInvalid` | value | `-2147168423` | The hardware id is not valid. |
| `EmailNotVerified` | value | `-2147168422` | The email address is not verified. |
| `DebuggerDetected` | value | `-2147168416` | A debugger was detected. |
| `InvalidLockboxType` | value | `-2147168400` | The lockbox type is not valid. |
| `InvalidLockboxPath` | value | `-2147168399` | The lockbox path is not valid. |
| `InvalidRegistryPath` | value | `-2147168398` | The registry path is not valid. |
| `NoAesCryptoProvider` | value | `-2147168397` | No AES provider is available. |
| `GlobalOptionAlreadySet` | value | `-2147168396` | The global option is already set. |
| `OwnerLicenseNotFound` | value | `-2147168395` | The owner license was not found. |

</details>

## See also

- [WindowsBase reference](windows-base.md)
- [Package file members](windows-base-packaging.md)
