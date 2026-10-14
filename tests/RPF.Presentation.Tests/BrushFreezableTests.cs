// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies real dependency properties, cloning and immutable sharing of solid paint resources.</summary>
public sealed class BrushFreezableTests
{
    /// <summary>Defines the paint opacity used by mutation and clone fixtures.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Defines a valid alternate opacity used to verify frozen mutation rejection.</summary>
    private const double AlternateOpacity = 0.75;

    /// <summary>Defines an invalid opacity outside the unit interval.</summary>
    private const double InvalidOpacity = 2;

    /// <summary>Defines the number of effective edits in the direct assignment fixture.</summary>
    private const int EffectiveEditCount = 2;

    /// <summary>Checks the public hierarchy, constructor and documented metadata defaults.</summary>
    [Test]
    public void SolidBrushUsesAnimatableDependencyPropertiesAndTransparentDefault()
    {
        var brush = new SolidColorBrush();
        Require(typeof(Brush).BaseType == typeof(System.Windows.Media.Animation.Animatable), "Brush must inherit the actual Animatable foundation.");
        Require(typeof(Brush).IsAbstract, "Brush must remain abstract.");
        Require(typeof(SolidColorBrush).IsSealed, "SolidColorBrush must remain sealed.");
        Require(brush.Color == Colors.Transparent, "The parameterless brush must use the documented transparent color.");
        Require(ExactStoredDoubleEqual(brush.Opacity, 1.0), "Default opacity must be one.");
        Require((Color)brush.GetValue(SolidColorBrush.ColorProperty)! == Colors.Transparent, "Direct Color DP access must have the same default.");
        Require(ExactStoredDoubleEqual((double)brush.GetValue(Brush.OpacityProperty)!, 1.0), "Direct Opacity DP access must have the same default.");
        Require(!brush.HasLocalValue(SolidColorBrush.ColorProperty), "The parameterless constructor must not write the color default locally.");
        Require(!brush.HasLocalValue(Brush.OpacityProperty), "The constructor must not write the opacity default locally.");
        Require(Color.Parse(brush.ToString(System.Globalization.CultureInfo.InvariantCulture)) == brush.Color, "The brush's canonical ARGB representation must round trip.");
    }

