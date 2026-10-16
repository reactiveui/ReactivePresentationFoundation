using System.Windows;

public static class CallbackNullabilityCalls
{
    public static CoerceValueCallback IntegerUnboxing() => static (owner, baseValue) => (int)baseValue;
}
