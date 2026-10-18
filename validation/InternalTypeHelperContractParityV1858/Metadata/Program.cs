// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

if (args[0] == "baseline") BaselineGuard.Verify(args[1]);
else if (args[0] == "pe") PeContracts.Verify(args[1], args[2]);
else FullMetadata.Run(args);
