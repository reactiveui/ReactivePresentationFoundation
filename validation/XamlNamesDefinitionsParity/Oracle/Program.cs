using System.Text.Json;
using XamlNamesDefinitionsParity.Fixtures;
Console.WriteLine(JsonSerializer.Serialize(NamesDefinitionsParityCases.Run(), new JsonSerializerOptions { WriteIndented = true }));
