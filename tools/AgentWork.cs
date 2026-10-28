#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:project RPF.BuildTools/RPF.BuildTools.csproj
using RPF.BuildTools;

try
{
    // Positional arguments keep tokens and evidence out of shell interpolation.
    if (args.Length == 0)
    {
        const string commands = "Usage: AgentWork.cs list | prepare <claim-next|claim|renew|release|checkpoint|complete>";
        const string parameters = " [owner] [id] [token] [commit] [summary] [tests] [nextActions] | confirm <operationId> <publicationSha>.";
        const string publication = " Prepare does not grant ownership; explicitly publish its GitHub commit with an expected-tip lease before confirm.";
        throw new ArgumentException($"{commands}{parameters}{publication} This tool never commits or pushes.");
    }

    var work = new AgentWork(Environment.GetEnvironmentVariable("RPF_AGENT_WORK_ROOT") ?? Directory.GetCurrentDirectory(), Environment.GetEnvironmentVariable("RPF_AGENT_WORK_SHARED"));
    using var output = new StreamWriter(Console.OpenStandardOutput());
    output.WriteLine(AgentWork.Format(work.Execute(args[0], args[1..])));
    return 0;
}
catch (Exception exception)
{
    using var error = new StreamWriter(Console.OpenStandardError());
    error.WriteLine(exception.Message);
    return 1;
}
