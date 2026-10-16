using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using BooleanVisibility.Genuine;

namespace BooleanVisibility.Contracts;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void ForwardDistinguishesActualBooleansAndNeverCoercesOtherInputs()
    {
        IValueConverter converter = new BooleanToVisibilityConverter();
        foreach (var input in Cases())
        foreach (var context in Contexts())
        {
            Require(converter.Convert(input.value!, context.target!, context.parameter!, context.culture!) is Visibility actual && actual == input.forward);
            Require(Calls.Forward(input.value, context.target, context.parameter, context.culture) is Visibility binary && binary == input.forward);
        }
    }

    [Test]
    public void BackAcceptsOnlyTheVisibilityEnumAndOnlyItsVisibleValue()
    {
        IValueConverter converter = new BooleanToVisibilityConverter();
        foreach (var input in Cases())
        foreach (var context in Contexts())
        {
            Require(converter.ConvertBack(input.value!, context.target!, context.parameter!, context.culture!) is bool actual && actual == input.back);
            Require(Calls.Back(input.value, context.target, context.parameter, context.culture) is bool binary && binary == input.back);
        }
        Require(Calls.RoundTrip(true));
        Require(!Calls.RoundTrip(false));
        Require(!Calls.RoundTrip(null));
    }

    [Test]
    public void MetadataAndNullabilityRetainThePublicContract()
    {
        var type = typeof(BooleanToVisibilityConverter);
        Require(type.IsPublic && type.IsSealed && type.BaseType == typeof(object));
        Require(type.GetInterfaces().SequenceEqual([typeof(IValueConverter)]));
        Require(type.GetConstructors().Single().GetParameters().Length == 0);
        Require(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0);
        Require(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0);
        var attr = type.GetCustomAttribute<LocalizabilityAttribute>()!;
        Require(attr.Category == LocalizationCategory.NeverLocalize);
        Require(type.GetCustomAttributesData().Count == 1);
        foreach (var name in new[] { "Convert", "ConvertBack" })
        {
            var method = type.GetMethod(name)!;
            Require(method.IsPublic && method.IsFinal && method.IsVirtual && method.ReturnType == typeof(object));
            Require(method.GetCustomAttributesData().Count == 0);
            Require(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState == NullabilityState.Unknown);
            var parameters = method.GetParameters();
            Require(parameters.Select(p => p.Name).SequenceEqual(["value", "targetType", "parameter", "culture"]));
            Require(parameters.Select(p => p.ParameterType).SequenceEqual([typeof(object), typeof(Type), typeof(object), typeof(CultureInfo)]));
            Require(parameters.All(p => !p.IsOptional && !p.HasDefaultValue && p.GetCustomAttributesData().Count == 0 && new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown));
        }
    }

    [Test]
    public void CurrentBindingUsesConverterInBothDirections()
    {
        var model = new Model { Flag = true };
        var target = new Border();
        using var expression = target.SetBinding(UIElement.VisibilityProperty, new Binding(nameof(Model.Flag))
        {
            Source = model,
            Converter = new BooleanToVisibilityConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        Require(target.Visibility == Visibility.Visible);
        model.Flag = false;
        Require(target.Visibility == Visibility.Collapsed);
        model.Flag = true;
        Require(target.Visibility == Visibility.Visible);
        target.Visibility = Visibility.Hidden;
        expression.UpdateSource();
        Require(!model.Flag);
        target.Visibility = Visibility.Visible;
        expression.UpdateSource();
        Require(model.Flag);
        target.Visibility = Visibility.Collapsed;
        expression.UpdateSource();
        Require(!model.Flag);
    }

    private static (object? value, Visibility forward, bool back)[] Cases() =>
    [
        (true, Visibility.Visible, false),
        (false, Visibility.Collapsed, false),
        ((bool?)true, Visibility.Visible, false),
        ((bool?)false, Visibility.Collapsed, false),
        ((bool?)null, Visibility.Collapsed, false),
        (null, Visibility.Collapsed, false),
        (0, Visibility.Collapsed, false),
        (1, Visibility.Collapsed, false),
        ("true", Visibility.Collapsed, false),
        ("", Visibility.Collapsed, false),
        (new object(), Visibility.Collapsed, false),
        (new Hostile(), Visibility.Collapsed, false),
        (Visibility.Visible, Visibility.Collapsed, true),
        (Visibility.Hidden, Visibility.Collapsed, false),
        (Visibility.Collapsed, Visibility.Collapsed, false),
        (unchecked((Visibility)(-1)), Visibility.Collapsed, false),
        ((Visibility)254, Visibility.Collapsed, false),
        (DayOfWeek.Sunday, Visibility.Collapsed, false),
        (DependencyProperty.UnsetValue, Visibility.Collapsed, false),
        (Binding.DoNothing, Visibility.Collapsed, false),
    ];

    private static (Type? target, object? parameter, CultureInfo? culture)[] Contexts() => [(null, null, null), (typeof(Visibility), "ignored", CultureInfo.InvariantCulture), (typeof(int), new Hostile(), CultureInfo.GetCultureInfo("tr-TR")), (typeof(List<>), false, CultureInfo.GetCultureInfo("ar-SA"))];

    private static void Require(bool value)
    {
        if (!value) throw new InvalidOperationException("BooleanToVisibilityConverter contract failed.");
    }

    public sealed class Model : INotifyPropertyChanged
    {
        private bool _flag;
        public event PropertyChangedEventHandler? PropertyChanged;
        public bool Flag
        {
            get => _flag;
            set { _flag = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Flag))); }
        }
    }

    private sealed class Hostile
    {
        public override string ToString() => throw new InvalidOperationException("Must not stringify inputs or parameters.");
        public override bool Equals(object? obj) => throw new InvalidOperationException("Must not compare arbitrary objects.");
        public override int GetHashCode() => throw new InvalidOperationException("Must not hash inputs or parameters.");
    }
}
