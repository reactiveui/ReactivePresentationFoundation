using System.Reflection;
using System.Windows.Threading;

namespace DispatcherNullableFixture;

public static class Calls
{
    public static DispatcherOperation<TResult> Forward<TResult>(Dispatcher dispatcher, Func<TResult>? callback) => dispatcher.InvokeAsync(callback);

    public static DispatcherOperation<TResult> Forward<TResult>(Dispatcher dispatcher, Func<TResult>? callback, DispatcherPriority priority) => dispatcher.InvokeAsync(callback, priority);

    public static DispatcherOperation<TResult> Forward<TResult>(Dispatcher dispatcher, Func<TResult>? callback, DispatcherPriority priority, CancellationToken cancellation) => dispatcher.InvokeAsync(callback, priority, cancellation);

    public static int Run(object owner, Action pump)
    {
        var dispatcher = (Dispatcher)owner;
        Func<string?>? callback = static () => null;
        var first = Forward(dispatcher, callback);
        var second = Forward(dispatcher, callback, DispatcherPriority.Background);
        var third = Forward(dispatcher, callback, DispatcherPriority.Normal, CancellationToken.None);
        pump();
        if (first.Result is not null || second.Result is not null || third.Result is not null)
        {
            throw new InvalidOperationException("Nullable callbacks lost their actual result.");
        }

        var context = new NullabilityInfoContext();
        foreach (var method in typeof(Dispatcher).GetMethods().Where(static method => method.Name == "InvokeAsync" && method.IsGenericMethodDefinition))
        {
            CheckUnknown(context.Create(method.ReturnParameter), method.Name + " return");
            CheckUnknown(context.Create(method.GetParameters()[0]), method.Name + " callback");
        }

        CheckUnknown(context.Create(typeof(DispatcherOperation).GetProperty("Dispatcher")!), "operation Dispatcher");
        CheckUnknown(context.Create(typeof(DispatcherOperation).GetMethod("InvokeDelegateCore", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!.ReturnParameter), "base protected result");
        var typed = typeof(DispatcherOperation<string>);
        CheckUnknown(context.Create(typed.GetProperty("Result", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!), "typed Result");
        CheckUnknown(context.Create(typed.GetProperty("Task", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!), "typed Task");
        CheckUnknown(context.Create(typed.GetMethod("GetAwaiter", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.ReturnParameter), "typed awaiter");
        CheckUnknown(context.Create(typed.GetMethod("InvokeDelegateCore", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.ReturnParameter), "typed protected result");
        return 31;
    }

    private static void CheckUnknown(NullabilityInfo info, string position)
    {
        if (!info.Type.IsValueType && info.ReadState != NullabilityState.Unknown)
        {
            throw new InvalidOperationException(position + " differs from WPF: " + info.ReadState);
        }

        foreach (var argument in info.GenericTypeArguments)
        {
            CheckUnknown(argument, position + " generic argument");
        }
    }
}
