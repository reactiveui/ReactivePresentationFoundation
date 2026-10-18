        // Explicit negative-control caller only; preserve the normal caller bytes elsewhere.
        var probePath = Environment.GetEnvironmentVariable("RPF_NEGATIVE_ASSEMBLY_PATH") ?? throw new InvalidOperationException("Missing probe path");
        switch (Environment.GetEnvironmentVariable("RPF_NEGATIVE_LOAD_MODE"))
        {
            case "unknown-default":
            case "no-default-wpf":
                System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(probePath); break;
            case "load-file":
                System.Reflection.Assembly.LoadFile(probePath); break;
            case "other-alc":
                var other = new System.Runtime.Loader.AssemblyLoadContext("RootNegativeOther", isCollectible: true);
                other.LoadFromAssemblyPath(probePath); other.Unload(); break;
            case "direct-guard-stream":
                using (var probeStream = File.OpenRead(probePath))
                    System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(ReadyDelegateContractsReferenceCaller).Assembly)!.LoadFromStream(probeStream);
                break;
            case "direct-native":
                // Observation-scope demonstration; no host-failure expectation is asserted.
                var native = System.Runtime.InteropServices.NativeLibrary.Load(probePath);
                System.Runtime.InteropServices.NativeLibrary.Free(native); break;
            default: throw new InvalidOperationException("Missing or unknown probe mode");
        }
