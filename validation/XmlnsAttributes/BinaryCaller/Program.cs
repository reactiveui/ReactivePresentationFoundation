// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using XmlnsAttributesValidation;

ContractChecks.PreserveInputs();

ContractChecks.RejectNulls();

ContractChecks.ChangeAssemblyName();

ContractChecks.ReadAssemblyMetadata();

File.WriteAllText(args[0], "PASS: unchanged reference-compiled caller verified constructors, null validation, mutable assembly name, and repeated assembly metadata.");
