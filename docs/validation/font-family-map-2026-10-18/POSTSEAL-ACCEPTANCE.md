# Shared font source acceptance

PASS for the bounded FontFamilyMap and FamilyTypefaceCollection source sections after independent review V2955. The shared archive is 3,795,323 bytes, SHA-256 `493243e935419c59b668a69bd51b30f00d6474282dfcb2ae94c507e54829234b`.

It retains 2,126 regular files, 2,125 payload hashes, 3,738 mappings to 3,729 distinct physical origins, the complete 1,673-file snapshot and all 1,181 frozen-actor PDB documents. All 49 snapshot omissions identified in the historical V2945 review are repaired. All 58 external identities, 52 main source/document pins and 17 main output identities passed review.

Actual main build V2913 passes with zero warnings/errors; Map tests V2917 pass 8/8 and Collection V2918 passes 13/13. Whole-file coverage is Map 109/109 lines and 68/68 branches; Collection 131/131 and 46/46. Genuine-reference portable callers pass 468 and 174 checks respectively; all 26 Map negatives and 16+11 Collection negatives pass. Qualified-attribute supplements cover the retained observed shapes, with their documented declared-member-type limit.

This acceptance supersedes the immutable archive's preseal documentation and public-packet status fields. It does not change archived bytes or claim that archived document pins bind these later pages. Source sections are committed separately against the shared evidence; see repository history. Frozen actor2860 and actual-main outputs remain distinct cohorts. Windows native font behavior, owner reachability, complete API/behavior parity, full compiler/runtime dependency closure and arbitrary attribute equivalence remain outside scope.
