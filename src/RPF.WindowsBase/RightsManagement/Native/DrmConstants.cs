// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The names and values that the AD RMS client defines.</summary>
internal static class DrmConstants
{
    /// <summary>The callback version.</summary>
    internal const uint CallbackVersion = 1;

    /// <summary>The success code that reports a finished asynchronous operation (<c>S_DRM_COMPLETED</c>).</summary>
    internal const int CompletedStatus = 0x0004CF04;

    /// <summary>The name of the client library.</summary>
    internal const string LibraryName = "msdrm.dll";

    /// <summary>The AES key type name.</summary>
    internal const string AlgorithmAes = "AES";

    /// <summary>The query for the object name.</summary>
    internal const string QueryName = "name";

    /// <summary>The query for the block size of a coder.</summary>
    internal const string QueryBlockSize = "block-size";

    /// <summary>The query for the address value of a distribution point.</summary>
    internal const string QueryAddressValue = "address-value";

    /// <summary>The query for application data names.</summary>
    internal const string QueryAppDataName = "appdata-name";

    /// <summary>The query for application data values.</summary>
    internal const string QueryAppDataValue = "appdata-value";

    /// <summary>The query for condition lists.</summary>
    internal const string QueryConditionList = "condition-list";

    /// <summary>The query for distribution points.</summary>
    internal const string QueryDistributionPoint = "distribution-point";

    /// <summary>The query for the object type.</summary>
    internal const string QueryObjectType = "object-type";

    /// <summary>The query for the start of a time range.</summary>
    internal const string QueryFromTime = "from-time";

    /// <summary>The query for identifier types.</summary>
    internal const string QueryIdType = "id-type";

    /// <summary>The query for identifier values.</summary>
    internal const string QueryIdValue = "id-value";

    /// <summary>The query for the issued principal.</summary>
    internal const string QueryIssuedPrincipal = "issued-principal";

    /// <summary>The query for the issue time.</summary>
    internal const string QueryIssuedTime = "issued-time";

    /// <summary>The query for time range conditions.</summary>
    internal const string QueryRangeTimeCondition = "rangetime-condition";

    /// <summary>The query for rights.</summary>
    internal const string QueryRight = "right";

    /// <summary>The query for rights groups.</summary>
    internal const string QueryRightsGroup = "rights-group";

    /// <summary>The query for the end of a time range.</summary>
    internal const string QueryUntilTime = "until-time";

    /// <summary>The query for the work item.</summary>
    internal const string QueryWork = "work";

    /// <summary>The identifier type of content identifiers.</summary>
    internal const string ContentIdType = "MS-GUID";

    /// <summary>The identifier type that stands for a user of unspecified authentication.</summary>
    internal const string UnspecifiedAuthenticationType = "Unspecified";

    /// <summary>The distribution point type of the license acquisition URL.</summary>
    internal const string DistributionPointLicenseAcquisition = "License-Acquisition-URL";

    /// <summary>The distribution point type of the referral information.</summary>
    internal const string DistributionPointReferralInfo = "Referral-Info";

    /// <summary>The user name of the default user that carries machine activation.</summary>
    internal const string DefaultUserName = "DefaultUser@DefaultDomain.DefaultCom";

    /// <summary>The registry key below <c>HKEY_LOCAL_MACHINE</c> that holds the Passport certification URL.</summary>
    internal const string PassportActivationRegistryKey = @"Software\Microsoft\MSDRM\ServiceLocation\PassportActivation";
}
