# Negative runtime evidence addendum

Independently read the worker's cleanup-negative-tests and reentry-negative-tests receipts. Exact receipt hashes are in negative-runtime-evidence-hashes.json; runtime closure guards are preserved by the worker.

Cleanup: 2 cases failed, with an actual target observer retained after the source event removal callback threw. Reentry: 3 of 4 cases failed; converter clear and converter replacement both published obsolete text, and a multi-segment getter that cleared the expression left one child source event subscriber. Foreign-thread Dispose was the passing control and preserved the original live binding.

These are real product operations, direct target value/expression checks and actual producer/target subscriber counts. They establish the source findings concretely and do not rely on a detached callback merely becoming harmless. The cleanup source repair is present; final guards for transfer/getter retirement remain in progress. Initial-construction callback ownership is a related review concern awaiting root admission direction. No approval is implied before final passing gates and source/metadata identity checks.
