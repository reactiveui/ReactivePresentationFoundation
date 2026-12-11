using System.Diagnostics;
using System.IO.Pipes;

// Self-contained sacrificial process. No child processes and no ACL APIs.
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(35));
using var self = Process.GetCurrentProcess();
Console.WriteLine($"PARENT {Environment.ProcessId} {self.StartTime.ToUniversalTime().ToFileTimeUtc()}");
try
{
    if (await Console.In.ReadLineAsync(deadline.Token) != "CONNECT") return 0;
    using var pipe = new NamedPipeClientStream(".", args[0], PipeDirection.InOut, PipeOptions.Asynchronous);
    await pipe.ConnectAsync(deadline.Token);
    using var reader = new StreamReader(pipe);
    Console.WriteLine(await reader.ReadLineAsync(deadline.Token));
    // Keep the actual client process alive until explicitly released or deadline.
    await Console.In.ReadLineAsync(deadline.Token);
    return 0;
}
catch (OperationCanceledException) { return 3; }
