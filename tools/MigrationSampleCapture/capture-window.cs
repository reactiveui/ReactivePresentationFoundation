#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include WindowTitlePattern.cs

using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using MigrationSampleCapture;

if (!OperatingSystem.IsWindows())
{
    throw new PlatformNotSupportedException("Window capture requires Windows.");
}

const int argumentsPerOption = 2;

const int restoreWindow = 9;

const int foregroundDelayMs = 700;

const int cursorDelayMs = 300;

const int mouseDownDelayMs = 80;

const int minimumShowMs = 900;

var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

for (var i = 0; i < args.Length; i += argumentsPerOption)
{
    if (i + 1 >= args.Length || !args[i].StartsWith('-'))
    {
        throw new ArgumentException("Usage: -TitleLike <pattern> -Out <path> [-ClickX <x> -ClickY <y> -ProcessId <id> -ShowMs <ms>]");
    }

    values.Add(args[i][1..], args[i + 1]);
}

string Required(string key) => values.TryGetValue(key, out var value) ? value : throw new ArgumentException($"Missing -{key}.");

int Number(string key, int fallback) => values.TryGetValue(key, out var value) ? int.Parse(value, CultureInfo.InvariantCulture) : fallback;

var titleLike = Required("TitleLike");

var outputPath = Required("Out");

var clickX = Number("ClickX", -1);

var clickY = Number("ClickY", -1);

var processId = Number("ProcessId", 0);

var showMs = Number("ShowMs", 0);

WindowTitlePattern.Validate(titleLike);

var output = Console.Out;

Process? process = null;

var library = NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "user32.dll"));

try
{
    unsafe
    {
        var setProcessDpiAware = (delegate* unmanaged[Stdcall]<int>)NativeLibrary.GetExport(library, "SetProcessDPIAware");
        var showWindow = (delegate* unmanaged[Stdcall]<nint, int, int>)NativeLibrary.GetExport(library, "ShowWindow");
        var setForegroundWindow = (delegate* unmanaged[Stdcall]<nint, int>)NativeLibrary.GetExport(library, "SetForegroundWindow");
        var getClientRect = (delegate* unmanaged[Stdcall]<nint, int*, int>)NativeLibrary.GetExport(library, "GetClientRect");
        var clientToScreen = (delegate* unmanaged[Stdcall]<nint, int*, int>)NativeLibrary.GetExport(library, "ClientToScreen");
        var setCursorPos = (delegate* unmanaged[Stdcall]<int, int, int>)NativeLibrary.GetExport(library, "SetCursorPos");
        var mouseEvent = (delegate* unmanaged[Stdcall]<uint, uint, uint, uint, nuint, void>)NativeLibrary.GetExport(library, "mouse_event");

        _ = setProcessDpiAware();
        foreach (var candidate in Process.GetProcesses())
        {
            try
            {
                if (candidate.MainWindowHandle != IntPtr.Zero &&
                    (processId == 0 || candidate.Id == processId) &&
                    WindowTitlePattern.IsMatch(titleLike, candidate.MainWindowTitle))
                {
                    process = candidate;
                    break;
                }
            }
            catch (InvalidOperationException)
            {
            }
        }

        if (process is null)
        {
            throw new InvalidOperationException($"No window matching '{titleLike}' (pid {processId}).");
        }

        using (process)
        {
            var hwnd = process.MainWindowHandle;
            _ = showWindow(hwnd, restoreWindow);
            _ = setForegroundWindow(hwnd);
            Thread.Sleep(foregroundDelayMs);
            int* rect = stackalloc int[4] { 0, 0, 0, 0 };
            int* origin = stackalloc int[2] { 0, 0 };
            _ = getClientRect(hwnd, rect);
            _ = clientToScreen(hwnd, origin);
            var width = rect[2] - rect[0];
            var height = rect[3] - rect[1];
            if (clickX >= 0 && clickY >= 0)
            {
                var x = origin[0] + clickX;
                var y = origin[1] + clickY;
                _ = setCursorPos(x, y);
                Thread.Sleep(cursorDelayMs);
                mouseEvent(0x0002, 0, 0, 0, 0);
                Thread.Sleep(mouseDownDelayMs);
                mouseEvent(0x0004, 0, 0, 0, 0);
                output.WriteLine($"CLICK client=({clickX},{clickY}) screen=({x},{y})");
            }

            Thread.Sleep(Math.Max(showMs, minimumShowMs));
            using var bitmap = new Bitmap(width, height);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(origin[0], origin[1], 0, 0, new(width, height));
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                _ = Directory.CreateDirectory(directory);
            }

            bitmap.Save(outputPath, ImageFormat.Png);
            output.WriteLine($"CAPTURED pid={process.Id} title='{process.MainWindowTitle}' client={width}x{height} out={outputPath}");
        }
    }
}
finally
{
    NativeLibrary.Free(library);
}
