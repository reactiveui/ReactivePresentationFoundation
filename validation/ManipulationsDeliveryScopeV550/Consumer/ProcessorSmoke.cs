using System.Windows.Input.Manipulations;

// Compile this into the adapted actual-package V389 consumer; never compile owner sources.
internal static class ProcessorSmoke
{
    internal static object Run()
    {
        var manipulation = new ManipulationProcessor2D(Manipulations2D.All);
        var events = new List<string>();
        manipulation.Started += (_, _) => events.Add("Started");
        manipulation.Delta += (_, _) => events.Add("Delta");
        manipulation.Completed += (_, _) => events.Add("Completed");
        manipulation.ProcessManipulators(0, new[] { new Manipulator2D(1, 0, 0) });
        manipulation.ProcessManipulators(10000, new[] { new Manipulator2D(1, 3, 4) });
        manipulation.CompleteManipulation(20000);
        var inertia = new InertiaProcessor2D();
        inertia.TranslationBehavior.InitialVelocityX = 1;
        inertia.TranslationBehavior.InitialVelocityY = 0;
        inertia.TranslationBehavior.DesiredDeceleration = 0.001f;
        var inertiaEvents = new List<string>();
        inertia.Delta += (_, _) => inertiaEvents.Add("Delta");
        inertia.Completed += (_, _) => inertiaEvents.Add("Completed");
        var active = inertia.Process(0);
        inertia.Complete(10000);
        // Observations are retained. Canonical expected callback/value assertions must come
        // from the independently frozen genuine public oracle, never from this candidate.
        return new { owner = typeof(ManipulationProcessor2D).Assembly.FullName,
            manipulationEvents = events, inertiaEvents, initiallyActive = active };
    }
}