    /// <summary>Checks direct property assignments, change publication and DP validation without bypasses.</summary>
    [Test]
    public void ColorAndOpacityAssignmentsPublishActualGraphChanges()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var changes = new ChangeProbe();
        brush.Changed += changes.OnChanged;
        brush.Color = Colors.Blue;
        brush.SetValue(Brush.OpacityProperty, HalfOpacity);
        Require(brush.Color == Colors.Blue && ExactStoredDoubleEqual(brush.Opacity, HalfOpacity), "Both paint values must be read through dependency properties.");
        Require(changes.Count == EffectiveEditCount, "Each committed effective property edit must publish one change.");
        brush.Color = Colors.Blue;
        brush.Opacity = HalfOpacity;
        Require(changes.Count == EffectiveEditCount, "Same-value assignments must not fabricate graph changes.");
        RequireThrows<ArgumentException>(() => brush.SetValue(Brush.OpacityProperty, double.NaN));
        RequireThrows<ArgumentException>(() => brush.SetValue(Brush.OpacityProperty, InvalidOpacity));
        RequireThrows<ArgumentOutOfRangeException>(() => brush.Opacity = double.PositiveInfinity);
        Require(ExactStoredDoubleEqual(brush.Opacity, HalfOpacity), "Rejected values must not change the effective paint.");
    }

    /// <summary>Checks cloned paint values are independently mutable and frozen copies do not retain the dispatcher.</summary>
    [Test]
    public void BrushClonesAreIndependentAndFrozenReadsAreDispatcherFree()
    {
        var source = new SolidColorBrush(Colors.Red) { Opacity = HalfOpacity };
        var clone = source.Clone();
        clone.Color = Colors.Blue;
        clone.Opacity = 1;
        Require(source.Color == Colors.Red && ExactStoredDoubleEqual(source.Opacity, HalfOpacity), "Changing a mutable clone must not change the source.");
        source.Freeze();
        Require(source.IsFrozen && source.Dispatcher is null, "Freezing must detach the creator dispatcher.");
        Require(OnWorker(() => source.Color == Colors.Red && ExactStoredDoubleEqual(source.Opacity, HalfOpacity) && source.CheckAccess()), "A frozen brush must be readable on a foreign thread.");
        RequireThrows<InvalidOperationException>(() => source.Color = Colors.Blue);
        RequireThrows<InvalidOperationException>(() => source.SetValue(Brush.OpacityProperty, AlternateOpacity));
        var clonedOnWorker = OnWorker(() =>
        {
            var mutable = source.Clone();
            mutable.Color = Colors.Blue;
            return !mutable.IsFrozen && mutable.Color == Colors.Blue && source.Color == Colors.Red;
        });
        Require(clonedOnWorker, "A clone made from frozen data must be independently mutable on its new owner thread.");
        Require(OnWorker(() => !source.IsFrozen || source.Dispatcher is null), "Frozen reads must not recreate a dispatcher reference.");
    }

    /// <summary>Checks mutable reads and writes reject foreign dispatchers without accepting a color change.</summary>
    [Test]
    public void MutableBrushRejectsForeignAccess()
    {
        var brush = new SolidColorBrush(Colors.Red);
        Require(OnWorker(() => Throws<InvalidOperationException>(() => _ = brush.Color)), "Foreign mutable reads must fail.");
        Require(OnWorker(() => Throws<InvalidOperationException>(() => brush.Color = Colors.Blue)), "Foreign mutable writes must fail.");
        Require(brush.Color == Colors.Red, "The rejected foreign write must leave the source color unchanged.");
    }

    /// <summary>Checks generated and direct named brushes are shared frozen values across dispatchers.</summary>
    [Test]
    public void AllNamedBrushesAreFrozenAndSharedAcrossDispatchers()
    {
        var red = Brushes.Red;
        var generated = Brushes.AliceBlue;
        Require(red.IsFrozen && generated.IsFrozen, "Both handwritten and generated named properties must return frozen brushes.");
        Require(red.Dispatcher is null && generated.Dispatcher is null, "Shared named resources must release their creator dispatcher.");
        Require(OnWorker(() => ReferenceEquals(Brushes.Red, red) && ReferenceEquals(Brushes.AliceBlue, generated)), "A named property must share its frozen identity across dispatchers.");
        RequireThrows<InvalidOperationException>(() => red.Opacity = HalfOpacity);
        var mutable = red.Clone();
        mutable.Color = Colors.Blue;
        Require(Brushes.Red.Color == Colors.Red, "Editing a mutable named-brush clone must preserve the global default.");
        Require(OnWorker(static () => new Button().Foreground!.IsFrozen), "Default control style paint must remain readable on another dispatcher.");
    }

    /// <summary>Checks IFormattable applies numeric format and culture to linear-light color text.</summary>
    [Test]
    public void BrushFormattingUsesActualColorDataAndRequestedCulture()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        var french = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        var formatted = (IFormattable)brush;
        Require(formatted.ToString(null, invariant) == "#FFFF0000", "The default format must be canonical ARGB data.");
        Require(formatted.ToString("F1", invariant) == "sc# 1.0, 1.0, 0.0, 0.0", "A requested numeric format must produce linear-light component text.");
        Require(formatted.ToString("F1", french) == "sc# 1,0; 1,0; 0,0; 0,0", "Decimal-comma cultures must use an unambiguous list separator.");
        brush.Color = Colors.Blue;
        Require(formatted.ToString("F1", invariant) == "sc# 1.0, 0.0, 0.0, 1.0", "Formatting must read the current color dependency property.");
    }

    /// <summary>Checks exact preservation of an assigned, copied or documented default paint value.</summary>
    /// <param name="actual">The stored paint value.</param>
    /// <param name="expected">The original assignment or metadata default.</param>
    /// <returns>Whether the stored value is exactly preserved.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Reliability",
        "SST1473",
        Justification = "These fixtures require exact preservation of finite assigned, copied and metadata-default double values; computed animation output uses a separate tolerance check.")]
    internal static bool ExactStoredDoubleEqual(double actual, double expected) => actual.Equals(expected);

    /// <summary>Throws a descriptive test failure when a required condition is false.</summary>
    /// <param name="condition">The required condition.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Checks that an operation throws the required exception type.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The rejected operation.</param>
    private static void RequireThrows<TException>(Action action)
        where TException : Exception => Require(Throws<TException>(action), $"The operation must throw {typeof(TException).Name}.");

    /// <summary>Runs an operation and reports whether it throws the expected exception.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>Whether the expected exception occurred.</returns>
    private static bool Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    /// <summary>Runs one foreign-thread operation without changing the owning test thread.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="action">The worker operation.</param>
    /// <returns>The worker result.</returns>
    private static TResult OnWorker<TResult>(Func<TResult> action)
    {
        TResult result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }

    /// <summary>Records event callbacks in mutable probe state rather than a captured local counter.</summary>
    private sealed class ChangeProbe
    {
        /// <summary>Gets the number of observed graph changes.</summary>
        internal int Count { get; private set; }

        /// <summary>Records one committed graph change.</summary>
        /// <param name="sender">The changed resource.</param>
        /// <param name="args">The change notification.</param>
        internal void OnChanged(object? sender, EventArgs args) => Count++;
    }
}
