# えとけし３ 演出資料 2026-11-28
既存パレット: 黒漆・朱・金、十二支それぞれの色と元のイラストを維持。背景は藍色の青海波。

外部作例（形状・色・速度の観察のみ、素材の転載なし）:
- https://www.magesbox.com/works/detail/id/5572 : 鋭い先端、白い芯、橙から赤の尾。
- https://realtimevfx.com/t/vfx-practice-feedback-please/26028 : 一閃の細い主線と短い火の粉。
ゲーム内 flame-slash.png は本作向けに新規生成した透過素材。AIモデルの学習・再訓練は行っていない。

実装確認資料:
- Unity 6000.3 AudioSource.UnPause, Mesh.SetNormals, ParticleSystem.Emit の公式API。
- https://developer.mozilla.org/en-US/docs/Web/API/Navigator/vibrate : 端末とブラウザが対応する場合のみ振動。非対応は画面の微振動で応答。
- craft-game-floors: vfx.md / game-audio.md / visual-scorecard.md。既存ゲイン管理を維持。ユーザー希望により初期音声OFF。

和風音楽は自作DSP音源、五音 [D,E,F,A,Bb]、琴風の撥音・笛風の持続音・小太鼓風低音。76/96/120/144 BPM、残り120/60/15秒でクロスフェード。外部楽曲の転用なし。
