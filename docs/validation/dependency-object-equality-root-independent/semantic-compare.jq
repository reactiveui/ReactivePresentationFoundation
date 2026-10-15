def effective:
 walk(if type=="array" then map(select((type!="object") or (.type!="System.Runtime.CompilerServices.NullableAttribute" and .type!="System.Runtime.CompilerServices.NullableContextAttribute"))) else . end);
{comparison:"Two equality override slots plus open public construction; all names/flags/semantic attributes and effective per-position NRT retained. Only Nullable/NullableContext compiler carriers normalized; raw records remain alongside this result.", expected:(.expected|effective), actual:(.actual|effective)} | . + {matches:(.expected==.actual)}
