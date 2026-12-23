#!/bin/zsh
# u.sh r            -> yeniden derle   |  u.sh e '<C#>' [saniye] -> Editor'de çalıştır
P=${0:A:h:h}
case $1 in
 r) unity recompile $P --timeout 200 --format json 2>&1 | python3 -c "
import json,sys
t=sys.stdin.read()
try:
  d=json.loads(t[t.index('{'):]); print('derleme', 'TAMAM' if d['success'] else 'HATA'); s=json.dumps(d,ensure_ascii=False)
  if not d['success']: print(s[:3500])
except Exception as e: print(t[:3000])" ;;
 e) unity command script eval --project-path $P --timeout ${3:-100} --format json -- "$2" --timeout $(( ${3:-100}*1000 )) 2>&1 | python3 -c "
import json,sys
t=sys.stdin.read()
try:
  d=json.loads(t[t.index('{'):]); r=d.get('data'); print(json.dumps(r.get('result',r) if isinstance(r,dict) else r,ensure_ascii=False)[:2500] if d['success'] else 'HATA '+json.dumps(d['errors'],ensure_ascii=False)[:2500])
except Exception as e: print(t[:3000])" ;;
esac
