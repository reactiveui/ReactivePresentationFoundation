// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ToolBarTray.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>The grouping of the tool bars of the tray into bands, ordered by band and by position within the band.</summary>
public partial class ToolBarTray
{
    /// <summary>Inserts a tool bar into a band so that the band stays ordered by position.</summary>
    /// <param name="toolBar">The tool bar.</param>
    /// <param name="band">The tool bars of the band.</param>
    private static void InsertToolBar(ToolBar toolBar, List<ToolBar> band)
    {
        for (var i = 0; i < band.Count; i++)
        {
            if (toolBar.BandIndex < band[i].BandIndex)
            {
                band.Insert(i, toolBar);
                return;
            }
        }

        band.Add(toolBar);
    }

    /// <summary>Finds the band that holds a position across the tray.</summary>
    /// <param name="toolBarOffset">The position across the bands: the vertical position in a horizontal tray, the horizontal one in a vertical tray.</param>
    /// <returns>The index of the band, -1 before the first band and the number of bands after the last one.</returns>
    private int GetBandFromOffset(double toolBarOffset)
    {
        if (ScrollDoubleUtil.LessThan(toolBarOffset, 0))
        {
            return NoBand;
        }

        var bandOffset = 0D;
        for (var i = 0; i < _bands.Count; i++)
        {
            bandOffset += _bands[i].Thickness;
            if (ScrollDoubleUtil.GreaterThan(bandOffset, toolBarOffset))
            {
                return i;
            }
        }

        return _bands.Count;
    }

    /// <summary>Generates the bands again when a tool bar changed its band or position, and gives the tool bars the numbers 0, 1, 2 and so on.</summary>
    private void GenerateBands()
    {
        if (!IsBandsDirty())
        {
            return;
        }

        var toolBars = Bars;
        _bands.Clear();
        for (var i = 0; i < toolBars.Count; i++)
        {
            InsertBand(toolBars[i], i);
        }

        // The band and the position of each tool bar become consecutive numbers, which invalidates the layout of a tool bar that changes.
        for (var bandIndex = 0; bandIndex < _bands.Count; bandIndex++)
        {
            var band = _bands[bandIndex].ToolBars;
            for (var toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                band[toolBarIndex].Band = bandIndex;
                band[toolBarIndex].BandIndex = toolBarIndex;
            }
        }

        _bandsDirty = false;
    }

    /// <summary>Gets a value that indicates whether the bands no longer match the tool bars, their bands or their positions.</summary>
    /// <returns>True when the bands must be generated again.</returns>
    private bool IsBandsDirty()
    {
        if (_bandsDirty)
        {
            return true;
        }

        var totalNumber = 0;
        var toolBars = Bars;
        for (var bandIndex = 0; bandIndex < _bands.Count; bandIndex++)
        {
            var band = _bands[bandIndex].ToolBars;
            for (var toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                var toolBar = band[toolBarIndex];
                if (toolBar.Band != bandIndex || toolBar.BandIndex != toolBarIndex || !toolBars.Contains(toolBar))
                {
                    return true;
                }
            }

            totalNumber += band.Count;
        }

        return totalNumber != toolBars.Count;
    }

    /// <summary>Creates the band of a tool bar when no band with its number exists yet.</summary>
    /// <param name="toolBar">The tool bar.</param>
    /// <param name="toolBarIndex">The index of the tool bar in the collection.</param>
    private void InsertBand(ToolBar toolBar, int toolBarIndex)
    {
        var bandNumber = toolBar.Band;
        for (var i = 0; i < _bands.Count; i++)
        {
            var currentBandNumber = _bands[i].ToolBars[0].Band;
            if (bandNumber == currentBandNumber)
            {
                return;
            }

            if (bandNumber < currentBandNumber)
            {
                _bands.Insert(i, CreateBand(toolBarIndex));
                return;
            }
        }

        _bands.Add(CreateBand(toolBarIndex));
    }

    /// <summary>Creates a band from the tool bar at an index and the tool bars after it that share its band number.</summary>
    /// <param name="startIndex">The index of the first tool bar of the band in the collection.</param>
    /// <returns>The band, ordered by position.</returns>
    private ToolBarBand CreateBand(int startIndex)
    {
        var toolBars = Bars;
        ToolBarBand bandInfo = new();
        var toolBar = toolBars[startIndex];
        bandInfo.ToolBars.Add(toolBar);
        var bandNumber = toolBar.Band;
        for (var i = startIndex + 1; i < toolBars.Count; i++)
        {
            toolBar = toolBars[i];
            if (bandNumber == toolBar.Band)
            {
                InsertToolBar(toolBar, bandInfo.ToolBars);
            }
        }

        return bandInfo;
    }

    /// <summary>The tool bars of one band and the thickness that the last measure gave the band.</summary>
    private sealed class ToolBarBand
    {
        /// <summary>Gets the tool bars of the band, ordered by their position.</summary>
        public List<ToolBar> ToolBars { get; } = [];

        /// <summary>Gets or sets the thickness of the band across the tray.</summary>
        public double Thickness { get; set; }
    }
}
