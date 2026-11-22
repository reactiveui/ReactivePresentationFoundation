// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Media.Imaging;
using static RPF.Media.Tests.BitmapMetadataTestImages;

namespace RPF.Media.Tests;

/// <summary>Checks the photo metadata policies against the ordered path lists of the "Photo Metadata Policies" property pages.</summary>
[NotInParallel]
public sealed class BitmapMetadataPolicyPathTests
{
    /// <summary>The kind of a read path list.</summary>
    private const string Read = "Read";

    /// <summary>The kind of a write path list.</summary>
    private const string Write = "Write";

    /// <summary>The kind of a remove path list.</summary>
    private const string Remove = "Remove";

    /// <summary>The title policy.</summary>
    private const string TitlePolicy = "System.Title";

    /// <summary>The author policy.</summary>
    private const string AuthorPolicy = "System.Author";

    /// <summary>The keywords policy.</summary>
    private const string KeywordsPolicy = "System.Keywords";

    /// <summary>The capture date policy.</summary>
    private const string DateTakenPolicy = "System.Photo.DateTaken";

    /// <summary>The rating policy from 0 to 99.</summary>
    private const string RatingPolicy = "System.Rating";

    /// <summary>The rating policy from 0 to 5.</summary>
    private const string SimpleRatingPolicy = "System.SimpleRating";

    /// <summary>The text written by the write tests.</summary>
    private const string WrittenText = "Written";

    /// <summary>The number of fields of a table line.</summary>
    private const int TableFields = 4;

    /// <summary>The star rating written by the write tests.</summary>
    private const int TwoStars = 2;

    /// <summary>The EXIF date text of the capture time.</summary>
    private const string ExifDate = "2021:05:06 07:08:09";

    /// <summary>The XMP date text of the capture time.</summary>
    private const string XmpDate = "2021-05-06T07:08:09";

    /// <summary>The IPTC date text of the capture day.</summary>
    private const string IptcDate = "20210506";

    /// <summary>The query of the PNG creation time text.</summary>
    private const string PngCreationTime = "/tEXt/Creation Time";

    /// <summary>The policies that hold one text value.</summary>
    private static readonly string[] TextPolicies =
    [
        TitlePolicy,
        "System.Subject",
        "System.Comment",
        "System.Copyright",
        "System.ApplicationName",
        "System.Photo.CameraManufacturer",
        "System.Photo.CameraModel",
    ];

    /// <summary>The policies that hold a list of strings.</summary>
    private static readonly string[] ListPolicies = [AuthorPolicy, KeywordsPolicy];

    /// <summary>The containers with policy path lists for every policy.</summary>
    private static readonly string[] Containers = ["jpg", "tiff"];

    /// <summary>The tags that store UTF-16 text as bytes.</summary>
    private static readonly string[] XpTags = ["40091", "40092", "40093", "40094", "40095", "18247"];

    /// <summary>The list written by the list tests.</summary>
    private static readonly string[] OneTwo = ["one", "two"];

    /// <summary>The keywords of the XP tag test.</summary>
    private static readonly string[] SandWorm = ["sand", "worm"];

    /// <summary>The local time the date tests use.</summary>
    private static readonly DateTime CaptureTime = new(2021, 5, 6, 7, 8, 9, DateTimeKind.Unspecified);

