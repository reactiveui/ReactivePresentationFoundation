// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing.Spooling;

namespace RPF.Printing.Tests;

/// <summary>Keeps the tests away from the printers of the machine they run on.</summary>
public static class PrintSystemTestSetup
{
    /// <summary>Makes the print system of the test process a spooler inside the process, whatever print system the machine has.</summary>
    [Before(Assembly)]
    public static void UseTheSpoolerInsideTheProcess() => PrintSpooler.Current = new MemoryPrintSpooler();
}
