using System.Collections.Concurrent;
using System.Windows;

namespace RoutedEventRegistry.Focused;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void PublicRegistryContractsAndCandidatePolicies()
    {
        var initial = EventManager.GetRoutedEvents();
        Require(EventManager.GetRoutedEventsForOwner(typeof(Unregistered)) is null);
        Throws<ArgumentNullException>(() => EventManager.GetRoutedEventsForOwner(null!), "ownerType");
        Throws<ArgumentNullException>(() => Register(null!), "name");
        Throws<ArgumentException>(() => Register(string.Empty), "name");
        Throws<ArgumentException>(() => Register("BadStrategy", (RoutingStrategy)(-1)), "routingStrategy");
        Throws<ArgumentException>(() => Register("BadStrategy", (RoutingStrategy)3), "routingStrategy");
        Throws<ArgumentNullException>(() => EventManager.RegisterRoutedEvent("BadHandler", RoutingStrategy.Bubble, null!, typeof(Owner)), "handlerType");
        Throws<ArgumentException>(() => EventManager.RegisterRoutedEvent("BadHandler", RoutingStrategy.Bubble, typeof(int), typeof(Owner)), "handlerType");
        Throws<ArgumentNullException>(() => EventManager.RegisterRoutedEvent("BadOwner", RoutingStrategy.Bubble, typeof(Action), null!), "ownerType");
        Require(EventManager.GetRoutedEvents().Length == initial.Length);

        var bubble = Register("Shared");
        var tunnel = Register("Tunnel", RoutingStrategy.Tunnel);
        var direct = Register("Direct", RoutingStrategy.Direct);
        var sameName = EventManager.RegisterRoutedEvent("Shared", RoutingStrategy.Direct, typeof(Action), typeof(OtherOwner));
        var derivedName = EventManager.RegisterRoutedEvent("Shared", RoutingStrategy.Direct, typeof(Action), typeof(DerivedOwner));
        var lowerCase = Register("shared");
        var whitespace = Register(" ");
        Require(bubble.Name == "Shared" && bubble.ToString() == "Shared");
        Require(bubble.RoutingStrategy == RoutingStrategy.Bubble && tunnel.RoutingStrategy == RoutingStrategy.Tunnel && direct.RoutingStrategy == RoutingStrategy.Direct);
        Require(bubble.HandlerType == typeof(Action<object, EventArgs>) && bubble.OwnerType == typeof(Owner));
        Throws<ArgumentException>(() => Register("Shared"), "name");
        Require(ReferenceEquals(bubble.AddOwner(typeof(AddedOwner)), bubble));
        Require(ReferenceEquals(bubble.AddOwner(typeof(AddedOwner)), bubble));
        Require(ReferenceEquals(bubble.AddOwner(typeof(Owner)), bubble));
        Require(ReferenceEquals(bubble.AddOwner(typeof(AddedDerivedOwner)), bubble));
        Throws<ArgumentNullException>(() => bubble.AddOwner(null!), "ownerType");
        Throws<ArgumentException>(() => bubble.AddOwner(typeof(OtherOwner)), "ownerType");
        Require(bubble.OwnerType == typeof(Owner) && sameName.OwnerType == typeof(OtherOwner));
        Equal(EventManager.GetRoutedEventsForOwner(typeof(Owner))!, [bubble, tunnel, direct, lowerCase, whitespace]);
        Equal(EventManager.GetRoutedEventsForOwner(typeof(DerivedOwner))!, [bubble, tunnel, direct, derivedName, lowerCase, whitespace]);
        Equal(EventManager.GetRoutedEventsForOwner(typeof(AddedDerivedOwner))!, [bubble]);

        var structEvent = EventManager.RegisterRoutedEvent("StructOwner", RoutingStrategy.Bubble, typeof(Action), typeof(int));
        var interfaceEvent = EventManager.RegisterRoutedEvent("InterfaceOwner", RoutingStrategy.Bubble, typeof(Action), typeof(IMarker));
        Require(ReferenceEquals(structEvent.AddOwner(typeof(long)), structEvent));
        Equal(EventManager.GetRoutedEventsForOwner(typeof(int))!, [structEvent]);
        Equal(EventManager.GetRoutedEventsForOwner(typeof(IMarker))!, [interfaceEvent]);
        Require(EventManager.GetRoutedEventsForOwner(typeof(InterfaceImplementer)) is null);

        var snapshot = EventManager.GetRoutedEvents();
        Require(snapshot.Length == initial.Length + 9);
        snapshot[initial.Length] = sameName;
        Require(ReferenceEquals(EventManager.GetRoutedEvents()[initial.Length], bubble));
        var ownedSnapshot = EventManager.GetRoutedEventsForOwner(typeof(Owner))!;
        ownedSnapshot[0] = sameName;
        Require(ReferenceEquals(EventManager.GetRoutedEventsForOwner(typeof(Owner))![0], bubble));

        var synthetic = new RoutedEvent("Shared");
        var duplicateSynthetic = new RoutedEvent("Shared", RoutingStrategy.Tunnel);
        Require(synthetic.Name == "Shared" && synthetic.RoutingStrategy == RoutingStrategy.Bubble);
        Require(synthetic.HandlerType is null && synthetic.OwnerType is null && synthetic.ToString() == "Shared");
        Require(duplicateSynthetic.RoutingStrategy == RoutingStrategy.Tunnel && duplicateSynthetic.OwnerType is null);
        Throws<InvalidOperationException>(() => synthetic.AddOwner(typeof(Owner)));
        Require(!EventManager.GetRoutedEvents().Contains(synthetic) && EventManager.GetRoutedEvents().Length == initial.Length + 9);
    }

    [Test]
    public void ConcurrentRegistrationOwnershipAndSnapshots()
    {
        var events = new ConcurrentBag<RoutedEvent>();
        Parallel.For(0, 64, index =>
        {
            var routedEvent = EventManager.RegisterRoutedEvent("Concurrent" + index, RoutingStrategy.Bubble, typeof(Action), typeof(ConcurrentOwner));
            routedEvent.AddOwner(typeof(ConcurrentAddedOwner));
            events.Add(routedEvent);
            Require(EventManager.GetRoutedEvents().Contains(routedEvent));
            Require(EventManager.GetRoutedEventsForOwner(typeof(ConcurrentAddedOwner))!.Contains(routedEvent));
        });
        Require(events.Distinct().Count() == 64);
        var successes = 0;
        Parallel.For(0, 32, _ =>
        {
            try
            {
                EventManager.RegisterRoutedEvent("OneWinner", RoutingStrategy.Direct, typeof(Action), typeof(ConcurrentOwner));
                Interlocked.Increment(ref successes);
            }
            catch (ArgumentException exception)
            {
                Require(exception.ParamName == "name");
            }
        });
        Require(successes == 1);
        var shared = events.First();
        Parallel.For(0, 32, _ => Require(ReferenceEquals(shared.AddOwner(typeof(ConcurrentAddedOwner)), shared)));
        var owned = EventManager.GetRoutedEventsForOwner(typeof(ConcurrentAddedOwner))!;
        Require(owned.Length == 64 && owned.Distinct().Count() == 64 && events.All(owned.Contains));
    }

