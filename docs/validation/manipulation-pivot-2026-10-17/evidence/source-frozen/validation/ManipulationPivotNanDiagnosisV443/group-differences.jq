# Run from repository root (root or read-only inspector):
# jq -n --slurpfile raw artifacts/pivot-v413-genuine-001/genuine-full.raw.json \
#   --slurpfile actual /workspace/scratch/pivot-v442-result-audit.json.candidate.json \
#   --slurpfile comparison /workspace/scratch/pivot-v442-result-audit.json.comparison.json \
#   -f validation/ManipulationPivotNanDiagnosisV443/group-differences.jq
($raw[0].result | fromjson) as $expected
| $actual[0] as $actual
| $comparison[0] as $comparison
| {
    comparisonPassed: $comparison.pass,
    rowCount: $comparison.rows,
    countProof: $comparison.countProof,
    diagnosticStacksIgnored: $comparison.diagnosticStacksIgnored,
    differences: ($comparison.differences | length),
    pairs: ($comparison.differences | group_by([.expected, .actual])
        | map({expected: .[0].expected, actual: .[0].actual, count: length})),
    paths: ($comparison.differences | group_by(.path | sub("^/[0-9]+/"; "/"))
        | map({path: (.[0].path | sub("^/[0-9]+/"; "/")), count: length})),
    affectedRows: ($comparison.differences | map(.path | split("/")[1]) | unique | length),
    allDifferencesInSeedRows: all($comparison.differences[];
        (.path | split("/")[1] | tonumber) as $i
        | $expected[$i].id | contains("/nan-payload/")),
    cultureGroups: ($comparison.differences
        | group_by((.path | split("/")[1] | tonumber) as $i | $expected[$i].id | split("/")[1])
        | map({culture: ((.[0].path | split("/")[1] | tonumber) as $i
            | $expected[$i].id | split("/")[1]), differences: length})),
    rowsByDifferenceCount: ($comparison.differences
        | group_by(.path | split("/")[1]) | map(length) | group_by(.)
        | map({differencesPerRow: .[0], rows: length})),
    directSignalingCounterexamples: [
        $expected | to_entries[]
        | select(.value.id | test("/pivot/set/(X|Y|Radius)/(default|finite)/7f800001$"))
        | .key as $i
        | .value.observation.result.step.property as $property
        | {
            id: .value.id,
            expectedSupplied: .value.observation.result.step.supplied.bits,
            actualSupplied: $actual[$i].observation.result.step.supplied.bits,
            expectedStored: ([.value.observation.result.step.after.properties[]
                | select(.name == $property) | .value.bits][0]),
            actualStored: ([$actual[$i].observation.result.step.after.properties[]
                | select(.name == $property) | .value.bits][0])
        }
    ]
}
