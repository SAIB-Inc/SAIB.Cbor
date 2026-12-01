#!/usr/bin/env bash
# Package check. With no argument it packs into a temp folder and checks that package;
# with a .nupkg path it checks that file and its sibling .snupkg and packs nothing.
# Prints OK or FAIL for each check, runs them all, exits 1 if any failed.
set -u
ARG=${1:+$(realpath "$1")}
cd "$(dirname "${BASH_SOURCE[0]}")/.."
T=$(mktemp -d)
trap 'rm -rf "$T"' EXIT
FAILED=0
URL=https://github.com/SAIB-Inc/SAIB.Cbor

zlist() { python3 -c 'import sys,zipfile; print("\n".join(sorted(zipfile.ZipFile(sys.argv[1]).namelist())))' "$1"; }
zget() { python3 -c 'import sys,zipfile,fnmatch; z=zipfile.ZipFile(sys.argv[1]); [z.extract(n, sys.argv[2]) for n in z.namelist() if fnmatch.fnmatch(n, sys.argv[3])]' "$1" "$2" "$3"; }
unzip_nuspec() { python3 -c 'import sys,zipfile; z=zipfile.ZipFile(sys.argv[1]); print(z.read([n for n in z.namelist() if n.endswith(".nuspec")][0]).decode())' "$1"; }
nus() { printf '%s' "$NUSPEC" | python3 -c 'import sys,xml.etree.ElementTree as E; e=E.fromstring(sys.stdin.read()).find("{*}metadata/{*}"+sys.argv[1]); print("" if e is None else (e.get(sys.argv[2]) if len(sys.argv) > 2 else e.text) or "")' "$@"; }
chk() { if "c_$1"; then echo "OK $1"; else echo "FAIL $1"; FAILED=1; fi; }

if [ $# -eq 0 ]; then
  dotnet pack src/SAIB.Cbor/SAIB.Cbor.csproj -c Release -o "$T/pack" -p:VersionSuffix=check.${GITHUB_RUN_NUMBER:-0} -p:ContinuousIntegrationBuild=true || { echo "FAIL pack"; exit 1; }
  PKG=$(ls "$T"/pack/*.nupkg)
else
  PKG=$ARG
fi
SYM=${PKG%.nupkg}.snupkg
V=${PKG##*/}; V=${V#SAIB.Cbor.}; V=${V%.nupkg}
P=${V%%-*}
NUSPEC=$(unzip_nuspec "$PKG")
FILES=$(zlist "$PKG")

c_id() { [ "$(nus id)" = SAIB.Cbor ]; }
c_version() { [ "$(nus version)" = "$V" ]; }
c_license() { [ "$(nus license type)" = expression ] && [ "$(nus license)" = MIT ]; }
c_readme() { [ "$(nus readme)" = README.md ] && grep -qx README.md <<< "$FILES"; }
c_repository() { [ "$(nus repository type)" = Git ] && [ "$(nus repository url)" = "$URL" ] && [[ $(nus repository commit) =~ ^[0-9a-f]{40}$ ]]; }
c_projectUrl() { [ "$(nus projectUrl)" = "$URL" ]; }
c_releaseNotes() { [[ "$(nus releaseNotes)" == */releases/tag/$P ]]; }
c_dll() { grep -qx lib/net11.0/SAIB.Cbor.dll <<< "$FILES"; }
c_xmldoc() { grep -qx lib/net11.0/SAIB.Cbor.xml <<< "$FILES"; }
c_snupkg() { [ -f "$SYM" ] && zlist "$SYM" | grep -qx lib/net11.0/SAIB.Cbor.pdb; }
c_pdbcheck() { [ -f "$SYM" ] && zget "$PKG" "$T/x" lib/net11.0/SAIB.Cbor.dll && zget "$SYM" "$T/x" lib/net11.0/SAIB.Cbor.pdb && [ -f "$T/x/lib/net11.0/SAIB.Cbor.dll" ] && [ -f "$T/x/lib/net11.0/SAIB.Cbor.pdb" ] && dotnet run eng/pdbcheck.cs -- "$T/x/lib/net11.0/SAIB.Cbor.dll" "$T/x/lib/net11.0/SAIB.Cbor.pdb"; }
c_apicompat() {
  local d=$(dirname "$(readlink -f "$(command -v dotnet)")") ref
  ref=$(ls -d "$d"/packs/Microsoft.NETCore.App.Ref/11.*/ref/net11.0 | sort -V | tail -n1)
  zget "$PKG" "$T/x" lib/net11.0/SAIB.Cbor.dll \
    && dotnet tool restore \
    && curl -sSfL -o "$T/2.0.0.nupkg" https://api.nuget.org/v3-flatcontainer/saib.cbor/2.0.0/saib.cbor.2.0.0.nupkg \
    && echo "9a0230d5393eabe868b0dc3293edc3d77010f90e58e9e686a6acf4bab02515f2  $T/2.0.0.nupkg" | sha256sum -c - \
    && zget "$T/2.0.0.nupkg" "$T/old" lib/net10.0/SAIB.Cbor.dll \
    && dotnet tool run apicompat -l "$T/old/lib/net10.0/SAIB.Cbor.dll" -r "$T/x/lib/net11.0/SAIB.Cbor.dll" --lref "$ref" --rref "$ref"
}
c_suppressions() {
  local f=src/SAIB.Cbor/CompatibilitySuppressions.xml n=0 covered=0 t
  [ -f "$f" ] || return 1
  while read -r t; do
    n=$((n + 1))
    grep -qF -- "$t" RELEASE-NOTES.md && covered=$((covered + 1))
  done < <(sed -n 's@.*<Target>\(.*\)</Target>.*@\1@p' "$f")
  echo "release notes cover $covered of $n suppressions"
  [ "$n" -gt 0 ] && [ "$covered" -eq "$n" ]
}

for c in id version license readme repository projectUrl releaseNotes dll xmldoc snupkg pdbcheck apicompat suppressions; do chk "$c"; done
exit "$FAILED"
