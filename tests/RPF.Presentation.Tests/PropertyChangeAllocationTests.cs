// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>
/// Guards that a steady-state dependency property change allocates nothing beyond the boxed value its caller passes, as in WPF,
/// and that reusing the change records keeps the order of reentrant callbacks.
/// </summary>
[NotInParallel]
public sealed class PropertyChangeAllocationTests
{
    /// <summary>The number of operations measured by one round.</summary>
    private const int Operations = 2_000;

    /// <summary>The number of operations that warm the paths up before measuring.</summary>
    private const int WarmUp = 500;

    /// <summary>The number of interleaved rounds whose smallest result counts, so that a one-off cache fill does not fail a test.</summary>
    private const int Rounds = 4;

    /// <summary>The largest allocation per operation, in bytes, that still counts as allocation free; it absorbs rare runtime-internal allocations.</summary>
    private const double AllocationFreeBound = 8;

    /// <summary>
    /// The largest allocation, in bytes, of a change that keeps a current or coerced value: the one modifier record that holds it. It was
    /// 472 bytes for a current value and 448 bytes per two writes for a capped value before the change records were reused.
    /// </summary>
    private const double ModifierBound = 160;

    /// <summary>The largest allocation per write, in bytes, when every other write keeps a capped value: half of <see cref="ModifierBound"/>.</summary>
    private const double CappedModifierBound = 80;

    /// <summary>The largest allocation, in bytes, of a change a binding reads from its source: the box of one double.</summary>
    private const double BoxedReadBound = 24;

    /// <summary>The first of two alternating values.</summary>
    private const double FirstValue = 0.25;

    /// <summary>The second of two alternating values.</summary>
    private const double SecondValue = 0.75;

    /// <summary>The value the coercion callback caps the probe value to.</summary>
    private const double CoercionCap = 10;

    /// <summary>A value above the coercion cap.</summary>
    private const double AboveCap = 20;

    /// <summary>The number of times the reentrant test repeats, so that later repetitions reuse the change records of earlier ones.</summary>
    private const int Repetitions = 3;

    /// <summary>The value a reentrant callback writes back.</summary>
    private const double ReentrantValue = 3;

    /// <summary>The boxed coercion cap.</summary>
    private static readonly object BoxedCap = CoercionCap;

    /// <summary>The property whose metadata has a changed callback.</summary>
    private static readonly DependencyProperty CallbackProperty = DependencyProperty.RegisterAttached(
        "Callback",
        typeof(double),
        typeof(PropertyChangeAllocationTests),
        new(0.0, static (_, _) => CallbackCalls++));

    /// <summary>The property whose metadata caps its value with a coercion callback that returns a pre-boxed value.</summary>
    private static readonly DependencyProperty CappedProperty = DependencyProperty.RegisterAttached(
        "Capped",
        typeof(double),
        typeof(PropertyChangeAllocationTests),
        new(0.0, null, static (_, value) => (double)value > CoercionCap ? BoxedCap : value));

    /// <summary>The property whose changed callback writes itself and another property again.</summary>
    private static readonly DependencyProperty ReentrantProperty = DependencyProperty.RegisterAttached(
        "Reentrant",
        typeof(double),
        typeof(PropertyChangeAllocationTests),
        new(0.0, OnReentrantChanged));

    /// <summary>The property the reentrant callback writes as a side effect.</summary>
    private static readonly DependencyProperty SideEffectProperty = DependencyProperty.RegisterAttached(
        "SideEffect",
        typeof(double),
        typeof(PropertyChangeAllocationTests),
        new(0.0, static (d, e) => Log(d, Describe("side", e))));

    /// <summary>The order of reentrant notifications, per element.</summary>
    private static readonly Dictionary<DependencyObject, List<string>> Logs = [];

    /// <summary>Gets or sets the number of changed callback invocations.</summary>
    private static int CallbackCalls { get; set; }

