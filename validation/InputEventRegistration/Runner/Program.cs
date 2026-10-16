using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using InputEventRegistration.Validation;

var mode = args.Single();
switch (mode)
{
    case "keyboard-first":
        RuntimeHelpers.RunClassConstructor(typeof(Keyboard).TypeHandle);
        Checks.OwnerCatalog(typeof(Keyboard), ["KeyDown", "KeyUp"]);
        RuntimeHelpers.RunClassConstructor(typeof(Mouse).TypeHandle);
        Checks.OwnerCatalog(typeof(Mouse), ["MouseWheel", "PreviewMouseWheel"]);
        Checks.NoElementAliases(["KeyDown", "KeyUp", "MouseWheel", "PreviewMouseWheel"]);
        RuntimeHelpers.RunClassConstructor(typeof(UIElement).TypeHandle);
        break;
    case "mouse-first":
        RuntimeHelpers.RunClassConstructor(typeof(Mouse).TypeHandle);
        Checks.OwnerCatalog(typeof(Mouse), ["MouseWheel", "PreviewMouseWheel"]);
        RuntimeHelpers.RunClassConstructor(typeof(Keyboard).TypeHandle);
        Checks.OwnerCatalog(typeof(Keyboard), ["KeyDown", "KeyUp"]);
        Checks.NoElementAliases(["KeyDown", "KeyUp", "MouseWheel", "PreviewMouseWheel"]);
        RuntimeHelpers.RunClassConstructor(typeof(UIElement).TypeHandle);
        break;
    case "uie-first":
        RuntimeHelpers.RunClassConstructor(typeof(UIElement).TypeHandle);
        break;
    default: throw new ArgumentException("Unknown initialization order.");
}
Checks.IdentitiesAndCatalog();
Checks.GenuineCaller();
Checks.TypedClassAndWrapperDelivery();
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, mode, processId = Environment.ProcessId, product = typeof(UIElement).Assembly.Location, mvid = typeof(UIElement).Module.ModuleVersionId, genuine = typeof(InputEventRegistration.Genuine.Calls).Assembly.Location, genuineMvid = typeof(InputEventRegistration.Genuine.Calls).Module.ModuleVersionId }));
