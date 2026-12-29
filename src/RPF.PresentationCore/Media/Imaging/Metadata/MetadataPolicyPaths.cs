// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Imaging;

/// <summary>Holds the ordered read, write and remove query paths of each photo metadata policy, as the "Photo Metadata Policies" property pages list them.</summary>
internal static class MetadataPolicyPaths
{
    /// <summary>The kind of the paths a policy reads, in order of precedence.</summary>
    internal const string Read = "Read";

    /// <summary>The kind of the paths a policy writes, in order.</summary>
    internal const string Write = "Write";

    /// <summary>The kind of the paths a policy removes, in order.</summary>
    internal const string Remove = "Remove";

    /// <summary>The number of fields of a table line: container, policy, kind and path.</summary>
    private const int TableFields = 4;

    /// <summary>The path lists by <c>container|policy|kind</c>.</summary>
    private static readonly Dictionary<string, string[]> Lists = Parse();

    /// <summary>Gets the documented table: one <c>container|policy|kind|path</c> line per path, in documented order.</summary>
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

    /// <summary>Gets the paths of a policy.</summary>
    /// <param name="format">The container short name: <c>jpg</c>, <c>tiff</c> or <c>png</c>.</param>
    /// <param name="policy">The policy name.</param>
    /// <param name="kind">The kind of path list: <see cref="Read"/>, <see cref="Write"/> or <see cref="Remove"/>.</param>
    /// <returns>The paths in documented order, or an empty array when the policy does not exist for the container.</returns>
    internal static string[] Get(string format, string policy, string kind) => Lists.TryGetValue($"{(format == "wmphoto" ? "tiff" : format)}|{policy}|{kind}", out var paths) ? paths : [];

    /// <summary>Determines whether a path addresses one of the Windows XP tags, which store null-terminated UTF-16 text as bytes.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Whether the last segment is the XP title, comment, author, keywords or subject tag, or the Microsoft keywords tag.</returns>
    internal static bool IsUtf16Tag(string path) =>
        path.EndsWith("{ushort=40091}", StringComparison.Ordinal) || path.EndsWith("{ushort=40092}", StringComparison.Ordinal) ||
        path.EndsWith("{ushort=40093}", StringComparison.Ordinal) || path.EndsWith("{ushort=40094}", StringComparison.Ordinal) ||
        path.EndsWith("{ushort=40095}", StringComparison.Ordinal) || path.EndsWith("{ushort=18247}", StringComparison.Ordinal);

    /// <summary>Determines whether a path addresses an XMP array property or an IPTC item, which hold several values.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Whether the path stores a list.</returns>
    internal static bool IsListPath(string path) =>
        path.Contains("<xmpbag>", StringComparison.Ordinal) || path.Contains("<xmpseq>", StringComparison.Ordinal) || path.Contains("/iptc/", StringComparison.Ordinal);

    /// <summary>Parses the table.</summary>
    /// <returns>The path lists.</returns>
    private static Dictionary<string, string[]> Parse()
    {
        var lists = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var line in Table.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var fields = line.Split('|', TableFields);
            ref var list = ref CollectionsMarshal.GetValueRefOrAddDefault(lists, $"{fields[0]}|{fields[1]}|{fields[2]}", out _);
            list ??= [];
            list.Add(fields[3]);
        }

        var result = new Dictionary<string, string[]>(lists.Count, StringComparer.Ordinal);
        foreach (var (key, list) in lists)
        {
            result.Add(key, [.. list]);
        }

        return result;
    }
}
