# Reactive frame validation fixture

This headless fixture checks reactive property storage and PNG rendering without a window. The Operations Dashboard's **Reactive frame** workspace presents the same operations interactively, including a preview and save action.

After preparing the local SDK feed with `dotnet run tools/Build.cs -- pack`, run `dotnet run --project validation/ReactiveFrame -c Release -- /path/to/frame.png`. The repository `verify` command also runs this fixture.
