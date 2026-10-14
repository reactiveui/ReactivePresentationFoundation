"""Create a new, reviewable Viewport3D metadata input snapshot; never update an old one.
Only file hashing occurs here. The C# utility separately checks reference/facade metadata.
This helper does not build, execute an audit, load assemblies or publish inventory results.
"""
import argparse
import collections
import datetime
import hashlib
import json
import pathlib
import sys

TARGETS = ["System.Windows.Controls.Viewport3D"]
WPF_FILES = ["PresentationCore.dll", "PresentationFramework.dll", "WindowsBase.dll", "System.Xaml.dll"]
SOURCE_PATTERNS = [
    "src/RPF.PresentationFramework/Controls/Viewport3D.cs",
    "src/RPF.PresentationCore/Viewport3D/*.cs",
    "src/RPF.PresentationCore/Viewport*.cs",
    "src/RPF.PresentationCore/Media3D/*Visual3D*.cs",
    "src/RPF.PresentationCore/Media3D/*Camera*.cs",
]


def fingerprint(path):
    path = path.resolve(strict=True)
    if not path.is_file():
        raise ValueError(f"A regular input file is required: {path}")
    before = path.stat()
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    after = path.stat()
    if (before.st_size, before.st_mtime_ns) != (after.st_size, after.st_mtime_ns):
        raise ValueError(f"Input changed while hashing; finish builds before snapshotting: {path}")
    return {"path": str(path), "sha256": digest.hexdigest(), "bytes": after.st_size}


def directory(path):
    path = path.resolve(strict=True)
    if not path.is_dir():
        raise ValueError(f"An actual input directory is required: {path}")
    return path


