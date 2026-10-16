using Tmds.DBus.Protocol;

internal static class DaemonCalls
{
    private const string BusName = "org.freedesktop.DBus";
    private const string BusPath = "/org/freedesktop/DBus";
    public static Task<string> GetIdAsync(DBusConnection connection) => connection.CallMethodAsync(Call(connection, "GetId"), static (message, _) => message.GetBodyReader().ReadString());
    public static Task<string[]> ListNamesAsync(DBusConnection connection) => connection.CallMethodAsync(Call(connection, "ListNames"), static (message, _) => message.GetBodyReader().ReadArrayOfString());
    public static Task<bool> NameHasOwnerAsync(DBusConnection connection, string name) => connection.CallMethodAsync(Call(connection, "NameHasOwner", name), static (message, _) => message.GetBodyReader().ReadBool());
    public static Task<string> GetNameOwnerAsync(DBusConnection connection, string name) => connection.CallMethodAsync(Call(connection, "GetNameOwner", name), static (message, _) => message.GetBodyReader().ReadString());

    public static OwnerChange ReadChange(Message message, object? state)
    {
        var reader = message.GetBodyReader();
        return new OwnerChange(reader.ReadString(), reader.ReadString(), reader.ReadString(), message.SenderAsString, message.PathAsString, message.InterfaceAsString, message.MemberAsString, Environment.CurrentManagedThreadId);
    }
    private static MessageBuffer Call(DBusConnection connection, string member, string? argument = null)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(destination: BusName, path: BusPath, @interface: BusName, member: member, signature: argument is null ? null : "s");
        if (argument is not null) writer.WriteString(argument);
        return writer.CreateMessage();
    }
}
internal sealed record OwnerChange(string Name, string OldOwner, string NewOwner, string? Sender, string? Path, string? Interface, string? Member, int ReaderThread);
