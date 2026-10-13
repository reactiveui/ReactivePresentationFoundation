// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Compiles independently authored public-API exports inside the external Servo C API crate.</summary>
internal sealed class ServoEngineExtension
{
    /// <summary>The external crate entry point.</summary>
    private readonly string _entryPoint;

    /// <summary>The owned temporary module path.</summary>
    private readonly string _module;

    /// <summary>The untouched entry point bytes.</summary>
    private readonly byte[] _original;

    /// <summary>The expected entry point while the build is running.</summary>
    private readonly byte[] _patched;

    /// <summary>The independently authored module bytes.</summary>
    private readonly byte[] _moduleBytes;

    /// <summary>Tracks whether cleanup has completed.</summary>
    private bool _restored;

    /// <summary>Initializes a new instance of the <see cref="ServoEngineExtension"/> class.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified clean external Servo checkout.</param>
    internal ServoEngineExtension(string root, string source)
    {
        var directory = Path.Combine(source, "ffi", "capi");
        _entryPoint = Path.Combine(directory, "lib.rs");
        _module = Path.Combine(directory, "rpf_engine_extension.rs");
        _original = File.ReadAllBytes(_entryPoint);
        _moduleBytes = File.ReadAllBytes(Path.Combine(root, "native", "rpf-servo", "engine-extension.rs"));
        var declaration = "\n#[path = \"rpf_engine_extension.rs\"]\nmod rpf_engine_extension;\n"u8;
        _patched = new byte[checked(_original.Length + declaration.Length)];
        _original.CopyTo(_patched, 0);
        declaration.CopyTo(_patched.AsSpan(_original.Length));
        using var module = new FileStream(_module, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        module.Write(_moduleBytes);
        try
        {
            File.WriteAllBytes(_entryPoint, _patched);
        }
        catch
        {
            File.WriteAllBytes(_entryPoint, _original);
            module.Dispose();
            File.Delete(_module);
            throw;
        }
    }

    /// <summary>Restores the entry point and removes only the unchanged owned module.</summary>
    internal void Restore()
    {
        if (_restored)
        {
            return;
        }

        var current = File.ReadAllBytes(_entryPoint);
        var module = File.ReadAllBytes(_module);
        if (!current.AsSpan().SequenceEqual(_patched) || !module.AsSpan().SequenceEqual(_moduleBytes))
        {
            throw new InvalidOperationException("External Servo files changed during the build; they are preserved for inspection.");
        }

        File.WriteAllBytes(_entryPoint, _original);
        File.Delete(_module);
        _restored = true;
    }
}
