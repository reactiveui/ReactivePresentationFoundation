// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Validated operation arguments.</summary>
internal sealed class AgentWorkRequest
{
    /// <summary>Initializes a new instance of the <see cref="AgentWorkRequest"/> class.</summary>
    /// <param name="command">The command value.</param>
    /// <param name="arguments">The arguments value.</param>
    public AgentWorkRequest(string command, string[] arguments)
    {
        const int tokenIndex = 2;
        const int commitIndex = 3;
        const int summaryIndex = 4;
        const int testsIndex = 5;
        Command = command;
        Owner = At(arguments, 0);
        Id = At(arguments, 1);
        Token = At(arguments, tokenIndex);
        Commit = At(arguments, commitIndex);
        Summary = At(arguments, summaryIndex);
        Tests = At(arguments, testsIndex);
        NextActions = At(arguments, testsIndex + 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(Owner);
        if (command is not "complete" and not "checkpoint")
        {
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(Summary);
        ArgumentException.ThrowIfNullOrWhiteSpace(Tests);
        if (command != "checkpoint")
        {
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(NextActions);
    }

    /// <summary>Gets operation name.</summary>
    public string Command { get; }

    /// <summary>Gets session identity.</summary>
    public string Owner { get; }

    /// <summary>Gets work identity.</summary>
    public string Id { get; }

    /// <summary>Gets claim capability.</summary>
    public string Token { get; }

    /// <summary>Gets implementation commit.</summary>
    public string Commit { get; }

    /// <summary>Gets completion summary.</summary>
    public string Summary { get; }

    /// <summary>Gets test evidence.</summary>
    public string Tests { get; }

    /// <summary>Gets explicit remaining actions after a tested partial commit.</summary>
    public string NextActions { get; }

    /// <summary>Reads an optional positional argument.</summary>
    /// <param name="arguments">The arguments value.</param>
    /// <param name="index">The index value.</param>
    /// <returns>The operation result.</returns>
    private static string At(string[] arguments, int index) => index < arguments.Length ? arguments[index] : string.Empty;
}
