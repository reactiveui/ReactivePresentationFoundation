#!/usr/bin/env dotnet
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:include PluginRelease.Documents.cs
#:include PluginRelease.ValidateArguments.cs
#:include PluginRelease.SelfTest.cs
#:include PluginRelease.CreateFixtures.cs
#:include PluginRelease.RejectTampering.cs
#:include PluginRelease.RequireRejection.cs
#:include PluginRelease.WriteEntry.cs
#:include PluginRelease.Build.cs
#:include PluginRelease.GradleBuild.cs
#:include PluginRelease.GradleToolchains.cs
#:include PluginRelease.PruneHost.cs
#:include PluginRelease.PackageVsix.cs
#:include PluginRelease.Sign.cs
#:include PluginRelease.Verify.cs
#:include PluginRelease.ValidatePackages.cs
#:include PluginRelease.ValidateVsix.cs
#:include PluginRelease.ValidateRider.cs
#:include PluginRelease.Entry.cs
#:include PluginRelease.ValidateHost.cs
#:include PluginRelease.RequireNative.cs
#:include PluginRelease.CopyBranding.cs
#:include PluginRelease.CheckIcon.cs
#:include PluginRelease.Signer.cs
#:include PluginRelease.Vsce.cs
#:include PluginRelease.Java.cs
#:include PluginRelease.Prepend.cs
#:include PluginRelease.NpmInstall.cs
#:include PluginRelease.Required.cs
#:include PluginRelease.SafeMessage.cs
#:include PluginRelease.Run.cs

return await RPF.Tools.PluginRelease.Execute(args);

namespace RPF.Tools
{
    /// <summary>Builds, signs, and verifies the IDE release packages.</summary>
    internal static partial class PluginRelease
    {
        /// <summary>The maximum duration of one release command in minutes.</summary>
        private const int CommandTimeoutMinutes = 20;

        /// <summary>The branding svg.</summary>
        private const string BrandingSvg = "rpf-icon.svg";

        /// <summary>The runtime directory.</summary>
        private const string RuntimeDirectory = "XDG_RUNTIME_DIR";

        /// <summary>The node executable.</summary>
        private const string NodeExecutable = "node";

        /// <summary>The host assembly.</summary>
        private const string HostAssembly = "RPF.Designer.Host.dll";

        /// <summary>The certificate fingerprint.</summary>
        private const string CertificateFingerprint = "CERTUM_CERT_FINGERPRINT";

        /// <summary>The author certificate.</summary>
        private const string AuthorCertificate = "author.crt";

        /// <summary>The output option.</summary>
        private const string OutputOption = "--out";

        /// <summary>The package path option.</summary>
        private const string PackagePathOption = "--packagePath";

        /// <summary>The generate manifest.</summary>
        private const string GenerateManifest = "generate-manifest";

        /// <summary>The build operation.</summary>
        private const string BuildOperation = "build";

        /// <summary>The signer hash.</summary>
        private const string SignerHash = "FCDEF5857C53751FFA7E4EEB61980BA88AB10E028B2561DBA4D23A59A48256DC";

        /// <summary>The root.</summary>
        private static readonly string Root = Directory.GetCurrentDirectory();

        /// <summary>The vs code.</summary>
        private static readonly string VsCode = Path.Combine(Root, "Plugins", "RPF.VSCode");

        /// <summary>The rider.</summary>
        private static readonly string Rider = Path.Combine(Root, "Plugins", "RPF.Rider");

        /// <summary>The client.</summary>
        private static readonly HttpClient Client = new();

        /// <summary>Executes a release operation without exposing signing secrets.</summary>
        /// <param name="arguments">The arguments value.</param>
        /// <returns>A task completing with the release result.</returns>
        internal static async Task<int> Execute(string[] arguments)
        {
            try
            {
                ValidateArguments(arguments);
                var directory = Path.GetFullPath(arguments[1]);
                var version = arguments[2];

                if (arguments[0] == BuildOperation)
                {
                    await Build(directory, version);
                }
                else if (arguments[0] == "inspect")
                {
                    ValidatePackages(Path.Combine(directory, "unsigned"), version);
                }
                else
                {
                    var jar = await Signer();
                    if (arguments[0] == "self-test")
                    {
                        await SelfTest(directory, version, jar);
                    }
                    else if (arguments[0] == "sign")
                    {
                        await Sign(directory, version, jar);
                    }
                    else
                    {
                        await Verify(Path.Combine(directory, "signed"), version, jar);
                    }
                }

                return 0;
            }
            catch (Exception error)
            {
                // Child processes inherit credentials, but their arguments and output are never logged here.
                await Console.Error.WriteLineAsync($"Plugin release failed ({error.GetType().Name}). {SafeMessage(error.Message)}");
                return 1;
            }
        }
    }
}
