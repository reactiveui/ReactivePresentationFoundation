using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml.Linq;
using RPF.Xaml.Compiler;
using TUnit.Core;

namespace TemplateBindingOriginV720;

public partial class TemplatePage : UserControl
{
    public TemplatePage() => InitializeComponent();
}

public sealed class OriginTests
{
    [Test]
    public void GeneratedTemplatesRetainOriginAndLiveValues()
    {
        var page = new TemplatePage();
        foreach (var key in new[] { "Synthetic", "Explicit" })
        {
            var template = (ControlTemplate)page.Resources[key];
            var owner = new Button { Opacity = .25, Template = template };
            Require(owner.ApplyTemplate(), "template applied");
            var part = (Border)template.FindName("Part", owner)!;
            Require(part is not null, "generated named part");
            Require(part!.Opacity == .25, "initial transfer");
            var expected = key == "Explicit" ? BindingOperations.GetBinding(part, UIElement.OpacityProperty) : null;
            Require(key != "Explicit" || expected is not null, "authored Binding retained");
            Inspect(part, UIElement.OpacityProperty, expected);
            owner.Opacity = .75;
            Require(part.Opacity == .75, "source change propagated");
            Inspect(part, UIElement.OpacityProperty, expected);
            Inspect(part, FrameworkElement.WidthProperty, null);
            part.SetValue(UIElement.OpacityProperty, .5);
            Require(part.Opacity == .5, "local precedence");
            Inspect(part, UIElement.OpacityProperty, expected);
            part.ClearValue(UIElement.OpacityProperty);
            Require(part.Opacity == .75, "template value restored");
            Inspect(part, UIElement.OpacityProperty, expected);
            var replacement = new Binding(nameof(UIElement.Opacity)) { Source = owner };
            part.SetBinding(UIElement.OpacityProperty, replacement);
            Inspect(part, UIElement.OpacityProperty, replacement);
            BindingOperations.ClearBinding(part, UIElement.OpacityProperty);
            Inspect(part, UIElement.OpacityProperty, null);
        }
    }

    [Test]
    public void HelperOverloadsAndOrdinaryBindingsPreserveDefinitions()
    {
        foreach (var named in new[] { false, true })
        foreach (var synthetic in new[] { false, true })
        {
            var part = new Border();
            var definition = new Binding(nameof(UIElement.Opacity)) { Source = new Border { Opacity = .3 } };
            var expression = named
                ? part.SetTemplateBinding(nameof(UIElement.Opacity), definition, synthetic)
                : part.SetTemplateBinding(UIElement.OpacityProperty, definition, synthetic);
            Require(part.Opacity == .3, "helper transfer");
            Inspect(part, UIElement.OpacityProperty, synthetic ? null : definition);
            Require(synthetic || ReferenceEquals(expression, part.GetBindingExpression(UIElement.OpacityProperty)), "expression identity");
            if (named) part.SetTemplateBinding(nameof(UIElement.Opacity), definition);
            else part.SetTemplateBinding(UIElement.OpacityProperty, definition);
            Inspect(part, UIElement.OpacityProperty, definition);
            part.SetBinding(nameof(UIElement.Opacity), definition);
            Inspect(part, UIElement.OpacityProperty, definition);
        }

        var target = new Border();
        var relative = new Binding(nameof(UIElement.Opacity)) { RelativeSource = new(RelativeSourceMode.TemplatedParent) };
        target.SetBinding(UIElement.OpacityProperty, relative);
        Inspect(target, UIElement.OpacityProperty, relative);

        foreach (var synthetic in new[] { false, true })
        {
            var clr = new ClrTarget();
            clr.SetTemplateBinding(nameof(ClrTarget.Value), new Binding(nameof(UIElement.Opacity)) { Source = new Border { Opacity = .4 } }, synthetic);
            Require(clr.Value == .4, "named CLR target still transfers");
        }
    }

    [Test]
    public void StyleBindingObserversKeepTheirExistingQueryBehavior()
    {
        var source = new Border { Opacity = .25 };
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, 20d));
        var trigger = new DataTrigger
        {
            Binding = new Binding(nameof(UIElement.Opacity)) { Source = source },
            Value = .25,
        };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, 40d));
        style.Triggers.Add(trigger);
        var target = new Border { Style = style };
        Require(target.Width == 40d, "style binding condition matched");
        Inspect(target, FrameworkElement.WidthProperty, null);
        source.Opacity = .75;
        Require(target.Width == 20d, "style binding condition updated");
        Inspect(target, FrameworkElement.WidthProperty, null);
        var local = new Binding(nameof(UIElement.Opacity)) { Source = source };
        target.SetBinding(UIElement.OpacityProperty, local);
        Inspect(target, UIElement.OpacityProperty, local);
        target.Style = null;
        Inspect(target, UIElement.OpacityProperty, local);
    }

    [Test]
    public void CompilerMarksOnlyTemplateBindingMarkup()
    {
        var synthetic = Emit("{TemplateBinding Opacity}", true);
        var authored = Emit("{Binding Opacity, RelativeSource={RelativeSource TemplatedParent}}", true);
        var ordinary = Emit("{Binding Opacity}", false);
        Require(synthetic.Contains("SetTemplateBinding(\"Opacity\"", StringComparison.Ordinal), "template target");
        Require(synthetic.Contains("}, templateBinding: true);", StringComparison.Ordinal), "origin supplied explicitly");
        Require(authored.Contains("SetTemplateBinding(\"Opacity\"", StringComparison.Ordinal), "authored template layer");
        Require(!authored.Contains("templateBinding:", StringComparison.Ordinal), "authored binding keeps default origin");
        Require(ordinary.Contains("SetBinding(\"Opacity\"", StringComparison.Ordinal), "ordinary layer");
        Expect<InvalidDataException>(() => Emit("{TemplateBinding Opacity}", false));
        Expect<InvalidDataException>(() => Emit("{TemplateBinding Opacity", true));
        Expect<InvalidDataException>(() => Emit("{TemplateBinding invalid.path}", true));
    }

    private static string Emit(string value, bool template)
    {
        var element = new XElement(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml/presentation") + "Border", new XAttribute("Opacity", value));
        var emitter = new XamlEmitter(new("Origin.xaml"));
        emitter.Emit(element, null, template);
        return emitter.Statements.ToString();
    }

    private static void Inspect(FrameworkElement target, DependencyProperty property, Binding? expected)
    {
        Require(ReferenceEquals(BindingOperations.GetBinding(target, property), expected), "GetBinding identity");
        Require(ReferenceEquals(BindingOperations.GetBindingBase(target, property), expected), "GetBindingBase identity");
        Require(BindingOperations.IsDataBound(target, property) == (expected is not null), "IsDataBound");
        Require(ReferenceEquals(BindingOperations.GetBindingExpressionBase(target, property)?.ParentBindingBase, expected), "base expression");
        Require(ReferenceEquals(BindingOperations.GetBindingExpression(target, property)?.ParentBinding, expected), "single expression");
        Require(ReferenceEquals(target.GetBindingExpression(property)?.ParentBinding, expected), "element expression");
    }

    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public sealed class ClrTarget : FrameworkElement
    {
        public double Value { get; set; }
    }
}
