#!/bin/zsh
# sahneyi (istenirse yeniden) kur ve birkaç açıdan çek: shots.sh [kur]
cd ${0:A:h}
./u.sh r
[ "$1" = kur ] && ./u.sh e 'return Yanlama.EditorTools.CityScene.Build();' 280
./u.sh e 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Yanlama.EditorTools.CityScene.Path_); return Yanlama.EditorTools.CityScene.Shot("c1",-60,-9,1.5f,84,2)+Yanlama.EditorTools.CityScene.Shot("c2",-60,-9,28,60,28)+Yanlama.EditorTools.CityScene.Shot("c3",151,-90,1.6f,-20,2)+Yanlama.EditorTools.CityScene.Shot("c4",3,40,1.5f,2,1)+Yanlama.EditorTools.CityScene.Shot("c5",-60,-9,1.5f,84,2,60,1)+Yanlama.EditorTools.CityScene.Shot("c6",30,1,1.5f,84,2,60,2)+Yanlama.EditorTools.CityScene.Shot("c7",30,1,1.5f,84,2,60,3);' 100
