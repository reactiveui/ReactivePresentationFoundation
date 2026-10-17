using RPF.BuildTools;

// Execution of this helper is reserved to root. Inspected images are never loaded.
if (args.Length == 2 && args[0] == "controls")
{
    WindowsBaseMigrationGuard.ValidateV425Controls(args[1]);
    return 0;
}
if (args.Length == 3 && args[0] == "package-controls")
{
    WindowsBaseMigrationGuard.ValidateReviewedPackageControls(args[1], args[2]);
    return 0;
}
if (args.Length == 3 && args[0] == "probe")
    return WindowsBaseMigrationGuard.Probe25(args[1], args[2]);
if (args.Length >= 3 && args[0] == "inspect")
{
    WindowsBaseMigrationGuard.InspectInputs(args[1], args[2..]);
    return 0;
}
Console.Error.WriteLine("usage: Probe package-controls reviewed-five-pins.json new-controls.json | controls new-controls.json | probe reviewed-pins.json new-result.json | inspect new-inventory.json image.dll [...]");
return 2;
