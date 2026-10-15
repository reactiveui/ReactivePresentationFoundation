using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace DispatcherNullableFixture;

public static class Calls
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object ReadBase(DispatcherOperation operation) => operation.Result;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static object? ReadNullableBase(DispatcherOperation operation) => operation.Result;

    public static int Run(object owner, Action pump)
    {
        var dispatcher = (Dispatcher)owner;
        DispatcherOperation operation = dispatcher.InvokeAsync(static () => 42);
        pump();
        return ReadBase(operation) is 42 ? 31 : 0;
    }
}
