// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintDocumentImageableArea.cpp.
namespace System.Printing;

/// <summary>Describes the media size and the printable area of a document, in device-independent units.</summary>
public class PrintDocumentImageableArea
{
    /// <summary>Ties the area to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>Stores the height of the printable area.</summary>
    private double _extentHeight;

    /// <summary>Stores the width of the printable area.</summary>
    private double _extentWidth;

    /// <summary>Stores the height of the media.</summary>
    private double _mediaSizeHeight;

    /// <summary>Stores the width of the media.</summary>
    private double _mediaSizeWidth;

    /// <summary>Stores the distance from the top of the media to the printable area.</summary>
    private double _originHeight;

    /// <summary>Stores the distance from the left edge of the media to the printable area.</summary>
    private double _originWidth;

    /// <summary>Initializes a new instance of the <see cref="PrintDocumentImageableArea"/> class with all sizes zero.</summary>
    internal PrintDocumentImageableArea()
    {
    }

    /// <summary>Gets the height of the printable area.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the area.</exception>
    public double ExtentHeight
    {
        get
        {
            _access.VerifyAccess();
            return _extentHeight;
        }

        internal set
        {
            _access.VerifyAccess();
            _extentHeight = value;
        }
    }

    /// <summary>Gets the width of the printable area.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the area.</exception>
    public double ExtentWidth
    {
        get
        {
            _access.VerifyAccess();
            return _extentWidth;
        }

        internal set
        {
            _access.VerifyAccess();
            _extentWidth = value;
        }
    }

    /// <summary>Gets the height of the media.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the area.</exception>
    public double MediaSizeHeight
    {
        get
        {
            _access.VerifyAccess();
            return _mediaSizeHeight;
        }

        internal set
        {
            _access.VerifyAccess();
            _mediaSizeHeight = value;
        }
    }

    /// <summary>Gets the width of the media.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the area.</exception>
    public double MediaSizeWidth
    {
        get
        {
            _access.VerifyAccess();
            return _mediaSizeWidth;
        }

        internal set
        {
            _access.VerifyAccess();
            _mediaSizeWidth = value;
        }
    }

    /// <summary>Gets the distance from the top of the media to the printable area.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the area.</exception>
    public double OriginHeight
    {
        get
        {
            _access.VerifyAccess();
            return _originHeight;
        }

        internal set
        {
            _access.VerifyAccess();
            _originHeight = value;
        }
    }

    /// <summary>Gets the distance from the left edge of the media to the printable area.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the area.</exception>
    public double OriginWidth
    {
        get
        {
            _access.VerifyAccess();
            return _originWidth;
        }

        internal set
        {
            _access.VerifyAccess();
            _originWidth = value;
        }
    }
}
