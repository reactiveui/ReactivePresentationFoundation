// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Designer.Host;
using RPF.Wpf.Skia;

if (args.Length != 0 || !File.Exists("RPF.slnx") || !Directory.Exists("samples"))
{
    Console.Error.WriteLine("Run dotnet run --project Plugins/tests from the RPF checkout with no arguments.");
    return 2;
}

TextServices.Measurer = new SkiaTextMeasurer();
var decoder = new SkiaImageDecoder();
ImageServices.Decoder = decoder;
ImageServices.PngEncoder = decoder;
var session = new DesignerSession();
var output = Directory.CreateTempSubdirectory("rpf-sample-previews-");
Console.WriteLine($"Previews: {output.FullName}");
var files = new List<(FileInfo File, DirectoryInfo Project)>();
Collect(new DirectoryInfo("samples"), null, files);
files.Sort(static (left, right) => string.CompareOrdinal(left.File.FullName, right.File.FullName));
var rendered = 0;
foreach (var (file, project) in files)
{
    var relative = Path.GetRelativePath(Environment.CurrentDirectory, file.FullName);
    var response = session.Handle(new RenderRequest
    {
        Xaml = File.ReadAllText(file.FullName),
        FilePath = file.FullName,
        ProjectDirectory = project.FullName,
        Width = 800,
        Height = 600
    });
    if (response.Png is { Length: > 0 } png)
    {
        var name = relative.Replace(Path.DirectorySeparatorChar, '_') + ".png";
        using var stream = new FileStream(Path.Combine(output.FullName, name), FileMode.CreateNew, FileAccess.Write);
        stream.Write(Convert.FromBase64String(png));
    }

    if (response.Ok)
    {
        rendered++;
        Console.WriteLine($"OK   {relative} elements={response.Elements.Count}");
    }
    else
    {
        Console.WriteLine($"FAIL {relative} {response.Diagnostics.FirstOrDefault()?.Message}");
    }
}

Console.WriteLine($"{rendered}/{files.Count} rendered");
return rendered == files.Count && rendered > 0 ? 0 : 1;

static void Collect(DirectoryInfo directory, DirectoryInfo? project, List<(FileInfo, DirectoryInfo)> files)
{
    if ((directory.Attributes & FileAttributes.ReparsePoint) != 0 ||
        directory.Name is "bin" or "obj" || directory.Name.StartsWith('.'))
    {
        return;
    }

    if (directory.EnumerateFiles("*.csproj").Any())
    {
        project = directory;
    }

    foreach (var file in directory.EnumerateFiles("*.xaml"))
    {
        if ((file.Attributes & FileAttributes.ReparsePoint) == 0)
        {
            files.Add((file, project ?? directory));
        }
    }

    foreach (var child in directory.EnumerateDirectories())
    {
        Collect(child, project, files);
    }
}
