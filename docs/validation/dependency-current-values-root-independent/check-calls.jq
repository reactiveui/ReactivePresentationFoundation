def textstate($s;$effective;$raw;$expression): $s.effective==$effective and $s.raw==$raw and $s.expressionPreserved==$expression;
def intstate($s;$effective;$raw): textstate($s;$effective;$raw;true);
def pending:
 .observation.result as $r | (.name|endswith("OneTime")) as $once |
 .exit==0 and $r.reentered and
 (["initial","afterStyle","afterStyleClear","afterCoerce"]|all(textstate($r[.];"current";"source-initial";true))) and
 textstate($r.afterSourceChange;(if $once then "current" else "source-next" end);(if $once then "source-initial" else "source-next" end);true) and
 textstate($r.afterBindingClear;"default";"<UnsetValue>";false);
def retirement:
 .observation.result as $r |
 .exit==0 and $r.before==2 and $r.raw==1 and $r.effectiveAfterOuter==2 and $r.effectiveAfterFreshCoercion==2 and
 (if $r.rejected then $r.caught=="System.ArgumentException" and $r.lookupFaults==0 else $r.originalLookupFailurePreserved and $r.caught=="System.InvalidOperationException" and $r.lookupFaults==1 end);
def failure:
 .observation.result as $r |
 (if $r.phase=="newer" then 40 elif $r.phase=="pending" then 30 else 20 end) as $effective |
 (if $r.phase=="coercion" or $r.phase=="validation" then 10 else 30 end) as $raw |
 .exit==0 and $r.template==false and intstate($r.initial;20;10) and intstate($r.after;$effective;$raw) and
 intstate($r.afterFreshCoercion;(if $r.phase=="unset" then 30 else $effective end);$raw) and
 (if $r.phase=="coercion" or $r.phase=="validation" then $r.originalFailurePreserved and $r.error=="System.InvalidOperationException" else $r.error==null end);
. as $calls |
[$calls[]|select(.phase=="after" and (.flavor|endswith("primary")))|{name,flavor,passed:(.exit==0 and .observation.result==31)}] as $markers |
[$calls[]|select(.phase=="after" and (.flavor|endswith("pending")) and (.name|startswith("GetterAdmission")|not))|{name,flavor,passed:pending}] as $pending |
[$calls[]|select(.phase=="after" and (.flavor|endswith("retirement")))|{name,flavor,passed:retirement}] as $retirement |
[$calls[]|select(.phase=="after" and (.flavor|endswith("failure")))|{name,flavor,passed:failure}] as $failure |
[$calls[]|select(.phase=="after" and (.flavor=="measure" or .flavor=="cold"))|{name,flavor,passed:(.exit==0 and .observation.result.sameThread and
 (if .flavor=="cold" then .observation.result.valuePublicationStackBytes==80 and .observation.result.sourceStampStackBytes==24 and .observation.result.effective==20
 elif .name=="Measure-construction" then .observation.result.bytesPerOperation==120
 elif .name=="Measure-get-value" then .observation.result.bytes==0
 elif .name=="Measure-warm-replacement" then .observation.result.bytesPerOperation==56
 elif .name=="Measure-allocation-control" then .observation.result.bytesPerOperation==4120
 else .observation.result.bytes>0 end))}] as $allocation |
{scope:"Current after-gates only. Original before failures and deferred pre-installation admission observations remain raw evidence, not required to pass the revised installed-expression policy.",calls:($calls|length),markers:$markers,pending:$pending,retirement:$retirement,failures:$failure,allocation:$allocation,
 passed:(($calls|length)==87 and ($markers|length)==14 and ($pending|length)==10 and ($retirement|length)==4 and ($failure|length)==10 and ($allocation|length)==12 and ([$markers[],$pending[],$retirement[],$failure[],$allocation[]]|all(.passed)))}
