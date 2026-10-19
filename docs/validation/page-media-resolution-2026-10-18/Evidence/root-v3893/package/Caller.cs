// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors license this file under the MIT license.
using System.Globalization;
using System.Printing;
using System.Text.Json;

namespace ReachPrintValueCarriersParityV3726.Caller;

/// <summary>Exercises every public page-carrier constructor and getter through typed call sites.</summary>
public static class Program
{
    /// <summary>Runs the bounded public caller.</summary>
    /// <returns>Zero when every typed observation has the expected value.</returns>
    public static int Main()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            var named = new PageMediaSize(PageMediaSizeName.ISOA4);
            var dimensions = new PageMediaSize(816d, 1056d);
            var completeMedia = new PageMediaSize(PageMediaSizeName.NorthAmericaLetter, 816d, 1056d);
            var numeric = new PageResolution(600, 1200);
            var qualitative = new PageResolution(PageQualitativeResolution.Draft);
            var completeResolution = new PageResolution(600, 1200, PageQualitativeResolution.High);

            Require(named.PageMediaSizeName == PageMediaSizeName.ISOA4 && named.Width is null && named.Height is null);
            Require(dimensions.PageMediaSizeName is null && dimensions.Width == 816d && dimensions.Height == 1056d);
            Require(completeMedia.PageMediaSizeName == PageMediaSizeName.NorthAmericaLetter && completeMedia.Width == 816d && completeMedia.Height == 1056d);
            Require(numeric.X == 600 && numeric.Y == 1200 && numeric.QualitativeResolution is null);
            Require(qualitative.X is null && qualitative.Y is null && qualitative.QualitativeResolution == PageQualitativeResolution.Draft);
            Require(completeResolution.X == 600 && completeResolution.Y == 1200 && completeResolution.QualitativeResolution == PageQualitativeResolution.High);
            Require(named.ToString() == "ISOA4 (Null x Null)");
            Require(numeric.ToString() == "600 x 1200 (QualitativeResolution: Null)");

            var owner = typeof(PageMediaSize).Assembly;
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                passed = true,
                owner = owner.FullName,
                path = owner.Location,
                mvid = owner.ManifestModule.ModuleVersionId,
                constructors = 6,
                getters = 6,
                toStringCalls = 2,
            }));
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("The typed page-carrier caller observed an unexpected value.");
        }
    }
}
