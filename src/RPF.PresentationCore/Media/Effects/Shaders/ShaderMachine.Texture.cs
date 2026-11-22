// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>The texture instructions of the shader machine.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>Executes texld, texldl, texldd and texkill.</summary>
    /// <param name="instruction">The instruction.</param>
    private void ExecuteTexture(in ShaderInstruction instruction)
    {
        if (instruction.Opcode == ShaderOpcode.Texkill)
        {
            var coordinate = _file[instruction.Destination.Slot];
            _discarded = coordinate.X < 0 || coordinate.Y < 0 || coordinate.Z < 0;
            return;
        }

        var position = Fetch(instruction.Sources.First);
        if (instruction.Opcode == ShaderOpcode.Texld && (instruction.Control & ShaderTokens.ProjectControl) != 0 && position.W != 0)
        {
            position /= position.W;
        }

        var sampler = _samplers[instruction.Sources.Second.Index];
        Write(in instruction, sampler.Sample(position.X, position.Y));
    }
}
