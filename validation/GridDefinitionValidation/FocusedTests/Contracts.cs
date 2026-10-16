using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using GridDefinitionValidation.Genuine;
namespace GridDefinitionValidation.Contracts;
[NotInParallel]
public sealed class Contracts
{
    private static double[] Values => [double.MinValue, -1d, -double.Epsilon, -0d, 0d, double.Epsilon, 1d, double.MaxValue];
    private static GridUnitType[] Modes => [GridUnitType.Auto, GridUnitType.Pixel, GridUnitType.Star];

    [Test]
    public void RegistrationsExposeNonnegativeValidationAndStarDefaults()
    {
        var actor = typeof(RowDefinition).Assembly;
        var actorPath = Path.GetFullPath(actor.Location);
        var expectedPath = Environment.GetEnvironmentVariable("GRID_DEFINITION_EXPECTED_ACTOR_PATH");
        if (expectedPath is not null) Require(actorPath == Path.GetFullPath(expectedPath));
        var expectedMvid = Environment.GetEnvironmentVariable("GRID_DEFINITION_EXPECTED_MVID");
        if (expectedMvid is not null) Require(actor.ManifestModule.ModuleVersionId == Guid.Parse(expectedMvid));
        Require(Calls.Row().GetType().Assembly == actor && Calls.Column().GetType().Assembly == actor);
        var recordPath = Environment.GetEnvironmentVariable("GRID_DEFINITION_OBSERVATION");
        if (recordPath is not null) File.WriteAllText(recordPath, JsonSerializer.Serialize(new {actorPath, mvid=actor.ManifestModule.ModuleVersionId, loadedSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actorPath))), originalSha256=Environment.GetEnvironmentVariable("GRID_DEFINITION_ORIGINAL_SHA256"), coverage=Environment.GetEnvironmentVariable("GRID_DEFINITION_COVERAGE"), callerPath=typeof(Calls).Assembly.Location, callerSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(Calls).Assembly.Location)))}, new JsonSerializerOptions{WriteIndented=true}));
        foreach (var row in new[] { true, false })
        {
            var definition = New(row);
            var property = Property(row);
            Require(property == (row ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty));
            Require(property.Name == (row ? "Height" : "Width") && property.PropertyType == typeof(GridLength));
            Require(property.OwnerType == (row ? typeof(RowDefinition) : typeof(ColumnDefinition)));
            Require(property.ValidateValueCallback is not null);
            Require((GridLength)property.DefaultMetadata.DefaultValue == new GridLength(1, GridUnitType.Star));
            Require(Get(definition) == new GridLength(1, GridUnitType.Star));
            Require(ReferenceEquals(definition.ReadLocalValue(property), DependencyProperty.UnsetValue));
            foreach (var wrong in new object?[] { null, 1d, -1d, "Auto", new object(), GridUnitType.Star })
                Require(!property.IsValidValue(wrong!) && !Calls.IsValid(property, wrong!));
            foreach (var number in Values) foreach (var mode in Modes)
            {
                var length = new GridLength(number, mode);
                var valid = mode == GridUnitType.Auto || number >= 0;
                Require(property.IsValidValue(length) == valid && Calls.IsValid(property, length) == valid);
                Require(property.ValidateValueCallback!(length) == valid);
            }
        }
    }

    [Test]
    public void AcceptedLengthsPreserveSignedZeroAndAutomaticNormalizationThroughEveryRoute()
    {
        foreach (var row in new[] { true, false }) foreach (var number in Values) foreach (var mode in Modes)
        {
            if (number < 0 && mode != GridUnitType.Auto) continue;
            var expected = new GridLength(number, mode);
            for (var route = 0; route != 6; route++)
            {
                var definition = New(row);
                Set(definition, expected, route);
                var actual = Get(definition);
                Require(actual.GridUnitType == expected.GridUnitType);
                Require(BitConverter.DoubleToInt64Bits(actual.Value) == BitConverter.DoubleToInt64Bits(expected.Value));
                Require((GridLength)definition.GetValue(Property(row)) == expected);
                definition.ClearValue(Property(row));
                Require(Get(definition) == new GridLength(1, GridUnitType.Star));
            }
        }
    }

    [Test]
    public void RejectedLengthsLeaveEffectiveAndLocalValuesUnchanged()
    {
        foreach (var row in new[] { true, false }) foreach (var number in new[] {double.MinValue, -1d, -double.Epsilon})
        foreach (var mode in new[] {GridUnitType.Pixel, GridUnitType.Star})
        for (var route = 0; route != 6; route++) foreach (var hasLocal in new[] {false, true})
        {
            var definition = New(row);
            var property = Property(row);
            if (hasLocal) Set(definition, new GridLength(17, GridUnitType.Star), 0);
            var before = Get(definition);
            var local = definition.ReadLocalValue(property);
            var rejected = false;
            try { Set(definition, new GridLength(number, mode), route); }
            catch (ArgumentException failure) { rejected = true; Require(failure.GetType() == typeof(ArgumentException)); }
            Require(rejected && Get(definition) == before);
            Require(Equals(definition.ReadLocalValue(property), local));
            Set(definition, new GridLength(3), route);
            Require(Get(definition) == new GridLength(3));
        }
    }

    [Test]
    public void DefinitionInstancesAndAxesRetainIndependentValues()
    {
        var row = Calls.Row(); var secondRow = new RowDefinition();
        var column = Calls.Column(); var secondColumn = new ColumnDefinition();
        Calls.SetHeight(row, new GridLength(2, GridUnitType.Star));
        Calls.SetWidth(column, new GridLength(4));
        Require(row.Height == new GridLength(2, GridUnitType.Star) && column.Width == new GridLength(4));
        Require(secondRow.Height == new GridLength(1, GridUnitType.Star) && secondColumn.Width == new GridLength(1, GridUnitType.Star));
        Require(row.MinHeight == 0 && column.MinWidth == 0 && double.IsPositiveInfinity(row.MaxHeight) && double.IsPositiveInfinity(column.MaxWidth));
        Require(row.ActualHeight == 0 && column.ActualWidth == 0);
    }

    private static DependencyObject New(bool row) => row ? Calls.Row() : Calls.Column();
    private static DependencyProperty Property(bool row) => row ? Calls.HeightProperty() : Calls.WidthProperty();
    private static GridLength Get(DependencyObject definition) => definition is RowDefinition row ? Calls.Height(row) : Calls.Width((ColumnDefinition)definition);
    private static void Set(DependencyObject definition, GridLength length, int route)
    {
        var isRow = definition is RowDefinition;
        if (route == 0) { if (definition is RowDefinition row) row.Height = length; else ((ColumnDefinition)definition).Width = length; }
        else if (route == 1) { if (definition is RowDefinition row) Calls.SetHeight(row, length); else Calls.SetWidth((ColumnDefinition)definition, length); }
        else if (route == 2) definition.SetValue(Property(isRow), length);
        else if (route == 3) Calls.Set(definition, Property(isRow), length);
        else if (route == 4) definition.SetCurrentValue(Property(isRow), length);
        else Calls.SetCurrent(definition, Property(isRow), length);
    }
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Grid definition validation contract failed."); }
}