def main(args):
    repository = directory(args.repository_root)
    built_sources = directory(args.rpf_source_root)
    wpf = directory(args.wpf_ref_directory)
    framework = directory(args.framework_ref_directory)
    portable = directory(args.rpf_framework_output_directory)
    tool = pathlib.Path(__file__).resolve().parent
    output = args.output.resolve()
    review_output = pathlib.Path(str(output) + ".review.json")
    if output.exists() or review_output.exists():
        raise ValueError("Snapshot outputs already exist. Choose new paths; existing guards are never overwritten.")
    if not args.review_reason.strip():
        raise ValueError("A nonempty review reason is required for this new source/binary snapshot.")
    if wpf == framework or portable in (wpf, framework):
        raise ValueError("WPF, framework and RPF metadata directories must be distinct.")

    assemblies = []
    for path in sorted(framework.glob("*.dll")):
        if path.name == "WindowsBase.dll":
            continue  # Exclude the non-WPF framework facade; WPF supplies its own WindowsBase.
        assemblies.append({"role": "framework", "requireReferenceAssembly": True, "file": fingerprint(path)})
    if not assemblies:
        raise ValueError("No framework reference assemblies were found.")
    for name in WPF_FILES:
        assemblies.append({"role": "wpf", "requireReferenceAssembly": True, "file": fingerprint(wpf / name)})
    rpf_files = sorted(portable.glob("*.dll"))
    available = {path.name for path in rpf_files}
    required = {"PresentationFramework.dll", "PresentationCore.dll", "RPF.WindowsBase.dll", "System.Xaml.dll"}
    if not required <= available:
        raise ValueError(f"RPF Framework output is missing required dependencies: {sorted(required - available)}")
    for path in rpf_files:
        assemblies.append({"role": "rpf", "requireReferenceAssembly": False, "file": fingerprint(path)})

    built_viewport_sources = sorted(built_sources.glob(SOURCE_PATTERNS[0]))
    if not built_viewport_sources:
        raise ValueError("No actual Viewport3D source exists in the selected build source root. Capture inputs only after the reviewed feature build.")
    source_paths = [tool / "Program.cs", tool / "ViewportDeclaredMemberAudit.csproj", pathlib.Path(__file__).resolve()]
    for pattern in SOURCE_PATTERNS:
        source_paths += sorted(built_sources.glob(pattern))
        # The gated feature may not be published live yet; guard live counterparts only when present.
        source_paths += sorted(repository.glob(pattern))
    source_paths += [repository / "schema/wpf-events.json"]
    source_paths += args.source_evidence
    source_evidence = []
    seen = set()
    for path in source_paths:
        record = fingerprint(path)
        if record["path"] not in seen:
            source_evidence.append(record)
            seen.add(record["path"])
    inventory = fingerprint(repository / "docs/wpf-control-compatibility.json")

    previous = None
    baseline_hash = None
    if args.baseline_manifest:
        baseline_record = fingerprint(args.baseline_manifest)
        baseline_hash = baseline_record["sha256"]
        previous = json.loads(args.baseline_manifest.read_text(encoding="utf-8"))
        if previous.get("schemaVersion") != 1 or previous.get("targetTypes") != TARGETS:
            raise ValueError("Baseline must be an existing single-Viewport3D audit input manifest.")
    old_assemblies = {} if previous is None else {
        (entry["role"], pathlib.Path(entry["file"]["path"]).name): entry["file"]
        for entry in previous["assemblies"]
    }
    assembly_changes = []
    for entry in assemblies:
        key = (entry["role"], pathlib.Path(entry["file"]["path"]).name)
        old = old_assemblies.get(key)
        if old is None or (old["sha256"], old["bytes"]) != (entry["file"]["sha256"], entry["file"]["bytes"]):
            assembly_changes.append({"role": key[0], "name": key[1], "previous": old, "captured": entry["file"]})
    new_keys = {(entry["role"], pathlib.Path(entry["file"]["path"]).name) for entry in assemblies}
    removed = [{"role": key[0], "name": key[1], "previous": value} for key, value in old_assemblies.items() if key not in new_keys]

    manifest = {
        "schemaVersion": 1,
        "targetTypes": TARGETS,
        "assemblies": assemblies,
        "sourceEvidence": source_evidence,
        "inventory": inventory,
        "frameworkReferenceDirectory": str(framework),
        "snapshotReview": {
            "kind": "New candidate snapshot; existing guards were not refreshed or overwritten",
            "reviewReason": args.review_reason,
            "baselineManifestSha256": baseline_hash,
            "generatedBySha256": fingerprint(pathlib.Path(__file__))["sha256"],
            "auditExecuted": False,
            "sourceBuildCorrespondence": "Caller must verify that selected RPF output was built from the supplied source root and evidence. Hash capture alone cannot establish that correspondence.",
        },
    }
    review = {
        "createdUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "reviewReason": args.review_reason,
        "baselineManifest": str(args.baseline_manifest.resolve()) if args.baseline_manifest else None,
        "baselineManifestSha256": baseline_hash,
        "candidateManifest": str(output),
        "assemblyRoleCounts": dict(collections.Counter(entry["role"] for entry in assemblies)),
        "changedOrNewAssemblyFingerprints": assembly_changes,
        "removedAssemblyFingerprints": removed,
        "capturedSourceEvidence": source_evidence,
        "capturedInventory": inventory,
        "auditExecuted": False,
        "existingManifestModified": False,
        "nextStep": "Review source/build correspondence and every changed assembly fingerprint, then explicitly run the C# audit using this new manifest. Do not replace a rejected old guard manifest to hide drift.",
    }
    # Exclusive creation makes accidental overwrite impossible, including if another process races us.
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open("x", encoding="utf-8") as stream:
        json.dump(manifest, stream, indent=2)
        stream.write("\n")
    review["candidateManifestSha256"] = fingerprint(output)["sha256"]
    with review_output.open("x", encoding="utf-8") as stream:
        json.dump(review, stream, indent=2)
        stream.write("\n")
    print(f"New guard snapshot: {output}")
    print(f"Review record: {review_output}")
    print(f"Changed/new assemblies versus baseline: {len(assembly_changes)}; removed: {len(removed)}")
    print("No audit was executed and no existing guard manifest was changed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--wpf-ref-directory", required=True, type=pathlib.Path)
    parser.add_argument("--framework-ref-directory", required=True, type=pathlib.Path)
    parser.add_argument("--rpf-framework-output-directory", required=True, type=pathlib.Path)
    parser.add_argument("--rpf-source-root", required=True, type=pathlib.Path)
    parser.add_argument("--repository-root", required=True, type=pathlib.Path)
    parser.add_argument("--source-evidence", required=True, action="append", type=pathlib.Path, help="Reviewed build/evidence file; repeat for additional files")
    parser.add_argument("--baseline-manifest", type=pathlib.Path)
    parser.add_argument("--review-reason", required=True)
    parser.add_argument("--output", required=True, type=pathlib.Path)
    options = parser.parse_args()
    try:
        main(options)
    except (OSError, ValueError, KeyError, TypeError) as error:
        print(f"Snapshot generation failed: {error}", file=sys.stderr)
        raise SystemExit(1) from error
