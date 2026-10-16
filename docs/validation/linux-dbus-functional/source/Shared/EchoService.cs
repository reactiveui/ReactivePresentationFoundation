using System.Collections.Concurrent;
using Tmds.DBus.Protocol;

internal sealed class EchoService(SynchronizationContext? synchronizationContext = null) : IPathMethodHandler
{
    public const string ObjectPath = "/org/rpf/CodexTest/Echo";
    public const string Interface = "org.rpf.CodexTest.Echo1";
    public const string DeliberateError = "org.rpf.CodexTest.Error.Deliberate";
    public const string DeliberateMessage = "own error: é / 日本語";
    public string Path => ObjectPath;
    public bool HandlesChildPaths => false;
    public ConcurrentQueue<object> Calls { get; } = new();
    public ConcurrentQueue<Exception> Failures { get; } = new();
    public int LastThread { get; private set; }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (synchronizationContext is null) { Handle(context); return default; }
        context.DisposesAsynchronously = true;
        synchronizationContext.Post(static state =>
        {
            var (owner, request) = ((EchoService, MethodContext))state!;
            try { owner.Handle(request); }
            catch (Exception failure) { owner.Failures.Enqueue(failure); request.HandleException(failure, shouldDisconnect: false); }
            finally { request.Dispose(); }
        }, (this, context));
        return default;
    }
    private void Handle(MethodContext context)
    {
        var request = context.Request;
        LastThread = Environment.CurrentManagedThreadId;
        Calls.Enqueue(new { request.InterfaceAsString, request.MemberAsString, threadId = Environment.CurrentManagedThreadId, contextName = SynchronizationContext.Current?.GetType().FullName });
        if (request.InterfaceAsString != Interface) { context.ReplyUnknownMethodError(); return; }
        if (request.MemberAsString == "Echo")
        {
            var payload = request.GetBodyReader().ReadString();
            using var writer = context.CreateReplyWriter("s");
            writer.WriteString(payload);
            context.Reply(writer.CreateMessage());
        }
        else if (request.MemberAsString == "Fail") context.ReplyError(DeliberateError, DeliberateMessage);
        else context.ReplyUnknownMethodError();
    }
    public static Task<string> EchoAsync(DBusConnection connection, string destination, string payload)
        => connection.CallMethodAsync(Call(connection, destination, "Echo", payload), static (message, _) => message.GetBodyReader().ReadString());
    public static Task FailAsync(DBusConnection connection, string destination)
        => connection.CallMethodAsync(Call(connection, destination, "Fail", null));
    private static MessageBuffer Call(DBusConnection connection, string destination, string member, string? payload)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(destination: destination, path: ObjectPath, @interface: Interface, member: member, signature: payload is null ? null : "s");
        if (payload is not null) writer.WriteString(payload);
        return writer.CreateMessage();
    }
}
