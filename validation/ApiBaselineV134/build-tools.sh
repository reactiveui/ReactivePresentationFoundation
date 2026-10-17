set -eu
cd /workspace/ReactivePresentationFoundation
for spec in capture/ApiBaseline planner/WpfApiPriorityPlan audit/SupportingAudit; do
/workspace/toolchains/dotnet/dotnet build "validation/ApiBaselineV134/tools/$spec.csproj" -c Release -m:1 -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -warnaserror
 done