#if CANDIDATE_BINARY
    [Test]
    public void GenuineReferenceCallerExecutesCandidate() => Require(Genuine.Calls.Exercise(typeof(GenuineOwner), typeof(GenuineAddedOwner)));
#endif

    private static RoutedEvent Register(string name, RoutingStrategy strategy = RoutingStrategy.Bubble) => EventManager.RegisterRoutedEvent(name, strategy, typeof(Action<object, EventArgs>), typeof(Owner));
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Contract failed."); }
    private static void Equal(RoutedEvent[] actual, RoutedEvent[] expected) => Require(actual.SequenceEqual(expected));
    private static void Throws<T>(Action action, string? parameter = null) where T : Exception
    {
        try { action(); }
        catch (T exception) { Require(parameter is null || exception is ArgumentException argument && argument.ParamName == parameter); return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    public interface IMarker;
    public sealed class InterfaceImplementer : IMarker;
    public class Owner;
    public sealed class DerivedOwner : Owner;
    public sealed class OtherOwner;
    public class AddedOwner;
    public sealed class AddedDerivedOwner : AddedOwner;
    public sealed class Unregistered;
    public sealed class ConcurrentOwner;
    public sealed class ConcurrentAddedOwner;
    public sealed class GenuineOwner;
    public sealed class GenuineAddedOwner;
}
