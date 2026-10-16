# Operational audit tools

Audit compares only two own RPF System.Xaml implementations using Mono.Cecil, supplied with `CecilLibraryPath`. It requires exactly the two admitted internal context-wrapper body differences and rejects any other raw declaration/body/field change. It does not inspect Microsoft implementation bodies.

ContextTraces preserves the exact observed entry wrapper and original operational project. That project records its original relative reference directory and absolute frozen public-observer DLL dependency; it is an audit receipt, not a portable consumer project. The portable consumer projects are under `validation/ValueSerializerContextAuthority` at the repository root. They compile the unchanged ordinary caller and have been independently built from that location. Original actor, fresh SDK actor and portable-location SDK actor hashes are distinct and pinned separately.
