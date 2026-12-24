試合用のサッカーの動き（2026-12-24、指示役 Claude。まだ見本の段階。Unity には入れていない）
clips.py  動きの数字（7つ）。角度は度、時間は秒。px/py/pz＝体の位置（横・上・前）、pp/pr/pyaw＝腰、s＝背中、h＝頭、a＝腕、l＝足
          腕と足の s＝前後の振り（＋が前）、r/o＝外への開き、e/k＝ひじ・ひざの曲げ、f＝つま先（＋が下）、t＝足の外ひねり
eng.py    骨15本（足首・手首を足した）の計算、シャツの脇の重みの直し、確認用の描画
vid.py    見本動画（python3 vid.py go 出力.mp4）。ras.c は描画の部品（gcc -O3 -shared -fPIC -o ras.so ras.c -lm）
ext.py / ext2.py  FBX からモデルを取り出す（bpy を使う。先に実行する）
