// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides information about a bitmap codec.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1496", Justification = "WPF declares this type abstract with virtual, rather than abstract, properties.")]
public abstract class BitmapCodecInfo
{
    /// <summary>Initializes a new instance of the <see cref="BitmapCodecInfo"/> class.</summary>
    protected BitmapCodecInfo()
    {
    }

    /// <summary>Gets the name of the codec author.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual string Author => throw new NotImplementedException();

    /// <summary>Gets the identifier of the codec's container format.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual Guid ContainerFormat => throw new NotImplementedException();

    /// <summary>Gets the name of the device manufacturer.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual string DeviceManufacturer => throw new NotImplementedException();

    /// <summary>Gets the names of the supported device models.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual string DeviceModels => throw new NotImplementedException();

    /// <summary>Gets the file extensions associated with the codec.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual string FileExtensions => throw new NotImplementedException();

    /// <summary>Gets the friendly name of the codec.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual string FriendlyName => throw new NotImplementedException();

    /// <summary>Gets the MIME types associated with the codec.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual string MimeTypes => throw new NotImplementedException();

    /// <summary>Gets the version of the codec's specification.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual Version SpecificationVersion => throw new NotImplementedException();

    /// <summary>Gets a value indicating whether the codec supports animation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual bool SupportsAnimation => throw new NotImplementedException();

    /// <summary>Gets a value indicating whether the codec supports lossless compression.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual bool SupportsLossless => throw new NotImplementedException();

    /// <summary>Gets a value indicating whether the codec supports multiple frames.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual bool SupportsMultipleFrames => throw new NotImplementedException();

    /// <summary>Gets the version of the codec.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base codec properties throw NotImplementedException.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base codec properties throw NotImplementedException.")]
    public virtual Version Version => throw new NotImplementedException();
}
