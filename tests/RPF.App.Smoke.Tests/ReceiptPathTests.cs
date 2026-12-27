// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.App.Smoke.Tests;

/// <summary>Checks receipt destination confinement.</summary>
public sealed class ReceiptPathTests
{
    /// <summary>Rejects traversal and outputs outside the dedicated directory.</summary>
    /// <param name="path">The unsafe destination.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("../escape.txt")]
    [Arguments("nested/file.txt")]
    [Arguments("nested\\file.txt")]
    [Arguments(".")]
    [Arguments("name:stream")]
    public async Task RejectsUnsafeNames(string path) =>
        await Assert.That(() => OperationsDashboard.ReceiptPath.Resolve(path)).Throws<ArgumentException>();

    /// <summary>Leaves optional output disabled.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task EmptyDisablesOutput() => await Assert.That(OperationsDashboard.ReceiptPath.Resolve(null)).IsNull();

    /// <summary>Accepts a new file directly in the dedicated directory.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task AcceptsNewName()
    {
        var name = $"receipt-{Guid.NewGuid():N}.txt";
        var expected = Path.Combine(Environment.CurrentDirectory, "receipts", name);
        await Assert.That(OperationsDashboard.ReceiptPath.Resolve(name)).IsEqualTo(expected);
        await Assert.That(OperationsDashboard.ReceiptPath.Resolve(expected)).IsEqualTo(expected);
    }

    /// <summary>Rejects an existing file rather than overwriting it.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsExistingFile()
    {
        var name = $"receipt-{Guid.NewGuid():N}.txt";
        var path = OperationsDashboard.ReceiptPath.Resolve(name)!;
        try
        {
            await File.WriteAllTextAsync(path, "existing");
            await Assert.That(() => OperationsDashboard.ReceiptPath.Resolve(name)).Throws<IOException>();
            await Assert.That(await File.ReadAllTextAsync(path)).IsEqualTo("existing");
        }
        finally
        {
            File.Delete(path);
        }
    }
}
