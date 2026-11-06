; Unshipped analyzer release

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
RPFAOT001 | NativeAOT | Info | RuntimeRegistrationGenerator, explicit registration for inaccessible and open types
RPFAOT002 | NativeAOT | Info | RuntimeRegistrationGenerator, ref-like types cannot participate in boxed conversion
RPFAOT003 | NativeAOT | Info | RuntimeRegistrationGenerator, enum serializer registration requires dynamic code
RPFAOT004 | NativeAOT | Info | RuntimeRegistrationGenerator, array element cannot be a generic registration argument
