#!/bin/zsh
# derle.sh [kaynak klasörü]   Unity AÇMADAN derleme denetimi (Unity'nin kendi derleyicisi ve ayarları).
# Kod yazarken bunu kullan; Unity yalnız oyunu görmek ya da sahne kurmak gerekince açılsın.
# Unity projeyi en az bir kez derlemiş olmalı (Library/Bee ayar dosyaları oradan okunur).
cd ${0:A:h:h} || exit 1
K=${1:-Assets/_Game}
U=/Applications/Unity/Hub/Editor/$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)/Unity.app/Contents/Resources/Scripting
D=$(ls -dt Library/Bee/artifacts/*E.dag 2>/dev/null | head -1)
[[ -f $D/Assembly-CSharp.rsp ]] || { echo "Library boş: önce tools/kopya.sh ya da tools/unity.sh ac"; exit 1; }
T=$(mktemp -d) || exit 1
trap 'rm -rf "$T"' EXIT INT TERM
tek() {   # $1 derleme adı, $2 kaynak listesi dosyası
  { grep -vE '\.cs"$|^-out:|^-refout:|^/additionalfile:|^-analyzer:' $D/$1.rsp | sed "s#\"$D/Assembly-CSharp.ref.dll\"#\"$T/Assembly-CSharp.ref.dll\"#"
    echo "-out:\"$T/$1.dll\""; echo "-refout:\"$T/$1.ref.dll\""; cat $2; } > $T/$1.rsp
  "$U/NetCoreRuntime/dotnet" "$U/DotNetSdkRoslyn/csc.dll" /noconfig @$T/$1.rsp 2>&1 | grep -E "error|warning CS0(162|219|414|168|649)" | sort -u | head -40
  [[ -f $T/$1.dll ]]
}
find "$K" -name '*.cs' -not -path '*/Editor/*' | sed 's/.*/"&"/' > $T/oyun.txt
find "$K" -name '*.cs' -path '*/Editor/*' | sed 's/.*/"&"/' > $T/editor.txt
tek Assembly-CSharp $T/oyun.txt || { echo "derleme HATA (oyun)"; exit 1; }
tek Assembly-CSharp-Editor $T/editor.txt || { echo "derleme HATA (editör)"; exit 1; }
echo "derleme TAMAM ($(wc -l < $T/oyun.txt | tr -d ' ') oyun, $(wc -l < $T/editor.txt | tr -d ' ') editör dosyası)"
