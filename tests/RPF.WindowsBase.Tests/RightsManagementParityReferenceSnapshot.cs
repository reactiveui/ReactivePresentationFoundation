// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

// Generated from microsoft.windowsdesktop.app.ref 10.0.13, ref/net10.0/WindowsBase.dll, with a metadata-only dump of each class.
/// <summary>Stores the member signatures that the WindowsBase reference assembly declares for the System.Security.RightsManagement classes.</summary>
internal static class RightsManagementParityReferenceSnapshot
{
    /// <summary>The GetHashCode override that ContentUser, LocalizedNameDescriptionPair and UseLicense declare.</summary>
    private const string GetHashCodeSignature = "METHOD public override System.Int32 GetHashCode()";

    /// <summary>The ToString override that PublishLicense, UnsignedPublishLicense and UseLicense declare.</summary>
    private const string ToStringSignature = "METHOD public override System.String ToString()";

    /// <summary>Gets the reference members, one section per class, each section starting with the full type name in brackets.</summary>
    internal static IReadOnlyList<string> Members { get; } =
    [
        "[System.Security.RightsManagement.ContentGrant]",
        "CTOR public (System.Security.RightsManagement.ContentUser user, System.Security.RightsManagement.ContentRight right)",
        "CTOR public (System.Security.RightsManagement.ContentUser user, "
            + "System.Security.RightsManagement.ContentRight right, System.DateTime validFrom, System.DateTime validUntil)",
        "PROP System.Security.RightsManagement.ContentRight Right get=public set=none",
        "PROP System.Security.RightsManagement.ContentUser User get=public set=none",
        "PROP System.DateTime ValidFrom get=public set=none",
        "PROP System.DateTime ValidUntil get=public set=none",
        "[System.Security.RightsManagement.ContentUser]",
        "CTOR public (System.String name, System.Security.RightsManagement.AuthenticationType authenticationType)",
        "PROP System.Security.RightsManagement.ContentUser AnyoneUser get=public set=none static",
        "PROP System.Security.RightsManagement.AuthenticationType AuthenticationType get=public set=none",
        "PROP System.String Name get=public set=none",
        "PROP System.Security.RightsManagement.ContentUser OwnerUser get=public set=none static",
        "METHOD public override System.Boolean Equals(System.Object obj)",
        GetHashCodeSignature,
        "METHOD public System.Boolean IsAuthenticated()",
        "[System.Security.RightsManagement.CryptoProvider]",
        "PROP System.Int32 BlockSize get=public set=none",
        "PROP System.Collections.ObjectModel.ReadOnlyCollection<System.Security.RightsManagement.ContentGrant> BoundGrants get=public set=none",
        "PROP System.Boolean CanDecrypt get=public set=none",
        "PROP System.Boolean CanEncrypt get=public set=none",
        "PROP System.Boolean CanMergeBlocks get=public set=none",
        "METHOD public System.Byte[] Decrypt(System.Byte[] cryptoText)",
        "METHOD public System.Void Dispose()",
        "METHOD protected virtual System.Void Dispose(System.Boolean disposing)",
        "METHOD public System.Byte[] Encrypt(System.Byte[] clearText)",
        "METHOD protected override System.Void Finalize()",
        "[System.Security.RightsManagement.LocalizedNameDescriptionPair]",
        "CTOR public (System.String name, System.String description)",
        "PROP System.String Description get=public set=none",
        "PROP System.String Name get=public set=none",
        "METHOD public override System.Boolean Equals(System.Object obj)",
        GetHashCodeSignature,
        "[System.Security.RightsManagement.PublishLicense]",
        "CTOR public (System.String signedPublishLicense)",
        "PROP System.Guid ContentId get=public set=none",
        "PROP System.String ReferralInfoName get=public set=none",
        "PROP System.Uri ReferralInfoUri get=public set=none",
        "PROP System.Uri UseLicenseAcquisitionUrl get=public set=none",
        "METHOD public System.Security.RightsManagement.UseLicense AcquireUseLicense(System.Security.RightsManagement.SecureEnvironment secureEnvironment)",
        "METHOD public System.Security.RightsManagement.UseLicense AcquireUseLicenseNoUI(System.Security.RightsManagement.SecureEnvironment secureEnvironment)",
        "METHOD public System.Security.RightsManagement.UnsignedPublishLicense "
            + "DecryptUnsignedPublishLicense(System.Security.RightsManagement.CryptoProvider cryptoProvider)",
        ToStringSignature,
        "[System.Security.RightsManagement.RightsManagementException]",
        "CTOR public ()",
        "CTOR protected (System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)",
        "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode)",
        "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode, System.Exception innerException)",
        "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode, System.String message)",
        "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode, System.String message, System.Exception innerException)",
        "CTOR public (System.String message)",
        "CTOR public (System.String message, System.Exception innerException)",
        "PROP System.Security.RightsManagement.RightsManagementFailureCode FailureCode get=public set=none",
        "METHOD public override System.Void GetObjectData(System.Runtime.Serialization.SerializationInfo "
            + "info, System.Runtime.Serialization.StreamingContext context)",
        "[System.Security.RightsManagement.SecureEnvironment]",
        "PROP System.String ApplicationManifest get=public set=none",
        "PROP System.Security.RightsManagement.ContentUser User get=public set=none",
        "METHOD public static System.Security.RightsManagement.SecureEnvironment Create(System.String applicationManifest, "
            + "System.Security.RightsManagement.AuthenticationType authentication, System.Security.RightsManagement.UserActivationMode userActivationMode)",
        "METHOD public static System.Security.RightsManagement.SecureEnvironment "
            + "Create(System.String applicationManifest, System.Security.RightsManagement.ContentUser user)",
        "METHOD public System.Void Dispose()",
        "METHOD protected virtual System.Void Dispose(System.Boolean disposing)",
        "METHOD public static System.Collections.ObjectModel.ReadOnlyCollection<System.Security.RightsManagement.ContentUser> GetActivatedUsers()",
        "METHOD public static System.Boolean IsUserActivated(System.Security.RightsManagement.ContentUser user)",
        "METHOD public static System.Void RemoveActivatedUser(System.Security.RightsManagement.ContentUser user)",
        "[System.Security.RightsManagement.UnsignedPublishLicense]",
        "CTOR public ()",
        "CTOR public (System.String publishLicenseTemplate)",
        "PROP System.Guid ContentId get=public set=public",
        "PROP System.Collections.Generic.ICollection<System.Security.RightsManagement.ContentGrant> Grants get=public set=none",
        "PROP System.Collections.Generic.IDictionary<System.Int32,System.Security.RightsManagement.LocalizedNameDescriptionPair> "
            + "LocalizedNameDescriptionDictionary get=public set=none",
        "PROP System.Security.RightsManagement.ContentUser Owner get=public set=public",
        "PROP System.String ReferralInfoName get=public set=public",
        "PROP System.Uri ReferralInfoUri get=public set=public",
        "METHOD public System.Security.RightsManagement.PublishLicense Sign(System.Security.RightsManagement.SecureEnvironment "
            + "secureEnvironment, out System.Security.RightsManagement.UseLicense authorUseLicense)",
        ToStringSignature,
        "[System.Security.RightsManagement.UseLicense]",
        "CTOR public (System.String useLicense)",
        "PROP System.Collections.Generic.IDictionary<System.String,System.String> ApplicationData get=public set=none",
        "PROP System.Guid ContentId get=public set=none",
        "PROP System.Security.RightsManagement.ContentUser Owner get=public set=none",
        "METHOD public System.Security.RightsManagement.CryptoProvider Bind(System.Security.RightsManagement.SecureEnvironment secureEnvironment)",
        "METHOD public override System.Boolean Equals(System.Object x)",
        GetHashCodeSignature,
        ToStringSignature,
    ];
}