    /// <summary>The local midnight of the capture day.</summary>
    private static readonly DateTime CaptureDay = new(2021, 5, 6, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>The documented path lists, keyed by <c>container|policy|kind</c>.</summary>
    private static readonly Dictionary<string, List<string>> Paths = ParseTable();

    /// <summary>Gets the documented path table: one <c>container|policy|kind|path</c> line per path in documented order.</summary>
    private static string Table => """
jpg|System.Title|Read|/app1/ifd/{ushort=40091}
jpg|System.Title|Read|/xmp/<xmpalt>dc:title
jpg|System.Title|Read|/xmp/dc:title
jpg|System.Title|Read|/app1/ifd/exif/{ushort=37510}
jpg|System.Title|Read|/app1/ifd/{ushort=270}
jpg|System.Title|Read|/app13/irb/8bimiptc/iptc/caption
jpg|System.Title|Read|/xmp/<xmpalt>dc:description
jpg|System.Title|Read|/xmp/dc:description
jpg|System.Title|Read|/app13/irb/8bimiptc/iptc/caption
jpg|System.Title|Read|/xmp/<xmpalt>exif:UserComment
jpg|System.Title|Write|/app1/ifd/{ushort=40091}
jpg|System.Title|Write|/xmp/dc:title
jpg|System.Title|Write|/xmp/<xmpalt>dc:title
jpg|System.Title|Write|/app1/ifd/exif/{ushort=37510}
jpg|System.Title|Write|/xmp/<xmpalt>exif:UserComment
jpg|System.Title|Write|/app1/ifd/{ushort=270}
jpg|System.Title|Write|/app13/irb/8bimiptc/iptc/caption
jpg|System.Title|Write|/xmp/dc:description
jpg|System.Title|Write|/xmp/<xmpalt>dc:description
jpg|System.Title|Remove|/app1/ifd/{ushort=40091}
jpg|System.Title|Remove|/xmp/dc:title
jpg|System.Title|Remove|/app1/ifd/exif/{ushort=37510}
jpg|System.Title|Remove|/xmp/<xmpalt>exif:UserComment
jpg|System.Title|Remove|/app1/ifd/{ushort=270}
jpg|System.Title|Remove|/app13/irb/8bimiptc/iptc/caption
jpg|System.Title|Remove|/xmp/dc:description
tiff|System.Title|Read|/ifd/{ushort=40091}
tiff|System.Title|Read|/ifd/xmp/<xmpalt>dc:title
tiff|System.Title|Read|/ifd/xmp/dc:title
tiff|System.Title|Read|/ifd/exif/{ushort=37510}
tiff|System.Title|Read|/ifd/{ushort=270}
tiff|System.Title|Read|/ifd/iptc/caption
tiff|System.Title|Read|/ifd/xmp/<xmpalt>dc:description
tiff|System.Title|Read|/ifd/xmp/dc:description
tiff|System.Title|Read|/ifd/iptc/caption
tiff|System.Title|Read|/ifd/irb/8bimiptc/iptc/caption
tiff|System.Title|Read|/ifd/xmp/<xmpalt>exif:UserComment
tiff|System.Title|Write|/ifd/{ushort=40091}
tiff|System.Title|Write|/ifd/xmp/dc:title
tiff|System.Title|Write|/ifd/xmp/<xmpalt>dc:title
tiff|System.Title|Write|/ifd/exif/{ushort=37510}
tiff|System.Title|Write|/ifd/xmp/<xmpalt>exif:UserComment
tiff|System.Title|Write|/ifd/{ushort=270}
tiff|System.Title|Write|/ifd/iptc/caption
tiff|System.Title|Write|/ifd/irb/8bimiptc/iptc/caption
tiff|System.Title|Write|/ifd/xmp/dc:description
tiff|System.Title|Write|/ifd/xmp/<xmpalt>dc:description
tiff|System.Title|Remove|/ifd/{ushort=40091}
tiff|System.Title|Remove|/ifd/xmp/dc:title
tiff|System.Title|Remove|/ifd/exif/{ushort=37510}
tiff|System.Title|Remove|/ifd/xmp/<xmpalt>exif:UserComment
tiff|System.Title|Remove|/ifd/{ushort=270}
tiff|System.Title|Remove|/ifd/iptc/caption
tiff|System.Title|Remove|/ifd/irb/8bimiptc/iptc/caption
tiff|System.Title|Remove|/ifd/xmp/dc:description
jpg|System.Author|Read|/app1/ifd/{ushort=315}
jpg|System.Author|Read|/app13/irb/8bimiptc/iptc/by-line
jpg|System.Author|Read|/xmp/<xmpseq>dc:creator
jpg|System.Author|Read|/app13/irb/8bimiptc/iptc/by-line
jpg|System.Author|Read|/app1/ifd/{ushort=40093}
jpg|System.Author|Read|/xmp/tiff:artist
jpg|System.Author|Write|/xmp/<xmpseq>dc:creator
jpg|System.Author|Write|/xmp/tiff:artist
jpg|System.Author|Write|/app13/irb/8bimiptc/iptc/by-line
jpg|System.Author|Write|/app1/ifd/{ushort=315}
jpg|System.Author|Write|/app1/ifd/{ushort=40093}
jpg|System.Author|Remove|/xmp/dc:creator
jpg|System.Author|Remove|/xmp/tiff:artist
jpg|System.Author|Remove|/app13/irb/8bimiptc/iptc/by-line
jpg|System.Author|Remove|/app1/ifd/{ushort=315}
jpg|System.Author|Remove|/app1/ifd/{ushort=40093}
tiff|System.Author|Read|/ifd/{ushort=315}
tiff|System.Author|Read|/ifd/iptc/by-line
tiff|System.Author|Read|/ifd/xmp/<xmpseq>dc:creator
tiff|System.Author|Read|/ifd/iptc/by-line
tiff|System.Author|Read|/ifd/{ushort=40093}
tiff|System.Author|Read|/ifd/irb/8bimiptc/iptc/by-line
tiff|System.Author|Read|/ifd/xmp/tiff:artist
tiff|System.Author|Write|/ifd/xmp/<xmpseq>dc:creator
tiff|System.Author|Write|/ifd/xmp/tiff:artist
tiff|System.Author|Write|/ifd/iptc/by-line
tiff|System.Author|Write|/ifd/{ushort=315}
tiff|System.Author|Write|/ifd/{ushort=40093}
tiff|System.Author|Write|/ifd/iptc/by-line
tiff|System.Author|Remove|/ifd/xmp/dc:creator
tiff|System.Author|Remove|/ifd/xmp/tiff:artist
tiff|System.Author|Remove|/ifd/iptc/by-line
tiff|System.Author|Remove|/ifd/irb/8bimiptc/iptc/by-line
tiff|System.Author|Remove|/ifd/{ushort=315}
tiff|System.Author|Remove|/ifd/{ushort=40093}
jpg|System.Subject|Read|/app1/ifd/{ushort=40095}
jpg|System.Subject|Read|/app1/ifd/{ushort=270}
jpg|System.Subject|Write|/app1/ifd/{ushort=40095}
jpg|System.Subject|Remove|/app1/ifd/{ushort=40095}
jpg|System.Subject|Remove|/app1/ifd/{ushort=270}
tiff|System.Subject|Read|/ifd/{ushort=40095}
tiff|System.Subject|Read|/ifd/{ushort=270}
tiff|System.Subject|Write|/ifd/{ushort=40095}
tiff|System.Subject|Remove|/ifd/{ushort=40095}
tiff|System.Subject|Remove|/ifd/{ushort=270}
jpg|System.Keywords|Read|/xmp/<xmpbag>dc:subject
jpg|System.Keywords|Read|/app13/irb/8bimiptc/iptc/keywords
jpg|System.Keywords|Read|/app1/ifd/{ushort=18247}
jpg|System.Keywords|Read|/app1/ifd/{ushort=40094}
jpg|System.Keywords|Write|/xmp/<xmpbag>dc:subject
jpg|System.Keywords|Write|/app13/irb/8bimiptc/iptc/keywords
jpg|System.Keywords|Write|/app1/ifd/{ushort=18247}
jpg|System.Keywords|Write|/app1/ifd/{ushort=40094}
jpg|System.Keywords|Write|/xmp/<xmpbag>MicrosoftPhoto:LastKeywordXMP
jpg|System.Keywords|Write|/xmp/<xmpbag>MicrosoftPhoto:LastKeywordIPTC
jpg|System.Keywords|Remove|/xmp/dc:subject
jpg|System.Keywords|Remove|/app13/irb/8bimiptc/iptc/keywords
jpg|System.Keywords|Remove|/app1/ifd/{ushort=18247}
jpg|System.Keywords|Remove|/app1/ifd/{ushort=40094}
jpg|System.Keywords|Remove|/xmp/<xmpbag>MicrosoftPhoto:LastKeywordXMP
jpg|System.Keywords|Remove|/xmp/<xmpbag>MicrosoftPhoto:LastKeywordIPTC
tiff|System.Keywords|Read|/ifd/xmp/<xmpbag>dc:subject
tiff|System.Keywords|Read|/ifd/iptc/keywords
tiff|System.Keywords|Read|/ifd/{ushort=18247}
tiff|System.Keywords|Read|/ifd/{ushort=40094}
tiff|System.Keywords|Read|/ifd/irb/8bimiptc/iptc/keywords
tiff|System.Keywords|Write|/ifd/xmp/<xmpbag>dc:subject
tiff|System.Keywords|Write|/ifd/iptc/keywords
tiff|System.Keywords|Write|/ifd/irb/8bimiptc/iptc/keywords
tiff|System.Keywords|Write|/ifd/{ushort=18247}
tiff|System.Keywords|Write|/ifd/{ushort=40094}
tiff|System.Keywords|Write|/ifd/xmp/<xmpbag>MicrosoftPhoto:LastKeywordXMP
tiff|System.Keywords|Write|/ifd/xmp/<xmpbag>MicrosoftPhoto:LastKeywordIPTC
tiff|System.Keywords|Write|/ifd/xmp/<xmpbag>MicrosoftPhoto:LastKeywordIPTC_TIFF_IRB
tiff|System.Keywords|Remove|/ifd/xmp/dc:subject
tiff|System.Keywords|Remove|/ifd/iptc/keywords
tiff|System.Keywords|Remove|/ifd/irb/8bimiptc/iptc/keywords
tiff|System.Keywords|Remove|/ifd/{ushort=18247}
tiff|System.Keywords|Remove|/ifd/{ushort=40094}
tiff|System.Keywords|Remove|/ifd/xmp/<xmpbag>MicrosoftPhoto:LastKeywordXMP
tiff|System.Keywords|Remove|/ifd/xmp/<xmpbag>MicrosoftPhoto:LastKeywordIPTC
tiff|System.Keywords|Remove|/ifd/xmp/<xmpbag>MicrosoftPhoto:LastKeywordIPTC_TIFF_IRB
jpg|System.Comment|Read|/app1/ifd/{ushort=40092}
jpg|System.Comment|Read|/app1/ifd/{ushort=37510}
jpg|System.Comment|Read|/xmp/<xmpalt>exif:UserComment
jpg|System.Comment|Write|/app1/ifd/{ushort=40092}
jpg|System.Comment|Remove|/app1/ifd/{ushort=40092}
jpg|System.Comment|Remove|/app1/ifd/exif/{ushort=37510}
jpg|System.Comment|Remove|/xmp/exif:UserComment
tiff|System.Comment|Read|/ifd/{ushort=40092}
tiff|System.Comment|Read|/ifd/{ushort=37510}
tiff|System.Comment|Read|/ifd/xmp/<xmpalt>exif:UserComment
tiff|System.Comment|Write|/ifd/{ushort=40092}
tiff|System.Comment|Remove|/ifd/{ushort=40092}
tiff|System.Comment|Remove|/ifd/{ushort=37510}
tiff|System.Comment|Remove|/ifd/xmp/exif:UserComment
jpg|System.Copyright|Read|/app1/ifd/{ushort=33432}
jpg|System.Copyright|Read|/app13/irb/8bimiptc/iptc/copyright notice
jpg|System.Copyright|Read|/xmp/<xmpalt>dc:rights
jpg|System.Copyright|Read|/xmp/dc:rights
jpg|System.Copyright|Read|/app13/irb/8bimiptc/iptc/copyright notice
jpg|System.Copyright|Write|/xmp/dc:rights
jpg|System.Copyright|Write|/xmp/<xmpalt>dc:rights
jpg|System.Copyright|Write|/app13/irb/8bimiptc/iptc/copyright notice
jpg|System.Copyright|Write|/app1/ifd/{ushort=33432}
jpg|System.Copyright|Remove|/xmp/dc:rights
jpg|System.Copyright|Remove|/app13/irb/8bimiptc/iptc/copyright notice
jpg|System.Copyright|Remove|/app1/ifd/{ushort=33432}
tiff|System.Copyright|Read|/ifd/{ushort=33432}
tiff|System.Copyright|Read|/ifd/iptc/copyright notice
tiff|System.Copyright|Read|/ifd/xmp/<xmpalt>dc:rights
tiff|System.Copyright|Read|/ifd/xmp/dc:rights
tiff|System.Copyright|Read|/ifd/iptc/copyright notice
tiff|System.Copyright|Read|/ifd/irb/8bimiptc/iptc/copyright notice
tiff|System.Copyright|Write|/ifd/xmp/dc:rights
tiff|System.Copyright|Write|/ifd/xmp/<xmpalt>dc:rights
tiff|System.Copyright|Write|/ifd/iptc/copyright notice
tiff|System.Copyright|Write|/ifd/irb/8bimiptc/iptc/copyright notice
tiff|System.Copyright|Write|/ifd/{ushort=33432}
tiff|System.Copyright|Remove|/ifd/xmp/dc:rights
tiff|System.Copyright|Remove|/ifd/iptc/copyright notice
tiff|System.Copyright|Remove|/ifd/irb/8bimiptc/iptc/copyright notice
tiff|System.Copyright|Remove|/ifd/{ushort=33432}
jpg|System.ApplicationName|Read|/app1/ifd/{ushort=305}
jpg|System.ApplicationName|Read|/app13/irb/8bimiptc/iptc/Originating Program
jpg|System.ApplicationName|Read|/xmp/xmp:CreatorTool
jpg|System.ApplicationName|Read|/xmp/xmp:creatortool
jpg|System.ApplicationName|Read|/xmp/tiff:Software
jpg|System.ApplicationName|Read|/xmp/tiff:software
jpg|System.ApplicationName|Read|/app13/irb/8bimiptc/iptc/Originating Program
jpg|System.ApplicationName|Write|/app1/ifd/{ushort=305}
jpg|System.ApplicationName|Write|/xmp/xmp:CreatorTool
jpg|System.ApplicationName|Write|/xmp/xmp:creatortool
jpg|System.ApplicationName|Write|/xmp/tiff:Software
jpg|System.ApplicationName|Write|/xmp/tiff:software
jpg|System.ApplicationName|Write|/app13/irb/8bimiptc/iptc/Originating Program
jpg|System.ApplicationName|Remove|/app1/ifd/{ushort=305}
jpg|System.ApplicationName|Remove|/xmp/xmp:CreatorTool
jpg|System.ApplicationName|Remove|/xmp/xmp:creatortool
jpg|System.ApplicationName|Remove|/xmp/tiff:Software
jpg|System.ApplicationName|Remove|/xmp/tiff:software
jpg|System.ApplicationName|Remove|/app13/irb/8bimiptc/iptc/Originating Program
tiff|System.ApplicationName|Read|/ifd/{ushort=305}
tiff|System.ApplicationName|Read|/ifd/iptc/Originating Program
tiff|System.ApplicationName|Read|/ifd/xmp/xmp:CreatorTool
tiff|System.ApplicationName|Read|/ifd/xmp/xmp:creatortool
tiff|System.ApplicationName|Read|/ifd/xmp/tiff:Software
tiff|System.ApplicationName|Read|/ifd/xmp/tiff:software
tiff|System.ApplicationName|Read|/ifd/iptc/Originating Program
tiff|System.ApplicationName|Read|/ifd/irb/8bimiptc/iptc/Originating Program
tiff|System.ApplicationName|Write|/ifd/{ushort=305}
tiff|System.ApplicationName|Write|/ifd/xmp/xmp:CreatorTool
tiff|System.ApplicationName|Write|/ifd/xmp/xmp:creatortool
tiff|System.ApplicationName|Write|/ifd/xmp/tiff:Software
tiff|System.ApplicationName|Write|/ifd/xmp/tiff:software
tiff|System.ApplicationName|Write|/ifd/iptc/Originating Program
tiff|System.ApplicationName|Write|/ifd/irb/8bimiptc/iptc/Originating Program
tiff|System.ApplicationName|Remove|/ifd/{ushort=305}
tiff|System.ApplicationName|Remove|/ifd/xmp/xmp:CreatorTool
tiff|System.ApplicationName|Remove|/ifd/xmp/xmp:creatortool
tiff|System.ApplicationName|Remove|/ifd/xmp/tiff:Software
tiff|System.ApplicationName|Remove|/ifd/xmp/tiff:software
tiff|System.ApplicationName|Remove|/ifd/iptc/Originating Program
tiff|System.ApplicationName|Remove|/ifd/irb/8bimiptc/iptc/Originating Program
jpg|System.Rating|Read|/app1/ifd/{ushort=18249}
jpg|System.Rating|Read|/xmp/MicrosoftPhoto:Rating
jpg|System.Rating|Write|/app1/ifd/{ushort=18249}
jpg|System.Rating|Write|/xmp/MicrosoftPhoto:Rating
jpg|System.Rating|Remove|/app1/ifd/{ushort=18249}
jpg|System.Rating|Remove|/xmp/microsoftphoto:rating
tiff|System.Rating|Read|/ifd/{ushort=18249}
tiff|System.Rating|Read|/ifd/xmp/MicrosoftPhoto:Rating
tiff|System.Rating|Write|/ifd/{ushort=18249}
tiff|System.Rating|Write|/ifd/xmp/MicrosoftPhoto:Rating
tiff|System.Rating|Remove|/ifd/{ushort=18249}
tiff|System.Rating|Remove|/ifd/xmp/microsoftphoto:rating
jpg|System.SimpleRating|Read|/app1/ifd/{ushort=18246}
jpg|System.SimpleRating|Read|/xmp/xmp:Rating
jpg|System.SimpleRating|Write|/app1/ifd/{ushort=18246}
jpg|System.SimpleRating|Write|/xmp/xmp:Rating
jpg|System.SimpleRating|Remove|/app1/ifd/{ushort=18246}
jpg|System.SimpleRating|Remove|/xmp/xmp:rating
tiff|System.SimpleRating|Read|/ifd/{ushort=18246}
tiff|System.SimpleRating|Read|/ifd/xmp/xmp:Rating
tiff|System.SimpleRating|Write|/ifd/{ushort=18246}
tiff|System.SimpleRating|Write|/ifd/xmp/xmp:Rating
tiff|System.SimpleRating|Remove|/ifd/{ushort=18246}
tiff|System.SimpleRating|Remove|/ifd/xmp/xmp:rating
jpg|System.Photo.CameraManufacturer|Read|/app1/ifd/{ushort=271}
jpg|System.Photo.CameraManufacturer|Read|/xmp/tiff:Make
jpg|System.Photo.CameraManufacturer|Read|/xmp/tiff:make
jpg|System.Photo.CameraManufacturer|Write|/app1/ifd/{ushort=271}
jpg|System.Photo.CameraManufacturer|Write|/xmp/tiff:Make
jpg|System.Photo.CameraManufacturer|Write|/xmp/tiff:make
jpg|System.Photo.CameraManufacturer|Remove|/app1/ifd/{ushort=271}
jpg|System.Photo.CameraManufacturer|Remove|/xmp/tiff:Make
jpg|System.Photo.CameraManufacturer|Remove|/xmp/tiff:make
tiff|System.Photo.CameraManufacturer|Read|/ifd/{ushort=271}
tiff|System.Photo.CameraManufacturer|Read|/ifd/xmp/tiff:Make
tiff|System.Photo.CameraManufacturer|Read|/ifd/xmp/tiff:make
tiff|System.Photo.CameraManufacturer|Write|/ifd/{ushort=271}
tiff|System.Photo.CameraManufacturer|Write|/ifd/xmp/tiff:Make
tiff|System.Photo.CameraManufacturer|Write|/ifd/xmp/tiff:make
tiff|System.Photo.CameraManufacturer|Remove|/ifd/{ushort=271}
tiff|System.Photo.CameraManufacturer|Remove|/ifd/xmp/tiff:Make
tiff|System.Photo.CameraManufacturer|Remove|/ifd/xmp/tiff:make
jpg|System.Photo.CameraModel|Read|/app1/ifd/{ushort=272}
jpg|System.Photo.CameraModel|Read|/xmp/tiff:Model
jpg|System.Photo.CameraModel|Read|/xmp/tiff:model
jpg|System.Photo.CameraModel|Write|/app1/ifd/{ushort=272}
jpg|System.Photo.CameraModel|Write|/xmp/tiff:Model
jpg|System.Photo.CameraModel|Write|/xmp/tiff:model
jpg|System.Photo.CameraModel|Remove|/app1/ifd/{ushort=272}
jpg|System.Photo.CameraModel|Remove|/xmp/tiff:Model
jpg|System.Photo.CameraModel|Remove|/xmp/tiff:model
tiff|System.Photo.CameraModel|Read|/ifd/{ushort=272}
tiff|System.Photo.CameraModel|Read|/ifd/xmp/tiff:Model
tiff|System.Photo.CameraModel|Read|/ifd/xmp/tiff:model
tiff|System.Photo.CameraModel|Write|/ifd/{ushort=272}
tiff|System.Photo.CameraModel|Write|/ifd/xmp/tiff:Model
tiff|System.Photo.CameraModel|Write|/ifd/xmp/tiff:model
tiff|System.Photo.CameraModel|Remove|/ifd/{ushort=272}
tiff|System.Photo.CameraModel|Remove|/ifd/xmp/tiff:Model
tiff|System.Photo.CameraModel|Remove|/ifd/xmp/tiff:model
jpg|System.Photo.DateTaken|Read|/app1/ifd/exif/{ushort=36867}
jpg|System.Photo.DateTaken|Read|/app13/irb/8bimiptc/iptc/date created
jpg|System.Photo.DateTaken|Read|/xmp/xmp:CreateDate
jpg|System.Photo.DateTaken|Read|/app1/ifd/exif/{ushort=36868}
jpg|System.Photo.DateTaken|Read|/app13/irb/8bimiptc/iptc/date created
jpg|System.Photo.DateTaken|Read|/xmp/exif:DateTimeOriginal
jpg|System.Photo.DateTaken|Write|/app1/ifd/exif/{ushort=36867}
jpg|System.Photo.DateTaken|Write|/app13/irb/8bimiptc/iptc/date created
jpg|System.Photo.DateTaken|Write|/xmp/xmp:CreateDate
jpg|System.Photo.DateTaken|Write|/app1/ifd/exif/{ushort=36868}
jpg|System.Photo.DateTaken|Write|/xmp/exif:DateTimeOriginal
jpg|System.Photo.DateTaken|Remove|/app1/ifd/exif/{ushort=36867}
jpg|System.Photo.DateTaken|Remove|/app1/ifd/exif/{ushort=37521}
jpg|System.Photo.DateTaken|Remove|/app1/ifd/exif/{ushort=36868}
jpg|System.Photo.DateTaken|Remove|/app1/ifd/exif/{ushort=37522}
jpg|System.Photo.DateTaken|Remove|/xmp/exif:DateTimeOriginal
jpg|System.Photo.DateTaken|Remove|/xmp/xmp:CreateDate
jpg|System.Photo.DateTaken|Remove|/app13/irb/8bimiptc/iptc/date created
jpg|System.Photo.DateTaken|Remove|/app13/irb/8bimiptc/iptc/time created
tiff|System.Photo.DateTaken|Read|/ifd/exif/{ushort=36867}
tiff|System.Photo.DateTaken|Read|/ifd/iptc/date created
tiff|System.Photo.DateTaken|Read|/ifd/xmp/xmp:CreateDate
tiff|System.Photo.DateTaken|Read|/ifd/exif/{ushort=36868}
tiff|System.Photo.DateTaken|Read|/ifd/iptc/date created
tiff|System.Photo.DateTaken|Read|/ifd/irb/8bimiptc/iptc/date created
tiff|System.Photo.DateTaken|Read|/ifd/xmp/exif:DateTimeOriginal
tiff|System.Photo.DateTaken|Write|/ifd/exif/{ushort=36867}
tiff|System.Photo.DateTaken|Write|/ifd/iptc/date created
tiff|System.Photo.DateTaken|Write|/ifd/xmp/xmp:CreateDate
tiff|System.Photo.DateTaken|Write|/ifd/exif/{ushort=36868}
tiff|System.Photo.DateTaken|Write|/ifd/irb/8bimiptc/iptc/date created
tiff|System.Photo.DateTaken|Write|/ifd/xmp/exif:DateTimeOriginal
tiff|System.Photo.DateTaken|Remove|/ifd/exif/{ushort=36867}
tiff|System.Photo.DateTaken|Remove|/ifd/exif/{ushort=37521}
tiff|System.Photo.DateTaken|Remove|/ifd/exif/{ushort=36868}
tiff|System.Photo.DateTaken|Remove|/ifd/exif/{ushort=37522}
tiff|System.Photo.DateTaken|Remove|/ifd/xmp/exif:DateTimeOriginal
tiff|System.Photo.DateTaken|Remove|/ifd/xmp/xmp:CreateDate
tiff|System.Photo.DateTaken|Remove|/ifd/iptc/date created
tiff|System.Photo.DateTaken|Remove|/ifd/iptc/time created
tiff|System.Photo.DateTaken|Remove|/ifd/irb/8bimiptc/iptc/date created
tiff|System.Photo.DateTaken|Remove|/ifd/irb/8bimiptc/iptc/time created
png|System.Photo.DateTaken|Read|/[*]tEXt/Creation Time
png|System.Photo.DateTaken|Write|/[*]tEXt/Creation Time
png|System.Photo.DateTaken|Remove|/[*]tEXt/Creation Time

""";

    /// <summary>Each text policy reads the first documented path that holds a value, in the documented order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextPoliciesReadTheFirstPathWithAValue()
    {
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            foreach (var policy in TextPolicies)
            {
                CheckPrecedence(container, policy, failures, static (metadata, name) => metadata.GetQuery(name) as string);
            }
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>The author policy reads the first documented path that holds a value and returns a string array.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AuthorPolicyReadsTheFirstPathWithAValue()
    {
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            CheckPrecedence(container, AuthorPolicy, failures, static (metadata, name) => ((string[]?)metadata.GetQuery(name))?[0]);
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>The keywords policy merges the values of every documented path, in the documented order, without repeating a keyword.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeywordsPolicyMergesTheDocumentedPaths()
    {
        foreach (var container in Containers)
        {
            var metadata = new BitmapMetadata(container);
            var reads = Paths[$"{container}|{KeywordsPolicy}|{Read}"];
            for (var i = reads.Count - 1; i >= 0; i--)
            {
                metadata.SetQuery(reads[i], Stored(reads[i], $"key{i}", true));
            }

            var expected = new List<string>();
            for (var i = 0; i < reads.Count; i++)
            {
                expected.Add($"key{i}");
            }

            await Assert.That(string.Join(",", (string[])metadata.GetQuery(KeywordsPolicy)!)).IsEqualTo(string.Join(",", expected));
        }
    }

    /// <summary>Setting a text policy writes the documented write paths and the value reads back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextPoliciesWriteTheDocumentedPaths()
    {
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            foreach (var policy in TextPolicies)
            {
                var metadata = new BitmapMetadata(container);
                metadata.SetQuery(policy, WrittenText);
                CheckWritten(metadata, $"{container}|{policy}", failures);
                if (metadata.GetQuery(policy) as string != WrittenText)
                {
                    failures.Add($"{container} {policy}: value did not read back");
                }
            }
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>Setting a list policy writes the documented write paths and the list reads back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListPoliciesWriteTheDocumentedPaths()
    {
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            foreach (var policy in ListPolicies)
            {
                var metadata = new BitmapMetadata(container);
                metadata.SetQuery(policy, OneTwo);
                CheckWritten(metadata, $"{container}|{policy}", failures);
                if (metadata.GetQuery(policy) is not string[] list || string.Join(",", list) != string.Join(",", OneTwo))
                {
                    failures.Add($"{container} {policy}: list did not read back");
                }
            }
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>The Windows XP tags hold null-terminated UTF-16 text and list policies join their items with a semicolon there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XpTagsHoldUtf16TextAndSemicolonLists()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery(TitlePolicy, "Dune");
        metadata.SetQuery(KeywordsPolicy, SandWorm);
        await Assert.That(Encoding.Unicode.GetString((byte[])metadata.GetQuery("/app1/ifd/{ushort=40091}")!)).IsEqualTo("Dune\0");
        await Assert.That(Encoding.Unicode.GetString((byte[])metadata.GetQuery("/app1/ifd/{ushort=40094}")!)).IsEqualTo("sand;worm\0");
        await Assert.That(Encoding.Unicode.GetString((byte[])metadata.GetQuery("/app1/ifd/{ushort=18247}")!)).IsEqualTo("sand;worm\0");
    }

    /// <summary>Removing a policy removes the documented remove paths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingAPolicyRemovesTheDocumentedPaths()
    {
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            foreach (var policy in TextPolicies)
            {
                var metadata = new BitmapMetadata(container);
                metadata.SetQuery(policy, WrittenText);
                var removed = Paths[$"{container}|{policy}|{Remove}"];
                foreach (var path in removed)
                {
                    metadata.SetQuery(path, WrittenText);
                }

                metadata.RemoveQuery(policy);
                foreach (var path in removed)
                {
                    if (metadata.ContainsQuery(path))
                    {
                        failures.Add($"{container} {policy}: {path} was not removed");
                    }
                }
            }
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>The capture date reads the documented paths in order and returns a FILETIME.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DateTakenReadsTheDocumentedPaths()
    {
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            foreach (var path in Paths[$"{container}|{DateTakenPolicy}|{Read}"])
            {
                var metadata = new BitmapMetadata(container);
                metadata.SetQuery(path, DateText(path));
                var expected = path.Contains("iptc", StringComparison.Ordinal) ? CaptureDay : CaptureTime;
                if (ReadDate(metadata) != expected)
                {
                    failures.Add($"{container} {path}: {ReadDate(metadata)}");
                }
            }
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>Setting the capture date writes the documented write paths in their documented formats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DateTakenWritesTheDocumentedPaths()
    {
        var fileTime = CaptureTime.ToFileTime();
        var time = new FILETIME { dwLowDateTime = unchecked((int)fileTime), dwHighDateTime = unchecked((int)(fileTime >> 32)) };
        var failures = new List<string>();
        foreach (var container in Containers)
        {
            var metadata = new BitmapMetadata(container);
            metadata.SetQuery(DateTakenPolicy, time);
            foreach (var path in Paths[$"{container}|{DateTakenPolicy}|{Write}"])
            {
                if (metadata.GetQuery(path) as string != DateText(path))
                {
                    failures.Add($"{container} {path}: {metadata.GetQuery(path)}");
                }
            }
        }

        await Assert.That(string.Join("; ", failures)).IsEqualTo(string.Empty);
    }

    /// <summary>The PNG policy of the capture date is the only PNG policy; it uses the Creation Time text chunk.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PngSupportsOnlyTheCaptureDatePolicy()
    {
        var utc = DateTime.SpecifyKind(CaptureTime, DateTimeKind.Utc);
        var metadata = FirstFrameMetadata(Png(("tEXt", TextChunk("Creation Time", utc.ToString("R", CultureInfo.InvariantCulture)))));
        var read = (FILETIME)metadata.GetQuery(DateTakenPolicy)!;
        await Assert.That(DateTime.FromFileTimeUtc(((long)read.dwHighDateTime << 32) + (uint)read.dwLowDateTime)).IsEqualTo(utc);
        await Assert.That(metadata.Title).IsNull();
        await Assert.That(metadata.Rating).IsEqualTo(0);
        await Assert.That(metadata.ContainsQuery(TitlePolicy)).IsFalse();
        var created = new BitmapMetadata("png");
        created.SetQuery(DateTakenPolicy, read);
        await Assert.That(created.ContainsQuery(PngCreationTime)).IsTrue();
        await Assert.That(() => created.SetQuery(TitlePolicy, WrittenText)).ThrowsExactly<NotSupportedException>();
        created.RemoveQuery(DateTakenPolicy);
        await Assert.That(created.ContainsQuery(PngCreationTime)).IsFalse();
    }

    /// <summary>The simple rating reads the 18246 tag and the XMP rating, as an unsigned 32-bit value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimpleRatingReadsTheDocumentedPaths()
    {
        foreach (var container in Containers)
        {
            var prefix = container == "jpg" ? "/app1/ifd" : "/ifd";
            var xmp = container == "jpg" ? "/xmp" : "/ifd/xmp";
            var metadata = new BitmapMetadata(container);
            metadata.SetQuery($"{xmp}/xmp:Rating", "3");
            await Assert.That(Check(metadata, $"{SimpleRatingPolicy} => uint32:3")).IsEqualTo(string.Empty);
            BitmapMetadataTestValues.Fill(metadata, $"{prefix}/{{ushort=18246}} <= uint16:4");
            await Assert.That(Check(metadata, $"{SimpleRatingPolicy} => uint32:4")).IsEqualTo(string.Empty);
        }
    }

    /// <summary>The simple rating writes the 18246 tag and the XMP rating and no other rating path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimpleRatingWritesTheDocumentedPaths()
    {
        foreach (var container in Containers)
        {
            var prefix = container == "jpg" ? "/app1/ifd" : "/ifd";
            var xmp = container == "jpg" ? "/xmp" : "/ifd/xmp";
            var written = new BitmapMetadata(container);
            written.Rating = TwoStars;
            var mismatches = Check(written, $"{prefix}/{{ushort=18246}} => uint16:2", $"{xmp}/xmp:Rating => string:2", $"{prefix}/{{ushort=18249}} => null");
            await Assert.That(mismatches).IsEqualTo(string.Empty);
            await Assert.That(written.Rating).IsEqualTo(TwoStars);
        }
    }

    /// <summary>The rating policy reads and writes the Microsoft rating tag and the Microsoft Photo XMP rating from 0 to 99.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RatingPolicyUsesTheDocumentedPaths()
    {
        var metadata = new BitmapMetadata("jpg");
        BitmapMetadataTestValues.Fill(metadata, $"{RatingPolicy} <= uint16:75");
        var mismatches = Check(metadata, "/app1/ifd/{ushort=18249} => uint16:75", "/xmp/MicrosoftPhoto:Rating => string:75", $"{RatingPolicy} => uint32:75");
        metadata.RemoveQuery(RatingPolicy);
        await Assert.That(mismatches).IsEqualTo(string.Empty);
        await Assert.That(metadata.ContainsQuery("/app1/ifd/{ushort=18249}")).IsFalse();
        await Assert.That(metadata.GetQuery(RatingPolicy)).IsNull();
    }

    /// <summary>Checks that every documented write path of a policy exists.</summary>
    /// <param name="metadata">The metadata a policy was written to.</param>
    /// <param name="prefix">The <c>container|policy</c> prefix of the table key.</param>
    /// <param name="failures">Receives the paths that are missing.</param>
    private static void CheckWritten(BitmapMetadata metadata, string prefix, List<string> failures)
    {
        foreach (var path in Paths[$"{prefix}|{Write}"])
        {
            if (!metadata.ContainsQuery(path))
            {
                failures.Add($"{prefix}: {path} was not written");
            }
        }
    }

    /// <summary>Reads the capture date policy as a local date and time.</summary>
    /// <param name="metadata">The metadata.</param>
    /// <returns>The local date and time, or null when the policy has no value.</returns>
    private static DateTime? ReadDate(BitmapMetadata metadata)
    {
        return metadata.GetQuery(DateTakenPolicy) is FILETIME time
            ? DateTime.FromFileTime(((long)time.dwHighDateTime << 32) + (uint)time.dwLowDateTime)
            : (DateTime?)null;
    }

    /// <summary>Gets the text of the capture time in the format a documented path stores.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The IPTC, XMP or EXIF date text.</returns>
    private static string DateText(string path)
    {
        if (path.Contains("iptc", StringComparison.Ordinal))
        {
            return IptcDate;
        }

        return path.Contains("xmp", StringComparison.Ordinal) ? XmpDate : ExifDate;
    }

    /// <summary>Reads a policy once for every documented path that is the only path with a value, and for every earlier and later pair.</summary>
    /// <param name="container">The container short name.</param>
    /// <param name="policy">The policy.</param>
    /// <param name="failures">Receives the mismatches.</param>
    /// <param name="read">Reads the policy value as text.</param>
    private static void CheckPrecedence(string container, string policy, List<string> failures, Func<BitmapMetadata, string, string?> read)
    {
        var reads = Paths[$"{container}|{policy}|{Read}"];
        var isList = Array.IndexOf(ListPolicies, policy) >= 0;
        for (var i = 0; i < reads.Count; i++)
        {
            var single = new BitmapMetadata(container);
            single.SetQuery(reads[i], Stored(reads[i], $"v{i}", isList));
            if (read(single, policy) != $"v{i}")
            {
                failures.Add($"{container} {policy}: {reads[i]} alone gave {read(single, policy)}");
            }

            CheckPairs(container, policy, reads, i, failures, read);
        }
    }

    /// <summary>Checks that a path wins over every later path of the list that stores a different entry.</summary>
    /// <param name="container">The container short name.</param>
    /// <param name="policy">The policy.</param>
    /// <param name="reads">The documented read paths.</param>
    /// <param name="first">The index of the path that must win.</param>
    /// <param name="failures">Receives the mismatches.</param>
    /// <param name="read">Reads the policy value as text.</param>
    private static void CheckPairs(string container, string policy, List<string> reads, int first, List<string> failures, Func<BitmapMetadata, string, string?> read)
    {
        var isList = Array.IndexOf(ListPolicies, policy) >= 0;
        for (var later = first + 1; later < reads.Count; later++)
        {
            if (IsRepeated(reads, first, later))
            {
                continue;
            }

            var both = new BitmapMetadata(container);
            both.SetQuery(reads[later], Stored(reads[later], $"v{later}", isList));
            both.SetQuery(reads[first], Stored(reads[first], $"v{first}", isList));
            if (read(both, policy) != $"v{first}")
            {
                failures.Add($"{container} {policy}: {reads[first]} did not win over {reads[later]}");
            }
        }
    }

    /// <summary>Determines whether a later path stores the entry of the earlier path or of a path before it, so that it cannot be read instead.</summary>
    /// <param name="reads">The documented read paths.</param>
    /// <param name="first">The index of the earlier path.</param>
    /// <param name="later">The index of the later path.</param>
    /// <returns>Whether the later path addresses the entry of a path at or before the earlier path.</returns>
    private static bool IsRepeated(List<string> reads, int first, int later)
    {
        for (var index = 0; index <= first; index++)
        {
            if (Key(reads[index]) == Key(reads[later]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Normalizes a path so that paths of the same stored entry compare equal.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The path without implied blocks and in lower case.</returns>
    private static string Key(string path)
    {
        var start = path.IndexOf('<', StringComparison.Ordinal);
        var end = path.IndexOf('>', StringComparison.Ordinal);
        return (start < 0 ? path : path.Remove(start, end - start + 1)).ToLowerInvariant();
    }

    /// <summary>Creates the value a documented path stores for a text.</summary>
    /// <param name="path">The path.</param>
    /// <param name="text">The text.</param>
    /// <param name="isList">Whether the policy value is a list.</param>
    /// <returns>The stored value: UTF-16 bytes for the Windows XP tags, a string array for IPTC and XMP arrays, otherwise a string.</returns>
    private static object Stored(string path, string text, bool isList)
    {
        if (IsXpTag(path))
        {
            return Encoding.Unicode.GetBytes($"{text}\0");
        }

        return IsArrayPath(path, isList) ? new[] { text } : text;
    }

    /// <summary>Determines whether a documented path is one of the Windows XP or Microsoft keyword tags.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Whether the path stores UTF-16 bytes.</returns>
    private static bool IsXpTag(string path)
    {
        foreach (var tag in XpTags)
        {
            if (path.EndsWith($"{{ushort={tag}}}", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a documented path stores a list.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isList">Whether the policy value is a list.</param>
    /// <returns>Whether the path is an XMP bag or sequence, or an IPTC item of a list policy.</returns>
    private static bool IsArrayPath(string path, bool isList) =>
        path.Contains("<xmpbag>", StringComparison.Ordinal) || path.Contains("<xmpseq>", StringComparison.Ordinal) ||
        (isList && path.Contains("/iptc/", StringComparison.Ordinal));

    /// <summary>Parses the documented path table.</summary>
    /// <returns>The path lists by <c>container|policy|kind</c>.</returns>
    private static Dictionary<string, List<string>> ParseTable()
    {
        var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var line in Table.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var fields = line.Split('|', TableFields);
            ref var list = ref CollectionsMarshal.GetValueRefOrAddDefault(result, $"{fields[0]}|{fields[1]}|{fields[2]}", out _);
            list ??= [];
            list.Add(fields[3]);
        }

        return result;
    }
}
