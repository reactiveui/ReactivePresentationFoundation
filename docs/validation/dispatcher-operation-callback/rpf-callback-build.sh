#!/usr/bin/env bash
set -euo pipefail
cd /tmp/rpf-dispatcher-operation-callback
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
gate=$PWD/artifacts/dispatcher-operation-callback/candidate
before=/tmp/rpf-dependency-refresh-authority-root/products
mkdir -p "$gate"
for tuple in 'RPF.Core RPF.Core' 'RPF.System.Xaml System.Xaml' 'RPF.WindowsBase RPF.WindowsBase' 'RPF.WindowsBase.Facade WindowsBase' 'RPF.PresentationCore PresentationCore' 'RPF.PresentationFramework PresentationFramework'; do
 read -r project assembly <<< "$tuple"
 mkdir -p "src/$project/bin/Release/net10.0" "src/$project/obj/Release/net10.0/ref"
 for extension in dll pdb xml; do cp -a "$before/$assembly.$extension" "src/$project/bin/Release/net10.0/"; done
 cp -a "$before/$assembly.dll" "src/$project/obj/Release/net10.0/ref/"
done
for project in src/RPF.WindowsBase/RPF.WindowsBase.csproj src/RPF.WindowsBase.Facade/RPF.WindowsBase.Facade.csproj src/RPF.PresentationFramework/RPF.PresentationFramework.csproj tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj; do
 name=$(basename "$project" .csproj)
 set +e
 dotnet build "$project" -c Release -f net10.0 --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror > "$gate/$name-build001.txt" 2>&1
 status=$?
 set -e
 printf '%s\n' "$status" > "$gate/$name-build001.exit"
 tail -9 "$gate/$name-build001.txt"
 test "$status" -eq 0
done
mkdir "$gate/products"
for tuple in 'RPF.Core RPF.Core' 'RPF.System.Xaml System.Xaml' 'RPF.WindowsBase RPF.WindowsBase' 'RPF.WindowsBase.Facade WindowsBase' 'RPF.PresentationCore PresentationCore' 'RPF.PresentationFramework PresentationFramework'; do
 read -r project assembly <<< "$tuple"
 for extension in dll pdb xml; do cp -a "src/$project/bin/Release/net10.0/$assembly.$extension" "$gate/products/"; done
done
(cd "$gate/products" && sha256sum * > "$gate/products.sha256")
