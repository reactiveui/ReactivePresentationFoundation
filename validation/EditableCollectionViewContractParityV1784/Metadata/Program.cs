if (args[0] == "baseline") BaselineGuard.Verify(args[1]);
else if (args[0] == "pe") PeContracts.Verify(args[1]);
else FullMetadata.Run(args);
