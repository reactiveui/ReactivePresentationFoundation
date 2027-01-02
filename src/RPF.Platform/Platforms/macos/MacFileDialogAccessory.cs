// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;
using Microsoft.Win32;
using UniformTypeIdentifiers;

namespace RPF.Platform.MacOS;

/// <summary>Owns the optional controls for one file panel, including retries.</summary>
internal sealed class MacFileDialogAccessory : IDisposable
{
    /// <summary>Width of each accessory row in points.</summary>
    private const int Width = 400;

    /// <summary>Height of each accessory row in points.</summary>
    private const int Height = 28;

    /// <summary>The panel receiving filter updates.</summary>
    private readonly NSSavePanel _panel;

    /// <summary>The current managed options.</summary>
    private readonly FileDialog _dialog;

    /// <summary>Menu entries in filter order.</summary>
    private readonly MacFileFilter[] _filters;

    /// <summary>Captures native callback errors.</summary>
    private readonly FolderDialogCallbackGuard _failure = new();

    /// <summary>Optional shortcut navigation.</summary>
    private readonly MacFolderDialogPlaces? _places;

    /// <summary>Optional file type control.</summary>
    private readonly NSPopUpButton? _menu;

    /// <summary>Optional read-only checkbox.</summary>
    private readonly NSButton? _readOnly;

    /// <summary>The accessory container.</summary>
    private readonly NSView? _view;

    /// <summary>Initializes a new instance of the <see cref="MacFileDialogAccessory"/> class.</summary>
    /// <param name="panel">The native panel.</param>
    /// <param name="dialog">The managed options.</param>
    internal MacFileDialogAccessory(NSSavePanel panel, FileDialog dialog)
    {
        _panel = panel;
        _dialog = dialog;
        _filters = MacFileFilter.Parse(dialog.Filter);
        var paths = FolderDialogPlaces.Resolve(dialog.CustomPlaces);
        var rows = 0;
        if (_filters.Length > 0)
        {
            _menu = new(new CGRect(0, rows * Height, Width, Height), false);
            rows++;
            for (var index = 0; index < _filters.Length; index++)
            {
                _menu.Menu!.AddItem(new(_filters[index].Label));
            }

            _menu.SelectItem(InitialIndex(dialog.FilterIndex, _filters.Length));
            _menu.Activated += FilterChanged;
            ApplyFilter();
        }

        if (paths.Length > 0)
        {
            _places = new(panel, paths);
            _places.View.Frame = new(0, rows * Height, Width, Height);
            rows++;
        }

        if (dialog is OpenFileDialog { ShowReadOnly: true } open)
        {
            _readOnly = NSButton.CreateCheckbox("Open as read-only", static () => { });
            _readOnly.State = open.ReadOnlyChecked ? NSCellStateValue.On : NSCellStateValue.Off;
            _readOnly.Frame = new(0, rows * Height, Width, Height);
            rows++;
        }

        if (rows > 0)
        {
            _view = new(new CGRect(0, 0, Width, rows * Height));
            if (_menu is not null)
            {
                _view.AddSubview(_menu);
            }

            if (_places is not null)
            {
                _view.AddSubview(_places.View);
            }

            if (_readOnly is not null)
            {
                _view.AddSubview(_readOnly);
            }
        }
    }

    /// <summary>Gets the one-based filter selection.</summary>
    internal int FilterIndex => MacFileFilter.ResultIndex(_menu?.IndexOfSelectedItem ?? -1, _dialog.FilterIndex);

    /// <summary>Gets the checkbox state when displayed.</summary>
    internal bool? ReadOnlyChecked => _readOnly is null ? null : _readOnly.State == NSCellStateValue.On;

    /// <inheritdoc/>
    public void Dispose()
    {
        _panel.AccessoryView = null;
        if (_menu is not null)
        {
            _menu.Activated -= FilterChanged;
            _menu.Dispose();
        }

        _readOnly?.Dispose();
        _places?.Dispose();
        _view?.Dispose();
    }

    /// <summary>Reattaches controls after a veto.</summary>
    internal void Attach()
    {
        _panel.AccessoryView = _view;
        if (_view is not null && _panel is NSOpenPanel open)
        {
            MacFolderDialogAccessory.Disclose(open);
        }
    }

    /// <summary>Raises callback errors from the managed loop.</summary>
    internal void ThrowIfFailed()
    {
        _failure.ThrowIfFailed();
        _places?.ThrowIfFailed();
    }

    /// <summary>Falls back to the first row for an unavailable filter.</summary>
    /// <param name="index">The requested filter.</param>
    /// <param name="count">The number of filters.</param>
    /// <returns>The zero-based menu index.</returns>
    private static int InitialIndex(int index, int count) => index > 0 && index <= count ? index - 1 : 0;

    /// <summary>Updates native types on selection without unwinding through AppKit.</summary>
    /// <param name="sender">The menu.</param>
    /// <param name="e">The activation event.</param>
    private void FilterChanged(object? sender, EventArgs e) => _failure.Run(ApplyFilter);

    /// <summary>Maps literal suffixes to uniform types. An empty list allows all files.</summary>
    private void ApplyFilter()
    {
        var extensions = _filters[FilterIndex - 1].AllowedExtensions(_dialog);
        var types = new UTType[extensions.Length];
        for (var index = 0; index < extensions.Length; index++)
        {
            if (UTType.CreateFromExtension(extensions[index]) is not { } type)
            {
                _panel.AllowedContentTypes = [];
                return;
            }

            types[index] = type;
        }

        _panel.AllowedContentTypes = types;
    }
}
