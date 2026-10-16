using System.Text.Json;
File.WriteAllText(args.Length > 0 ? args[0] : "observations.json", JsonSerializer.Serialize(Rpf.XamlTypeParity.TypeParityCases.Run(), new JsonSerializerOptions { WriteIndented = true }));
