using System;
using System.Reflection;
using System.Windows;
using System.Windows.Diagnostics;

var constructor = typeof(ResourceDictionaryInfo).GetConstructor(
    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
    binder: null,
    [typeof(Assembly), typeof(Assembly), typeof(ResourceDictionary), typeof(Uri)],
    modifiers: null) ?? throw new InvalidOperationException("Candidate implementation constructor is missing.");

var assembly = typeof(GenuineCallerMarker).Assembly;
var dictionaryAssembly = typeof(Uri).Assembly;
var dictionary = new ResourceDictionary();
var source = new Uri("caller.xaml", UriKind.Relative);
var value = (ResourceDictionaryInfo)constructor.Invoke([assembly, dictionaryAssembly, dictionary, source]);
var observed = Read(value);

if (!ReferenceEquals(observed[0], assembly) ||
    !ReferenceEquals(observed[1], dictionaryAssembly) ||
    !ReferenceEquals(observed[2], dictionary) ||
    !ReferenceEquals(observed[3], source))
{
    throw new InvalidOperationException("A supplied reference changed across the genuine REF caller boundary.");
}

Console.WriteLine("PASS: genuine 10.0.13 REF caller read all four candidate properties with exact reference identity.");
return 0;

static object[] Read(ResourceDictionaryInfo value) =>
[
    value.Assembly,
    value.ResourceDictionaryAssembly,
    value.ResourceDictionary,
    value.SourceUri,
];

internal static class GenuineCallerMarker
{
}
