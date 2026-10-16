using System.Windows;
namespace DependencyObjectNonvirtualFixture;
public static class Probe
{
    public static int Run()
    {
        var property = DependencyProperty.Register("OrdinaryValue", typeof(int), typeof(Caller), new PropertyMetadata(0));
        var key = DependencyProperty.RegisterReadOnly("AuthorizedValue", typeof(int), typeof(Caller), new PropertyMetadata(0));
        var owner = new Caller();
        owner.SetValue(dp: property, value: 7);
        owner.SetValue(key: key, value: 13);
        owner.SetCurrentValue(dp: property, value: 31);
        if ((int)owner.ReadLocalValue(property) != 7 || Caller.Read(owner, property) is not int current || current != 31 || (int)owner.GetValue(key.DependencyProperty) != 13)
            throw new InvalidOperationException("Ordinary and key-authorized values did not agree.");
        owner.ClearValue(dp: property);
        owner.ClearValue(key: key);
        if ((int)owner.GetValue(property) != 0 || (int)owner.GetValue(key.DependencyProperty) != 0)
            throw new InvalidOperationException("Clear did not restore defaults.");
        owner.SetValue(dp: property, value: 31);
        return owner.ReadInherited(property) is int result ? result : throw new InvalidOperationException("The inherited read did not return an integer.");
    }
}
