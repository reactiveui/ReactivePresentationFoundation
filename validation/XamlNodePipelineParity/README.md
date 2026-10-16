# XAML node pipeline validation

This directory preserves the typed public-API caller and the declaration evidence for `XamlWriter`, `XamlNodeList`, and `XamlNodeQueue`. The consumer-facing behavior guide is [XAML node streams and buffers](../../docs/xaml-node-pipeline.md). The combined actual-producer run, which also covers background readers, is documented at [XAML pipeline parity](../XamlPipelineParity/README.md).

## Scope and provenance

The canonical compile-time reference is WindowsDesktop 10.0.13 `System.Xaml.dll`. Its metadata was read with MetadataLoadContext; it was not executed. The behavior caller ran against the genuine WindowsDesktop 10.0.12 `System.Xaml.dll` from the retained reference-extension runtime package. Runtime identity is recorded in `records/oracle-runtime-identity.json` and the loaded-assembly audit. Thus the behavior observations and canonical declaration metadata have distinct version provenance.

`NodePipelineParityCases.cs` contains 119 named public-call observations: the original 93 plus 26 supplemental cases. The frozen caller, JSON output, metadata capture, provenance, hashes, and verification records are under `records/`. Canonical declaration comparison is supplemented by the separate exact-metadata record set at `validation/XamlPipelineMetadata/records-root-v78` and `records-root-v79`; that work compared four public types and 57 declaration rows. Independent canonical replay and eight negative controls are retained under `validation/XamlPipelineMetadata/records-root-v77`.

The `records/guidance` sources are public Microsoft WPF source at tag `v10.0.0`, retained with its MIT license and provenance. They are implementation guidance, not an executable oracle. The caller is original fixture code under this repository's MIT license. Do not treat the excluded historical `ProductDraft` as product evidence.

## Current composed actual-producer evidence

The combined harness at `validation/XamlPipelineParity` uses four frozen caller capsules, preserving 119 node observations and 47 background-reader observations. Its actual-attempt1-v80 run executed six tests with 166 genuine observations. All seven in-scope product files reached 100% line and branch coverage in the same unfiltered actual-DLL report: 253/253 lines and 97/97 branches. For the node component, the six files accounted for 143/143 lines and 45/45 branches. The report, per-component JSON, test logs, source guards, manifest, restoration record, and inventory checks are under `validation/XamlPipelineParity/records/actual-attempt1-v80/`.

The root's independent replay and review is retained under `records/root-review-v82` and confirms the composed run. The combined receipt is scoped to these seven files and captured scenarios. It does not establish whole-library coverage or complete WPF parity. The earlier preparatory account is superseded by the executed v80 receipt; historical attempt records remain for provenance.
