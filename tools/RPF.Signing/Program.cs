// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Signing;

try
{
    await SigningCommand.ExecuteAsync(args);
    return 0;
}
catch (Exception error)
{
    // Provider exceptions may contain authentication responses; never print their text.
    await Console.Error.WriteLineAsync($"Plugin signature operation failed ({error.GetType().Name}).");
    return 1;
}
