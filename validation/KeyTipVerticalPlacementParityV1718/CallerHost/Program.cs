using System.Text.Json;

if (args.Length is < 2 or > 3)
    throw new ArgumentException("Usage: CallerHost candidateDir manifestPath [genuineCallerPath]");

var context = ClosureGuard.Create(args[0], args[1]);
const string callerName = "KeyTipVerticalPlacementReferenceCaller";
var callerPath = args.Length == 3 ? args[2] : Path.Combine(AppContext.BaseDirectory, callerName + ".dll");
var result = context.Invoke(callerPath, callerName, "Calls")
    ?? throw new InvalidDataException("Calls.Run did not return its result.");
Console.WriteLine(JsonSerializer.Serialize(result, result.GetType()));
