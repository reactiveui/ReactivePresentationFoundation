Formatting-only follow-up to sdk-viewport-async-test-admission-stage.

Root reported two SST1521 long-line errors in its actual strict NET10 retry, recorded in artifacts/sdk-provider-viewport-repaired-build.*. This stage preserves the original candidate a84e19703ad268a1dc37a0340c63a935c3c38932d259a7efaa06dee15ce49789 and changes only the presentation of two method-scoped suppression attributes. The compile-time concatenated justification strings are exactly unchanged, including the joining space. All test bodies, assertion values, disposal declarations and explicit Dispose calls remain unchanged. No project/global suppression is added.

Apply only if the destination original hash matches manifest.json. The other three test files and prior frozen stage remain untouched. This author performed no build or test; root must retry strict compilation and retain actual results.
