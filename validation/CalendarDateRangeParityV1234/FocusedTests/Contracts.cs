using System.Linq.Expressions;
using System.Reflection;
using System.Windows.Controls;

public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Constructors() => CalendarDateRangeReferenceCaller.Constructors();
    [Test] public void PublicChanges() => CalendarDateRangeReferenceCaller.Changes();
    [Test] public void NotificationFailures() => CalendarDateRangeReferenceCaller.FailuresAndSubscriptions();

    [Test]
    public void InternalPrechangeAndIntersection()
    {
        var day = new DateTime(2026, 10, 17);
        var range = new CalendarDateRange(day, day.AddDays(2));
        var changing = typeof(CalendarDateRange).GetEvent("Changing", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var invoke = changing.EventHandlerType!.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters().Select(p => Expression.Parameter(p.ParameterType)).ToArray();
        var callback = new Action<object, object>((sender, args) =>
        {
            CalendarDateRangeReferenceCaller.Check(ReferenceEquals(sender, range), "changing sender");
            var type = args.GetType();
            CalendarDateRangeReferenceCaller.Check((DateTime)type.GetProperty("Start")!.GetValue(args)! == day.AddDays(4), "proposed start");
            CalendarDateRangeReferenceCaller.Check((DateTime)type.GetProperty("End")!.GetValue(args)! == day.AddDays(4), "proposed coerced end");
            CalendarDateRangeReferenceCaller.Check(range.Start == day && range.End == day.AddDays(2), "prechange snapshot");
            throw new ApplicationException("veto");
        });
        var handler = Expression.Lambda(changing.EventHandlerType, Expression.Invoke(Expression.Constant(callback), parameters.Select(p => Expression.Convert(p, typeof(object)))), parameters).Compile();
        changing.GetAddMethod(true)!.Invoke(range, new object[] { handler });
        try { range.Start = day.AddDays(4); throw new InvalidOperationException("expected veto"); }
        catch (ApplicationException) { CalendarDateRangeReferenceCaller.Check(range.Start == day, "start veto before mutation"); }
        changing.GetRemoveMethod(true)!.Invoke(range, new object[] { handler });
        // The same event also runs for End; observe both proposed bounds without vetoing.
        var count = 0;
        callback = (sender, args) =>
        {
            count++;
            CalendarDateRangeReferenceCaller.Check((DateTime)args.GetType().GetProperty("Start")!.GetValue(args)! == day, "end proposed start");
            CalendarDateRangeReferenceCaller.Check((DateTime)args.GetType().GetProperty("End")!.GetValue(args)! == day.AddDays(3), "end proposed value");
            throw new ApplicationException("end veto");
        };
        handler = Expression.Lambda(changing.EventHandlerType, Expression.Invoke(Expression.Constant(callback), parameters.Select(p => Expression.Convert(p, typeof(object)))), parameters).Compile();
        changing.GetAddMethod(true)!.Invoke(range, new object[] { handler });
        try { range.End = day.AddDays(3); throw new InvalidOperationException("expected veto"); }
        catch (ApplicationException) { CalendarDateRangeReferenceCaller.Check(count == 1 && range.End == day.AddDays(2), "end veto"); }
        changing.GetRemoveMethod(true)!.Invoke(range, new object[] { handler });
        callback = (_, _) => count++;
        handler = Expression.Lambda(changing.EventHandlerType, Expression.Invoke(Expression.Constant(callback), parameters.Select(p => Expression.Convert(p, typeof(object)))), parameters).Compile();
        changing.GetAddMethod(true)!.Invoke(range, new object[] { handler });
        range.End = day.AddDays(3);
        range.Start = day.AddDays(-1);
        CalendarDateRangeReferenceCaller.Check(count == 3, "successful prechange subscriptions");
        changing.GetRemoveMethod(true)!.Invoke(range, new object[] { handler });
        range.Start = day;
        range.End = day.AddDays(2);
        var contains = typeof(CalendarDateRange).GetMethod("ContainsAny", BindingFlags.NonPublic | BindingFlags.Instance)!;
        bool Contains(CalendarDateRange other) => (bool)contains.Invoke(range, new object[] { other })!;
        CalendarDateRangeReferenceCaller.Check(Contains(new(day)) && Contains(new(day.AddDays(2))) && Contains(new(day.AddDays(-1), day.AddDays(3))), "inclusive intersections");
        CalendarDateRangeReferenceCaller.Check(!Contains(new(day.AddTicks(-1))) && !Contains(new(day.AddDays(2).AddTicks(1))), "disjoint both sides");
        try { contains.Invoke(range, new object?[] { null }); throw new InvalidOperationException("expected null failure"); }
        catch (TargetInvocationException e) when (e.InnerException is NullReferenceException) { }
    }
}
