浴衣とハロウィンの仮装（指示役が作成 2026-12-25）　※見た目はユーザー確認前。まだ組み込まない。Unity ではまだ動かしていない
party_adv.zip … Adv/ の中身（体の FBX 4・絵 4 と .meta）。入れる先は Assets/SoccerLife/Resources/Adv/。T-065 のジャージ・私服と同じ仕組み（AdvCharacter.SetOutfit）で着る
  adv_yukataf（浴衣・女性）／adv_yukatam（浴衣・男性）／adv_witch（魔女）／adv_vampire（吸血鬼）
色を変えられる所（絵の 赤・緑・青・むらさき の順）
  浴衣（女性）：布・帯・花・鼻緒　　浴衣（男性）：布・帯・しま・鼻緒
  魔女：服・リボンと帯・くつ下のしま・くつ　　吸血鬼：ベスト・マントの表・マントの裏・くつ
見本の色（2通りずつ）は party_tools.zip の wear/sheet2.py の C と wear/final.py の C2
AdvAccessories.bytes … 鬼の面に、魔女の帽子 hat_witch（髪型11種）を足した版。今の装飾 88 個はそのまま。ai/assets/season/oni/ の物より新しい
浴衣（女性）には、今ある装飾「花の髪飾り」flower を合わせる
すその決まり：胴の布は腰と背だけに付ける。浴衣のすそは両足のあいだをなめらかに分ける（party.py の w_skirt）。魔女は足ごとの筒（キュロット）
浴衣と仮装の見本.png … 立つ・横・後ろ・歩く・座る（計算の絵）
