#!/usr/bin/env bash
set -u
source /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
candidate=/tmp/rpf-markup-return-type-post-nonvirtual
before=/tmp/rpf-api-workers/dependency-object-nonvirtual-implementation/artifacts/dependency-object-nonvirtual/products-final
out="$root/artifacts/markup-return-type-root"
host=/workspace/rpf-api-workers/markup-return-type/validation/MarkupReturnType/Host/bin/Release/net10.0/Host.dll
reader=/workspace/rpf-api-workers/markup-return-type/validation/MarkupReturnType/MetadataReader/bin/Release/net10.0/MetadataReader.dll
sdk="$root/validation/MarkupReturnType/SourceSdk/MarkupReturnType.SourceSdk.csproj"
compiler="$root/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll"
run() {
 local name=$1 expected=$2
 shift 2
 "$@" > "$out/$name.stdout.txt" 2> "$out/$name.stderr.txt"
 local actual=$?
 printf '%s\n' "$actual" > "$out/$name.exit"
 if [ "$actual" -ne "$expected" ]; then printf 'Unexpected %s exit %s (wanted %s)\n' "$name" "$actual" "$expected"; return 1; fi
}
(cd "$candidate/products" && sha256sum -c "$candidate/products.sha256") > "$out/products-before-check.txt" || exit 1
sha256sum "$sdk" "$root/validation/MarkupReturnType/Shared/Calls.cs" "$compiler" "$host" "$reader" "$candidate/ReferenceFixture.dll" > "$out/root-actors-and-inputs.sha256"
flags=(-c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror "-p:RPFCompilerPath=$compiler")
run SourceSdk-before 1 dotnet build "$sdk" "${flags[@]}" "-p:RpfRuntimeDirectory=$before" || exit 1
cp "$root/validation/MarkupReturnType/SourceSdk/obj/Release/net10.0/resolved-references.txt" "$out/SourceSdk-before-resolved-references.txt" || exit 1
run SourceSdk-after 0 dotnet build "$sdk" "${flags[@]}" "-p:RpfRuntimeDirectory=$candidate/products" || exit 1
cp "$root/validation/MarkupReturnType/SourceSdk/obj/Release/net10.0/resolved-references.txt" "$out/SourceSdk-after-resolved-references.txt" || exit 1
cp "$root/validation/MarkupReturnType/SourceSdk/bin/Release/net10.0/MarkupReturnType.SourceSdk.dll" "$out/ActualSourceSdk.dll" || exit 1
run Genuine-before 2 dotnet "$host" "$before" "$candidate/ReferenceFixture.dll" || exit 1
run Genuine-after 0 dotnet "$host" "$candidate/products" "$candidate/ReferenceFixture.dll" || exit 1
run SourceSdk-private-owner 0 dotnet "$host" "$candidate/products" "$out/ActualSourceSdk.dll" || exit 1
run PlainSource-private-owner 0 dotnet "$host" "$candidate/products" "$candidate/PlainSourceFixture.dll" || exit 1
run metadata 0 dotnet "$reader" /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll "$candidate/products/System.Xaml.dll" || exit 1
for probe in InvalidUsage LegacyWarnings; do
 run "SourceSdk-$probe" 1 dotnet build "$sdk" "${flags[@]}" "-p:RpfRuntimeDirectory=$candidate/products" "-p:SharedCallerPath=$root/validation/MarkupReturnType/Shared/$probe.cs" || exit 1
 rg 'error [A-Z][A-Z0-9]+:' "$out/SourceSdk-$probe.stdout.txt" | sed -E 's/^.*error /error /;s/ \[.*$//' | sort -u > "$out/SourceSdk-$probe-all-diagnostics.txt"
 cmp "$root/docs/validation/markup-extension-return-type-post-nonvirtual/reused-genuine-$probe-all-diagnostics.txt" "$out/SourceSdk-$probe-all-diagnostics.txt" || exit 1
done
sha256sum -c "$out/root-actors-and-inputs.sha256" > "$out/root-actors-and-inputs-after-check.txt" || exit 1
(cd "$candidate/products" && sha256sum -c "$candidate/products.sha256") > "$out/products-after-check.txt" || exit 1
printf 'All independent current-root markup SDK/caller/metadata/diagnostic gates pass.\n'
