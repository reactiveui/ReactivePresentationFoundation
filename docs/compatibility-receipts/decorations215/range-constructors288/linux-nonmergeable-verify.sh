#!/usr/bin/env bash
set -euo pipefail
source /home/rpf/rpf-env.sh
repo=/root/rpf-cleanup-validation
workspace=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation
receipt="$workspace/docs/compatibility-receipts/decorations215/range-constructors288"
logs="$workspace/artifacts/range-constructors288"
for file in Span.cs Bold.cs Italic.cs Underline.cs Hyperlink.cs Run.cs Run.Editing.cs FlowDocument.cs FlowDocument.Symbols.cs TextPointer.Editing.cs TextPointer.RangeWrapping.cs TextElementCollection.EditingMutation.cs TextElementCollection.RangeWrapping.cs TextElement.RangeWrapping.cs TextSymbolSnapshot.cs; do
  cp "$workspace/src/RPF.PresentationFramework/Documents/$file" "$repo/src/RPF.PresentationFramework/Documents/$file"
done
for file in TextBlock.Inlines.cs TextBlock.LayoutRanges.cs; do
  cp "$workspace/src/RPF.PresentationFramework/$file" "$repo/src/RPF.PresentationFramework/$file"
done
cd "$repo"
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release -f net10.0 --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/final-nonmergeable-linux-product-build.txt" 2>&1
for cohort in range callback atomic nonmergeable run-split-callback run-split-failure editing-local-values; do
  probe="/home/rpf/range-constructors288-final-nonmergeable-$cohort"
  mkdir -p "$probe"
  source_file=WindowsOracle.cs
  if [[ "$cohort" == callback ]]; then source_file=CallbackOracle.cs; fi
  if [[ "$cohort" == atomic ]]; then source_file=AtomicOracle.cs; fi
  if [[ "$cohort" == nonmergeable ]]; then source_file=NonmergeableOracle.cs; fi
  if [[ "$cohort" == run-split-callback ]]; then source_file=RunSplitCallbackOracle.cs; fi
  if [[ "$cohort" == run-split-failure ]]; then source_file=RunSplitFailureOracle.cs; fi
  if [[ "$cohort" == editing-local-values ]]; then source_file=EditingLocalValuesOracle.cs; fi
  cp "$receipt/$source_file" "$probe/WindowsOracle.cs"
  cp "$receipt/RpfOracle.csproj" "$probe/"
  cd "$probe"
  dotnet publish RpfOracle.csproj -c Release -r linux-x64 -p:PublishAot=true -p:TrimmerSingleWarn=false -p:FrameworkDllDirectory="$repo/src/RPF.PresentationFramework/bin/Release/net10.0" -m:1 -nr:false -o native > "$logs/final-nonmergeable-linux-native-$cohort-publish.txt" 2>&1
  native/RpfOracle > "$logs/final-nonmergeable-linux-native-$cohort.txt" 2>&1
  printf 'native_%s_exit=0\n' "$cohort"
  sha256sum native/RpfOracle "$repo/src/RPF.PresentationFramework/bin/Release/net10.0/PresentationFramework.dll" WindowsOracle.cs RpfOracle.csproj > "$logs/final-nonmergeable-linux-native-$cohort-identities.txt"
done
