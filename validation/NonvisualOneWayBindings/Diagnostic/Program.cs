using System.Text.Json;
using ExplicitSourceOneWayFixture;

// RPF-only BEFORE diagnostic: records existing rejection and real source accessors.
// It is not a genuine WPF behavior expectation or the proposed implementation.
var method = Environment.GetEnvironmentVariable("RPF_ONEWAY_ENTRY") ?? "Ordinary";
var output = Environment.GetEnvironmentVariable("RPF_ONEWAY_OUTPUT") ?? throw new InvalidOperationException("Require NEW output.");
Exception? failure = null;
var marker = 0;
try
{
    marker = method switch
    {
        "Ordinary" => Probe.Ordinary(), "Content" => Probe.Content(),
        "OneTimeOrdinary" => Probe.OneTimeOrdinary(), "OneTimeContent" => Probe.OneTimeContent(),
        "VisualOneWay" => Probe.VisualOneWay(), _ => throw new ArgumentException("Unknown entry.")
    };
}
catch (Exception error) { failure = error; }
var source = Probe.LastSource ?? throw new InvalidOperationException("No actual source.");
using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(file, new { method, marker, error = failure?.GetType().FullName, failure?.Message,
    source.Adds, source.Removes, source.Delivered, source.GetterCalls, source.SetterCalls, source.Subscribers,
    scope = "Existing RPF before admission; no candidate runtime or native WPF claim" });
var unsupported = method is "Ordinary" or "Content";
return unsupported
    ? failure is NotSupportedException && source.Adds == 0 && source.Removes == 0 && source.GetterCalls == 0 && source.Subscribers == 0 ? 0 : 1
    : failure is null && marker == 31 ? 0 : 1;
