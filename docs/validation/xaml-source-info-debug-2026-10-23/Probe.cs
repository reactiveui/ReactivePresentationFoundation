// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Reflection;
var path = args[0];
var a = Assembly.LoadFile(path);
var t = a.GetType("System.Windows.Diagnostics.XamlSourceInfo", true)!;
foreach (var f in t.GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)) {
 Console.Write($"{f.Name}:");
 foreach (var x in f.GetCustomAttributesData()) {
  Console.Write($" {x.AttributeType.FullName}(");
  foreach (var y in x.ConstructorArguments) Console.Write($"{y.Value};");
  Console.Write(")");
 }
 Console.WriteLine();
}
