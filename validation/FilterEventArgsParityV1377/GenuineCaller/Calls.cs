using System.Windows.Data;

public static class FilterEventArgsGenuineCalls
{
    public static object? Item(FilterEventArgs args) => args.Item;
    public static bool Accepted(FilterEventArgs args) => args.Accepted;
    public static void SetAccepted(FilterEventArgs args, bool value) => args.Accepted = value;
}
