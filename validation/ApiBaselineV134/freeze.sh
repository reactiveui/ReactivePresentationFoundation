set -eu
cd /workspace/ReactivePresentationFoundation
out=validation/ApiBaselineV134/freeze
git rev-parse HEAD > "$out/head-before.txt"
git status --porcelain=v1 > "$out/status-before.txt"
git ls-files -z --cached --others --exclude-standard -- src native build schema tools 'Directory.*' global.json | sort -z | xargs -0 sha256sum > "$out/source-build-inputs-before.sha256"
for spec in RPF.Core:RPF.Core RPF.WindowsBase:RPF.WindowsBase RPF.WindowsBase.Facade:WindowsBase RPF.PresentationCore:PresentationCore RPF.PresentationFramework:PresentationFramework RPF.System.Xaml:System.Xaml; do
project=${spec%:*}; assembly=${spec#*:}
for ext in dll pdb; do
file="src/$project/bin/Release/net10.0/$assembly.$ext"
sha256sum "$file" >> "$out/producer-before.sha256"
cp "$file" "$out/products/$assembly.$ext"
done
done
/workspace/toolchains/dotnet/dotnet validation/ApiBaseline/bin/Release/net11.0/ApiBaseline.dll capture /workspace/ReactivePresentationFoundation /workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0 /workspace/ReactivePresentationFoundation/validation/ApiBaselineV134/capture
sha256sum -c "$out/producer-before.sha256" > "$out/producer-postcheck.txt"
git ls-files -z --cached --others --exclude-standard -- src native build schema tools 'Directory.*' global.json | sort -z | xargs -0 sha256sum > "$out/source-build-inputs-after.sha256"
cmp "$out/source-build-inputs-before.sha256" "$out/source-build-inputs-after.sha256"
git rev-parse HEAD > "$out/head-after.txt"
cmp "$out/head-before.txt" "$out/head-after.txt"
date -u +%FT%TZ > "$out/frozen-utc.txt"
echo FROZEN
