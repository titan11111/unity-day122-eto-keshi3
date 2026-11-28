// 画面（uGUI）：上の帳場・ラッシュの輪・下25%の操作帯・タイトル・結果・休憩
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace D122
{
    public class GameUI : MonoBehaviour
    {
        public RectTransform safe, header, gaugeRow, panel, floatLayer;
        public Text timeT, countT, scoreT, bannerT, bannerSub, rescueT, soundT, bestTitle, meLabel, hintT;
        public Button bRescue, bSound, bPause;
        public GameObject title, result, pause;
        public Text rHead, rCount, rDetail, rBest, rAssessment;
        public readonly List<Image> gaugeDots = new List<Image>();
        public readonly List<Text> gaugeKanji = new List<Text>();
        public readonly List<Button> meButtons = new List<Button>();
        public Action onStart, onRetry, onTitle, onResume;
        public Action<int> onPickMe;
        Sprite lacquer, goldBtn, pill, circle, seal, selectedZodiac;
        readonly List<GameObject> meChecks=new List<GameObject>();
        readonly List<Text> meNames=new List<Text>();
        public int SelectedZodiac {get;private set;}
        public void SetSelectedZodiac(int kind){
            SelectedZodiac=Mathf.Clamp(kind,0,11);
            for(int i=0;i<meButtons.Count;i++){
                bool chosen=i==SelectedZodiac;
                meButtons[i].GetComponent<Image>().sprite=chosen?selectedZodiac:pill;
                meButtons[i].transform.localScale=Vector3.one;
                meChecks[i].SetActive(chosen);
                meNames[i].color=chosen?Paper:new Color(.85f,.78f,.68f);
            }
            meLabel.text="選択中："+Art.Kanji[SelectedZodiac]+"（"+Art.Yomi[SelectedZodiac]+"）";
        }
        float bannerLife;
        readonly List<(Text t, float life, Vector2 v)> floats = new List<(Text, float, Vector2)>();
        Canvas canvas;
        readonly List<Image> flames = new List<Image>();
        Text collectionT;
        Image flash;
        float flashLife;
        readonly List<Text[]> rankValues = new List<Text[]>();
        readonly List<Text> rankStatus = new List<Text>();
        readonly List<Button> rankRefresh = new List<Button>();
        public Action onRankRefresh;
        GameObject serviceNotice;
        public bool BlocksBoard => serviceNotice && serviceNotice.activeSelf;

        static readonly Color Paper = new Color(0.97f, 0.92f, 0.80f);

        public void Build()
        {
            if (!FindFirstObjectByType<EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            var cg = new GameObject("UI"); canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1080, 1920); sc.matchWidthOrHeight = 0.35f;
            cg.AddComponent<GraphicRaycaster>();
            lacquer = Art.Rounded(64, 18, new Color(0.20f, 0.035f, 0.025f, 0.97f), Art.GoldDeep, 3);
            goldBtn = Art.Rounded(64, 20, new Color(0.30f, 0.07f, 0.04f), Art.Gold, 4);
            pill = Art.Rounded(64, 30, new Color(0.28f, 0.045f, 0.028f), Art.GoldDeep, 3);
            circle = Art.Rounded(64, 31, Color.white);
            seal = Art.Rounded(64, 8, new Color(0.75f, 0.12f, 0.08f), new Color(0.95f, 0.35f, 0.25f), 3);

            selectedZodiac=Art.Rounded(64,16,new Color(.65f,.34f,.075f),new Color(1,.94f,.64f),5);
            safe = Rect("Safe", cg.transform, 0, 0, 1, 1);
            // 上の帳場
            header = Rect("帳場", safe, 0, 0.935f, 1, 1); Img(header, lacquer, Color.white);
            Label(Rect("l1",header,.025f,.67f,.43f,.98f),"残り時間",30,Art.Gold);
            timeT=Label(Rect("time",header,.025f,.03f,.43f,.74f),"3:00",108,Paper); timeT.fontStyle=FontStyle.Bold;
            Outline(timeT,2);
            Label(Rect("l2",header,.45f,.67f,.66f,.98f),"消した",28,Art.Gold);
            countT=Label(Rect("count",header,.45f,.07f,.66f,.70f),"0",62,Paper);
            Label(Rect("l3",header,.69f,.67f,.975f,.98f),"得点",28,Art.Gold);
            scoreT=Label(Rect("score",header,.69f,.07f,.975f,.70f),"0",60,Paper);
            // 十二支ラッシュの輪（12の玉）
            gaugeRow = Rect("ラッシュ", safe, 0.02f, 0.875f, 0.98f, 0.933f);
            var flameSprite = Art.FlameIcon();
            collectionT = Label(Rect("収集数", gaugeRow, 0, .0f, 1, .22f), "十二支の灯火  0 / 12", 24, Paper);
            for (int i = 0; i < 12; i++)
            {
                var d = Rect("灯火" + i, gaugeRow, i / 12f + .004f, .24f, (i + 1) / 12f - .004f, 1);
                gaugeDots.Add(Img(d, circle, new Color(.20f, .08f, .04f)));
                var f = Img(Rect("火", d, .10f, .18f, .90f, 1), flameSprite, new Color(.25f, .15f, .10f)); f.type = Image.Type.Simple; f.preserveAspect = true; flames.Add(f);
                gaugeKanji.Add(Label(Rect("干支", d, 0, .01f, 1, .58f), Art.Kanji[i], 31, Paper));
            }
            hintT = Label(Rect("ヒント", safe, 0.04f, 0.108f, 0.96f, 0.13f), "", 30, new Color(1, .9f, .7f, .85f));

            // 下部の3ボタンだけを残す
            panel = Rect("操作帯", safe, 0, 0, 1, 0.105f); Img(panel, lacquer, Color.white);
            bRescue = Btn(Rect("猫けし", panel, 0.02f, 0.06f, 0.44f, 0.94f), "猫けし ×2", 46, pill); rescueT = bRescue.GetComponentInChildren<Text>();
            bSound = Btn(Rect("音", panel, 0.46f, 0.06f, 0.71f, 0.94f), "音 なし", 42, pill); soundT = bSound.GetComponentInChildren<Text>();
            bPause = Btn(Rect("休む", panel, 0.73f, 0.06f, 0.98f, 0.94f), "休む", 42, pill);

            floatLayer = Rect("浮き文字", safe, 0, 0, 1, 1);
            bannerT = Label(Rect("banner", safe, 0, 0.50f, 1, 0.62f), "", 78, Art.Gold); Outline(bannerT, 4);
            bannerSub = Label(Rect("bannerSub", safe, 0, 0.45f, 1, 0.51f), "", 34, Paper); Outline(bannerSub, 3);

            flash = Img(Rect("炎の閃光", safe, 0, .13f, 1, .875f), null, new Color(1, .8f, .4f, 0)); flash.raycastTarget = false;
            BuildTitle(); BuildResult(); BuildPause();
        }

        void BuildTitle()
        {
            var t = Rect("タイトル", safe, 0, 0, 1, 1); title = t.gameObject;
            Img(t, null, new Color(0.03f, 0.01f, 0.01f, 0.62f));
            var ttl = Label(Rect("題字", t, .08f, .80f, .77f, .96f), "えとけし", 150, Art.Gold); Outline(ttl,4);
            var sealRect = Rect("印",t,.77f,.835f,.91f,.925f); Img(sealRect,seal,Color.white);
            Label(Rect("参",sealRect,0,0,1,1),"３",100,Paper);
            Label(Rect("副題",t,.05f,.745f,.95f,.80f),"まわして、そろえて、炎の一閃",38,Paper);
            BuildRankingCard(Rect("共通ランキング",t,.08f,.475f,.92f,.735f));
            var chosenBanner=Rect("選択した干支",t,.17f,.415f,.83f,.46f);Img(chosenBanner,lacquer,Color.white).raycastTarget=false;
            meLabel=Label(Rect("選択内容",chosenBanner,0,0,1,1),"干支をえらぶ",38,Paper);
            for (int i = 0; i < 12; i++)
            {
                int c = i % 6, r = i / 6; int k = i;
                var b = Btn(Rect("me" + i, t, 0.05f + c * 0.15f + 0.006f, 0.33f - r * 0.07f + 0.004f, 0.05f + (c + 1) * 0.15f - 0.006f, 0.40f - r * 0.07f - 0.004f), "", 64, pill);
                var icon = Img(Rect("絵", b.transform, .10f, .24f, .9f, .80f), Art.Animal(i), Color.white); icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
                meNames.Add(Label(Rect("干支名", b.transform, 0, 0, 1, .30f), Art.Kanji[i] + " " + Art.Yomi[i], 24, Paper));
                var badge=Rect("選択中",b.transform,.08f,.78f,.92f,.99f);Img(badge,seal,Color.white).raycastTarget=false;
                Label(Rect("印字",badge,0,0,1,1),"選択中",22,Paper);meChecks.Add(badge.gameObject);badge.gameObject.SetActive(false);
                b.onClick.AddListener(() => onPickMe?.Invoke(k)); meButtons.Add(b);
            }
            var go = Btn(Rect("はじめる", t, 0.18f, 0.12f, 0.82f, 0.20f), "はじめる", 72, goldBtn); go.onClick.AddListener(() => onStart?.Invoke());
            bestTitle = Label(Rect("最高", t, 0.05f, 0.08f, 0.95f, 0.115f), "", 36, Paper);
            Label(Rect("ルール", t, 0.06f, 0.005f, 0.94f, 0.08f), "同じ干支3つ／十二支の順3つ（逆順も）で消える。玉を順にタップかスワイプで交換。◇で浮かせて回し、同じ◇で収める。\n12種類の干支を消して集めると、炎で横一列を消す。自分の干支の隣の猫も一緒に消える。", 27, new Color(1, .93f, .8f, .85f));
        }
        void BuildResult()
        {
            var r = Rect("結果", safe, 0.06f, 0.16f, 0.94f, 0.86f); result = r.gameObject; Img(r, lacquer, Color.white);
            rHead = Label(Rect("段位", r, 0, 0.885f, 1, 0.985f), "", 94, Art.Gold); Outline(rHead, 4);
            rAssessment=Label(Rect("評価の説明",r,.04f,.805f,.96f,.885f),"",28,Paper);
            rCount = Label(Rect("枚", r, 0, 0.70f, 1, 0.805f), "", 96, Paper);
            rDetail = Label(Rect("詳細", r, 0, 0.62f, 1, 0.70f), "", 34, Paper);
            rBest = Label(Rect("最高", r, 0, 0.54f, 1, 0.61f), "", 44, Art.Gold);
            BuildRankingCard(Rect("共通ランキング",r,.05f,.205f,.95f,.53f));
            var a = Btn(Rect("もう一度", r, 0.06f, 0.035f, 0.52f, 0.17f), "もう一度", 58, goldBtn); a.onClick.AddListener(() => onRetry?.Invoke());
            var b = Btn(Rect("タイトル", r, 0.55f, 0.035f, 0.94f, 0.17f), "タイトル", 50, pill); b.onClick.AddListener(() => onTitle?.Invoke());
            result.SetActive(false);
        }
        void BuildRankingCard(RectTransform parent)
        {
            Img(parent,lacquer,Color.white);
            Label(Rect("見出し",parent,.04f,.79f,.76f,.98f),"みんなの最高枚数",38,Art.Gold);
            // カード全体を更新のタッチ対象にし、小さい更新文字を狙わせない。
            var refresh=parent.gameObject.AddComponent<UnityEngine.UI.Button>();refresh.targetGraphic=parent.GetComponent<UnityEngine.UI.Image>();
            var updateHint=Rect("更新",parent,.78f,.80f,.97f,.98f);var updateImage=Img(updateHint,pill,Color.white);updateImage.raycastTarget=false;
            Label(Rect("t",updateHint,0,0,1,1),"更新",27,Paper);
            refresh.onClick.AddListener(()=>onRankRefresh?.Invoke());rankRefresh.Add(refresh);
            var values=new Text[3];
            Color[] colors={Art.Gold,new Color(.82f,.88f,.94f),new Color(.89f,.66f,.42f)};
            for(int i=0;i<3;i++)
            {
                float y=.57f-i*.21f;
                Label(Rect("順位"+i,parent,.04f,y,.27f,y+.20f),(i+1)+"位",46,colors[i]);
                values[i]=Label(Rect("得点"+i,parent,.29f,y,.93f,y+.20f),"—",52,Paper);
                values[i].alignment=TextAnchor.MiddleRight;
            }
            rankValues.Add(values);
            rankStatus.Add(Label(Rect("状態",parent,.04f,.005f,.96f,.14f),"読み込み中…",22,new Color(.85f,.78f,.65f)));
        }
        public void SetRanking(SharedRanking ranking)
        {
            for(int card=0;card<rankValues.Count;card++)
            {
                for(int i=0;i<3;i++) rankValues[card][i].text=i<ranking.Scores.Length?ranking.Scores[i].ToString("N0")+" 枚":"記録待ち";
                rankStatus[card].text=ranking.Status;rankRefresh[card].interactable=!ranking.IsBusy;
            }
        }
        public void ShowServiceNotice(string message)
        {
            var layer=Rect("お知らせ",safe,.05f,.15f,.95f,.85f);serviceNotice=layer.gameObject;Img(layer,lacquer,Color.white);
            Label(Rect("見出し",layer,.06f,.84f,.94f,.97f),"サービスからのお知らせ",42,Art.Gold);
            var text=Label(Rect("本文",layer,.07f,.22f,.93f,.82f),message,34,Paper);text.supportRichText=false;
            var close=Btn(Rect("閉じる",layer,.20f,.045f,.80f,.16f),"閉じる",42,goldBtn);
            close.onClick.AddListener(()=>Destroy(layer.gameObject));
        }
        void BuildPause()
        {
            var p = Rect("休憩", safe, 0, 0, 1, 1); pause = p.gameObject; Img(p, null, new Color(0, 0, 0, 0.6f));
            Label(Rect("休憩中", p, 0, 0.58f, 1, 0.70f), "ひと休み", 110, Art.Gold);
            var a = Btn(Rect("つづける", p, 0.2f, 0.44f, 0.8f, 0.53f), "つづける", 66, goldBtn); a.onClick.AddListener(() => onResume?.Invoke());
            var b = Btn(Rect("やめる", p, 0.3f, 0.33f, 0.7f, 0.40f), "タイトルへ", 48, pill); b.onClick.AddListener(() => onTitle?.Invoke());
            pause.SetActive(false);
        }

        // ---------- 部品 ----------
        public static RectTransform Rect(string n, Transform p, float x0, float y0, float x1, float y1)
        {
            var g = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)g.transform; r.SetParent(p, false);
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }
        static Image Img(RectTransform r, Sprite s, Color c) { var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.type = s ? Image.Type.Sliced : Image.Type.Simple; i.color = c; return i; }
        public static Text Label(RectTransform r, string s, int size, Color c)
        {
            var t = r.gameObject.AddComponent<Text>(); t.font = Art.Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = FontStyle.Bold; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = size; return t;
        }
        static void Outline(Text t, float w) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.12f, 0.03f, 0.01f, 0.95f); o.effectDistance = new Vector2(w, -w); }
        Button Btn(RectTransform r, string s, int size, Sprite sp)
        {
            var im = Img(r, sp, Color.white); var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = im;
            var cb = b.colors; cb.pressedColor = new Color(1, .85f, .6f); cb.disabledColor = new Color(.45f, .4f, .4f, .55f); cb.fadeDuration = .05f; b.colors = cb;
            var t = Label(Rect("t", r, 0.04f, 0.04f, 0.96f, 0.96f), s, size, Paper); return b;
        }

        // ---------- 演出 ----------
        public void UpdateCollection(RushCollection collection)
        {
            collectionT.text = "十二支の灯火  " + collection.Count + " / 12　―　全種で炎の一閃";
            for (int i = 0; i < 12; i++)
            {
                bool on = collection.Has(i);
                float flicker = .88f + .12f * Mathf.Sin(Time.unscaledTime * 7 + i * 2);
                flames[i].color = on ? new Color(1, flicker, .75f, 1) : new Color(.26f, .16f, .11f, .6f);
                flames[i].transform.localScale = on ? new Vector3(1, flicker, 1) : Vector3.one * .8f;
                gaugeDots[i].color = on ? new Color(.65f, .22f, .035f) : new Color(.20f, .08f, .04f);
                gaugeKanji[i].color = on ? Color.white : new Color(.63f, .51f, .35f);
            }
        }
        public void RushFlash() { flashLife = .22f; }
        public void Banner(string big, string sub, float life = 1.1f) { bannerT.text = big; bannerSub.text = sub; bannerLife = life; bannerT.transform.localScale = Vector3.one * 1.35f; }
        public void Float(string s, Vector2 screenPos, Color c, bool big)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floatLayer, screenPos, null, out var lp);
            var r = Rect("f", floatLayer, 0.5f, 0.5f, 0.5f, 0.5f); r.sizeDelta = new Vector2(700, 120); r.anchoredPosition = lp;
            var t = Label(r, s, big ? 76 : 54, c); t.resizeTextForBestFit = false; Outline(t, 3);
            floats.Add((t, 0, new Vector2(0, big ? 120 : 90)));
        }
        /// 3D描画に使う画面範囲（帳場と操作帯の間）を正規化で返す
        public Rect BoardViewport()
        {
            var a = new Vector3[4]; var b = new Vector3[4];
            gaugeRow.GetWorldCorners(a); panel.GetWorldCorners(b);
            float pixelHeight = Mathf.Max(1,canvas.pixelRect.height);
            float top = Mathf.Clamp01(a[0].y / pixelHeight), bottom = Mathf.Clamp01(b[1].y / pixelHeight);
            bottom += 0.008f; // ヒント文字の余白
            return new Rect(0, bottom, 1, Mathf.Max(0.2f, top - bottom - 0.005f));
        }
        Rect lastSafe;
        Vector2 lastPixels;
        void Update()
        {
            var pixels=new Vector2(Mathf.Max(1,canvas.pixelRect.width),Mathf.Max(1,canvas.pixelRect.height));
            var sa = Screen.safeArea;
            // Editorのサイズ切替や埋め込みCanvasでは画面全体と描画領域が一致しないことがある。
            if(sa.xMin<0 || sa.yMin<0 || sa.xMax>pixels.x+.5f || sa.yMax>pixels.y+.5f || sa.width<pixels.x*.5f || sa.height<pixels.y*.5f)
                sa=new Rect(0,0,pixels.x,pixels.y);
            if (sa != lastSafe || pixels != lastPixels)
            {
                lastSafe = sa; lastPixels=pixels;
                safe.anchorMin = new Vector2(sa.xMin / pixels.x, sa.yMin / pixels.y);
                safe.anchorMax = new Vector2(sa.xMax / pixels.x, sa.yMax / pixels.y);
            }
            // 縦持ち8×12を優先。数字帯48〜64pt・灯火32pt・下帯54pt。
            float unit=pixels.x/390f, height=Mathf.Max(1,sa.height);
            float footer=Mathf.Clamp(54f*unit/height,.055f,.25f);
            panel.anchorMax=new Vector2(1,footer);
            float headerPt=Mathf.Lerp(48,64,Mathf.InverseLerp(690,840,height/unit));
            header.anchorMin=new Vector2(0,1-headerPt*unit/height);
            gaugeRow.anchorMin=new Vector2(.02f,1-(headerPt+32)*unit/height);
            gaugeRow.anchorMax=new Vector2(.98f,1-(headerPt+1)*unit/height);
            // 説明帯の常設をやめ、盤面に高さを返す（操作はタイトルで案内）。
            hintT.gameObject.SetActive(false);
            float dt = Time.unscaledDeltaTime;
            flashLife = Mathf.Max(0, flashLife - dt);
            flash.color = new Color(1, .87f, .6f, .32f * flashLife / .22f);
            if (bannerLife > 0)
            {
                bannerLife -= dt; float s = Mathf.Lerp(bannerT.transform.localScale.x, 1, 1 - Mathf.Exp(-dt * 14));
                bannerT.transform.localScale = Vector3.one * s;
                float a = Mathf.Clamp01(bannerLife / 0.3f); bannerT.canvasRenderer.SetAlpha(a); bannerSub.canvasRenderer.SetAlpha(a);
                if (bannerLife <= 0) { bannerT.text = bannerSub.text = ""; }
            }
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i]; f.life += dt;
                var rt = (RectTransform)f.t.transform; rt.anchoredPosition += f.v * dt; f.v *= Mathf.Exp(-dt * 2);
                f.t.canvasRenderer.SetAlpha(Mathf.Clamp01((1.0f - f.life) / 0.35f));
                if (f.life > 1.0f) { Destroy(f.t.gameObject); floats.RemoveAt(i); } else floats[i] = f;
            }
        }
    }
}
