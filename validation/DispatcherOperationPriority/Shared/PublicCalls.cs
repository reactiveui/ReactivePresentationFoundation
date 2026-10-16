using System.Runtime.CompilerServices;
using System.Windows.Threading;
namespace DispatcherPriorityCalls;
/// <summary>Provides one unchanged physical caller for genuine and actual portable SDK builds.</summary>
public static class PublicCalls
{
    private const int Success = 31;

    /// <summary>Executes a supported generic callback independently of the missing setter.</summary>
    /// <returns>The real owner-thread result marker.</returns>
    public static int Control()
    {
        var operation = Dispatcher.CurrentDispatcher.InvokeAsync(static () => Success, DispatcherPriority.Normal);
        return operation.Result;
    }

    /// <summary>Activates an actual inactive callback through the canonical base setter.</summary>
    /// <returns>The completed result marker only when inherited priority agrees.</returns>
    public static int ChangePriority()
    {
        var operation = Dispatcher.CurrentDispatcher.InvokeAsync(static () => Success, DispatcherPriority.Inactive);
        DispatcherOperation baseOperation = operation;
        Set(baseOperation, DispatcherPriority.Send);
        return operation.Result == Success && baseOperation.Priority == DispatcherPriority.Send ? Success : -1;
    }

    /// <summary>Keeps missing-method binding outside the healthy control entrypoint.</summary>
    /// <param name="operation">The actual queued base operation.</param>
    /// <param name="value">The canonical setter parameter.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Set(DispatcherOperation operation, DispatcherPriority value) => operation.Priority = value;
}
