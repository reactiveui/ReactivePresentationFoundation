using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AdornedElementPlaceholderOracle;

/// <summary>Checks the publicly observable real validation-adornment path.</summary>
[STAThreadExecutor]
public sealed class ValidationAdornerTests
{
    /// <summary>Checks error addition, removal, and placeholder sizing.</summary>
    [Test]
    public async Task ErrorAdditionAndRemovalAttachAndDetachAdorner()
    {
        var target = new Border { Width = 120, Height = 45 };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        Validation.SetErrorTemplate(target, Template("first"));
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression, "error", null));
        Layout(decorator);
        var adorners = decorator.AdornerLayer.GetAdorners(target);
        await Assert.That(adorners).IsNotNull();
        await Assert.That(adorners!.Length).IsEqualTo(1);
        var placeholder = FindPlaceholder(adorners[0]);
        await Assert.That(placeholder).IsNotNull();
        await Assert.That(placeholder!.AdornedElement).IsSameReferenceAs(target);
        await Assert.That(placeholder.DesiredSize).IsEqualTo(target.RenderSize);
        await Assert.That(placeholder.RenderSize).IsEqualTo(target.RenderSize);
        await Assert.That(placeholder.Child.RenderSize).IsEqualTo(target.RenderSize);
        Validation.ClearInvalid(expression);
        Layout(decorator);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Checks alternate site determines the adorned element and layout size.</summary>
    [Test]
    public async Task AlternateSiteUsesItsRenderSize()
    {
        var target = new Border { Width = 120, Height = 45 };
        var site = new Border { Width = 80, Height = 30 };
        var panel = new StackPanel();
        panel.Children.Add(target);
        panel.Children.Add(site);
        var decorator = new AdornerDecorator { Child = panel };
        using var source = Host(decorator);
        Layout(decorator);
        Validation.SetErrorTemplate(target, Template("source"));
        Validation.SetErrorTemplate(site, Template("site"));
        Validation.SetValidationAdornerSite(target, site);
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression, "error", null));
        Layout(decorator);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
        var adorners = decorator.AdornerLayer.GetAdorners(site);
        await Assert.That(adorners).IsNotNull();
        var placeholder = FindPlaceholder(adorners![0]);
        await Assert.That(placeholder).IsNotNull();
        await Assert.That(placeholder!.AdornedElement).IsSameReferenceAs(site);
        await Assert.That(placeholder.Tag).IsEqualTo("site");
        await Assert.That(placeholder.DesiredSize).IsEqualTo(site.RenderSize);
        await Assert.That(placeholder.Child.RenderSize).IsEqualTo(site.RenderSize);
        Validation.ClearInvalid(expression);
        await Assert.That(decorator.AdornerLayer.GetAdorners(site)).IsNull();
    }

    /// <summary>Checks changing the active error template replaces its adorner.</summary>
    [Test]
    public async Task ErrorTemplateChangeReplacesActiveAdorner()
    {
        var target = new Border { Width = 120, Height = 45 };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        Validation.SetErrorTemplate(target, Template("first"));
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression, "error", null));
        Layout(decorator);
        var original = decorator.AdornerLayer.GetAdorners(target)![0];
        await Assert.That(FindPlaceholder(original)!.Tag).IsEqualTo("first");
        Validation.SetErrorTemplate(target, Template("second"));
        Layout(decorator);
        var replacement = decorator.AdornerLayer.GetAdorners(target)![0];
        await Assert.That(ReferenceEquals(original, replacement)).IsFalse();
        await Assert.That(FindPlaceholder(replacement)!.Tag).IsEqualTo("second");
        Validation.SetErrorTemplate(target, null);
        Layout(decorator);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        Validation.ClearInvalid(expression);
    }

    /// <summary>Checks independent errors share feedback until the last error is removed.</summary>
    [Test]
    public async Task IndependentErrorsKeepOneAdornerUntilLastClear()
    {
        var target = new Border { Width = 120, Height = 45 };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var first = Bind(target);
        var second = (BindingExpression)BindingOperations.SetBinding(target, FrameworkElement.ToolTipProperty, new Binding("Value") { Source = new Model() });
        Validation.MarkInvalid(first, new ValidationError(new Rule(), first));
        var original = decorator.AdornerLayer.GetAdorners(target)![0];
        Validation.MarkInvalid(second, new ValidationError(new Rule(), second));
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)!.Length).IsEqualTo(1);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)![0]).IsSameReferenceAs(original);
        Validation.ClearInvalid(first);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)![0]).IsSameReferenceAs(original);
        Validation.ClearInvalid(second);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Checks validation visual-state groups suppress adorner feedback.</summary>
    [Test]
    public async Task ValidationStateGroupSuppressesAdorner()
    {
        var target = new Border { Width = 120, Height = 45 };
        VisualStateManager.GetVisualStateGroups(target).Add(new VisualStateGroup { Name = "ValidationStates" });
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
        Validation.ClearInvalid(expression);
    }

    /// <summary>Checks ordinary visual children do not supply validation state groups to their parent.</summary>
    [Test]
    public async Task OrdinaryBorderChildValidationGroupDoesNotSuppressParentAdorner()
    {
        var child = new Border();
        VisualStateManager.GetVisualStateGroups(child).Add(new VisualStateGroup { Name = "ValidationStates" });
        var target = new Border { Width = 120, Height = 45, Child = child };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNotNull();
        Validation.ClearInvalid(expression);
    }

    /// <summary>Checks a control template root supplies validation state groups to its control.</summary>
    [Test]
    public async Task ControlTemplateRootValidationGroupSuppressesControlAdorner()
    {
        var template = (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border><VisualStateManager.VisualStateGroups><VisualStateGroup Name='ValidationStates'/></VisualStateManager.VisualStateGroups></Border></ControlTemplate>");
        var target = new Control { Width = 120, Height = 45, Template = template };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = (BindingExpression)BindingOperations.SetBinding(target, FrameworkElement.TagProperty, new Binding("Value") { Source = new Model() });
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
        Validation.ClearInvalid(expression);
    }

    /// <summary>Checks an existing error migrates to an alternate site and back.</summary>
    [Test]
    public async Task ChangingSiteMigratesActiveFeedback()
    {
        var target = new Border { Width = 120, Height = 45 };
        var site = new Border { Width = 80, Height = 30 };
        var panel = new StackPanel();
        panel.Children.Add(target);
        panel.Children.Add(site);
        var decorator = new AdornerDecorator { Child = panel };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNotNull();
        Validation.SetValidationAdornerSite(target, site);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
        await Assert.That(decorator.AdornerLayer.GetAdorners(site)).IsNotNull();
        await Assert.That(Validation.GetValidationAdornerSiteFor(site)).IsSameReferenceAs(target);
        Validation.SetValidationAdornerSite(target, null);
        await Assert.That(decorator.AdornerLayer.GetAdorners(site)).IsNull();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNotNull();
        await Assert.That(Validation.GetValidationAdornerSiteFor(site)).IsNull();
        Validation.ClearInvalid(expression);
    }

    /// <summary>Checks native feedback state after an Added handler clears the same binding.</summary>
    [Test]
    public async Task AddedHandlerClearingBindingLeavesNativeAdorner()
    {
        var target = new Border();
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = Bind(target);
        Validation.AddErrorHandler(target, (_, args) =>
        {
            if (args.Action == ValidationErrorEventAction.Added)
            {
                Validation.ClearInvalid(expression);
            }
        });
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNotNull();
    }

    /// <summary>Checks native feedback state after a Removed handler invalidates the same binding.</summary>
    [Test]
    public async Task RemovedHandlerInvalidatingBindingLeavesNativeFeedbackAbsent()
    {
        var target = new Border();
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        Validation.AddErrorHandler(target, (_, args) =>
        {
            if (args.Action == ValidationErrorEventAction.Removed)
            {
                Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
            }
        });
        Validation.ClearInvalid(expression);
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Checks clearing an error after detachment leaves its old layer unchanged.</summary>
    [Test]
    public async Task ClearAfterDetachLeavesNativeOldLayerAdorner()
    {
        var target = new Border();
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        var original = decorator.AdornerLayer.GetAdorners(target)![0];
        decorator.Child = null;
        Validation.ClearInvalid(expression);
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)![0]).IsSameReferenceAs(original);
    }

    /// <summary>Checks desired-transform composition with placeholder offset and local transforms.</summary>
    /// <param name="singularExternal">Whether the adorner's external render transform is singular.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DesiredTransformAppliesIncomingBeforeReferenceInverse(bool singularExternal)
    {
        var target = new Border { Width = 40, Height = 20 };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        Layout(decorator);
        Validation.SetErrorTemplate(target, TransformTemplate());
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        Layout(decorator);
        var adorner = decorator.AdornerLayer.GetAdorners(target)![0];
        var placeholder = FindPlaceholder(adorner)!;
        if (singularExternal)
        {
            adorner.RenderTransform = new ScaleTransform(0, 1);
        }

        var incoming = new MatrixTransform(new Matrix(2, 1, -1, 3, 40, 50));
        var inverse = adorner.TransformToDescendant(placeholder);
        var actual = adorner.GetDesiredTransform(incoming);
        var point = new Point(3, 5);
        await Assert.That(actual.Transform(point)).IsEqualTo(inverse.Transform(incoming.Transform(point)));
        await AssertPoint(actual.Transform(point), new Point(30.5, -52.0 / 3));
        await Assert.That(actual.Transform(point) == incoming.Transform(inverse.Transform(point))).IsFalse();
        Validation.ClearInvalid(expression);
        await Assert.That(() => adorner.GetDesiredTransform(incoming)).Throws<InvalidOperationException>();
    }

    /// <summary>Checks layer feedback transform follows target movement and transform mutation.</summary>
    [Test]
    public async Task TargetMovementAndScalingAutomaticallyUpdateAdorner()
    {
        var target = new Border { Width = 40, Height = 20 };
        var scale = new ScaleTransform(2, 3);
        var transforms = new TransformGroup();
        transforms.Children.Add(scale);
        transforms.Children.Add(new RotateTransform(90));
        target.RenderTransform = transforms;
        var canvas = new Canvas();
        Canvas.SetLeft(target, 30);
        Canvas.SetTop(target, 40);
        canvas.Children.Add(target);
        var decorator = new AdornerDecorator { Child = canvas };
        using var source = Host(decorator);
        Layout(decorator);
        Validation.SetErrorTemplate(target, TransformTemplate());
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        Layout(decorator);
        var adorner = decorator.AdornerLayer.GetAdorners(target)![0];
        var placeholder = FindPlaceholder(adorner)!;
        decorator.UpdateLayout();
        var point = new Point(3, 5);
        var expected = adorner.GetDesiredTransform(target.TransformToVisual(decorator.AdornerLayer)).Transform(point);
        await AssertPoint(adorner.TransformToVisual(decorator.AdornerLayer).Transform(point), expected);
        var before = adorner.TransformToVisual(decorator.AdornerLayer).Transform(point);
        await AssertPoint(before, new Point(19.5, -26.0 / 3));
        Canvas.SetLeft(target, 80);
        Canvas.SetTop(target, 60);
        scale.ScaleX = 4;
        scale.ScaleY = 2;
        decorator.UpdateLayout();
        expected = adorner.GetDesiredTransform(target.TransformToVisual(decorator.AdornerLayer)).Transform(point);
        var after = adorner.TransformToVisual(decorator.AdornerLayer).Transform(point);
        await AssertPoint(after, expected);
        await AssertPoint(after, new Point(32.5, -27));
        await Assert.That(after == before).IsFalse();
        await Assert.That(placeholder.AdornedElement).IsSameReferenceAs(target);
        Validation.ClearInvalid(expression);
    }

    /// <summary>Checks reference remeasurement ignores a one-ULP desired-size difference.</summary>
    /// <param name="meaningfulDelta">Whether the render size differs by one DIP instead of one ULP.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReferenceMeasureComparisonUsesFloatingPointTolerance(bool meaningfulDelta)
    {
        var width = meaningfulDelta ? 81 : double.BitIncrement(80);
        var target = new Border { Child = new Border { Width = 80, Height = 30 } };
        var decorator = new AdornerDecorator { Child = target };
        using var source = Host(decorator);
        decorator.Measure(new Size(width, 30));
        decorator.Arrange(new Rect(0, 0, width, 30));
        var rootFactory = new FrameworkElementFactory(typeof(CountingPlaceholder));
        Validation.SetErrorTemplate(target, new ControlTemplate { VisualTree = rootFactory });
        var expression = Bind(target);
        Validation.MarkInvalid(expression, new ValidationError(new Rule(), expression));
        var adorner = decorator.AdornerLayer.GetAdorners(target)![0];
        var placeholder = (CountingPlaceholder)FindPlaceholder(adorner)!;
        adorner.InvalidateMeasure();
        adorner.Measure(new Size(300, 200));
        await Assert.That(target.DesiredSize.Width).IsEqualTo(80);
        await Assert.That(target.RenderSize.Width).IsEqualTo(width);
        await Assert.That(placeholder.DesiredSize.Width).IsEqualTo(width);
        var count = placeholder.MeasureCount;
        await Assert.That(target.IsMeasureValid).IsTrue();
        ((Control)placeholder.TemplatedParent).InvalidateMeasure();
        adorner.InvalidateMeasure();
        adorner.Measure(new Size(300, 200));
        await Assert.That(placeholder.MeasureCount).IsEqualTo(count + (meaningfulDelta ? 1 : 0));
        Validation.ClearInvalid(expression);
    }

    /// <summary>Counts genuine placeholder override executions without changing its behavior.</summary>
    public sealed class CountingPlaceholder : AdornedElementPlaceholder
    {
        /// <summary>Gets the number of measure override invocations.</summary>
        public int MeasureCount { get; private set; }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size constraint)
        {
            MeasureCount++;
            return base.MeasureOverride(constraint);
        }
    }

    private static ControlTemplate TransformTemplate() =>
        (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border Padding='7,11,0,0'><Border.RenderTransform><RotateTransform Angle='90'/></Border.RenderTransform><AdornedElementPlaceholder><AdornedElementPlaceholder.RenderTransform><ScaleTransform ScaleX='2' ScaleY='3'/></AdornedElementPlaceholder.RenderTransform><Border/></AdornedElementPlaceholder></Border></ControlTemplate>");

    private static async Task AssertPoint(Point actual, Point expected)
    {
        await Assert.That(Math.Abs(actual.X - expected.X)).IsLessThan(1e-10);
        await Assert.That(Math.Abs(actual.Y - expected.Y)).IsLessThan(1e-10);
    }

    private static BindingExpression Bind(Border target) =>
        (BindingExpression)BindingOperations.SetBinding(target, FrameworkElement.TagProperty, new Binding("Value") { Source = new Model(), NotifyOnValidationError = true });

    private static HwndSource Host(Visual root)
    {
        var source = new HwndSource(new HwndSourceParameters("AdornedElementPlaceholderOracle")
        {
            Width = 300,
            Height = 200,
            WindowStyle = unchecked((int)0x80000000),
        });
        source.RootVisual = root;
        return source;
    }

    private static ControlTemplate Template(string tag) =>
        (ControlTemplate)XamlReader.Parse($"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder Tag='{tag}'><Border/></AdornedElementPlaceholder></ControlTemplate>");

    private static void Layout(UIElement element)
    {
        element.Measure(new Size(300, 200));
        element.Arrange(new Rect(0, 0, 300, 200));
        element.UpdateLayout();
    }

    private static AdornedElementPlaceholder? FindPlaceholder(DependencyObject parent)
    {
        if (parent is Control control)
        {
            control.ApplyTemplate();
        }

        if (parent is Adorner adorner)
        {
            adorner.Measure(new Size(300, 200));
            adorner.Arrange(new Rect(new Point(), adorner.DesiredSize));
        }

        if (parent is AdornedElementPlaceholder placeholder)
        {
            return placeholder;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            if (FindPlaceholder(VisualTreeHelper.GetChild(parent, index)) is { } child)
            {
                return child;
            }
        }

        return null;
    }

    private sealed class Model
    {
        public string Value { get; set; } = "value";
    }

    private sealed class Rule : ValidationRule
    {
        public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo) => ValidationResult.ValidResult;
    }
}
