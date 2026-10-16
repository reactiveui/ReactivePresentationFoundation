using System.Windows;
using System.Windows.Controls;

// One physical source for genuine-reference and portable-SDK admission.
// UserControl is a deferred semantic failure, not an asserted passing migration.
public static class RefreshAuthorityCalls
{
    public static int Control() => new Control().CheckAccess() ? 31 : 0;

    public static int RunControls()
    {
        var control = new CustomControl(false);
        control.Measure(availableSize: new(100, 80));
        control.Arrange(finalRect: new(2, 3, 100, 80));
        return control.Measures == 1 && control.Arranges == 1 ? 31 : 0;
    }

    public static int RunUserControlDeferred()
    {
        var control = new CustomUserControl();
        control.Measure(availableSize: new(100, 80));
        control.Arrange(finalRect: new(2, 3, 100, 80));
        return control.Measures == 1 && control.Arranges == 1 ? 31 : 0;
    }

    public static object Observe(string scenario)
    {
        if (scenario == "user-control-deferred")
        {
            var user = new CustomUserControl();
            user.Measure(availableSize: new(100, 80));
            user.Arrange(finalRect: new(2, 3, 100, 80));
            return new
            {
                scenario,
                user.Measures,
                user.Arranges,
                expectedMeasures = 1,
                expectedArranges = 1,
                contractSatisfied = user.Measures == 1 && user.Arranges == 1,
            };
        }

        var control = new CustomControl(scenario == "forward-base");
        control.Measure(availableSize: new(100, 80));
        control.Arrange(finalRect: new(2, 3, 100, 80));
        if (scenario == "cached")
        {
            control.Measure(availableSize: new(100, 80));
            control.Arrange(finalRect: new(2, 3, 100, 80));
        }

        return new
        {
            scenario,
            control.Measures,
            control.Arranges,
            expectedMeasures = 1,
            expectedArranges = 1,
            contractSatisfied = control.Measures == 1 && control.Arranges == 1,
            desired = new[] { control.DesiredSize.Width, control.DesiredSize.Height },
            rendered = new[] { control.RenderSize.Width, control.RenderSize.Height },
        };
    }

    private sealed class CustomControl(bool forward) : Control
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }

        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            return forward ? base.MeasureOverride(constraint) : new(17, 19);
        }

        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            return forward ? base.ArrangeOverride(arrangeBounds) : new(17, 19);
        }
    }

    private sealed class CustomUserControl : UserControl
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }

        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            return new(17, 19);
        }

        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            return arrangeBounds;
        }
    }
}
