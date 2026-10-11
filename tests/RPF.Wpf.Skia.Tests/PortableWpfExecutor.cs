namespace RPF.Wpf.Skia.Tests;

/// <summary>Keeps WPF tests on one thread, using a COM apartment only on Windows.</summary>
public sealed class PortableWpfExecutor : TUnit.Core.Interfaces.ITestExecutor
{
    private readonly TUnit.Core.Interfaces.ITestExecutor _executor = OperatingSystem.IsWindows()
        ? new STAThreadExecutor()
        : new DedicatedThreadExecutor();

    /// <summary>Executes the test with its platform's thread model.</summary>
    /// <param name="context">The current test context.</param>
    /// <param name="action">The test to execute.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    public ValueTask ExecuteTest(TestContext context, Func<ValueTask> action) => _executor.ExecuteTest(context, action);
}
