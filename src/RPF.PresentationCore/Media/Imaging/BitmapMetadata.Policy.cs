// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Policy conversions adapted from dotnet/wpf v10.0.13 BitmapMetadata.cs.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Provides the WPF policy property surface for bitmap metadata.</summary>
public partial class BitmapMetadata
{
    /// <summary>Gets or sets the application that created the image.</summary>
    public string ApplicationName
    {
        get => GetQuery("System.ApplicationName") as string;
        set => SetQuery("System.ApplicationName", value);
    }

    /// <summary>Gets or sets the image authors.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF returns null when the author policy has no string vector.")]
    public ReadOnlyCollection<string> Author
    {
        get => GetQuery("System.Author") is string[] values ? new ReadOnlyCollection<string>(values) : null;
        set => SetQuery("System.Author", value?.ToArray());
    }

    /// <summary>Gets or sets the camera manufacturer.</summary>
    public string CameraManufacturer
    {
        get => GetQuery("System.Photo.CameraManufacturer") as string;
        set => SetQuery("System.Photo.CameraManufacturer", value);
    }

    /// <summary>Gets or sets the camera model.</summary>
    public string CameraModel
    {
        get => GetQuery("System.Photo.CameraModel") as string;
        set => SetQuery("System.Photo.CameraModel", value);
    }

    /// <summary>Gets or sets the image comment.</summary>
    public string Comment
    {
        get => GetQuery("System.Comment") as string;
        set => SetQuery("System.Comment", value);
    }

    /// <summary>Gets or sets the image copyright.</summary>
    public string Copyright
    {
        get => GetQuery("System.Copyright") as string;
        set => SetQuery("System.Copyright", value);
    }

    /// <summary>Gets or sets the local date and time when the photograph was taken.</summary>
    public string DateTaken
    {
        get
        {
            if (GetQuery("System.Photo.DateTaken") is not FILETIME time)
            {
                return null;
            }

            var fileTime = ((long)time.dwHighDateTime << 32) + (uint)time.dwLowDateTime;
            return DateTime.FromFileTime(fileTime).ToString(CultureInfo.CurrentCulture);
        }

        set
        {
            var fileTime = Convert.ToDateTime(value, CultureInfo.InvariantCulture).ToFileTime();
            var time = new FILETIME
            {
                dwLowDateTime = unchecked((int)fileTime),
                dwHighDateTime = unchecked((int)(fileTime >> 32)),
            };
            SetQuery("System.Photo.DateTaken", time);
        }
    }

    /// <summary>Gets or sets the image keywords.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF returns null when the keywords policy has no string vector.")]
    public ReadOnlyCollection<string> Keywords
    {
        get => GetQuery("System.Keywords") is string[] values ? new ReadOnlyCollection<string>(values) : null;
        set => SetQuery("System.Keywords", value?.ToArray());
    }

    /// <summary>Gets or sets the image rating.</summary>
    public int Rating
    {
        get => GetQuery("System.SimpleRating") is uint rating ? (int)rating : 0;
        set => SetQuery("System.SimpleRating", Convert.ToUInt16(value, CultureInfo.InvariantCulture));
    }

    /// <summary>Gets or sets the image subject.</summary>
    public string Subject
    {
        get => GetQuery("System.Subject") as string;
        set => SetQuery("System.Subject", value);
    }

    /// <summary>Gets or sets the image title.</summary>
    public string Title
    {
        get => GetQuery("System.Title") as string;
        set => SetQuery("System.Title", value);
    }
}

#nullable restore annotations
