# Last-mask removal reconciliation

Read exact immutable `/dev/shm/rpf-logical-ownership-revised-471b-clear-reconcile`, manifest `eb9dd25c010e3f5bd598ab4de425d1bd375a5735f1a54a62b91ce7584feceb3d`, ledger `be495b877a85666201176c66dba4e031d7dbd68061befe1094a09890313afcb9`; all entries verify. The new helper and33rd test were read in full against the prior thread-fence snapshot.

The concrete remaining case was local99 over hidden11, followed by parent42 whose inherited validator clears local99. That nested clear can publish11 before the outer request records hidden42. After recording42, the raw-authority/full-effective-authority split correctly suppresses the old request's effective publication, but now requires reconciliation because no higher source remains.

The helper is confined to that inherited-only stale-effective branch. It requires surviving ancestor/request authority, checks actual higher-precedence dictionaries and default-style results, captures a fresh full context around any default-style callback, then evaluates the currently recorded raw layer under that full fence. It neither repeats an ancestor read nor loops until arbitrary callbacks settle. A nested later parent request invalidates the outer helper; a nested higher source remains authoritative. Since the new raw ancestor layer is recorded before reconciliation, a subsequent nested clear also sees that current raw value. The real regression sets up both initial hidden/local layers and requires unmasked42 after the parent's callback update.

No remaining concrete source blocker was found in this narrow change. All prior source-only/genuine-WPF-scope qualifications remain, and actual strict/runtime/coherent Binding composition gates are still required.
