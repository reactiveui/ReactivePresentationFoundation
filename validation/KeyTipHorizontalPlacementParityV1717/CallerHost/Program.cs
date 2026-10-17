if (args.Length is < 2 or > 3)
    throw new ArgumentException("Usage: CallerHost candidateDir manifestPath [genuineCallerPath]");

var context = ClosureGuard.Create(args[0], args[1]);
const string callerName = "KeyTipHorizontalPlacementReferenceCallerV1717";
var callerPath = args.Length == 3 ? args[2] : Path.Combine(AppContext.BaseDirectory, callerName + ".dll");
var result = context.Invoke(callerPath, callerName, "Caller");
Console.WriteLine(result as string ?? throw new InvalidDataException("Caller.Run did not return its JSON result."));
