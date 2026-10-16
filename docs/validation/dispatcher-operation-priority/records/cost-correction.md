# Additive correction to frozen cost-probes001 README

The frozen README's statement `legacy264B per admission on all four actual hosts` is inaccurate. Raw net11-004.json is1048576/4096 =256B for legacy before AND after; net8/9/10 legacy is264B before AND after. All existing-API before/after equality predicates still passed. This correction preserves all original source, raw JSON, README, failed setup receipts and READY bytes; no historical byte was replaced. The guide and final parsed evidence use the per-target table, not the inaccurate shorthand.
