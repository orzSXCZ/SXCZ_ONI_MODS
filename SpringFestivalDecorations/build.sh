#!/usr/bin/env bash
# Run from a clean copy of the source distribution. No network or install steps.
set -euo pipefail
cd "$(dirname "$0")"
managed=$(cd "${1:?Pass the path to OxygenNotIncluded_Data/Managed or a reference assembly directory}" && pwd)
mcs_cmd=(mcs)
if [[ -n "${MCS_EXE:-}" ]]; then mcs_cmd=(mono "$MCS_EXE"); fi
refs=()
for name in netstandard Assembly-CSharp Assembly-CSharp-firstpass 0Harmony UnityEngine UnityEngine.CoreModule UnityEngine.ImageConversionModule UnityEngine.UI UnityEngine.UIModule UnityEngine.Physics2DModule Newtonsoft.Json Unity.TextMeshPro; do
  dll="$managed/$name.dll"
  [[ -f "$dll" ]] || { echo "Missing $dll" >&2; exit 1; }
  refs+=("-r:$dll")
done
node tools/build/pack.cjs
"${mcs_cmd[@]}" -warnaserror -langversion:7.2 -target:library -optimize+ -out:ChineseNewYear/ChineseNewYear.dll "${refs[@]}" src/*.cs
if [[ "${TEST:-0}" == 1 ]]; then
  tmp=$(mktemp -d)
  trap 'rm -rf "$tmp"' EXIT
  export MONO_PATH="$managed:${MONO_PATH:-}"
  python3 tests/verify.py
  node tests/art.cjs
  "${mcs_cmd[@]}" -warnaserror -out:"$tmp/RulesTests.exe" "${refs[@]}" src/Rules.cs src/Catalog.cs tests/RulesTests.cs
  mono "$tmp/RulesTests.exe"
  "${mcs_cmd[@]}" -warnaserror -out:"$tmp/ControlsTests.exe" src/Controls.cs src/Rules.cs tests/ControlsTests.cs
  mono "$tmp/ControlsTests.exe"
  if [[ -n "${CECIL_DLL:-}" ]]; then
    "${mcs_cmd[@]}" -warnaserror -out:"$tmp/VerifyAssembly.exe" -r:"$CECIL_DLL" tests/VerifyAssembly.cs
    MONO_PATH="$(dirname "$CECIL_DLL"):$MONO_PATH" mono "$tmp/VerifyAssembly.exe" ChineseNewYear/ChineseNewYear.dll "$managed"
  fi
fi
echo "Local mod ready in $PWD/ChineseNewYear"
