// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks native WPF live350/live371 large-list sorting and block boundaries.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveLargeSortTests
{
    /// <summary>Checks unstable initial ties, dirty notification order, and duplicate occurrences.</summary>
    /// <param name="equalCount">The number of initially equal rows.</param>
    /// <param name="dirtyCount">The number of separately notified rows.</param>
    /// <param name="reverse">Whether notifications arrive in reverse order.</param>
    /// <param name="duplicate">Whether the first row occurs twice.</param>
    /// <param name="expectedInitial">The native initial occurrence order.</param>
    /// <param name="expectedOrder">The native final occurrence order.</param>
    /// <param name="expectedEvents">The native action, indices, and item sequence.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(100, 1, false, false, "x00,mid,e062,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e060,e061,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "mid,e062,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,x00,e058,e059,e060,e061,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "Move:0>60:x00")]
    [Arguments(100, 3, false, false, "x00,x01,x02,mid,e060,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e061,e062,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "mid,e060,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,x00,x01,x02,e056,e057,e058,e059,e061,e062,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "Move:0>60:x00|Move:0>60:x01|Move:0>60:x02")]
    [Arguments(100, 3, true, false, "x00,x01,x02,mid,e060,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e061,e062,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "mid,e060,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,x02,x01,x00,e056,e057,e058,e059,e061,e062,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "Move:2>60:x02|Move:1>60:x01|Move:0>60:x00")]
    [Arguments(100, 2, false, true, "x00,x01,x00,mid,e060,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e061,e062,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "mid,e060,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,x00,x00,x01,e056,e057,e058,e059,e061,e062,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099", "Move:0>60:x00|Move:1>60:x00|Move:0>60:x01")]
    [Arguments(350, 1, false, false, "x00,mid,e233,e232,e231,e230,e229,e228,e227,e226,e225,e224,e223,e222,e221,e220,e219,e218,e217,e216,e215,e214,e213,e212,e211,e210,e209,e208,e207,e206,e205,e204,e203,e202,e201,e200,e199,e198,e197,e196,e195,e194,e193,e192,e191,e190,e062,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e060,e061,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099,e100,e101,e102,e103,e104,e105,e106,e107,e108,e109,e110,e111,e112,e113,e114,e115,e116,e117,e118,e119,e120,e121,e122,e123,e124,e125,e234,e126,e127,e128,e129,e130,e131,e132,e133,e134,e135,e136,e137,e138,e139,e140,e141,e142,e143,e144,e145,e146,e147,e148,e149,e150,e151,e152,e153,e154,e155,e156,e157,e158,e159,e160,e161,e162,e163,e164,e165,e166,e167,e168,e169,e170,e171,e172,e173,e174,e175,e176,e177,e178,e179,e180,e181,e182,e183,e184,e185,e186,e187,e188,e189,e235,e236,e237,e238,e239,e240,e241,e242,e243,e244,e245,e246,e247,e248,e249,e250,e251,e252,e253,e318,e254,e255,e256,e257,e258,e259,e260,e261,e262,e263,e264,e265,e266,e267,e268,e269,e270,e271,e272,e273,e274,e275,e276,e277,e278,e279,e280,e281,e282,e283,e284,e285,e286,e287,e288,e289,e290,e291,e292,e293,e294,e295,e296,e297,e298,e299,e300,e301,e302,e303,e304,e305,e306,e307,e308,e309,e310,e311,e312,e313,e314,e315,e316,e317,e319,e320,e321,e322,e323,e324,e325,e326,e327,e328,e329,e330,e331,e332,e333,e334,e335,e336,e337,e338,e339,e340,e341,e342,e343,e344,e345,e346,e347,e348,e349", "mid,e233,e232,e231,e230,e229,e228,e227,e226,e225,e224,e223,e222,e221,e220,e219,e218,e217,e216,e215,e214,e213,e212,e211,e210,e209,e208,e207,e206,e205,e204,e203,e202,e201,e200,e199,e198,e197,e196,e195,e194,x00,e193,e192,e191,e190,e062,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e060,e061,e063,e064,e065,e066,e067,e068,e069,e070,e071,e072,e073,e074,e075,e076,e077,e078,e079,e080,e081,e082,e083,e084,e085,e086,e087,e088,e089,e090,e091,e092,e093,e094,e095,e096,e097,e098,e099,e100,e101,e102,e103,e104,e105,e106,e107,e108,e109,e110,e111,e112,e113,e114,e115,e116,e117,e118,e119,e120,e121,e122,e123,e124,e125,e234,e126,e127,e128,e129,e130,e131,e132,e133,e134,e135,e136,e137,e138,e139,e140,e141,e142,e143,e144,e145,e146,e147,e148,e149,e150,e151,e152,e153,e154,e155,e156,e157,e158,e159,e160,e161,e162,e163,e164,e165,e166,e167,e168,e169,e170,e171,e172,e173,e174,e175,e176,e177,e178,e179,e180,e181,e182,e183,e184,e185,e186,e187,e188,e189,e235,e236,e237,e238,e239,e240,e241,e242,e243,e244,e245,e246,e247,e248,e249,e250,e251,e252,e253,e318,e254,e255,e256,e257,e258,e259,e260,e261,e262,e263,e264,e265,e266,e267,e268,e269,e270,e271,e272,e273,e274,e275,e276,e277,e278,e279,e280,e281,e282,e283,e284,e285,e286,e287,e288,e289,e290,e291,e292,e293,e294,e295,e296,e297,e298,e299,e300,e301,e302,e303,e304,e305,e306,e307,e308,e309,e310,e311,e312,e313,e314,e315,e316,e317,e319,e320,e321,e322,e323,e324,e325,e326,e327,e328,e329,e330,e331,e332,e333,e334,e335,e336,e337,e338,e339,e340,e341,e342,e343,e344,e345,e346,e347,e348,e349", "Move:0>41:x00")]
    [Arguments(61, 1, false, false, "x00,mid,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e060", "mid,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,x00,e058,e059,e060", "Move:0>59:x00")]
    [Arguments(62, 1, false, false, "x00,mid,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e060,e061", "mid,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,x00,e059,e060,e061", "Move:0>60:x00")]
    [Arguments(63, 1, false, false, "x00,mid,e062,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,e058,e059,e060,e061", "mid,e062,e000,e001,e002,e003,e004,e005,e006,e007,e008,e009,e010,e011,e012,e013,e014,e015,e016,e017,e018,e019,e020,e021,e022,e023,e024,e025,e026,e027,e028,e029,e030,e031,e032,e033,e034,e035,e036,e037,e038,e039,e040,e041,e042,e043,e044,e045,e046,e047,e048,e049,e050,e051,e052,e053,e054,e055,e056,e057,x00,e058,e059,e060,e061", "Move:0>60:x00")]
    public async Task EqualKeysMatchNative(int equalCount, int dirtyCount, bool reverse, bool duplicate, string expectedInitial, string expectedOrder, string expectedEvents)
    {
        const int equalKey = 3;
        var dirty = new Row[dirtyCount];
        for (var index = 0; index < dirtyCount; index++)
        {
            dirty[index] = new($"x{index:D2}", 1);
        }

        var source = new List<Row>(dirty) { new("mid", equalKey - 1) };
        for (var index = 0; index < equalCount; index++)
        {
            source.Add(new($"e{index:D3}", equalKey));
        }

        if (duplicate)
        {
            source.Insert(dirtyCount, dirty[0]);
        }

        var view = CreateView(source);
        var batch = Observe(view);
        for (var index = 0; index < dirtyCount; index++)
        {
            dirty[reverse ? dirtyCount - 1 - index : index].Key = equalKey;
        }

        await VerifyAsync(view, source, batch, expectedInitial, expectedOrder, expectedEvents);
    }

    /// <summary>Checks the accepted-count-plus-one density denominator and both dirty traversals.</summary>
    /// <param name="count">The accepted occurrence count.</param>
    /// <param name="dirtyCount">The dirty occurrence count.</param>
    /// <param name="reverse">Whether notifications arrive in reverse order.</param>
    /// <param name="ties">Whether all dirty rows acquire the same key.</param>
    /// <param name="expectedOrder">The native final occurrence order.</param>
    /// <param name="expectedEvents">The native action, indices, and item sequence.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(100, 79, false, true, "r079,r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r002,r004,r005,r006,r007,r008,r009,r010,r012,r013,r014,r015,r016,r017,r018,r019,r011,r003,r020,r021,r022,r023,r024,r025,r026,r029,r030,r065,r066,r067,r068,r069,r070,r071,r031,r032,r072,r073,r074,r075,r076,r077,r078,r033,r034,r035,r036,r037,r028,r027,r038,r039,r040,r041,r042,r043,r044,r046,r047,r048,r049,r050,r051,r052,r053,r054,r055,r056,r057,r058,r059,r060,r064,r061,r045,r001,r000,r063,r062", "Move:0>99:r000|Move:0>98:r001|Move:0>97:r002|Move:0>97:r003|Move:0>96:r004|Move:0>96:r005|Move:0>96:r006|Move:0>96:r007|Move:0>96:r008|Move:0>96:r009|Move:0>96:r010|Move:0>96:r011|Move:0>95:r012|Move:0>95:r013|Move:0>95:r014|Move:0>95:r015|Move:0>95:r016|Move:0>95:r017|Move:0>95:r018|Move:0>95:r019|Move:0>97:r020|Move:0>97:r021|Move:0>97:r022|Move:0>97:r023|Move:0>97:r024|Move:0>97:r025|Move:0>97:r026|Move:0>97:r027|Move:0>96:r028|Move:0>95:r029|Move:0>95:r030|Move:0>95:r031|Move:0>95:r032|Move:0>95:r033|Move:0>95:r034|Move:0>95:r035|Move:0>95:r036|Move:0>95:r037|Move:0>97:r038|Move:0>97:r039|Move:0>97:r040|Move:0>97:r041|Move:0>97:r042|Move:0>97:r043|Move:0>97:r044|Move:0>97:r045|Move:0>96:r046|Move:0>96:r047|Move:0>96:r048|Move:0>96:r049|Move:0>96:r050|Move:0>96:r051|Move:0>96:r052|Move:0>96:r053|Move:0>96:r054|Move:0>96:r055|Move:0>96:r056|Move:0>96:r057|Move:0>96:r058|Move:0>96:r059|Move:0>96:r060|Move:0>96:r061|Move:0>99:r062|Move:0>98:r063|Move:0>93:r064|Move:0>61:r065|Move:0>61:r066|Move:0>61:r067|Move:0>61:r068|Move:0>61:r069|Move:0>61:r070|Move:0>61:r071|Move:0>63:r072|Move:0>63:r073|Move:0>63:r074|Move:0>63:r075|Move:0>63:r076|Move:0>63:r077|Move:0>63:r078")]
    [Arguments(100, 79, true, true, "r079,r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r076,r074,r073,r072,r071,r070,r069,r068,r033,r032,r031,r030,r029,r028,r027,r026,r066,r065,r025,r024,r023,r022,r021,r020,r019,r001,r000,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r018,r064,r063,r062,r061,r060,r059,r067,r075,r058,r057,r056,r055,r054,r053,r052,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r034,r035,r051,r077,r078", "Move:78>99:r078|Move:77>98:r077|Move:76>97:r076|Move:75>97:r075|Move:74>96:r074|Move:73>96:r073|Move:72>96:r072|Move:71>96:r071|Move:70>96:r070|Move:69>96:r069|Move:68>96:r068|Move:67>96:r067|Move:66>95:r066|Move:65>95:r065|Move:64>95:r064|Move:63>95:r063|Move:62>95:r062|Move:61>95:r061|Move:60>95:r060|Move:59>95:r059|Move:58>97:r058|Move:57>97:r057|Move:56>97:r056|Move:55>97:r055|Move:54>97:r054|Move:53>97:r053|Move:52>97:r052|Move:51>97:r051|Move:50>96:r050|Move:49>96:r049|Move:48>96:r048|Move:47>96:r047|Move:46>96:r046|Move:45>96:r045|Move:44>96:r044|Move:43>96:r043|Move:42>96:r042|Move:41>96:r041|Move:40>96:r040|Move:39>96:r039|Move:38>96:r038|Move:37>96:r037|Move:36>96:r036|Move:35>96:r035|Move:34>95:r034|Move:33>62:r033|Move:32>62:r032|Move:31>62:r031|Move:30>62:r030|Move:29>62:r029|Move:28>62:r028|Move:27>62:r027|Move:26>62:r026|Move:25>64:r025|Move:24>64:r024|Move:23>64:r023|Move:22>64:r022|Move:21>64:r021|Move:20>64:r020|Move:19>64:r019|Move:18>64:r018|Move:17>63:r017|Move:16>63:r016|Move:15>63:r015|Move:14>63:r014|Move:13>63:r013|Move:12>63:r012|Move:11>63:r011|Move:10>63:r010|Move:9>63:r009|Move:8>63:r008|Move:7>63:r007|Move:6>63:r006|Move:5>63:r005|Move:4>63:r004|Move:3>63:r003|Move:2>63:r002|Move:1>47:r001|Move:0>47:r000")]
    [Arguments(100, 79, false, false, "r079,r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:0>99:r000|Move:0>98:r001|Move:0>97:r002|Move:0>96:r003|Move:0>95:r004|Move:0>94:r005|Move:0>93:r006|Move:0>92:r007|Move:0>91:r008|Move:0>90:r009|Move:0>89:r010|Move:0>88:r011|Move:0>87:r012|Move:0>86:r013|Move:0>85:r014|Move:0>84:r015|Move:0>83:r016|Move:0>82:r017|Move:0>81:r018|Move:0>80:r019|Move:0>79:r020|Move:0>78:r021|Move:0>77:r022|Move:0>76:r023|Move:0>75:r024|Move:0>74:r025|Move:0>73:r026|Move:0>72:r027|Move:0>71:r028|Move:0>70:r029|Move:0>69:r030|Move:0>68:r031|Move:0>67:r032|Move:0>66:r033|Move:0>65:r034|Move:0>64:r035|Move:0>63:r036|Move:0>62:r037|Move:0>61:r038|Move:0>60:r039|Move:0>59:r040|Move:0>58:r041|Move:0>57:r042|Move:0>56:r043|Move:0>55:r044|Move:0>54:r045|Move:0>53:r046|Move:0>52:r047|Move:0>51:r048|Move:0>50:r049|Move:0>49:r050|Move:0>48:r051|Move:0>47:r052|Move:0>46:r053|Move:0>45:r054|Move:0>44:r055|Move:0>43:r056|Move:0>42:r057|Move:0>41:r058|Move:0>40:r059|Move:0>39:r060|Move:0>38:r061|Move:0>37:r062|Move:0>36:r063|Move:0>35:r064|Move:0>34:r065|Move:0>33:r066|Move:0>32:r067|Move:0>31:r068|Move:0>30:r069|Move:0>29:r070|Move:0>28:r071|Move:0>27:r072|Move:0>26:r073|Move:0>25:r074|Move:0>24:r075|Move:0>23:r076|Move:0>22:r077|Move:0>21:r078")]
    [Arguments(100, 79, true, false, "r079,r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:78>99:r078|Move:77>99:r077|Move:76>99:r076|Move:75>99:r075|Move:74>99:r074|Move:73>99:r073|Move:72>99:r072|Move:71>99:r071|Move:70>99:r070|Move:69>99:r069|Move:68>99:r068|Move:67>99:r067|Move:66>99:r066|Move:65>99:r065|Move:64>99:r064|Move:63>99:r063|Move:62>99:r062|Move:61>99:r061|Move:60>99:r060|Move:59>99:r059|Move:58>99:r058|Move:57>99:r057|Move:56>99:r056|Move:55>99:r055|Move:54>99:r054|Move:53>99:r053|Move:52>99:r052|Move:51>99:r051|Move:50>99:r050|Move:49>99:r049|Move:48>99:r048|Move:47>99:r047|Move:46>99:r046|Move:45>99:r045|Move:44>99:r044|Move:43>99:r043|Move:42>99:r042|Move:41>99:r041|Move:40>99:r040|Move:39>99:r039|Move:38>99:r038|Move:37>99:r037|Move:36>99:r036|Move:35>99:r035|Move:34>99:r034|Move:33>99:r033|Move:32>99:r032|Move:31>99:r031|Move:30>99:r030|Move:29>99:r029|Move:28>99:r028|Move:27>99:r027|Move:26>99:r026|Move:25>99:r025|Move:24>99:r024|Move:23>99:r023|Move:22>99:r022|Move:21>99:r021|Move:20>99:r020|Move:19>99:r019|Move:18>99:r018|Move:17>99:r017|Move:16>99:r016|Move:15>99:r015|Move:14>99:r014|Move:13>99:r013|Move:12>99:r012|Move:11>99:r011|Move:10>99:r010|Move:9>99:r009|Move:8>99:r008|Move:7>99:r007|Move:6>99:r006|Move:5>99:r005|Move:4>99:r004|Move:3>99:r003|Move:2>99:r002|Move:1>99:r001|Move:0>99:r000")]
    [Arguments(100, 80, false, true, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r002,r003,r005,r006,r007,r008,r009,r010,r011,r013,r014,r015,r016,r017,r018,r019,r020,r012,r004,r021,r022,r023,r024,r025,r026,r027,r030,r065,r066,r067,r068,r069,r070,r071,r031,r032,r072,r073,r074,r075,r076,r077,r078,r079,r033,r034,r035,r036,r037,r029,r028,r038,r039,r040,r041,r042,r043,r044,r046,r047,r048,r049,r050,r051,r052,r053,r054,r055,r056,r057,r058,r059,r060,r064,r061,r045,r001,r000,r063,r062", "Move:0>99:r000|Move:0>98:r001|Move:0>97:r002|Move:0>97:r003|Move:0>97:r004|Move:0>96:r005|Move:0>96:r006|Move:0>96:r007|Move:0>96:r008|Move:0>96:r009|Move:0>96:r010|Move:0>96:r011|Move:0>96:r012|Move:0>95:r013|Move:0>95:r014|Move:0>95:r015|Move:0>95:r016|Move:0>95:r017|Move:0>95:r018|Move:0>95:r019|Move:0>95:r020|Move:0>97:r021|Move:0>97:r022|Move:0>97:r023|Move:0>97:r024|Move:0>97:r025|Move:0>97:r026|Move:0>97:r027|Move:0>97:r028|Move:0>96:r029|Move:0>95:r030|Move:0>95:r031|Move:0>95:r032|Move:0>95:r033|Move:0>95:r034|Move:0>95:r035|Move:0>95:r036|Move:0>95:r037|Move:0>97:r038|Move:0>97:r039|Move:0>97:r040|Move:0>97:r041|Move:0>97:r042|Move:0>97:r043|Move:0>97:r044|Move:0>97:r045|Move:0>96:r046|Move:0>96:r047|Move:0>96:r048|Move:0>96:r049|Move:0>96:r050|Move:0>96:r051|Move:0>96:r052|Move:0>96:r053|Move:0>96:r054|Move:0>96:r055|Move:0>96:r056|Move:0>96:r057|Move:0>96:r058|Move:0>96:r059|Move:0>96:r060|Move:0>96:r061|Move:0>99:r062|Move:0>98:r063|Move:0>93:r064|Move:0>61:r065|Move:0>61:r066|Move:0>61:r067|Move:0>61:r068|Move:0>61:r069|Move:0>61:r070|Move:0>61:r071|Move:0>63:r072|Move:0>63:r073|Move:0>63:r074|Move:0>63:r075|Move:0>63:r076|Move:0>63:r077|Move:0>63:r078|Move:0>63:r079")]
    [Arguments(100, 80, true, true, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r077,r076,r074,r073,r072,r071,r070,r069,r068,r033,r032,r031,r030,r029,r028,r027,r026,r066,r065,r025,r024,r023,r022,r021,r020,r019,r001,r000,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r018,r064,r063,r062,r061,r060,r059,r067,r075,r058,r057,r056,r055,r054,r053,r052,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r034,r035,r051,r078,r079", "Move:79>99:r079|Move:78>98:r078|Move:77>97:r077|Move:76>97:r076|Move:75>97:r075|Move:74>96:r074|Move:73>96:r073|Move:72>96:r072|Move:71>96:r071|Move:70>96:r070|Move:69>96:r069|Move:68>96:r068|Move:67>96:r067|Move:66>95:r066|Move:65>95:r065|Move:64>95:r064|Move:63>95:r063|Move:62>95:r062|Move:61>95:r061|Move:60>95:r060|Move:59>95:r059|Move:58>97:r058|Move:57>97:r057|Move:56>97:r056|Move:55>97:r055|Move:54>97:r054|Move:53>97:r053|Move:52>97:r052|Move:51>97:r051|Move:50>96:r050|Move:49>96:r049|Move:48>96:r048|Move:47>96:r047|Move:46>96:r046|Move:45>96:r045|Move:44>96:r044|Move:43>96:r043|Move:42>96:r042|Move:41>96:r041|Move:40>96:r040|Move:39>96:r039|Move:38>96:r038|Move:37>96:r037|Move:36>96:r036|Move:35>96:r035|Move:34>95:r034|Move:33>62:r033|Move:32>62:r032|Move:31>62:r031|Move:30>62:r030|Move:29>62:r029|Move:28>62:r028|Move:27>62:r027|Move:26>62:r026|Move:25>64:r025|Move:24>64:r024|Move:23>64:r023|Move:22>64:r022|Move:21>64:r021|Move:20>64:r020|Move:19>64:r019|Move:18>64:r018|Move:17>63:r017|Move:16>63:r016|Move:15>63:r015|Move:14>63:r014|Move:13>63:r013|Move:12>63:r012|Move:11>63:r011|Move:10>63:r010|Move:9>63:r009|Move:8>63:r008|Move:7>63:r007|Move:6>63:r006|Move:5>63:r005|Move:4>63:r004|Move:3>63:r003|Move:2>63:r002|Move:1>47:r001|Move:0>47:r000")]
    [Arguments(100, 80, false, false, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r079,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:0>99:r000|Move:0>98:r001|Move:0>97:r002|Move:0>96:r003|Move:0>95:r004|Move:0>94:r005|Move:0>93:r006|Move:0>92:r007|Move:0>91:r008|Move:0>90:r009|Move:0>89:r010|Move:0>88:r011|Move:0>87:r012|Move:0>86:r013|Move:0>85:r014|Move:0>84:r015|Move:0>83:r016|Move:0>82:r017|Move:0>81:r018|Move:0>80:r019|Move:0>79:r020|Move:0>78:r021|Move:0>77:r022|Move:0>76:r023|Move:0>75:r024|Move:0>74:r025|Move:0>73:r026|Move:0>72:r027|Move:0>71:r028|Move:0>70:r029|Move:0>69:r030|Move:0>68:r031|Move:0>67:r032|Move:0>66:r033|Move:0>65:r034|Move:0>64:r035|Move:0>63:r036|Move:0>62:r037|Move:0>61:r038|Move:0>60:r039|Move:0>59:r040|Move:0>58:r041|Move:0>57:r042|Move:0>56:r043|Move:0>55:r044|Move:0>54:r045|Move:0>53:r046|Move:0>52:r047|Move:0>51:r048|Move:0>50:r049|Move:0>49:r050|Move:0>48:r051|Move:0>47:r052|Move:0>46:r053|Move:0>45:r054|Move:0>44:r055|Move:0>43:r056|Move:0>42:r057|Move:0>41:r058|Move:0>40:r059|Move:0>39:r060|Move:0>38:r061|Move:0>37:r062|Move:0>36:r063|Move:0>35:r064|Move:0>34:r065|Move:0>33:r066|Move:0>32:r067|Move:0>31:r068|Move:0>30:r069|Move:0>29:r070|Move:0>28:r071|Move:0>27:r072|Move:0>26:r073|Move:0>25:r074|Move:0>24:r075|Move:0>23:r076|Move:0>22:r077|Move:0>21:r078|Move:0>20:r079")]
    [Arguments(100, 80, true, false, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r079,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:79>99:r079|Move:78>99:r078|Move:77>99:r077|Move:76>99:r076|Move:75>99:r075|Move:74>99:r074|Move:73>99:r073|Move:72>99:r072|Move:71>99:r071|Move:70>99:r070|Move:69>99:r069|Move:68>99:r068|Move:67>99:r067|Move:66>99:r066|Move:65>99:r065|Move:64>99:r064|Move:63>99:r063|Move:62>99:r062|Move:61>99:r061|Move:60>99:r060|Move:59>99:r059|Move:58>99:r058|Move:57>99:r057|Move:56>99:r056|Move:55>99:r055|Move:54>99:r054|Move:53>99:r053|Move:52>99:r052|Move:51>99:r051|Move:50>99:r050|Move:49>99:r049|Move:48>99:r048|Move:47>99:r047|Move:46>99:r046|Move:45>99:r045|Move:44>99:r044|Move:43>99:r043|Move:42>99:r042|Move:41>99:r041|Move:40>99:r040|Move:39>99:r039|Move:38>99:r038|Move:37>99:r037|Move:36>99:r036|Move:35>99:r035|Move:34>99:r034|Move:33>99:r033|Move:32>99:r032|Move:31>99:r031|Move:30>99:r030|Move:29>99:r029|Move:28>99:r028|Move:27>99:r027|Move:26>99:r026|Move:25>99:r025|Move:24>99:r024|Move:23>99:r023|Move:22>99:r022|Move:21>99:r021|Move:20>99:r020|Move:19>99:r019|Move:18>99:r018|Move:17>99:r017|Move:16>99:r016|Move:15>99:r015|Move:14>99:r014|Move:13>99:r013|Move:12>99:r012|Move:11>99:r011|Move:10>99:r010|Move:9>99:r009|Move:8>99:r008|Move:7>99:r007|Move:6>99:r006|Move:5>99:r005|Move:4>99:r004|Move:3>99:r003|Move:2>99:r002|Move:1>99:r001|Move:0>99:r000")]
    [Arguments(100, 81, false, true, "r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r064,r000,r001,r002,r003,r004,r005,r006,r007,r008,r009,r010,r011,r012,r013,r014,r015,r016,r017,r018,r019,r020,r021,r022,r023,r024,r025,r026,r027,r028,r029,r030,r031,r032,r033,r034,r035,r036,r037,r038,r039,r040,r041,r042,r043,r044,r045,r046,r047,r048,r049,r050,r051,r052,r053,r054,r055,r056,r057,r058,r059,r060,r061,r062,r063,r065,r066,r067,r068,r069,r070,r071,r072,r073,r074,r075,r076,r077,r078,r079,r080", "Move:64>0:r064|Move:81>0:r081|Move:82>1:r082|Move:83>2:r083|Move:84>3:r084|Move:85>4:r085|Move:86>5:r086|Move:87>6:r087|Move:88>7:r088|Move:89>8:r089|Move:90>9:r090|Move:91>10:r091|Move:92>11:r092|Move:93>12:r093|Move:94>13:r094|Move:95>14:r095|Move:96>15:r096|Move:97>16:r097|Move:98>17:r098|Move:99>18:r099")]
    [Arguments(100, 81, true, true, "r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r064,r000,r001,r002,r003,r004,r005,r006,r007,r008,r009,r010,r011,r012,r013,r014,r015,r016,r017,r018,r019,r020,r021,r022,r023,r024,r025,r026,r027,r028,r029,r030,r031,r032,r033,r034,r035,r036,r037,r038,r039,r040,r041,r042,r043,r044,r045,r046,r047,r048,r049,r050,r051,r052,r053,r054,r055,r056,r057,r058,r059,r060,r061,r062,r063,r065,r066,r067,r068,r069,r070,r071,r072,r073,r074,r075,r076,r077,r078,r079,r080", "Move:64>0:r064|Move:81>0:r081|Move:82>1:r082|Move:83>2:r083|Move:84>3:r084|Move:85>4:r085|Move:86>5:r086|Move:87>6:r087|Move:88>7:r088|Move:89>8:r089|Move:90>9:r090|Move:91>10:r091|Move:92>11:r092|Move:93>12:r093|Move:94>13:r094|Move:95>14:r095|Move:96>15:r096|Move:97>16:r097|Move:98>17:r098|Move:99>18:r099")]
    [Arguments(100, 81, false, false, "r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r080,r079,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:1>0:r001|Move:2>0:r002|Move:3>0:r003|Move:4>0:r004|Move:5>0:r005|Move:6>0:r006|Move:7>0:r007|Move:8>0:r008|Move:9>0:r009|Move:10>0:r010|Move:11>0:r011|Move:12>0:r012|Move:13>0:r013|Move:14>0:r014|Move:15>0:r015|Move:16>0:r016|Move:17>0:r017|Move:18>0:r018|Move:19>0:r019|Move:20>0:r020|Move:21>0:r021|Move:22>0:r022|Move:23>0:r023|Move:24>0:r024|Move:25>0:r025|Move:26>0:r026|Move:27>0:r027|Move:28>0:r028|Move:29>0:r029|Move:30>0:r030|Move:31>0:r031|Move:32>0:r032|Move:33>0:r033|Move:34>0:r034|Move:35>0:r035|Move:36>0:r036|Move:37>0:r037|Move:38>0:r038|Move:39>0:r039|Move:40>0:r040|Move:41>0:r041|Move:42>0:r042|Move:43>0:r043|Move:44>0:r044|Move:45>0:r045|Move:46>0:r046|Move:47>0:r047|Move:48>0:r048|Move:49>0:r049|Move:50>0:r050|Move:51>0:r051|Move:52>0:r052|Move:53>0:r053|Move:54>0:r054|Move:55>0:r055|Move:56>0:r056|Move:57>0:r057|Move:58>0:r058|Move:59>0:r059|Move:60>0:r060|Move:61>0:r061|Move:62>0:r062|Move:63>0:r063|Move:64>0:r064|Move:65>0:r065|Move:66>0:r066|Move:67>0:r067|Move:68>0:r068|Move:69>0:r069|Move:70>0:r070|Move:71>0:r071|Move:72>0:r072|Move:73>0:r073|Move:74>0:r074|Move:75>0:r075|Move:76>0:r076|Move:77>0:r077|Move:78>0:r078|Move:79>0:r079|Move:80>0:r080|Move:81>0:r081|Move:82>1:r082|Move:83>2:r083|Move:84>3:r084|Move:85>4:r085|Move:86>5:r086|Move:87>6:r087|Move:88>7:r088|Move:89>8:r089|Move:90>9:r090|Move:91>10:r091|Move:92>11:r092|Move:93>12:r093|Move:94>13:r094|Move:95>14:r095|Move:96>15:r096|Move:97>16:r097|Move:98>17:r098|Move:99>18:r099")]
    [Arguments(100, 81, true, false, "r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r099,r080,r079,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:1>0:r001|Move:2>0:r002|Move:3>0:r003|Move:4>0:r004|Move:5>0:r005|Move:6>0:r006|Move:7>0:r007|Move:8>0:r008|Move:9>0:r009|Move:10>0:r010|Move:11>0:r011|Move:12>0:r012|Move:13>0:r013|Move:14>0:r014|Move:15>0:r015|Move:16>0:r016|Move:17>0:r017|Move:18>0:r018|Move:19>0:r019|Move:20>0:r020|Move:21>0:r021|Move:22>0:r022|Move:23>0:r023|Move:24>0:r024|Move:25>0:r025|Move:26>0:r026|Move:27>0:r027|Move:28>0:r028|Move:29>0:r029|Move:30>0:r030|Move:31>0:r031|Move:32>0:r032|Move:33>0:r033|Move:34>0:r034|Move:35>0:r035|Move:36>0:r036|Move:37>0:r037|Move:38>0:r038|Move:39>0:r039|Move:40>0:r040|Move:41>0:r041|Move:42>0:r042|Move:43>0:r043|Move:44>0:r044|Move:45>0:r045|Move:46>0:r046|Move:47>0:r047|Move:48>0:r048|Move:49>0:r049|Move:50>0:r050|Move:51>0:r051|Move:52>0:r052|Move:53>0:r053|Move:54>0:r054|Move:55>0:r055|Move:56>0:r056|Move:57>0:r057|Move:58>0:r058|Move:59>0:r059|Move:60>0:r060|Move:61>0:r061|Move:62>0:r062|Move:63>0:r063|Move:64>0:r064|Move:65>0:r065|Move:66>0:r066|Move:67>0:r067|Move:68>0:r068|Move:69>0:r069|Move:70>0:r070|Move:71>0:r071|Move:72>0:r072|Move:73>0:r073|Move:74>0:r074|Move:75>0:r075|Move:76>0:r076|Move:77>0:r077|Move:78>0:r078|Move:79>0:r079|Move:80>0:r080|Move:81>0:r081|Move:82>1:r082|Move:83>2:r083|Move:84>3:r084|Move:85>4:r085|Move:86>5:r086|Move:87>6:r087|Move:88>7:r088|Move:89>8:r089|Move:90>9:r090|Move:91>10:r091|Move:92>11:r092|Move:93>12:r093|Move:94>13:r094|Move:95>14:r095|Move:96>15:r096|Move:97>16:r097|Move:98>17:r098|Move:99>18:r099")]
    [Arguments(99, 80, false, true, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r064,r000,r001,r002,r003,r004,r005,r006,r007,r008,r009,r010,r011,r012,r013,r014,r015,r016,r017,r018,r019,r020,r021,r022,r023,r024,r025,r026,r027,r028,r029,r030,r031,r032,r033,r034,r035,r036,r037,r038,r039,r040,r041,r042,r043,r044,r045,r046,r047,r048,r049,r050,r051,r052,r053,r054,r055,r056,r057,r058,r059,r060,r061,r062,r063,r065,r066,r067,r068,r069,r070,r071,r072,r073,r074,r075,r076,r077,r078,r079", "Move:64>0:r064|Move:80>0:r080|Move:81>1:r081|Move:82>2:r082|Move:83>3:r083|Move:84>4:r084|Move:85>5:r085|Move:86>6:r086|Move:87>7:r087|Move:88>8:r088|Move:89>9:r089|Move:90>10:r090|Move:91>11:r091|Move:92>12:r092|Move:93>13:r093|Move:94>14:r094|Move:95>15:r095|Move:96>16:r096|Move:97>17:r097|Move:98>18:r098")]
    [Arguments(99, 80, true, true, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r064,r000,r001,r002,r003,r004,r005,r006,r007,r008,r009,r010,r011,r012,r013,r014,r015,r016,r017,r018,r019,r020,r021,r022,r023,r024,r025,r026,r027,r028,r029,r030,r031,r032,r033,r034,r035,r036,r037,r038,r039,r040,r041,r042,r043,r044,r045,r046,r047,r048,r049,r050,r051,r052,r053,r054,r055,r056,r057,r058,r059,r060,r061,r062,r063,r065,r066,r067,r068,r069,r070,r071,r072,r073,r074,r075,r076,r077,r078,r079", "Move:64>0:r064|Move:80>0:r080|Move:81>1:r081|Move:82>2:r082|Move:83>3:r083|Move:84>4:r084|Move:85>5:r085|Move:86>6:r086|Move:87>7:r087|Move:88>8:r088|Move:89>9:r089|Move:90>10:r090|Move:91>11:r091|Move:92>12:r092|Move:93>13:r093|Move:94>14:r094|Move:95>15:r095|Move:96>16:r096|Move:97>17:r097|Move:98>18:r098")]
    [Arguments(99, 80, false, false, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r079,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:1>0:r001|Move:2>0:r002|Move:3>0:r003|Move:4>0:r004|Move:5>0:r005|Move:6>0:r006|Move:7>0:r007|Move:8>0:r008|Move:9>0:r009|Move:10>0:r010|Move:11>0:r011|Move:12>0:r012|Move:13>0:r013|Move:14>0:r014|Move:15>0:r015|Move:16>0:r016|Move:17>0:r017|Move:18>0:r018|Move:19>0:r019|Move:20>0:r020|Move:21>0:r021|Move:22>0:r022|Move:23>0:r023|Move:24>0:r024|Move:25>0:r025|Move:26>0:r026|Move:27>0:r027|Move:28>0:r028|Move:29>0:r029|Move:30>0:r030|Move:31>0:r031|Move:32>0:r032|Move:33>0:r033|Move:34>0:r034|Move:35>0:r035|Move:36>0:r036|Move:37>0:r037|Move:38>0:r038|Move:39>0:r039|Move:40>0:r040|Move:41>0:r041|Move:42>0:r042|Move:43>0:r043|Move:44>0:r044|Move:45>0:r045|Move:46>0:r046|Move:47>0:r047|Move:48>0:r048|Move:49>0:r049|Move:50>0:r050|Move:51>0:r051|Move:52>0:r052|Move:53>0:r053|Move:54>0:r054|Move:55>0:r055|Move:56>0:r056|Move:57>0:r057|Move:58>0:r058|Move:59>0:r059|Move:60>0:r060|Move:61>0:r061|Move:62>0:r062|Move:63>0:r063|Move:64>0:r064|Move:65>0:r065|Move:66>0:r066|Move:67>0:r067|Move:68>0:r068|Move:69>0:r069|Move:70>0:r070|Move:71>0:r071|Move:72>0:r072|Move:73>0:r073|Move:74>0:r074|Move:75>0:r075|Move:76>0:r076|Move:77>0:r077|Move:78>0:r078|Move:79>0:r079|Move:80>0:r080|Move:81>1:r081|Move:82>2:r082|Move:83>3:r083|Move:84>4:r084|Move:85>5:r085|Move:86>6:r086|Move:87>7:r087|Move:88>8:r088|Move:89>9:r089|Move:90>10:r090|Move:91>11:r091|Move:92>12:r092|Move:93>13:r093|Move:94>14:r094|Move:95>15:r095|Move:96>16:r096|Move:97>17:r097|Move:98>18:r098")]
    [Arguments(99, 80, true, false, "r080,r081,r082,r083,r084,r085,r086,r087,r088,r089,r090,r091,r092,r093,r094,r095,r096,r097,r098,r079,r078,r077,r076,r075,r074,r073,r072,r071,r070,r069,r068,r067,r066,r065,r064,r063,r062,r061,r060,r059,r058,r057,r056,r055,r054,r053,r052,r051,r050,r049,r048,r047,r046,r045,r044,r043,r042,r041,r040,r039,r038,r037,r036,r035,r034,r033,r032,r031,r030,r029,r028,r027,r026,r025,r024,r023,r022,r021,r020,r019,r018,r017,r016,r015,r014,r013,r012,r011,r010,r009,r008,r007,r006,r005,r004,r003,r002,r001,r000", "Move:1>0:r001|Move:2>0:r002|Move:3>0:r003|Move:4>0:r004|Move:5>0:r005|Move:6>0:r006|Move:7>0:r007|Move:8>0:r008|Move:9>0:r009|Move:10>0:r010|Move:11>0:r011|Move:12>0:r012|Move:13>0:r013|Move:14>0:r014|Move:15>0:r015|Move:16>0:r016|Move:17>0:r017|Move:18>0:r018|Move:19>0:r019|Move:20>0:r020|Move:21>0:r021|Move:22>0:r022|Move:23>0:r023|Move:24>0:r024|Move:25>0:r025|Move:26>0:r026|Move:27>0:r027|Move:28>0:r028|Move:29>0:r029|Move:30>0:r030|Move:31>0:r031|Move:32>0:r032|Move:33>0:r033|Move:34>0:r034|Move:35>0:r035|Move:36>0:r036|Move:37>0:r037|Move:38>0:r038|Move:39>0:r039|Move:40>0:r040|Move:41>0:r041|Move:42>0:r042|Move:43>0:r043|Move:44>0:r044|Move:45>0:r045|Move:46>0:r046|Move:47>0:r047|Move:48>0:r048|Move:49>0:r049|Move:50>0:r050|Move:51>0:r051|Move:52>0:r052|Move:53>0:r053|Move:54>0:r054|Move:55>0:r055|Move:56>0:r056|Move:57>0:r057|Move:58>0:r058|Move:59>0:r059|Move:60>0:r060|Move:61>0:r061|Move:62>0:r062|Move:63>0:r063|Move:64>0:r064|Move:65>0:r065|Move:66>0:r066|Move:67>0:r067|Move:68>0:r068|Move:69>0:r069|Move:70>0:r070|Move:71>0:r071|Move:72>0:r072|Move:73>0:r073|Move:74>0:r074|Move:75>0:r075|Move:76>0:r076|Move:77>0:r077|Move:78>0:r078|Move:79>0:r079|Move:80>0:r080|Move:81>1:r081|Move:82>2:r082|Move:83>3:r083|Move:84>4:r084|Move:85>5:r085|Move:86>6:r086|Move:87>7:r087|Move:88>8:r088|Move:89>9:r089|Move:90>10:r090|Move:91>11:r091|Move:92>12:r092|Move:93>13:r093|Move:94>14:r094|Move:95>15:r095|Move:96>16:r096|Move:97>17:r097|Move:98>18:r098")]
    public async Task DensityThresholdMatchesNative(int count, int dirtyCount, bool reverse, bool ties, string expectedOrder, string expectedEvents)
    {
        const int changedKey = 1000;
        var rows = CreateUniqueRows(count);
        var view = CreateView(rows);
        var batch = Observe(view);
        for (var notification = 0; notification < dirtyCount; notification++)
        {
            var index = reverse ? dirtyCount - 1 - notification : notification;
            rows[index].Key = ties ? changedKey : changedKey + dirtyCount - 1 - index;
        }

        await VerifyAsync(view, rows, batch, Names(rows), expectedOrder, expectedEvents);
    }

    /// <summary>Checks dense moves across one full block with grouping and excluded source rows.</summary>
    /// <param name="grouped">Whether a single group projects accepted items.</param>
    /// <param name="filtered">Whether forty extra source rows are rejected.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task GroupedAndFilteredDenseBatchMatchesNative(bool grouped, bool filtered)
    {
        const int acceptedCount = 65;
        const int excludedCount = 40;
        const int dirtyCount = 53;
        const int changedKey = 1000;
        var rows = CreateUniqueRows(acceptedCount);
        var source = new List<Row>();
        if (filtered)
        {
            for (var index = 0; index < excludedCount; index++)
            {
                source.Add(new($"h{index:D3}", index, false));
            }
        }

        source.AddRange(rows);
        var view = CreateView(source);
        if (filtered)
        {
            view.Filter = static item => ((Row)item).Included;
        }

        if (grouped)
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        }

        var batch = Observe(view);
        for (var index = dirtyCount - 1; index >= 0; index--)
        {
            rows[index].Key = changedKey + dirtyCount - 1 - index;
        }

        var (expected, events) = ExpectedDenseProjection(rows, dirtyCount, grouped);
        await VerifyAsync(view, source, batch, Names(rows), Names(expected), events);
        if (!grouped)
        {
            return;
        }

        await Assert.That(view.Groups!.Count).IsEqualTo(1);
        var group = (CollectionViewGroup)view.Groups[0];
        await Assert.That(group.Name).IsEqualTo("G");
        await Assert.That(Names(group.Items)).IsEqualTo(Names(expected));
        await VerifyIdentitiesAsync(group.Items, source, Names(expected));
    }

    /// <summary>Describes the native unique-key dense insertion pass.</summary>
    /// <param name="rows">The initially ascending accepted rows.</param>
    /// <param name="dirtyCount">The descending-key dirty prefix.</param>
    /// <param name="grouped">Whether each view move follows its group move.</param>
    /// <returns>The final occurrence order and exact notification sequence.</returns>
    private static (List<Row> Rows, string Events) ExpectedDenseProjection(Row[] rows, int dirtyCount, bool grouped)
    {
        var acceptedCount = rows.Length;
        var expected = new List<Row>(acceptedCount);
        for (var index = dirtyCount; index < acceptedCount; index++)
        {
            expected.Add(rows[index]);
        }

        for (var index = dirtyCount - 1; index >= 0; index--)
        {
            expected.Add(rows[index]);
        }

        var events = new List<string>();
        for (var index = 1; index < acceptedCount; index++)
        {
            var destination = index <= dirtyCount ? 0 : index - dirtyCount;
            var description = $"Move:{index}>{destination}:r{index:D3}";
            if (grouped)
            {
                events.Add($"G:{description}");
            }

            events.Add(description);
        }

        return (expected, string.Join('|', events));
    }

    /// <summary>Creates uniquely keyed rows in source order.</summary>
    /// <param name="count">The row count.</param>
    /// <returns>The original row objects.</returns>
    private static Row[] CreateUniqueRows(int count)
    {
        var rows = new Row[count];
        for (var index = 0; index < count; index++)
        {
            rows[index] = new($"r{index:D3}", index);
        }

        return rows;
    }

    /// <summary>Creates a live view without changing its sort history.</summary>
    /// <param name="rows">The source occurrences.</param>
    /// <returns>The sorted view.</returns>
    private static ListCollectionView CreateView(IEnumerable<Row> rows)
    {
        var view = new ListCollectionView(new ObservableCollection<Row>(rows));
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        return view;
    }

    /// <summary>Observes native group-before-view move ordering and payload identities.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The initial snapshot and captured notifications.</returns>
    private static Batch Observe(ListCollectionView view)
    {
        var batch = new Batch(Names(view));
        if (view.Groups is not null)
        {
            var group = (CollectionViewGroup)view.Groups[0];
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, change) => batch.Record("G:", change);
        }

        ((INotifyCollectionChanged)view).CollectionChanged += (_, change) => batch.Record(string.Empty, change);
        return batch;
    }

    /// <summary>Checks deferred publication, exact moves, object identity, and an idle second pump.</summary>
    /// <param name="view">The sorted view.</param>
    /// <param name="source">The original row objects, including repeated references.</param>
    /// <param name="batch">The initial snapshot and recorded changes.</param>
    /// <param name="expectedInitial">The native initial order.</param>
    /// <param name="expectedOrder">The native final order.</param>
    /// <param name="expectedEvents">The complete native notification stream.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyAsync(ListCollectionView view, IEnumerable<Row> source, Batch batch, string expectedInitial, string expectedOrder, string expectedEvents)
    {
        await Assert.That(batch.Initial).IsEqualTo(expectedInitial);
        await Assert.That(Names(view)).IsEqualTo(expectedInitial);
        await Assert.That(batch.Events.Count).IsEqualTo(0);
        Pump();
        await Assert.That(Names(view)).IsEqualTo(expectedOrder);
        await Assert.That(string.Join('|', batch.Events)).IsEqualTo(expectedEvents);
        await Assert.That(batch.ValidPayloads).IsTrue();
        await VerifyIdentitiesAsync(view, source, expectedOrder);
        Pump();
        await Assert.That(Names(view)).IsEqualTo(expectedOrder);
        await Assert.That(string.Join('|', batch.Events)).IsEqualTo(expectedEvents);
    }

    /// <summary>Checks every final position against the exact original object.</summary>
    /// <param name="items">The projected items.</param>
    /// <param name="source">The original row identities.</param>
    /// <param name="expectedOrder">The native occurrence sequence.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyIdentitiesAsync(IEnumerable items, IEnumerable<Row> source, string expectedOrder)
    {
        var identities = new Dictionary<string, Row>(StringComparer.Ordinal);
        foreach (var row in source)
        {
            identities[row.Id] = row;
        }

        var expected = expectedOrder.Split(',');
        var index = 0;
        foreach (var item in items)
        {
            await Assert.That(ReferenceEquals(item, identities[expected[index]])).IsTrue();
            index++;
        }

        await Assert.That(index).IsEqualTo(expected.Length);
    }

    /// <summary>Formats stable row identities, retaining repeated occurrences.</summary>
    /// <param name="items">The projected occurrences.</param>
    /// <returns>The comma-separated row identifiers.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (Row row in items)
        {
            names.Add(row.Id);
        }

        return string.Join(',', names);
    }

    /// <summary>Runs pending live shaping without creating a window.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A trace retaining payload identity validation.</summary>
    /// <param name="initial">The initial projected occurrence order.</param>
    private sealed class Batch(string initial)
    {
        /// <summary>Gets the pre-notification order.</summary>
        public string Initial { get; } = initial;

        /// <summary>Gets the ordered collection change descriptions.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets a value indicating whether every move retains the same single object.</summary>
        public bool ValidPayloads { get; private set; } = true;

        /// <summary>Records one collection notification.</summary>
        /// <param name="channel">The optional group channel prefix.</param>
        /// <param name="change">The original notification arguments.</param>
        public void Record(string channel, NotifyCollectionChangedEventArgs change)
        {
            Events.Add($"{channel}{change.Action}:{change.OldStartingIndex}>{change.NewStartingIndex}:{Names(change.OldItems ?? Array.Empty<Row>())}");
            ValidPayloads &= change.Action == NotifyCollectionChangedAction.Move
                && change.OldItems?.Count == 1
                && change.NewItems?.Count == 1
                && ReferenceEquals(change.OldItems[0], change.NewItems[0]);
        }
    }

    /// <summary>A row with a stable identity and a notifying sort key.</summary>
    /// <param name="id">The stable identity.</param>
    /// <param name="key">The initial key.</param>
    /// <param name="included">The filter decision.</param>
    private sealed class Row(string id, int key, bool included = true) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
        public string Id { get; } = id;

        /// <summary>Gets the single native group name.</summary>
        public string Group => "G";

        /// <summary>Gets a value indicating whether the filter accepts the row.</summary>
        public bool Included { get; } = included;

        /// <summary>Gets or sets the live sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;
    }
}
