// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Shaders;

namespace RPF.Media.Tests;

/// <summary>Checks that Direct3D 9 pixel shader bytecode is read, validated and written back as assembly text.</summary>
public sealed class PixelShaderBytecodeTests
{
    /// <summary>The bytes of a pixel shader version token for ps_2_0.</summary>
    private const uint VersionTwoZero = 0xFFFF0200;

    /// <summary>The assembly of the compiler output that samples a texture and writes it.</summary>
    private const string SamplingAssembly = "ps_2_0\ndcl t0.xy\ndcl_2d s0\ntexld r0, t0, s0\nmov oC0, r0\n";

    /// <summary>The number of instructions that run in the sampling shader.</summary>
    private const int SamplingInstructions = 2;

    /// <summary>The number of float constant registers the defined constants shader reads.</summary>
    private const int ConstantRegistersRead = 4;

    /// <summary>The length of a comment that holds a constant table header.</summary>
    private const uint CommentWords = 2;

    /// <summary>The number of bytes that is not a whole number of tokens.</summary>
    private const int PartialTokenLength = 7;

    /// <summary>The compiler output of a shader that samples a texture and writes it, as the fxc compiler emits it.</summary>
    private static readonly uint[] SamplingShader =
    [
        VersionTwoZero,
        0x0200001F, 0x80000000, 0xB0030000,
        0x0200001F, 0x90000000, 0xA00F0800,
        0x03000042, 0x800F0000, 0xB0E40000, 0xA0E40800,
        0x02000001, 0x800F0800, 0x80E40000,
        0x0000FFFF,
    ];

    /// <summary>The value the defined float constant of the constants test holds.</summary>
    private static readonly System.Numerics.Vector4 DefinedFloat = new(0.5F, 2F, -4F, 8F);

    /// <summary>The value the defined integer constant of the constants test holds.</summary>
    private static readonly System.Numerics.Vector4 DefinedInt = new(3F, 4F, 5F, 6F);

    /// <summary>Four bytes that are not a pixel shader version token.</summary>
    private static readonly byte[] NotAVersion = [1, 2, 3, 4];

    /// <summary>A shader with a comment that holds a constant table header, and a move to the colour output.</summary>
    private static readonly uint[] CommentedShader =
    [
        VersionTwoZero, (CommentWords << ShaderTokens.CommentLengthShift) | ShaderTokens.CommentOpcode, 0x42415443, 0x0000001C, 0x02000001, 0x800F0800, 0xA0E40000, ShaderTokens.End,
    ];

    /// <summary>Compiler output is read into the instructions it encodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompilerOutputIsReadIntoInstructions()
    {
        var program = ShaderBytecodeReader.Parse(ShaderAssembler.ToBytes([.. SamplingShader]));
        await Assert.That(ShaderDisassembler.Disassemble(program)).IsEqualTo(SamplingAssembly);
        await Assert.That(program.Code.Length).IsEqualTo(SamplingInstructions);
        await Assert.That(program.UsedSamplers).IsEqualTo(1);
    }

