using System.Windows;

public static class RefreshAuthorityCalls
{
    public static object StaleNumericGetterControl() => Run(0, 2, 1);
    public static object StalePayloadGetterControl() => Run(new Payload("previous"), new Payload("nested-winner"), new Payload("requested"));

    private static object Run(object original, object nested, object requested)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, original);
        owner.Transitions.Clear();
        owner.Getting = () => owner.SetValue(Owner.ValueProperty, nested);
        owner.SetValue(Owner.ValueProperty, requested);
        return new { raw = Name(owner.ReadLocalValue(Owner.ValueProperty)), effective = Name(owner.GetValue(Owner.ValueProperty)), transitions = owner.Transitions.ToArray() };
    }

    private static object? Name(object? value) => value is Payload payload ? payload.Name : value;

    private sealed class Owner : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(Owner), new PropertyMetadata(null, static (owner, change) => ((Owner)owner).Transitions.Add([Name(change.OldValue), Name(change.NewValue)])));
        public Action? Getting { get; set; }
        public List<object?[]> Transitions { get; } = [];
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var reported = base.GetValueCore(dp);
            var callback = Getting;
            Getting = null;
            callback?.Invoke();
            return reported;
        }
    }

    private sealed class Payload(string name)
    {
        public string Name { get; } = name;
    }
}
