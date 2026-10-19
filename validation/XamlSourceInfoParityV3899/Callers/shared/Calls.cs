// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;

namespace XamlSourceInfoParityV3899.Consumer;

/// <summary>Exercises the complete public carrier contract through ordinary consumer calls.</summary>
public static class Calls
{
    /// <summary>The null-carrier line number.</summary>
    private const int NullLineNumber = -1;

    /// <summary>The null-carrier line position.</summary>
    private const int NullLinePosition = -2;

    /// <summary>The initial carrier failure code.</summary>
    private const int ValueFailure = 1;

    /// <summary>The null carrier failure code.</summary>
    private const int NullValueFailure = 2;

    /// <summary>Returns zero only when URI identity, null acceptance, and signed boundaries are exact.</summary>
    /// <returns>A stable process exit code.</returns>
    public static int Exercise()
    {
        var source = new Uri("views/caller.xaml", UriKind.Relative);
        var value = new XamlSourceInfo(source, int.MinValue, int.MaxValue);
        if (!ReferenceEquals(value.SourceUri, source) ||
            value.LineNumber != int.MinValue ||
            value.LinePosition != int.MaxValue)
        {
            return ValueFailure;
        }

        var nullValue = new XamlSourceInfo(null!, NullLineNumber, NullLinePosition);
        return nullValue.SourceUri is null &&
            nullValue.LineNumber == NullLineNumber &&
            nullValue.LinePosition == NullLinePosition ? 0 : NullValueFailure;
    }
}
