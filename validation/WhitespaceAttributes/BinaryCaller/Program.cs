// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using WhitespaceAttributesValidation;

ContractChecks.Names();
ContractChecks.Markers();
ContractChecks.Inheritance();
File.WriteAllText(args[0], "PASS: unchanged reference-compiled caller exercised language storage, both markers, equality, usage, direct and inherited metadata lookup.");
