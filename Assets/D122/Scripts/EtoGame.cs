// 干支けし3 進行役：入力・消去・連鎖・十二支ラッシュ・タイトル/結果
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace D122
{
    public class EtoGame : MonoBehaviour
    {
        const int ROWS = EtoBoard.ROWS, COLS = EtoBoard.COLS, CAT = EtoBoard.CAT, EMPTY = EtoBoard.EMPTY;
        const float TIME = 180f, HINT_SEC = 30f;
        static readonly string[] KANSUJI = { "", "", "二", "三", "四", "五", "六", "七", "八", "九", "十" };

        enum State { Title, Playing, Paused, Result }
        State state = State.Title;
        public Stage stage; public GameUI ui; public Sfx sfx; public SharedRanking ranking;
        EtoBoard board;
        readonly PieceView[,] views = new PieceView[ROWS, COLS];
        readonly List<PieceView> pool = new List<PieceView>();
        Transform piecesRoot;

        int my, score, cleared, cats, rescues;
        readonly RushCollection collection = new RushCollection();
        float timeLeft, idle, pauseScale = 1; int lastTick = -1;
        bool busy, stuck, ended, lifted;
        int axR, axC; Transform pivot; float pivotAngle; int[] origKinds;
        int selR = -1, selC = -1;
        List<int> hint;

        public static EtoGame I;
        // --- 確認用（エディタのメニューから呼ぶ） ---
        public void DebugStart() => StartGame();
        public bool DebugMove()
        {
            if (state != State.Playing || busy || lifted) return false;
            var h = board.FindHint(); if (h == null) return false;
            for (int i = 0; i < h.Count; i++) for (int j = i + 1; j < h.Count; j++)
                {
                    int r1 = h[i] / COLS, c1 = h[i] % COLS, r2 = h[j] / COLS, c2 = h[j] % COLS;
                    if (Mathf.Abs(r1 - r2) > 1 || Mathf.Abs(c1 - c2) > 1) continue;
                    board.Swap(r1, c1, r2, c2); bool ok = board.FindMatches().cells.Count > 0; board.Swap(r1, c1, r2, c2);
                    if (ok) { StartCoroutine(TrySwap(r1, c1, r2, c2)); return true; }
                }
            return false;
        }
        public void DebugFillRush()
        {
            if (state != State.Playing || busy || lifted) return;
            for (int k = 0; k < 12; k++) collection.Collect(k);
            busy = true; StartCoroutine(DebugRush());
        }
        IEnumerator DebugRush() { yield return Rush(1); yield return Resolve(board.FindMatches()); }
        public string DebugStatus() => $"collected={collection.Count}; score={score}; cleared={cleared}; busy={busy}; state={state}";
        public void DebugLift() { DoLift(6, 4); }

        void Start()
        {
            I = this;
            Application.targetFrameRate = 60;
            stage = new GameObject("Stage").AddComponent<Stage>(); stage.Build();
            ui = new GameObject("GameUI").AddComponent<GameUI>(); ui.Build();
            sfx = new GameObject("Sfx").AddComponent<Sfx>();
            piecesRoot = new GameObject("駒").transform;
            pivot = new GameObject("回し軸").transform;
            my = Mathf.Clamp(PlayerPrefs.GetInt("tg.122.me", 2), 0, 11);

            ranking = gameObject.AddComponent<SharedRanking>();
            ranking.Changed += () => ui.SetRanking(ranking);
            ranking.Notice += ui.ShowServiceNotice;
            ui.onRankRefresh = ranking.Refresh;
            ui.SetRanking(ranking);
            ui.onStart = StartGame; ui.onRetry = StartGame;
            ui.onTitle = ToTitle; ui.onResume = Resume;
            ui.onPickMe = k => { my = k; PlayerPrefs.SetInt("tg.122.me", k); PlayerPrefs.Save(); sfx.Swap(); RefreshTitle(); };
            ui.bRescue.onClick.AddListener(() => StartCoroutine(Rescue()));
            ui.bSound.onClick.AddListener(() => { Sfx.Muted = !Sfx.Muted; RefreshHud(); });
            ui.bPause.onClick.AddListener(Pause);

            board = new EtoBoard(); board.Make(); SpawnAll(false);
            ToTitle();
        }

        // ---------- 画面の切り替え ----------
        void ToTitle()
        {
            Time.timeScale = 1; StopAllCoroutines(); busy = false; CancelGesture(); DropLift(); sfx.StopFire(); sfx.StopBgm();
            bool holes = false; for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) if (board.k[r, c] == EMPTY || !views[r, c]) holes = true;
            if (holes) { board.Make(); SpawnAll(false); }
            state = State.Title; ranking.AutoRefresh=true; ui.title.SetActive(true); ui.result.SetActive(false); ui.pause.SetActive(false);
            RefreshTitle(); RefreshHud(); if(ranking) ranking.Refresh();
        }
        void RefreshTitle()
        {
            for (int i = 0; i < 12; i++) { var t = ui.meButtons[i].GetComponentInChildren<UnityEngine.UI.Text>(); t.color = i == my ? Art.Gold : new Color(.85f, .78f, .68f); ui.meButtons[i].transform.localScale = Vector3.one * (i == my ? 1.08f : 1f); }
            ui.meLabel.text = "あなたの干支：" + Art.Kanji[my] + "（" + Art.Yomi[my] + "）";
            int best = PlayerPrefs.GetInt("tg.122.best", 0);
            ui.bestTitle.text = best > 0 ? "最高 " + best + "枚" : "";
        }
        void StartGame()
        {
            Time.timeScale = 1; StopAllCoroutines(); busy = false; CancelGesture(); DropLift();
            sfx.StopFire(); sfx.StartBgm(); ranking.AutoRefresh=false;
            state = State.Playing; ui.title.SetActive(false); ui.result.SetActive(false); ui.pause.SetActive(false);
            score = cleared = cats = 0; collection.Reset(); rescues = 2; timeLeft = TIME; idle = 0; lastTick = -1; busy = false; stuck = false; ended = false; selR = -1; hint = null;
            board = new EtoBoard(); board.Make(); SpawnAll(true);
            ui.Banner("はじめ", "自分の干支は「" + Art.Kanji[my] + "」", 1.0f);
            sfx.Taiko();
            RefreshHud();
        }
        void Pause() { if (state != State.Playing) return; CancelGesture(); pauseScale = Time.timeScale; state = State.Paused; Time.timeScale = 0; sfx.PauseFire(true); ui.pause.SetActive(true); }
        void Resume() { if (state != State.Paused) return; state = State.Playing; Time.timeScale = pauseScale; sfx.PauseFire(false); ui.pause.SetActive(false); }
        void EndGame()
        {
            if (ended) return; ended = true; CancelGesture(); DropLift();
            state = State.Result; timeLeft = 0; sfx.StopBgm();
            int best = Mathf.Max(PlayerPrefs.GetInt("tg.122.best", 0), cleared); PlayerPrefs.SetInt("tg.122.best", best); PlayerPrefs.Save();
            ui.rHead.text = ResultRating.Name(cleared); ui.rAssessment.text=ResultRating.Detail(cleared);
            ui.rCount.text = cleared + "枚";
            ui.rDetail.text = "得点 " + score.ToString("N0") + "点（連鎖込み）\n猫 " + cats + "枚";
            ui.rBest.text = "最高 " + best + "枚";
            ui.result.SetActive(true); sfx.Kira(); RefreshHud(); ranking.AutoRefresh=true; ranking.Submit(cleared);
        }

        // ---------- 駒の生成 ----------
        PieceView GetView()
        {
            foreach (var p in pool) if (!p.gameObject.activeSelf) return p;
            var v = PieceView.Create(piecesRoot); pool.Add(v); return v;
        }
        void SpawnAll(bool drop)
        {
            foreach (var p in pool) p.gameObject.SetActive(false);
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++)
                {
                    var v = GetView(); v.SetKind(board.k[r, c]); v.held = false; v.lift = 0; v.glow = 0;
                    var target = Stage.CellPos(r, c);
                    if (drop) { v.Place(target + new Vector3(0, 6 + r * 0.35f + Random.value * 0.6f, 0)); v.target = target; }
                    else v.Place(target);
                    views[r, c] = v;
                }
        }

        // ---------- 毎フレーム ----------
        void Update()
        {
            stage.viewRect = ui.BoardViewport();
            if (state == State.Playing)
            {
                timeLeft -= Time.deltaTime; sfx.Pace(timeLeft);
                int sec = Mathf.CeilToInt(timeLeft);
                if (sec <= 10 && sec >= 1 && sec != lastTick) { lastTick = sec; sfx.Tick(); }
                if (timeLeft <= 0) { timeLeft = 0; if (!busy) EndGame(); }
                if (!busy && !lifted) { idle += Time.deltaTime; if (idle > HINT_SEC && hint == null) hint = board.FindHint(); }
                HandleInput();
            }
            UpdatePivot();
            UpdateGlow();
            RefreshHud();
        }

        void RefreshHud()
        {
            int t = Mathf.CeilToInt(Mathf.Max(0, timeLeft));
            ui.timeT.text = (t / 60) + ":" + (t % 60).ToString("00");
            ui.timeT.color = t <= 15 && state == State.Playing ? new Color(1f,.40f,.28f) : t<=60 && state==State.Playing ? Art.Gold : new Color(.97f,.92f,.80f);
            ui.timeT.transform.localScale=Vector3.one*(state==State.Playing && t<=15 ? 1+.018f*Mathf.Sin(Time.unscaledTime*5):1);
            ui.countT.text = cleared.ToString(); ui.scoreT.text = score.ToString();
            ui.rescueT.text = "猫けし ×" + rescues;
            ui.soundT.text = Sfx.Muted ? "音 なし" : "音 あり";
            bool play = state == State.Playing;
            ui.bRescue.interactable = play && stuck && !busy && rescues > 0;
            ui.bPause.interactable = play;
            ui.hintT.text = !play ? "" : lifted ? "指で回し、同じ◇をタップで収める" : stuck ? (rescues > 0 ? "手詰まり！猫けしを使おう" : "") : "玉を順にタップかスワイプ／◇で浮かせて回す";
            ui.UpdateCollection(collection);
        }

        void UpdateGlow()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5);
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++)
                {
                    var v = views[r, c]; if (!v || v.dying) continue;
                    float g = 0;
                    if (v.kind == my) g = 0.22f;
                    if (v.kind == CAT && CatReady(r, c)) g = 0.25f + 0.5f * pulse;
                    if (hint != null && hint.Contains(r * COLS + c)) g = Mathf.Max(g, 0.4f + 0.6f * pulse);
                    if (r == selR && c == selC) g = Mathf.Max(g, 0.9f);
                    v.glow = g;
                    v.SetFrames(v.held || (r==selR && c==selC),v.kind==my,v.kind==CAT && CatReady(r,c));
                    if (!v.held) v.lift = v.touching ? .20f : (r == selR && c == selC) ? .12f : 0;
                }
        }
        bool CatReady(int r, int c)
        {
            return board.Get(r + 1, c) == my || board.Get(r - 1, c) == my || board.Get(r, c + 1) == my || board.Get(r, c - 1) == my;
        }

        // ---------- 直接タッチ（同じ指を所有し、押下→追従→スワイプ/回転→解放） ----------
        bool pressing, swiped, turning, pointerIsTouch;
        int pointerId = -1, touchTurns;
        Vector2 pressBoard, arcPrevious;
        int pressR, pressC;
        float touchAngle, maxTravel, gestureAngleStart;
        int gestureTurnStart, tappedR=-1, tappedC=-1;
        bool justLifted, pressOnAxis;
        PieceView contact;
        public int DebugGestureSwaps { get; private set; }
        public int DebugGestureTurns { get; private set; }

        void HandleInput()
        {
            if(ui.BlocksBoard) { CancelGesture(); return; }
            Vector2 pos = Vector2.zero; bool began = false, held = false, released = false, canceled = false;
#if ENABLE_INPUT_SYSTEM
            var screen = UnityEngine.InputSystem.Touchscreen.current;
            bool gotTouch = false;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    int id = touch.touchId.ReadValue();
                    if (pressing ? !pointerIsTouch || id != pointerId : !touch.press.wasPressedThisFrame) continue;
                    gotTouch = true; pos = touch.position.ReadValue();
                    began = touch.press.wasPressedThisFrame; held = touch.press.isPressed;
                    var phase = touch.phase.ReadValue();
                    released = touch.press.wasReleasedThisFrame || phase == UnityEngine.InputSystem.TouchPhase.Ended;
                    canceled = phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                    if (began) { pointerId = id; pointerIsTouch = true; }
                    break;
                }
            }
            if (!gotTouch)
            {
                if (pressing && pointerIsTouch) { CancelGesture(); return; }
                var mouse = UnityEngine.InputSystem.Mouse.current; if (mouse == null) return;
                pos = mouse.position.ReadValue(); began = mouse.leftButton.wasPressedThisFrame;
                held = mouse.leftButton.isPressed; released = mouse.leftButton.wasReleasedThisFrame;
                if (began) { pointerIsTouch = false; pointerId = -1; }
            }
