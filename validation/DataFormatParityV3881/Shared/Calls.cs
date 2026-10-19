// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows;

namespace DataFormatParityV3881.Caller;

#nullable disable annotations

/// <summary>Exercises the complete public compile-time surface through ordinary consumer calls.</summary>
[SuppressMessage(
    "Style",
    "SST1449",
    Justification = "This standalone caller emits its deterministic observation to standard output.")]
public static class Calls
{
    /// <summary>Runs the shared caller and fails closed if its observation vector changes.</summary>
    /// <returns>Zero when construction, values, and reference identity match the contract.</returns>
    public static int Main()
    {
        var observations = Exercise();
        if (observations is not
            [DataFormat minimum, string minimumName, int minimumId, string maximumName, int maximumId, bool preservesIdentity] ||
            !ReferenceEquals(minimum.Name, minimumName) ||
            minimumId != int.MinValue ||
            maximumName != " " ||
            maximumId != int.MaxValue ||
            !preservesIdentity)
        {
            return 1;
        }

        Console.WriteLine(FormattableString.Invariant($"{minimumName}\t{minimumId}\t{maximumName}\t{maximumId}\t{preservesIdentity}"));
        return 0;
    }

    /// <summary>Constructs and reads the canonical passive carrier.</summary>
    /// <returns>A stable observation vector.</returns>
    public static object[] Exercise()
    {
        var name = new string(['c', 'u', 's', 't', 'o', 'm']);
        var minimum = new DataFormat(name, int.MinValue);
        var maximum = new DataFormat(" ", int.MaxValue);
        return [minimum, minimum.Name, minimum.Id, maximum.Name, maximum.Id, ReferenceEquals(name, minimum.Name)];
    }
}

#nullable restore annotations