    /// <summary>The test assembler writes the same tokens the compiler does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssemblerMatchesCompilerOutput()
    {
        var expected = ShaderAssembler.ToBytes([.. SamplingShader]);
        await Assert.That(ShaderAssembler.Assemble(SamplingAssembly).AsSpan().SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Shaders survive assembly, reading and disassembly unchanged.</summary>
    /// <param name="assembly">The assembly text, in the canonical form the disassembler writes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ps_2_0\ndef c0, 0.5, 0, -1, 1\ndcl t0.xy\ndcl_2d s0\ntexld r0, t0, s0\nmul_sat r0.xyz, r0, c0.x\nmov oC0, r0\n")]
    [Arguments("ps_2_0\ndcl t0\ndcl_2d s1\ntexldp r1, t0, s1\ntexldb r2, t0, s1\nadd r0, -r1_abs.zyxw, 1-r2\nmov_pp oC0, r0\n")]
    [Arguments("ps_2_0\ndef c1, 0.25, 0.5, 0.75, 1\nmad r0.w, -c1_abs.y, c1_bias, c1_bx2.z\nmul r1, r0_x2, c1.xy\nmov oC0, r1\n")]
    [Arguments("ps_2_x\ndefb b0, true\nif b0\nmov oC0, c0\nelse\nmov oC0, c1\nendif\n")]
    [Arguments("ps_3_0\ndcl_texcoord v0\ndcl_color1 v1\ndcl vPos.xy\ndcl_2d s0\nmov r0, v0.xyxy\nmov oC0, r0\n")]
    [Arguments("ps_3_0\ndefi i0, 4, 0, 1, 0\ndef c0, 1, 2, 3, 4\nloop aL, i0\nadd r0, r0, c[aL+1]\nbreak_ge r0.x, c0.x\nendloop\nmov oC0, r0\n")]
    [Arguments("ps_3_0\ndefb b1, false\ncallnz l0, b1\ncall l0\nrep i1\nendrep\nmov oC0, c0\nret\nlabel l0\nmov r0, c0\nret\n")]
    [Arguments("ps_2_0\ndef c0, 0.1, 0.2, 0.3, 0.4\ndp2add r0, c0, c0, c0.z\nnrm r1, c0\ncmp r2, r1, r0, c0\nmov_x2 oC0, r2\n")]
    public async Task ShadersRoundTripThroughBytecode(string assembly)
    {
        var program = ShaderBytecodeReader.Parse(ShaderAssembler.Assemble(assembly));
        await Assert.That(ShaderDisassembler.Disassemble(program)).IsEqualTo(assembly);
    }

    /// <summary>A comment, such as the constant table the compiler writes, is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommentsAreSkipped()
    {
        var program = ShaderBytecodeReader.Parse(ShaderAssembler.ToBytes([.. CommentedShader]));
        await Assert.That(program.Code.Length).IsEqualTo(1);
    }

    /// <summary>The version of the bytecode is read from its first token.</summary>
    /// <param name="assembly">The shader.</param>
    /// <param name="expectedMajor">The expected major version.</param>
    /// <param name="expectedMinor">The expected minor version.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ps_3_0\nmov oC0, c0\n", 3, 0)]
    [Arguments("ps_2_0\nmov oC0, c0\n", 2, 0)]
    [Arguments("ps_2_x\nmov oC0, c0\n", 2, 1)]
    public async Task VersionIsReadFromTheFirstToken(string assembly, int expectedMajor, int expectedMinor)
    {
        var found = ShaderBytecodeReader.TryReadVersion(ShaderAssembler.Assemble(assembly), out var major, out var minor);
        await Assert.That(found).IsTrue();
        await Assert.That(major).IsEqualTo(expectedMajor);
        await Assert.That(minor).IsEqualTo(expectedMinor);
    }

    /// <summary>Bytes that are not a pixel shader version are not read as one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonVersionBytesAreNotAVersion()
    {
        await Assert.That(ShaderBytecodeReader.TryReadVersion(NotAVersion, out _, out _)).IsFalse();
        await Assert.That(ShaderBytecodeReader.TryReadVersion([], out _, out _)).IsFalse();
    }

    /// <summary>Bytecode that is not a whole number of tokens or has no room for a version is rejected.</summary>
    /// <param name="length">The length of the bytecode in bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PartialTokenLength)]
    [Arguments(0)]
    [Arguments(ShaderTokens.TokenSize)]
    public async Task BytecodeLengthIsChecked(int length)
    {
        var bytes = new byte[length];
        await Assert.That(() => ShaderBytecodeReader.Parse(bytes)).Throws<InvalidOperationException>();
    }

    /// <summary>Versions the machine cannot run are rejected.</summary>
    /// <param name="version">The version token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0xFFFE0200U)]
    [Arguments(0xFFFF0104U)]
    [Arguments(0xFFFF0400U)]
    [Arguments(0xFFFF0301U)]
    [Arguments(0x00000200U)]
    public async Task UnsupportedVersionsAreRejected(uint version)
    {
        var bytes = ShaderAssembler.ToBytes([version, ShaderTokens.End]);
        await Assert.That(() => ShaderBytecodeReader.Parse(bytes)).Throws<InvalidOperationException>();
    }

    /// <summary>Malformed shaders are rejected with an invalid operation, as WPF rejects invalid shader bytecode.</summary>
    /// <param name="assembly">The assembly of the malformed shader.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("ps_2_0\nmov oC0, c32\n")]
    [Arguments("ps_2_0\nmov r32, c0\n")]
    [Arguments("ps_2_0\nmov oC1, c0\n")]
    [Arguments("ps_2_0\nmov c0, c1\n")]
    [Arguments("ps_2_0\nmov oC0, s0\n")]
    [Arguments("ps_2_0\ntexld r0, t0, r1\n")]
    [Arguments("ps_2_0\nif b0\nendif\n")]
    [Arguments("ps_2_0\nmov oC0, c0\ncall l0\nlabel l0\nret\n")]
    [Arguments("ps_2_x\nif b0\nmov oC0, c0\n")]
    [Arguments("ps_2_x\nendif\n")]
    [Arguments("ps_2_x\nelse\n")]
    [Arguments("ps_2_x\nbreak\n")]
    [Arguments("ps_2_x\nrep i0\nendif\n")]
    [Arguments("ps_2_x\ncall l3\n")]
    [Arguments("ps_2_x\nlabel l0\nlabel l0\n")]
    [Arguments("ps_2_x\nrep i0\nrep i0\nrep i0\nrep i0\nrep i0\nendrep\nendrep\nendrep\nendrep\nendrep\n")]
    [Arguments("ps_3_0\nmov oC0, t0\n")]
    [Arguments("ps_3_0\nmov oC4, c0\n")]
    [Arguments("ps_3_0\nmov oC0, v10\n")]
    [Arguments("ps_2_0\nmov oC0, c[aL]\n")]
    public async Task MalformedShadersAreRejected(string assembly)
    {
        var bytes = ShaderAssembler.Assemble(assembly);
        await Assert.That(() => ShaderBytecodeReader.Parse(bytes)).Throws<InvalidOperationException>();
    }

    /// <summary>A shader with an unknown opcode, a predicated instruction or a missing end token is rejected.</summary>
    /// <param name="first">The first token after the version.</param>
    /// <param name="second">The second token.</param>
    /// <param name="third">The third token.</param>
    /// <param name="fourth">The fourth token, or the end token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x0100003FU, ShaderTokens.End, ShaderTokens.End, ShaderTokens.End)]
    [Arguments(0x12000001U, 0x800F0800U, 0x80E40000U, ShaderTokens.End)]
    [Arguments(0x02000001U, 0x800F0800U, 0x80E40000U, 0x80E40000U)]
    [Arguments(0x03000001U, 0x800F0800U, ShaderTokens.End, ShaderTokens.End)]
    [Arguments(0x0100FFFEU, ShaderTokens.End, ShaderTokens.End, ShaderTokens.End)]
    [Arguments(0x02000001U, 0x000F0800U, 0x80E40000U, ShaderTokens.End)]
    [Arguments(0x02000001U, 0x80000800U, 0x80E40000U, ShaderTokens.End)]
    [Arguments(0x0200001FU, 0x98000000U, 0xA00F0800U, ShaderTokens.End)]
    public async Task BrokenTokenStreamsAreRejected(uint first, uint second, uint third, uint fourth)
    {
        var bytes = ShaderAssembler.ToBytes([VersionTwoZero, first, second, third, fourth]);
        await Assert.That(() => ShaderBytecodeReader.Parse(bytes)).Throws<InvalidOperationException>();
    }

    /// <summary>Jump targets of flow control are resolved when the shader is read.</summary>
    /// <param name="index">The index of the instruction.</param>
    /// <param name="target">The expected jump target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 2)]
    [Arguments(2, 4)]
    [Arguments(5, 7)]
    [Arguments(7, 5)]
    [Arguments(6, 7)]
    [Arguments(8, 10)]
    public async Task FlowControlTargetsAreResolved(int index, int target)
    {
        var program = ShaderBytecodeReader.Parse(ShaderAssembler.Assemble("ps_3_0\nif b0\nmov r0, c0\nelse\nmov r0, c1\nendif\nrep i0\nbreak\nendrep\ncall l0\nret\nlabel l0\nret\n"));
        await Assert.That(program.Code[index].Target).IsEqualTo(target);
    }

    /// <summary>Constants that a shader defines are collected, with their registers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefinedConstantsAreCollected()
    {
        var program = ShaderBytecodeReader.Parse(ShaderAssembler.Assemble("ps_3_0\ndef c3, 0.5, 2, -4, 8\ndefi i2, 3, 4, 5, 6\ndefb b5, true\nmov oC0, c3\n"));
        await Assert.That(program.FloatDefined[3]).IsTrue();
        await Assert.That(program.FloatDefaults[3]).IsEqualTo(DefinedFloat);
        await Assert.That(program.IntDefaults[2]).IsEqualTo(DefinedInt);
        await Assert.That(program.BoolDefaults[5]).IsTrue();
        await Assert.That(program.ConstantRegisterCount).IsEqualTo(ConstantRegistersRead);
    }
}
