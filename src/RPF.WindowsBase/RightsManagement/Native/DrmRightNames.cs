// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/ClientSession.cs.

using System.Globalization;
using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Maps <see cref="ContentRight"/> values to the right names of the AD RMS client and back.</summary>
internal static class DrmRightNames
{
    /// <summary>The right values, in the order of <see cref="Names"/>.</summary>
    private static readonly ContentRight[] Rights =
    [
        ContentRight.View,
        ContentRight.Edit,
        ContentRight.Print,
        ContentRight.Extract,
        ContentRight.ObjectModel,
        ContentRight.Owner,
        ContentRight.ViewRightsData,
        ContentRight.Forward,
        ContentRight.Reply,
        ContentRight.ReplyAll,
        ContentRight.Sign,
        ContentRight.DocumentEdit,
        ContentRight.Export,
    ];

    /// <summary>The names, in the order of <see cref="Rights"/>.</summary>
    private static readonly string[] Names =
    [
        "VIEW",
        "EDIT",
        "PRINT",
        "EXTRACT",
        "OBJMODEL",
        "OWNER",
        "VIEWRIGHTSDATA",
        "FORWARD",
        "REPLY",
        "REPLYALL",
        "SIGN",
        "DOCEDIT",
        "EXPORT",
    ];

    /// <summary>Finds the right that a name stands for.</summary>
    /// <param name="rightName">The name, in any case.</param>
    /// <returns>The right, or <see langword="null"/> when the name is not a known right.</returns>
    internal static ContentRight? GetRightFromString(string rightName)
    {
        var upper = rightName.ToUpper(CultureInfo.InvariantCulture);
        for (var i = 0; i < Names.Length; i++)
        {
            if (string.Equals(Names[i], upper, StringComparison.Ordinal))
            {
                return Rights[i];
            }
        }

        return null;
    }

    /// <summary>Finds the name of a right.</summary>
    /// <param name="right">The right.</param>
    /// <returns>The name that the AD RMS client uses.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="right"/> is not a defined right.</exception>
    internal static string GetStringFromRight(ContentRight right)
    {
        for (var i = 0; i < Rights.Length; i++)
        {
            if (Rights[i] == right)
            {
                return Names[i];
            }
        }

        throw new ArgumentOutOfRangeException(nameof(right));
    }
}
