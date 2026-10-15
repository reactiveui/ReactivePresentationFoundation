def in_scope:
  if .fullName == "System.Windows.Threading.DispatcherOperation`1" or .fullName == "System.Windows.Threading.DispatcherOperationStatus" then .members
  elif .fullName == "System.Windows.Threading.Dispatcher" then [.members[] | select(.name == "InvokeAsync" and (.genericParameters | length) == 1)]
  elif .fullName == "System.Windows.Threading.DispatcherOperation" then [.members[] | select(.name == "Result" or .name == "get_Result" or .name == "Dispatcher" or .name == "get_Dispatcher" or .name == "InvokeDelegateCore" or .name == "Wait")]
  else [] end;
[ $reference[] as $type | ($type | in_scope)[] as $member |
  { type: $type.fullName, member: $member.comparisonKey,
    present: any($candidate[]; .fullName == $type.fullName and any(.members[]; .comparisonKey == $member.comparisonKey)) }
] as $checks |
{ checks: $checks,
  missing: [$checks[] | select(.present | not)],
  typedShape: [$candidate[] | select(.fullName == "System.Windows.Threading.DispatcherOperation`1") | {baseType, accessibility, sealed, abstract, genericParameters}],
  valid: (($checks | length) > 0 and all($checks[]; .present) and any($candidate[]; .fullName == "System.Windows.Threading.DispatcherOperation`1" and .sealed == false and .abstract == false and .baseType == "System.Windows.Threading.DispatcherOperation")) }