    /// <summary>Changing a local value of a border allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingALocalValueAllocatesNothing()
    {
        var element = new Border();
        var bytes = MeasureAlternating(element, UIElement.OpacityProperty, FirstValue, SecondValue, static (d, p, v) => d.SetValue(p, v));
        await Assert.That(element.Opacity).IsEqualTo(SecondValue);
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>Changing a local value of a plain dependency object, outside the framework element hooks, allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingAValueOfAPlainDependencyObjectAllocatesNothing()
    {
        var element = new PlainObject();
        var before = CallbackCalls;
        var bytes = MeasureAlternating(element, CallbackProperty, FirstValue, SecondValue, static (d, p, v) => d.SetValue(p, v));
        await Assert.That(CallbackCalls - before).IsEqualTo(WarmUp + (Rounds * Operations));
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>Changing a value whose metadata has a changed callback allocates nothing and runs the callback on every change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingAValueWithACallbackAllocatesNothing()
    {
        var element = new Border();
        var before = CallbackCalls;
        var bytes = MeasureAlternating(element, CallbackProperty, FirstValue, SecondValue, static (d, p, v) => d.SetValue(p, v));
        await Assert.That(CallbackCalls - before).IsEqualTo(WarmUp + (Rounds * Operations));
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>Changing a current value allocates only its one modifier record, where WPF allocates one modified value per change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingACurrentValueAllocatesOnlyItsModifier()
    {
        var element = new Border();
        var bytes = MeasureAlternating(element, UIElement.OpacityProperty, FirstValue, SecondValue, static (d, p, v) => d.SetCurrentValue(p, v));
        await Assert.That(element.Opacity).IsEqualTo(SecondValue);
        await Assert.That(bytes).IsLessThanOrEqualTo(ModifierBound);
    }

    /// <summary>Changing a value that a coercion callback caps every other time allocates only the modifier record of each capped value, where WPF allocates one modified value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingACoercedValueAllocatesOnlyTheModifierOfACappedValue()
    {
        var element = new Border();
        var bytes = MeasureAlternating(element, CappedProperty, FirstValue, AboveCap, static (d, p, v) => d.SetValue(p, v));
        await Assert.That((double)element.GetValue(CappedProperty)).IsEqualTo(CoercionCap);
        await Assert.That(bytes).IsLessThanOrEqualTo(CappedModifierBound);
    }

    /// <summary>Setting and clearing a local value allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingAndClearingALocalValueAllocatesNothing()
    {
        var element = new Border();
        var bytes = MeasureAlternating(element, UIElement.OpacityProperty, FirstValue, SecondValue, static (d, p, v) =>
        {
            d.SetValue(p, v);
            d.ClearValue(p);
        });
        await Assert.That(element.ReadLocalValue(UIElement.OpacityProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>
    /// Changing the source of a one-way binding allocates at most the box of the value the binding reads from its source, with no
    /// validation error list when the source cannot report errors.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingABindingSourceAllocatesAtMostTheReadValue()
    {
        var source = new Border();
        var target = new Border();
        _ = target.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity)) { Source = source });
        var bytes = MeasureAlternating(source, UIElement.OpacityProperty, FirstValue, SecondValue, static (d, p, v) => d.SetValue(p, v));
        await Assert.That(target.Opacity).IsEqualTo(SecondValue);
        await Assert.That(bytes).IsLessThanOrEqualTo(BoxedReadBound);
    }

    /// <summary>Writing the value a property already has allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WritingAnUnchangedValueAllocatesNothing()
    {
        var element = new Border();
        var bytes = MeasureAlternating(element, UIElement.OpacityProperty, FirstValue, FirstValue, static (d, p, v) => d.SetValue(p, v));
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>A changed callback that writes its own property and another one nests those changes inside the outer one, as in WPF, on every repetition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AReentrantCallbackNestsItsChangesOnEveryRepetition()
    {
        string[] expected =
        [
            "enter 0->1",
            "side 0->1",
            "enter 1->3",
            "side 1->3",
            "exit 1->3",
            "exit 0->1",
        ];

        for (var repetition = 0; repetition < Repetitions; repetition++)
        {
            var element = new Border();
            Logs[element] = [];
            element.SetValue(ReentrantProperty, 1.0);
            await Assert.That(Logs[element]).IsEquivalentTo(expected);
            await Assert.That((double)element.GetValue(ReentrantProperty)).IsEqualTo(ReentrantValue);
            await Assert.That((double)element.GetValue(SideEffectProperty)).IsEqualTo(ReentrantValue);
            _ = Logs.Remove(element);
        }
    }

    /// <summary>Records one notification of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="entry">The notification.</param>
    private static void Log(DependencyObject element, string entry)
    {
        if (Logs.TryGetValue(element, out var log))
        {
            log.Add(entry);
        }
    }

    /// <summary>Writes the side effect and, on the first change, the property itself again.</summary>
    /// <param name="element">The changed element.</param>
    /// <param name="e">The change.</param>
    private static void OnReentrantChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        Log(element, Describe("enter", e));
        element.SetValue(SideEffectProperty, e.NewValue);
        if (!e.NewValue.Equals(ReentrantValue))
        {
            element.SetValue(ReentrantProperty, ReentrantValue);
        }

        Log(element, Describe("exit", e));
    }

    /// <summary>Describes one notification.</summary>
    /// <param name="kind">The kind of notification.</param>
    /// <param name="e">The change.</param>
    /// <returns>The description.</returns>
    private static string Describe(string kind, DependencyPropertyChangedEventArgs e) =>
        string.Create(CultureInfo.InvariantCulture, $"{kind} {e.OldValue}->{e.NewValue}");

    /// <summary>Measures the bytes the calling thread allocates per operation that writes two pre-boxed values in turn.</summary>
    /// <param name="element">The element written.</param>
    /// <param name="property">The property written.</param>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <param name="write">The write operation.</param>
    /// <returns>The smallest number of bytes per operation over the rounds.</returns>
    private static double MeasureAlternating(
        DependencyObject element,
        DependencyProperty property,
        double first,
        double second,
        Action<DependencyObject, DependencyProperty, object> write)
    {
        object boxedFirst = first;
        object boxedSecond = second;
        for (var index = 0; index < WarmUp; index++)
        {
            write(element, property, (index & 1) == 0 ? boxedFirst : boxedSecond);
        }

        var smallest = double.MaxValue;
        for (var round = 0; round < Rounds; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < Operations; index++)
            {
                write(element, property, (index & 1) == 0 ? boxedFirst : boxedSecond);
            }

            smallest = Math.Min(smallest, (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Operations);
        }

        return smallest;
    }

    /// <summary>A dependency object without framework element behaviour.</summary>
    private sealed class PlainObject : DependencyObject;
}
