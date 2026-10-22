// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:property AllowUnsafeBlocks=true
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true
using System.Runtime.InteropServices;
using System.Text.Json;

unsafe
{
    var library = NativeLibrary.Load(Path.GetFullPath(args[0]));
    var query = (delegate* unmanaged[Cdecl]<double*, int>)NativeLibrary.GetExport(library, "rpf_window_system_scale");
    double value = -77;
    var status = query(&value);
    var valid = status == 0 ? double.IsFinite(value) && value > 0 : status == -4 && value == -77;
    bool? windowLifecycle = null;
    if (args.Length > 1)
    {
        var create = (delegate* unmanaged[Cdecl]<byte*, uint, uint, uint, ulong>)NativeLibrary.GetExport(library, "rpf_window_create");
        var close = (delegate* unmanaged[Cdecl]<ulong, int>)NativeLibrary.GetExport(library, "rpf_window_close");
        ReadOnlySpan<byte> title = "RPF text DPI smoke"u8;
        ulong window;
        fixed (byte* text = title)
        {
            window = create(text, (uint)title.Length, 96, 96);
        }
        windowLifecycle = status == 0 && window != 0 && close(window) == 0;
        valid &= windowLifecycle == true;
    }
    Console.WriteLine(JsonSerializer.Serialize(new { success = valid, status, available = status == 0, scale = status == 0 ? value : (double?)null, noWindowCreated = windowLifecycle is null, windowLifecycle, runtime = Environment.Version.ToString() }));
    return valid ? 0 : 1;
}
