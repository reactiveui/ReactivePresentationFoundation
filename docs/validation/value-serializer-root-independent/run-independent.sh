#!/usr/bin/env bash
set -u
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
worker=/tmp/rpf-api-workers/value-serializer-foundation
packet="$worker/artifacts/value-serializer-foundation"
candidate="$packet/current-main/products"
before=/tmp/rpf-dependency-object-notification-parameter-implementation/artifacts/notification-parameter/final/products
out="$root/artifacts/value-serializer-root"
runtime="$out/runtime"
run() {
  local label="$1" expected="$2"
  shift 2
  "$@" >"$out/$label.stdout.txt" 2>"$out/$label.stderr.txt"
  local actual=$?
  printf '%s\n' "$actual" >"$out/$label.exit"
  if [ "$actual" -ne "$expected" ]; then return 1; fi
}
mkdir -p "$runtime"
(cd "$candidate" && sha256sum -c "$packet/current-main/products.sha256") >"$out/products-before-check.txt" || exit 1
cp -- "$candidate"/* "$runtime/" || exit 1
for support in DecoratorRecovery.PortableHost.dll DecoratorRecovery.PortableHost.deps.json DecoratorRecovery.PortableHost.runtimeconfig.json RPF.Wpf.Compatibility.dll; do
  cp -- "$packet/final/revision006/runtime/$support" "$runtime/$support" || exit 1
done
cp -- "$packet/final/revision005/runtime/ValueSerializer.PolicyCalls.dll" "$runtime/Revision005.dll" || exit 1
cp -- "$packet/final/revision006/runtime/ValueSerializer.PolicyCalls.dll" "$runtime/Revision006.dll" || exit 1
compiler="$root/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll"
project="$root/validation/ValueSerialization/SourceSdk/SourceSdk.csproj"
flags=(-c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror "-p:RPFCompilerPath=$compiler")
run SourceSdk-before 1 dotnet build "$project" "${flags[@]}" "-p:RpfRuntimeDirectory=$before" || exit 1
cp "$root/validation/ValueSerialization/sdk-references.txt" "$out/SourceSdk-before-resolved-references.txt" || exit 1
run SourceSdk-after 0 dotnet build "$project" "${flags[@]}" "-p:RpfRuntimeDirectory=$candidate" || exit 1
cp "$root/validation/ValueSerialization/sdk-references.txt" "$out/SourceSdk-after-resolved-references.txt" || exit 1
cp "$root/validation/ValueSerialization/SourceSdk/bin/Release/net10.0/ValueSerializer.PolicyCalls.dll" "$runtime/RootSourceSdk.dll" || exit 1
for method in Control DirectExample ContextExample BaseContract DiscoveryContract NullContract ConverterContract IntrinsicPolicy; do
  run "genuine005-$method" 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/Revision005.dll" ValueSerializerPolicy.Caller "$method" "$out/genuine005-$method" || exit 1
done
for method in ConstructorPolicy NullAttributePolicy NullArgumentBeforeContextPolicy; do
  run "genuine005-$method" 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/Revision005.dll" ValueSerializerPolicy.Edges "$method" "$out/genuine005-$method" || exit 1
done
run genuine006-Control 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/Revision006.dll" ValueSerializerPolicy.Caller Control "$out/genuine006-Control" || exit 1
run genuine006-StringContract 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/Revision006.dll" ValueSerializerPolicy.StringContract Check "$out/genuine006-StringContract" || exit 1
for method in Control DirectExample ContextExample BaseContract DiscoveryContract NullContract ConverterContract IntrinsicPolicy; do
  run "root-sdk-$method" 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/RootSourceSdk.dll" ValueSerializerPolicy.Caller "$method" "$out/root-sdk-$method" || exit 1
done
for method in ConstructorPolicy NullAttributePolicy NullArgumentBeforeContextPolicy; do
  run "root-sdk-$method" 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/RootSourceSdk.dll" ValueSerializerPolicy.Edges "$method" "$out/root-sdk-$method" || exit 1
done
run root-sdk-StringContract 0 dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/RootSourceSdk.dll" ValueSerializerPolicy.StringContract Check "$out/root-sdk-StringContract" || exit 1
(cd "$candidate" && sha256sum -c "$packet/current-main/products.sha256") >"$out/products-after-check.txt" || exit 1
sha256sum -c "$out/early-source-import.sha256" >"$out/source-after-check.txt" || exit 1
