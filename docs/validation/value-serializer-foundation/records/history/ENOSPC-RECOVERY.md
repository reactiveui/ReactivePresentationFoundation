# Interrupted runtime staging

The first final-epoch runtime staging encountered ENOSPC while copying into newly unlinked managed aliases. Only the new final runtime aliases were partially written; frozen source, supplied products, and compiled actor outputs were untouched. The subsequent attempted runs aborted before a valid test result. Their original `*-runtime-run.txt`/`.exit` files are retained, including empty files where the shell could not record an exit code. Empty exit files are UNKNOWN, never pass.

After the orchestrator verified a byte-preserving reclamation and released storage, the eighteen frozen product inputs and current source/actor inputs were checked again. The identified new managed aliases were unlinked and independently copied from the guarded final product closure. Fresh actor aliases were similarly restored from the successful strict build. Authoritative replays use `*-runtime-run002` files. No existing frozen runtime or dependency file was edited in place.
