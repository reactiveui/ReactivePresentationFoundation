namespace StaticAdmission;

// Existing compatibility host requires int/void. Keep the original API caller unchanged.
public static class Entry
{
    public static int Control() => (int)Caller.Control();
    public static int Missing() => (int)Caller.Missing();
}
