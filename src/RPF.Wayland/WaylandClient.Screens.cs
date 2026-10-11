// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Follows the outputs of the compositor as they come and go, and reads their logical geometry and the preferred scale of surfaces.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The first version of xdg_output that sends no done event, because wl_output.done ends a group of changes.</summary>
    private const uint XdgOutputDoneInWlOutput = 3;

    /// <summary>The outputs that are bound now. The array is replaced whole when an output appears or disappears, so other threads can read it without a lock.</summary>
    private WlOutput[] _outputs = [];

    /// <summary>The manager that creates the logical geometry objects of outputs.</summary>
    private ZxdgOutputManagerV1? _outputManager;

    /// <summary>The manager that creates the preferred scale objects of surfaces.</summary>
    private WpFractionalScaleManagerV1? _fractionalScaleManager;

    /// <summary>The scale a window last announced, in 1/120, or zero before any did.</summary>
    private uint _announcedScale;

    /// <summary>Gets the outputs that are bound now, in the order the compositor announced them.</summary>
    internal IReadOnlyList<WlOutput> Outputs => Volatile.Read(ref _outputs);

    /// <summary>Gets or sets the device pixels per logical unit of the system: the fraction a window last announced, else the largest integer scale of the outputs.</summary>
    internal double SystemScale
    {
        get => Volatile.Read(ref _announcedScale) is var announced and not 0 ? WaylandFractionalScale.ToFactor(announced) : OutputScale;
        set => Volatile.Write(ref _announcedScale, (uint)Math.Round(value * WpFractionalScaleV1.Denominator));
    }

    /// <summary>Gets the largest integer scale among the outputs, one when none report.</summary>
    internal int OutputScale
    {
        get
        {
            var outputs = Volatile.Read(ref _outputs);
            var scale = 1;
            for (var index = 0; index < outputs.Length; index++)
            {
                scale = Math.Max(scale, outputs[index].Scale);
            }

            return scale;
        }
    }

    /// <summary>Gets a value indicating whether the compositor tells the preferred scale of a surface as a fraction.</summary>
    internal bool SupportsFractionalScale => _globals.ContainsKey(WpFractionalScaleManagerV1.InterfaceName);

    /// <summary>Gets the outputs the compositor drives, in the order it announced them, with their position and size in logical units.</summary>
    /// <returns>The outputs; empty when the compositor has not told the size of any.</returns>
    internal List<WaylandScreen> GetScreens()
    {
        var outputs = Volatile.Read(ref _outputs);
        List<WaylandScreen> screens = [with(outputs.Length)];
        for (var index = 0; index < outputs.Length; index++)
        {
            var output = outputs[index];
            if (output.LogicalWidth > 0 && output.LogicalHeight > 0)
            {
                screens.Add(new(output.X, output.Y, output.LogicalWidth, output.LogicalHeight));
            }
        }

        return screens;
    }

    /// <summary>Gets the manager that tells the preferred scale of surfaces.</summary>
    /// <returns>The manager, or null when the compositor does not offer the fractional scale protocol.</returns>
    internal WpFractionalScaleManagerV1? GetFractionalScaleManager()
    {
        if (_fractionalScaleManager is null &&
            TryBindGlobal("wp_fractional_scale_manager_v1"u8, WpFractionalScaleManagerV1.InterfaceName, 1, static c => new WpFractionalScaleManagerV1(c), out var manager))
        {
            _fractionalScaleManager = manager;
        }

        return _fractionalScaleManager;
    }

    /// <summary>Tells the listeners of the system metrics that the screens or the scale changed.</summary>
    internal void NotifyMetricsChanged() => MetricsChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Binds an output the compositor announced, and asks for its logical geometry when the compositor offers it.</summary>
    /// <param name="name">The registry name of the output.</param>
    /// <param name="version">The advertised version.</param>
    private void AddOutput(uint name, uint version)
    {
        var output = Connection.Add<WlOutput>(new(Connection));
        output.GlobalName = name;
        output.BoundVersion = Math.Min(version, OutputVersion);
        output.Changed = NotifyMetricsChanged;
        Registry.Bind(name, "wl_output"u8, output.BoundVersion, output);
        var outputs = Volatile.Read(ref _outputs);
        var grown = new WlOutput[outputs.Length + 1];
        outputs.CopyTo(grown, 0);
        grown[outputs.Length] = output;
        Volatile.Write(ref _outputs, grown);
        AttachLogicalGeometry(output);
    }

    /// <summary>Drops the output of a global the compositor removed, which is a screen that was unplugged or turned off.</summary>
    /// <param name="name">The registry name of the removed global.</param>
    /// <returns>Whether the global was an output.</returns>
    private bool RemoveOutput(uint name)
    {
        var outputs = Volatile.Read(ref _outputs);
        var found = -1;
        for (var index = 0; index < outputs.Length && found < 0; index++)
        {
            found = outputs[index].GlobalName == name ? index : found;
        }

        if (found < 0)
        {
            return false;
        }

        var output = outputs[found];
        var remaining = new WlOutput[outputs.Length - 1];
        Array.Copy(outputs, 0, remaining, 0, found);
        Array.Copy(outputs, found + 1, remaining, found, remaining.Length - found);
        Volatile.Write(ref _outputs, remaining);
        output.XdgOutput?.Destroy();
        output.XdgOutput = null;
        output.Release(output.BoundVersion);
        NotifyMetricsChanged();
        return true;
    }

    /// <summary>Binds the output manager when it is announced after the outputs, and gives each output without one a logical geometry object.</summary>
    private void AttachLogicalGeometryToOutputs()
    {
        var outputs = Volatile.Read(ref _outputs);
        for (var index = 0; index < outputs.Length; index++)
        {
            AttachLogicalGeometry(outputs[index]);
        }
    }

    /// <summary>Creates the logical geometry object of an output, when the compositor offers the protocol.</summary>
    /// <param name="output">The output.</param>
    private void AttachLogicalGeometry(WlOutput output)
    {
        if (output.XdgOutput is not null || GetOutputManager() is not { } manager)
        {
            return;
        }

        var logical = manager.GetXdgOutput(output);
        logical.PositionChanged = output.ApplyLogicalPosition;
        logical.SizeChanged = output.ApplyLogicalSize;
        if (BoundVersion(ZxdgOutputManagerV1.InterfaceName) < XdgOutputDoneInWlOutput)
        {
            logical.Done = NotifyMetricsChanged;
        }

        output.XdgOutput = logical;
    }

    /// <summary>Gets the manager that creates the logical geometry objects of outputs.</summary>
    /// <returns>The manager, or null when the compositor does not offer the xdg_output protocol.</returns>
    private ZxdgOutputManagerV1? GetOutputManager()
    {
        if (_outputManager is null &&
            TryBindGlobal("zxdg_output_manager_v1"u8, ZxdgOutputManagerV1.InterfaceName, ZxdgOutputManagerV1.Version, static c => new ZxdgOutputManagerV1(c), out var manager))
        {
            _outputManager = manager;
        }

        return _outputManager;
    }
}
