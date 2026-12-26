using System.Text.Json;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Rider.Tests;

public class DesignerTests
{
    [Test]
    [Arguments("buildsTreeWithOffsets")]
    [Arguments("resolvesPathsAndFindsInnermost")]
    [Arguments("mapsHostPositionsToOffsets")]
    [Arguments("toleratesIncompleteDocuments")]
    [Arguments("propertyElementsAreFlagged")]
    [Arguments("jsonRoundTrips")]
    [Arguments("testUntrustedProjectCannotOpenOrRenderDesigner")]
    [Arguments("testTrustedProjectKeepsDesignerAvailable")]
    [Arguments("testSampleViewsOpenAndRender")]
    [Arguments("testClickSelectsElementAndMovesCaret")]
    [Arguments("testEditsApplyToDocumentRerenderAndUndo")]
    [Arguments("testSyntaxErrorKeepsLastGoodImageAndReportsLine")]
    [Arguments("testClickingAComponentShowsItsFullPropertyEditor")]
    [Arguments("testTypingInTheXamlUpdatesTheLiveView")]
    [Arguments("testUnsupportedControlsAreNotOffered")]
    public async Task DesignerScenario(string name)
    {
        var path = Environment.GetEnvironmentVariable("RPF_DESIGNER_OBSERVATIONS")
            ?? throw new InvalidOperationException("Run the Rider Gradle test task to collect IDE observations.");
        using var report = JsonDocument.Parse(await File.ReadAllBytesAsync(path));
        var scenario = report.RootElement.GetProperty(name);
        await Assert.That(scenario.ValueKind).IsEqualTo(JsonValueKind.Array).Because(scenario.ToString());
        await Assert.That(scenario.GetArrayLength()).IsGreaterThan(0);
        foreach (var item in scenario.EnumerateArray())
        {
            var expected = item.GetProperty("expected");
            var actual = item.GetProperty("actual");
            var tolerance = item.GetProperty("tolerance");
            var reason = $"{name} {item.GetProperty("message")} expected {expected}, received {actual}";
            if (tolerance.ValueKind == JsonValueKind.Number)
            {
                await Assert.That(Math.Abs(actual.GetDouble() - expected.GetDouble())).IsLessThanOrEqualTo(tolerance.GetDouble()).Because(reason);
            }
            else
            {
                await Assert.That(JsonElement.DeepEquals(expected, actual)).IsTrue().Because(reason);
            }
        }
    }
}