#else
            if (Input.touchCount > 0 || (pressing && pointerIsTouch))
            {
                bool found = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (pressing ? touch.fingerId != pointerId : touch.phase != TouchPhase.Began) continue;
                    found = true; pos = touch.position; began = touch.phase == TouchPhase.Began;
                    released = touch.phase == TouchPhase.Ended; canceled = touch.phase == TouchPhase.Canceled;
                    held = !released && !canceled;
                    if (began) { pointerId = touch.fingerId; pointerIsTouch = true; } break;
                }
                if (!found) { if (pressing) CancelGesture(); return; }
            }
            else
            {
                pos = Input.mousePosition; began = Input.GetMouseButtonDown(0);
                held = Input.GetMouseButton(0); released = Input.GetMouseButtonUp(0);
                if (began) pointerIsTouch = false;
            }
#endif
            ProcessPointer(pos, began, held, released, canceled);
        }

        // 実入力と自動検査が同じ判定・アニメーション経路を通る。
        public void DebugPointer(Vector2 pos, bool down, bool held, bool up, bool cancel = false) => ProcessPointer(pos, down, held, up, cancel);
        void ProcessPointer(Vector2 pos, bool began, bool held, bool released, bool canceled)
        {
            if(!began && !held && !released && !canceled && !pressing)return;
            if(canceled || state!=State.Playing || pos.x<0 || pos.y<0 || pos.x>stage.cam.pixelWidth || pos.y>stage.cam.pixelHeight)
            {CancelGesture();return;}
            if(busy){if(pressing)CancelGesture();return;}
            if(!stage.ScreenToBoard(pos,out float col,out float row)){if(released)CancelGesture();return;}
            Vector2 point=new Vector2(col,row);
            if(began){
                var vr=stage.viewRect;
                if(!vr.Contains(new Vector2(pos.x/Mathf.Max(1,stage.cam.pixelWidth),pos.y/Mathf.Max(1,stage.cam.pixelHeight))) || col<0 || col>=COLS || row<0 || row>=ROWS)return;
                ReleaseContact();pressing=true;swiped=false;pressBoard=point;maxTravel=0;Touched();
                pressR=Mathf.FloorToInt(row);pressC=Mathf.FloorToInt(col);
                stage.fx.TouchBegin(BoardPoint(point));
                justLifted=false;
                if(lifted){
                    turning=true;pressOnAxis=Vector2.Distance(point,new Vector2(axC,axR))<TouchGesture.CornerRadius;
                    touchAngle=touchTurns*90;arcPrevious=point-new Vector2(axC,axR);
                }
                else if(TouchGesture.Corner(point,out int r,out int c)){
                    ClearTapSelection();DoLift(r,c);turning=lifted;justLifted=true;pressOnAxis=true;
                    touchAngle=0;touchTurns=0;arcPrevious=point-new Vector2(c,r);
                }
                else {
                    turning=false;contact=views[pressR,pressC];contact.touching=true;contact.lift=.20f;
                    selR=pressR;selC=pressC;sfx.Touch();
                }
                gestureTurnStart=touchTurns;gestureAngleStart=touchAngle;
                return;
            }
            if(!pressing)return;
            stage.fx.TouchMove(BoardPoint(point));var delta=point-pressBoard;
            maxTravel=Mathf.Max(maxTravel,delta.magnitude);
            if(turning && lifted){
                var radial=point-new Vector2(axC,axR);
                if(radial.sqrMagnitude>=.0256f){touchAngle+=TouchGesture.ArcDelta(arcPrevious,radial);arcPrevious=radial;}
                if(touchTurns==gestureTurnStart && Mathf.Abs(touchAngle-gestureAngleStart)<15 && delta.magnitude>=TouchGesture.SlashThreshold){
                    int dir=Mathf.Abs(delta.x)>=Mathf.Abs(delta.y)?(delta.x>0?1:-1):(delta.y>0?1:-1);
                    touchAngle=gestureAngleStart+dir*90;arcPrevious=radial;
                }
                int wanted=TouchGesture.QuarterTurns(touchAngle);
                while(touchTurns!=wanted){int dir=wanted>touchTurns?1:-1;Rotate(dir);touchTurns+=dir;DebugGestureTurns++;}
                pivotAngle=touchAngle;
            }
            else if(!swiped && contact){
                var follow=Vector2.ClampMagnitude(delta,.24f);contact.dragOffset=new Vector3(follow.x,0,-follow.y);
                if(TouchGesture.SwapDirection(delta,out int dr,out int dc)){
                    int tr=pressR+dr,tc=pressC+dc;
                    if(tr>=0 && tr<ROWS && tc>=0 && tc<COLS){
                        swiped=true;ReleaseContact();ClearTapSelection();DebugGestureSwaps++;
                        stage.fx.TouchEnd();pressing=false;StartCoroutine(TrySwap(pressR,pressC,tr,tc));return;
                    }
                }
            }
            if(released || (!held && !began)){
                pressing=false;stage.fx.TouchEnd();ReleaseContact();
                if(turning && lifted){
                    turning=false;pivotAngle=touchTurns*90;
                    // 原作どおり、最初のタップや回転後に離しても4玉を保持する。
                    // 同じ交点をもう一度タップしたときだけ収めて消去判定。
                    if(!justLifted && maxTravel<TouchGesture.TapSlop){
                        if(pressOnAxis)StartCoroutine(Commit());
                        else if(TouchGesture.Corner(point,out int nextR,out int nextC) && (nextR!=axR || nextC!=axC))StartCoroutine(SwitchLift(nextR,nextC));
                    }
                }
                else if(!swiped && maxTravel<TouchGesture.TapSlop){
                    if(tappedR>=0 && Mathf.Max(Mathf.Abs(tappedR-pressR),Mathf.Abs(tappedC-pressC))==1){
                        int fromR=tappedR,fromC=tappedC;ClearTapSelection();DebugGestureSwaps++;
                        StartCoroutine(TrySwap(fromR,fromC,pressR,pressC));
                    }
                    else if(tappedR==pressR && tappedC==pressC)ClearTapSelection();
                    else {tappedR=selR=pressR;tappedC=selC=pressC;}
                }
                else {selR=tappedR;selC=tappedC;}
            }
        }
        IEnumerator SwitchLift(int r,int c){yield return Commit();if(state==State.Playing && !busy && timeLeft>0){DoLift(r,c);touchTurns=0;touchAngle=0;}}
        void ClearTapSelection(){tappedR=tappedC=selR=selC=-1;}
        static Vector3 BoardPoint(Vector2 p) => new Vector3(p.x - COLS / 2f, Art.PieceTop + .14f, ROWS / 2f - p.y);
        void ReleaseContact() { if (contact) contact.ReleaseTouch(); contact = null; }
        void CancelGesture()
        {
            pressing = false; turning = false; ReleaseContact(); ClearTapSelection();
            if (stage && stage.fx) stage.fx.TouchEnd();
            if (lifted && !busy)
            {
                // 中断された回転は開始状態へ戻す。確定済みの消去処理には触れない。
                while (touchTurns != 0) { int dir = touchTurns > 0 ? -1 : 1; Rotate(dir); touchTurns += dir; }
                pivot.rotation = Quaternion.identity; DropLift();
            }
        }
        void OnApplicationFocus(bool focus) { if (!focus) CancelGesture(); }
        void OnApplicationPause(bool paused) { if (paused) CancelGesture(); }

        void Touched() { idle = 0; hint = null; }

        // ---------- 入れ替え ----------
        IEnumerator TrySwap(int r1, int c1, int r2, int c2)
        {
            if (busy || lifted || timeLeft <= 0) yield break;
            busy = true; Touched();
            board.Swap(r1, c1, r2, c2); SwapViews(r1, c1, r2, c2); sfx.Roll();
            yield return WaitSettle(0.24f);
            var m = board.FindMatches();
            if (m.cells.Count == 0)
            {
                sfx.Reject(); board.Swap(r1, c1, r2, c2); SwapViews(r1, c1, r2, c2);
                yield return WaitSettle(0.24f); busy = false; yield break;
            }
            stuck = false;
            yield return Resolve(m);
        }
        void SwapViews(int r1, int c1, int r2, int c2)
        {
            (views[r1, c1], views[r2, c2]) = (views[r2, c2], views[r1, c1]);
            if (views[r1, c1]) views[r1, c1].SlideTo(Stage.CellPos(r1, c1));
            if (views[r2, c2]) views[r2, c2].SlideTo(Stage.CellPos(r2, c2));
        }

        // ---------- 回転（交点の4駒） ----------
        void DoLift(int R, int C)
        {
            if (busy || stuck || timeLeft <= 0) return;
            Touched(); selR = -1;
            lifted = true; axR = R; axC = C; pivotAngle = 0;
            pivot.position = Stage.CornerPos(R, C); pivot.rotation = Quaternion.identity;
            var g = EtoBoard.Group(R, C); origKinds = new int[4];
            for (int i = 0; i < 4; i++) { var v = views[g[i].r, g[i].c]; origKinds[i] = board.k[g[i].r, g[i].c]; v.held = true; v.transform.SetParent(pivot, true); }
            sfx.Lift();
        }
        void Rotate(int dir)
        {
            if (!lifted || busy) return;
            board.Rotate(axR, axC, dir);
            var g = EtoBoard.Group(axR, axC); var vs = new PieceView[4];
            for (int i = 0; i < 4; i++) vs[i] = views[g[i].r, g[i].c];
            for (int i = 0; i < 4; i++) views[g[i].r, g[i].c] = vs[(i - dir + 4) % 4];
            pivotAngle += dir * 90; sfx.Turn(dir);
        }
        void UpdatePivot()
        {
            if (!lifted) return;
            float dt = Time.deltaTime;
            var cur = pivot.rotation; var want = Quaternion.Euler(0, pivotAngle, 0);
            pivot.rotation = Quaternion.Slerp(cur, want, 1 - Mathf.Exp(-dt * 45));
            var p = pivot.position; p.y = Mathf.Lerp(p.y, 0.5f, 1 - Mathf.Exp(-dt * 36)); pivot.position = p;
            foreach (Transform ch in pivot) ch.rotation = Quaternion.identity;
        }
        void DropLift()
        {
            if (!lifted) return; lifted = false;
            var kids = new List<Transform>(); foreach (Transform ch in pivot) kids.Add(ch);
            foreach (var ch in kids) { ch.rotation = Quaternion.identity; ch.SetParent(piecesRoot, true); var v = ch.GetComponent<PieceView>(); v.held = false; }
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) if (views[r, c]) views[r, c].target = Stage.CellPos(r, c);
            pivot.position = Vector3.zero;
        }
        IEnumerator Commit()
        {
            if (!lifted || busy) yield break;
            busy = true; Touched();
            var g = EtoBoard.Group(axR, axC); bool changed = false;
            for (int i = 0; i < 4; i++) if (board.k[g[i].r, g[i].c] != origKinds[i]) changed = true;
            float snapWait = 0;
            while (Quaternion.Angle(pivot.rotation, Quaternion.Euler(0, pivotAngle, 0)) > .5f && snapWait < .16f)
            { snapWait += Time.deltaTime; yield return null; }
            pivot.rotation = Quaternion.Euler(0, pivotAngle, 0);
            foreach (Transform child in pivot) child.rotation = Quaternion.identity;
            DropLift(); sfx.Drop();
            yield return WaitSettle(0.6f);
            if (changed)
            {
                stuck = false;
                var m = board.FindMatches();
                if (m.cells.Count > 0) { yield return Resolve(m); yield break; }
            }
            busy = false;
        }

        // ---------- 消去と連鎖 ----------
        IEnumerator Resolve(EtoBoard.Match m)
        {
            int combo = 0;
            while (m.cells.Count > 0)
            {
                combo++;
                var catSet = new HashSet<int>();
                foreach (var idx in m.cells)
                {
                    int r = idx / COLS, c = idx % COLS; if (board.k[r, c] != my) continue;
                    for (int dr = -1; dr <= 1; dr++) for (int dc = -1; dc <= 1; dc++)
                            if ((dr != 0 || dc != 0) && board.Get(r + dr, c + dc) == CAT) catSet.Add((r + dr) * COLS + c + dc);
                }
                int gained = m.cells.Count * 10 * combo + catSet.Count * 50 * combo;
                score += gained; cats += catSet.Count; cleared += m.cells.Count + catSet.Count;
                bool wasReady = collection.Ready;
                foreach (var idx in m.cells) collection.Collect(board.k[idx / COLS, idx % COLS]);
                sfx.Pop(combo, m.cells.Count); if (catSet.Count > 0) sfx.Invoke(nameof(Sfx.Nya), 0.08f);
                stage.fx.shake = Mathf.Min(2.2f, 1.1f + combo*.2f); Haptics.Clear();
                Vector3 sum = Vector3.zero;
                foreach (var idx in m.cells)
                {
                    int r = idx / COLS, c = idx % COLS; var v = views[r, c]; var p = Stage.CellPos(r, c); sum += p;
                    stage.fx.Burst(p, Art.EtoColor(board.k[r, c]), 12 + combo * 3 + (m.cells.Count - 3) * 2);
                    stage.fx.Ring(p, m.cells.Count >= 5 ? 1.8f : 1.2f);
                    if (v) v.Die(); views[r, c] = null; board.k[r, c] = EMPTY;
                }
                foreach (var idx in catSet)
                {
                    int r = idx / COLS, c = idx % COLS; var v = views[r, c]; var p = Stage.CellPos(r, c);
                    stage.fx.Burst(p, Art.Gold, 20); stage.fx.Ring(p, 1.6f);
                    if (v) v.Die(); views[r, c] = null; board.k[r, c] = EMPTY;
                    ui.Float("にゃ！", stage.cam.WorldToScreenPoint(p), new Color(1, .9f, .64f), false);
                }
                var center = sum / Mathf.Max(1, m.cells.Count);
                string head = combo > 1 ? (combo < KANSUJI.Length ? KANSUJI[combo] : combo.ToString()) + "連　" : (m.cells.Count >= 5 ? "大あたり　" : "");
                ui.Float(head + "+" + gained, stage.cam.WorldToScreenPoint(center + Vector3.up * .4f), combo > 1 ? new Color(1, .9f, .64f) : new Color(.95f, .91f, .84f), combo > 2 || m.cells.Count >= 5);
                if (combo >= 3) ui.Banner(KANSUJI[Mathf.Min(combo, 10)] + "連！", "", 0.7f);
                if (!wasReady && collection.Ready) ui.Banner("十二支、集結！", "炎で横一列を一閃", 0.65f);
                yield return new WaitForSeconds(0.235f);
                Fall();
                yield return WaitSettle(1.2f);
                if (collection.Ready) yield return Rush(combo);
                m = board.FindMatches();
            }
            Touched();
            if (timeLeft <= 0) { yield return new WaitForSeconds(0.4f); busy = false; EndGame(); yield break; }
            stuck = !board.HasMoves();
            if (stuck && rescues <= 0) { ui.Banner("シャッフル", "", 0.8f); yield return DoShuffle(); stuck = false; }
            busy = false;
        }

        void Fall()
        {
            var falls = board.Gravity();
            var nv = new PieceView[ROWS, COLS];
            foreach (var f in falls)
            {
                if (!f.spawned) { nv[f.toR, f.c] = views[f.fromR, f.c]; continue; }
                var v = GetView(); v.SetKind(f.kind); v.held = false; v.lift = 0; v.glow = 0;
                v.Place(Stage.CellPos(f.fromR, f.c) + new Vector3(0, 1.1f, 0));
                nv[f.toR, f.c] = v;
            }
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) { views[r, c] = nv[r, c]; if (nv[r, c]) nv[r, c].target = Stage.CellPos(r, c); }
        }

        IEnumerator WaitSettle(float cap)
        {
            float t = 0;
            while (t < cap)
            {
                bool all = true;
                for (int r = 0; r < ROWS && all; r++) for (int c = 0; c < COLS; c++) { var v = views[r, c]; if (v && !v.Settled) { all = false; break; } }
                if (all) yield break;
                t += Time.deltaTime; yield return null;
            }
        }

        // ---------- 新ギミック：十二支ラッシュ ----------
        IEnumerator Rush(int combo)
        {
            // 盤上に一番多い干支の神紋が、その干支が一番多い横一列を駆け抜ける
            int bestK = 0, bestN = -1;
            for (int e = 0; e < 12; e++) { int n = board.CountKind(e); if (n > bestN) { bestN = n; bestK = e; } }
            int row = 0, rowN = -1;
            for (int r = 0; r < ROWS; r++) { int n = 0; for (int c = 0; c < COLS; c++) if (board.k[r, c] == bestK) n++; if (n > rowN || (n == rowN && Mathf.Abs(r - 5.5f) < Mathf.Abs(row - 5.5f))) { rowN = n; row = r; } }
            ui.Banner("十二支ラッシュ！", "十二の灯火が、炎の一閃に", 1.0f);
            sfx.RushHit();
            sfx.Fire();
            stage.fx.RowFlash(Stage.CellPos(row, 0).z); Haptics.Clear();
            ui.RushFlash();
            Time.timeScale = 0.6f;
            float z = Stage.CellPos(row, 0).z;
            float x0 = -Stage.W / 2f - 1.6f, x1 = Stage.W / 2f + 1.6f, dur = 0.48f, t = 0;
            int got = 0, catGot = 0; var done = new bool[COLS];
            while (t < dur)
            {
                if (state == State.Paused) { yield return null; continue; }
                t += Time.unscaledDeltaTime; float p = Mathf.Clamp01(t / dur);
                float x = Mathf.Lerp(x0, x1, p);

                for (int c = 0; c < COLS; c++)
                {
                    if (done[c] || Stage.CellPos(row, c).x > x) continue;
                    done[c] = true; var v = views[row, c]; int k = board.k[row, c];
                    if (k == EMPTY) continue;
                    if (k == CAT) catGot++; else got++;
                    var pos = Stage.CellPos(row, c);
                    stage.fx.Burst(pos, k == CAT ? Art.Gold : Art.EtoColor(k), 22); stage.fx.Ring(pos, 1.6f);
                    if (v) v.Die(); views[row, c] = null; board.k[row, c] = EMPTY;
                    sfx.Cinder(c); stage.fx.shake = 1.8f;
                }
                yield return null;
            }
            Time.timeScale = 1;
            int gained = (got * 10 + catGot * 50) * 2 * Mathf.Max(1, combo);
            score += gained; cleared += got + catGot; cats += catGot; collection.Reset();
            ui.Float("ラッシュ +" + gained, stage.cam.WorldToScreenPoint(new Vector3(0, .5f, z)), Art.Gold, true);
            sfx.Kira();
            Fall();
            yield return WaitSettle(1.2f);
        }

        // ---------- 猫けし・シャッフル ----------
        IEnumerator Rescue()
        {
            if (busy || !stuck || rescues <= 0 || timeLeft <= 0) yield break;
            var catIdx = new List<int>();
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) if (board.k[r, c] == CAT) catIdx.Add(r * COLS + c);
            busy = true;
            if (catIdx.Count == 0) { yield return DoShuffle(); stuck = false; busy = false; yield break; }
            rescues--; stuck = false;
            int gained = catIdx.Count * 50; score += gained; cats += catIdx.Count; cleared += catIdx.Count;
            sfx.Pop(1, catIdx.Count); sfx.Invoke(nameof(Sfx.Nya), 0.08f); stage.fx.shake = Mathf.Min(9, 2.6f + catIdx.Count * .9f);
            foreach (var idx in catIdx)
            {
                int r = idx / COLS, c = idx % COLS; var p = Stage.CellPos(r, c);
                stage.fx.Burst(p, Art.Gold, 18); stage.fx.Ring(p, 1.5f);
                if (views[r, c]) views[r, c].Die(); views[r, c] = null; board.k[r, c] = EMPTY;
            }
            ui.Banner("猫けし", "+" + gained, 0.9f);
            yield return new WaitForSeconds(0.235f);
            Fall(); yield return WaitSettle(1.2f);
            var m = board.FindMatches();
            if (m.cells.Count > 0) { yield return Resolve(m); yield break; }
            stuck = !board.HasMoves(); busy = false;
        }
        IEnumerator DoShuffle()
        {
            board.Shuffle();
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) { var v = views[r, c]; if (v) { v.SetKind(board.k[r, c]); v.transform.position += Vector3.up * 0.8f; } }
            sfx.Lift();
            yield return WaitSettle(0.8f);
        }
    }
}
