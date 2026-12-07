// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Emit;
using System.Windows.Media.Effects;
using BenchmarkDotNet.Attributes;

namespace RPF.ShaderDisassembly.Benchmarks;

/// <summary>Measures the real shader disassembler using decoded Direct3D bytecode.</summary>
public class ShaderDisassemblyBenchmarks
{
    /// <summary>The decoded shader.</summary>
    private object _program = null!;

    /// <summary>The cached direct-call thunk for the internal disassembler.</summary>
    private Func<object, string> _disassemble = null!;

    /// <summary>Gets or sets the number of repeated move instructions.</summary>
    [Params(1, 8)]
    public int InstructionCount { get; set; }

    /// <summary>Decodes valid shader bytecode and creates direct-call thunks outside timing.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var assembly = typeof(PixelShader).Assembly;
        var reader = assembly.GetType("RPF.Presentation.Shaders.ShaderBytecodeReader", throwOnError: true)!;
        var disassembler = assembly.GetType("RPF.Presentation.Shaders.ShaderDisassembler", throwOnError: true)!;
        var parse = reader.GetMethod("Parse", BindingFlags.Static | BindingFlags.NonPublic)!;
        var write = disassembler.GetMethod(nameof(Disassemble), BindingFlags.Static | BindingFlags.NonPublic)!;
        var parseThunk = new DynamicMethod("ParseShader", typeof(object), [typeof(byte[])], typeof(PixelShader).Module, true);
        var parseIl = parseThunk.GetILGenerator();
        parseIl.Emit(OpCodes.Ldarg_0);
        parseIl.Emit(OpCodes.Newobj, typeof(ReadOnlySpan<byte>).GetConstructor([typeof(byte[])])!);
        parseIl.Emit(OpCodes.Call, parse);
        parseIl.Emit(OpCodes.Ret);
        var parseShader = parseThunk.CreateDelegate<Func<byte[], object>>();
        var writeThunk = new DynamicMethod("WriteShader", typeof(string), [typeof(object)], typeof(PixelShader).Module, true);
        var writeIl = writeThunk.GetILGenerator();
        writeIl.Emit(OpCodes.Ldarg_0);
        writeIl.Emit(OpCodes.Castclass, parse.ReturnType);
        writeIl.Emit(OpCodes.Call, write);
        writeIl.Emit(OpCodes.Ret);
        _disassemble = writeThunk.CreateDelegate<Func<object, string>>();
        var tokens = new List<uint> { 0xFFFF0200 };
        for (var index = 0; index < InstructionCount; index++)
        {
            tokens.AddRange([0x02000001, 0x800F0000, 0xA0E40000]);
        }

        tokens.AddRange([0x02000001, 0x800F0800, 0x80E40000, 0x0000FFFF]);
        var words = tokens.ToArray();
        var bytes = new byte[words.Length * sizeof(uint)];
        Buffer.BlockCopy(words, 0, bytes, 0, bytes.Length);
        _program = parseShader(bytes);
        if (!Disassemble().StartsWith("ps_2_0\n", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The shader disassembler did not produce the expected header.");
        }
    }

    /// <summary>Formats the decoded shader through the actual framework disassembler.</summary>
    /// <returns>The complete shader assembly text.</returns>
    [Benchmark]
    public string Disassemble() => _disassemble(_program);
}
