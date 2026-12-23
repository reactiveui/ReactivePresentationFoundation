// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Verifies installed WIC descriptors using seven Windows Desktop 11 reference images.</summary>
[NotInParallel]
public sealed class BitmapDecoderCodecInfoTests
{
    /// <summary>Checks every public property after the decoder stream is disposed.</summary>
    /// <param name="encoded">The reference image.</param>
    /// <param name="expected">Windows WPF metadata.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(
        "Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABACAAAAAAAAAAAADEDgAAxA4AAAAAAAAAAAAAAAD//w==",
        "Microsoft|0af1d87e-fcfe-4188-bdeb-a7906471cbe3|||.bmp,.dib,.rle|BMP Decoder|image/bmp|1.0.0.0|False|" +
        "True|False|1.0.0.0")]
    [Arguments(
        "R0lGODlhAQABAHAAACH5BAEAAAEALAAAAAABAAEAgf8AAAAAAAAAAAAAAAICRAEAOw==",
        "Microsoft|1f8a5601-7d4d-4cbd-9c82-1bc8d4eeb9a5|||.gif|GIF Decoder|image/gif|1.0.0.0|True|True|True|1" +
        ".0.0.0")]
    [Arguments(
        "AAABAAEAAQEAAAEAIAB4AAAAFgAAAIlQTkcNChoKAAAADUlIRFIAAAABAAAAAQgGAAAAHxXEiQAAAAFzUkdCAK7OHOkAAAAEZ0FN" +
        "QQAAsY8L/GEFAAAACXBIWXMAAA7DAAAOwwHHb6hkAAAADUlEQVQYV2P4z8DwHwAFAAH/plybXQAAAABJRU5ErkJggg==",
        "Microsoft|a3a860c4-338f-4c17-919a-fba4b5628f21|||.ico,.icon|ICO Decoder|image/ico,image/x-icon|1.0.0" +
        ".0|False|True|True|1.0.0.0")]
    [Arguments(
        "/9j/4AAQSkZJRgABAQEAYABgAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMU" +
        "FRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQU" +
        "FBQUFBQUFBT/wAARCAABAAEDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUF" +
        "BAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVW" +
        "V1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi" +
        "4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAEC" +
        "AxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVm" +
        "Z2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq" +
        "8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD50ooor8MP9Uz/2Q==",
        "Microsoft|19e4a5aa-5662-4fc5-a0c0-1758028e1057|||.jpeg,.jpe,.jpg,.jfif,.exif|JPEG Decoder|image/jpeg" +
        ",image/jpe,image/jpg|1.0.0.0|False|False|False|1.0.0.0")]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAANSURBVBhXY/jPwPAfAAUAAf+mXJtdAAAAAElFTkSuQmCC",
        "Microsoft|1b7cfaf4-713f-473c-bbcd-6137425faeaf|||.png|PNG Decoder|image/png|1.0.0.0|False|True|False" +
        "|1.0.0.0")]
    [Arguments(
        "SUkqABAAAACAP8AAB/wEABAA/gAEAAEAAAAAAAAAAAEEAAEAAAABAAAAAQEEAAEAAAABAAAAAgEDAAQAAADWAAAAAwEDAAEAAAAF" +
        "AAAABgEDAAEAAAACAAAAEQEEAAEAAAAIAAAAFQEDAAEAAAAEAAAAFgEEAAEAAAABAAAAFwEEAAEAAAAHAAAAGgEFAAEAAADeAAAA" +
        "GwEFAAEAAADmAAAAHAEDAAEAAAABAAAAKAEDAAEAAAACAAAAPQEDAAEAAAACAAAAUgEDAAEAAAACAAAAAAAAAAgACAAIAAgAAHcB" +
        "AOgDAAAAdwEA6AMAAA==",
        "Microsoft|163bcc30-e2e9-4f0b-961d-a3e9fdb788a3|||.tiff,.tif|TIFF Decoder|image/tiff,image/tif|1.0.0." +
        "0|False|True|True|1.0.0.0")]
    [Arguments(
        "SUm8AQgAAAALAAG8AQAQAAAAkgAAAAK8BAABAAAAAAAAAAS8BAABAAAAAAAAAIC8BAABAAAAAQAAAIG8BAABAAAAAQAAAIK8CwAB" +
        "AAAAAADAQoO8CwABAAAAAADAQsC8BAABAAAAogAAAMG8BAABAAAAVgAAAMK8BAABAAAA+AAAAMO8BAABAAAAOwAAAAAAAAAkw91v" +
        "A07+S7GFPXd2jckPV01QSE9UTwARRMBxAAAAAHAAwgNjbCBISMMFRUAAAQAAAAkAJP8ABEKAAAEAAAEBaA0uy5AAAAECAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAEDRyBXTVBIT1RPABFEwAEAAAAAAIAgCAAAAQAAAAYAEv8ABEKAAAEAAAEBm8AAAAECAAAAAAAA" +
        "AAAAAAEDSA==",
        "Microsoft|57a37caa-367a-4540-916b-f183c5093a4b|||.wdp,.jxr|WMPhoto Decoder|image/vnd.ms-photo|1.0.0." +
        "0|False|True|True|1.0.0.0")]
    public Task CodecDescriptorMatchesReference(string encoded, string expected)
    {
        BitmapCodecInfo? info = null;
        BitmapMetadataTestImages.WithDecoder(Convert.FromBase64String(encoded), 1, decoder => info = decoder.CodecInfo);
        return Verify(info!, expected);
    }

    /// <summary>Verifies the descriptor after the decoder is disposed.</summary>
    /// <param name="info">The native snapshot.</param>
    /// <param name="expected">The WPF record.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task Verify(BitmapCodecInfo info, string expected)
    {
        var actual = string.Join(
            "|",
            info.Author,
            info.ContainerFormat,
            info.DeviceManufacturer,
            info.DeviceModels,
            info.FileExtensions,
            info.FriendlyName,
            info.MimeTypes,
            info.SpecificationVersion,
            info.SupportsAnimation,
            info.SupportsLossless,
            info.SupportsMultipleFrames,
            info.Version);
        await Assert.That(actual).IsEqualTo(expected);
    }
}
