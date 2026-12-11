using System.Diagnostics;
using System.Globalization;
using System.IO.Pipes;
using System.Security.AccessControl;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace AclGuardianProbeTests;

public sealed class GuardianProcessTests
{
    private const string Guardian = "C:/Temp/rpf-acl-guardian-prototype-20261129/bin/Debug/net10.0-windows/Guardian.dll";
    private const string Parent = "C:/Temp/rpf-acl-guardian-probe-tests-20261129/bin/ProbeParent/Debug/net10.0-windows/ProbeParent.dll";

    [Test]
    public async Task ReadyFromPinnedClientThenActualParentExitIsObserved()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-guardian-process-");
        var before = Dacl(directory);
        using var parent = Start(Parent, "rpf-guardian-" + Guid.NewGuid().ToString("N"));
        Process? guardian = null;
        try
        {
            var identity = (await Line(parent)).Split(' ');
            await Assert.That(identity[0]).IsEqualTo("PARENT");
            await Assert.That(int.Parse(identity[1], CultureInfo.InvariantCulture)).IsEqualTo(parent.Id);
            var pipe = parent.StartInfo.ArgumentList[1];
            guardian = Start(Guardian, directory.FullName, identity[1], identity[2], pipe, "20");
            var output = guardian.StandardOutput.ReadToEndAsync();
            var error = guardian.StandardError.ReadToEndAsync();
            await parent.StandardInput.WriteLineAsync("CONNECT");
            await parent.StandardInput.FlushAsync();
            var ready = await Line(parent);
            await Assert.That(ready.StartsWith("READY_READ_ONLY CAN_DENY=false ID=", StringComparison.Ordinal)).IsTrue();
            await Assert.That(ready.Contains(" DACL_SHA256=", StringComparison.Ordinal)).IsTrue();
            await Assert.That(parent.HasExited).IsFalse();
            await Assert.That(guardian.HasExited).IsFalse();
            // Parent exits voluntarily only after genuine readiness from its pipe connection.
            await Release(parent);
            await guardian.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(25));
            await Assert.That(guardian.ExitCode).IsEqualTo(0);
            await Assert.That((await output).Contains("PARENT_EXITED WOULD_RESTORE_BY_HANDLE", StringComparison.Ordinal)).IsTrue();
            await Assert.That(await error).IsEqualTo(string.Empty);
            await Assert.That(Dacl(directory)).IsEqualTo(before);
        }
        finally
        {
            await Release(parent);
            if (guardian is not null)
            {
                // Guardian is independently deadline-bounded; never terminate a process tree.
                await guardian.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(25));
                guardian.Dispose();
            }
            directory.Delete(); // Nonrecursive: our own empty directory only.
        }
    }

    [Test]
    public async Task WrongCreationTimeFailsBeforeReadinessAndLeavesDaclUnchanged()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-guardian-identity-");
        var before = Dacl(directory);
        using var parent = Start(Parent, "rpf-guardian-" + Guid.NewGuid().ToString("N"));
        try
        {
            var identity = (await Line(parent)).Split(' ');
            var wrongTime = (long.Parse(identity[2], CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
            using var guardian = Start(Guardian, directory.FullName, identity[1], wrongTime, parent.StartInfo.ArgumentList[1], "5");
            var output = guardian.StandardOutput.ReadToEndAsync();
            var error = guardian.StandardError.ReadToEndAsync();
            await guardian.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            await Assert.That(guardian.ExitCode).IsEqualTo(1);
            await Assert.That(await output).IsEqualTo(string.Empty);
            await Assert.That((await error).Contains("Parent creation identity mismatch.", StringComparison.Ordinal)).IsTrue();
            await Assert.That(parent.HasExited).IsFalse();
            await Assert.That(Dacl(directory)).IsEqualTo(before);
        }
        finally { await Release(parent); directory.Delete(); }
    }

    [Test]
    public async Task DifferentPipeClientProcessFailsClosed()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-guardian-client-");
        var before = Dacl(directory);
        var pipeName = "rpf-guardian-" + Guid.NewGuid().ToString("N");
        using var parent = Start(Parent, pipeName);
        try
        {
            var identity = (await Line(parent)).Split(' ');
            using var guardian = Start(Guardian, directory.FullName, identity[1], identity[2], pipeName, "5");
            var output = guardian.StandardOutput.ReadToEndAsync();
            var error = guardian.StandardError.ReadToEndAsync();
            // The test runner is deliberately a different client from the pinned parent.
            using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await client.ConnectAsync(deadline.Token);
            await guardian.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            await Assert.That(guardian.ExitCode).IsEqualTo(1);
            await Assert.That(await output).IsEqualTo(string.Empty);
            await Assert.That((await error).Contains("Pipe client is not the pinned parent process.", StringComparison.Ordinal)).IsTrue();
            await Assert.That(parent.HasExited).IsFalse();
            await Assert.That(Dacl(directory)).IsEqualTo(before);
        }
        finally { await Release(parent); directory.Delete(); }
    }

    private static string Dacl(DirectoryInfo directory) => directory.GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorSddlForm(AccessControlSections.Access);

    private static Process Start(string dll, params string[] args)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        info.ArgumentList.Add(dll);
        foreach (var arg in args) info.ArgumentList.Add(arg);
        return Process.Start(info) ?? throw new InvalidOperationException("Owned probe process failed to start.");
    }

    private static async Task<string> Line(Process process) => await process.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(12)) ?? throw new InvalidOperationException("Owned parent closed output before readiness.");

    private static async Task Release(Process process)
    {
        if (!process.HasExited)
        {
            await process.StandardInput.WriteLineAsync("EXIT");
            await process.StandardInput.FlushAsync();
            process.StandardInput.Close();
        }
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(40));
    }
}
