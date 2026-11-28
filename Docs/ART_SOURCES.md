# えとけし３ イラスト素材

2026-11-28。原作077-eto-keshi2のReference/animals.jsをそのままCanvasで描画してPNG化。12干支と猫の計13種類。顔の正規化は原作のbakeEtoSprites/bakeNekoSpriteを使用。

- Project/Assets/D122/Resources/Animals: 透明な動物イラスト13点。タイトル・下段の十二支一覧に使用。
- Project/Assets/D122/Resources/Faces: 和紙地、種類ごとの色、下部の干支漢字を添えた駒面13点。
- Resources/flame.png: 収集状況を示す灯火。
- Reference/illustration-bake.html: 元の描画コードとPNG生成コード。Chromeで開くとJSONにPNGのdata URLを出力する。

PNGは四角いテクスチャ容器。実際の駒は丸いDisc/Lathe/Torusメッシュで表示し、四角いカードにはしない。顔だけUnlitで判別性を確保し、胴・縁・影で立体感を出す。

## 朱の四季背景（2026-11-28）
Resources/Backgrounds/vermilion-seasons.png は本作向け新規生成の背景画。朱漆・金霞に梅/松/紅葉/雪山を控えめに描き、中央を静かな地にする。外部作品の画像を転載していない。プレイ中は盤面より後方の固定1枚に描画し、Colliderなし。

## 色付き玉（2026-11-28）
元のanimals.jsの描画を維持し、種類ごとの地色と白い干支文字へCanvasで再焼き出し。猫は墨色。Reference/bake-colored-orbs.htmlが再生成元。イラストを除去せず、曲面と光沢はUnityで重ねる。
