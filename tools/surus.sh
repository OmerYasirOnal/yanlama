#!/bin/zsh
# surus.sh                                     Sürüş hedef tablosu: Unity AÇMADAN, gerçek CarPhysics.cs ile, birkaç saniye.
# surus.sh kisa                                Aynı tablo, parça taraması olmadan
# surus.sh iz poyraz+ 1 tut|gaz|gecis|birak|duz|viraj   Tek sürüşün zaman izi ("+" modifiyeli; düzey 0 Kolay, 1 Dengeli, 2 Simülasyon)
# Düz zeminde sürer; son sözü yine oyundaki deneme (tools/dene.sh) söyler.
P=${0:A:h:h}
U=/Applications/Unity/Hub/Editor/$(awk '/^m_EditorVersion:/{print $2}' $P/ProjectSettings/ProjectVersion.txt)/Unity.app/Contents/Resources/Scripting
NET=($U/NetCoreRuntime/shared/Microsoft.NETCore.App/*(/))
SURUM=${NET[1]:t}
T=$(mktemp -d) || exit 1
trap 'rm -rf "$T"' EXIT INT TERM
R=()
for f in $NET[1]/System*.dll $NET[1]/{mscorlib,netstandard}.dll; do [[ $f == *Native* ]] || R+=(-r:$f); done
K=$P/Assets/_Game/Scripts
$U/NetCoreRuntime/dotnet $U/DotNetSdkRoslyn/csc.dll -nologo -noconfig -nostdlib -langversion:latest -o+ $R -out:$T/surus.dll \
  $P/tools/surus/*.cs $K/Car/{CarPhysics,CarSpec,Agirlik,Parcalar}.cs $K/Game/TusEgrisi.cs | grep error
[[ -f $T/surus.dll ]] || exit 1
echo "{\"runtimeOptions\":{\"configProperties\":{\"System.Globalization.Invariant\":false},\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$SURUM\"}}}" > $T/surus.runtimeconfig.json
$U/NetCoreRuntime/dotnet $T/surus.dll $@
