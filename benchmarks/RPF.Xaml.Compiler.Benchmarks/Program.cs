// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.Xaml.Compiler.Benchmarks;

_ = BenchmarkSwitcher.FromAssembly(typeof(XamlDocumentBenchmarks).Assembly).Run(args);
