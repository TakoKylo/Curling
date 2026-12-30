#!/bin/bash
# go.sh <quality> [quick|build]: model, light and bundles. Quality 0.3 takes about 40 s in all, 2.25 under two minutes.
# With - in place of the quality only the bundles are made again.
here="$(cd "$(dirname "$0")" && pwd)"; q="${1:-0.3}"; how="${2:-quick}"
errors="$(cd "$here/builder" && dotnet build -c Release -v q -nologo 2>&1 | grep -E " error " | sort -u | sed 's/\[[A-Z]:.*//' | head -20)"
[ -n "$errors" ] && { echo "$errors"; exit 1; }
if [ "$q" != "-" ]; then (cd "$here/builder" && dotnet bin/Release/net10.0/CurlingBuilder.dll bake "$q") > "$here/bake.log" 2>&1 || { grep -v "   at System" "$here/bake.log" | grep -A 7 -i "exception" | cut -c1-230; exit 1; }; grep -E "meshes|light|baked" "$here/bake.log"; fi
[ "$how" = build ] && m=Arena.Build || m=Arena.Quick
WAIT=600 "$here/unity.sh" $m 12 | grep -v "ARENA \(textures\|light\|prefab\|pictures\|Near\)"
grep -q "^ARENA built" "$here/unity.log"
