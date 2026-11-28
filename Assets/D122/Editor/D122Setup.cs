// メニュー Day122/… ：組み直す（素材・シーン）／駒をプレハブに保存／自動テスト／撮影／デモ操作／WebGLビルド
using System; using System.IO; using System.Text;
using UnityEditor; using UnityEditor.Build.Reporting; using UnityEditor.SceneManagement;
using UnityEngine; using UnityEngine.Rendering;

namespace D122.EditorTools
{
    public static class D122Setup
    {
        const string MatDir = "Assets/D122/Resources/D122Mats", PrefabDir = "Assets/D122/Resources/D122Prefabs", GenDir = "Assets/D122/Generated", Scene = "Assets/Scenes/D122_Main.unity";

        [MenuItem("Day122/組み直す（素材とシーン）")]
        public static void Rebuild()
        {
            try
            {
                Dir(MatDir); Dir(PrefabDir); Dir(GenDir); Dir("Assets/Scenes");
                // URP を有効化（Settings/D122_URP）
                var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/D122_URP.asset");
                if (urp) { GraphicsSettings.defaultRenderPipeline = urp; for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; } }
                // ビルドで消されないよう、使うシェーダーをマテリアルとして Resources に置く
                Mat("D122_Lit", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", .8f); });
                Mat("D122_LitEmis", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white); m.SetFloat("_Cull", 0); });
                Mat("D122_Unlit", "Universal Render Pipeline/Unlit", m => { });
                Mat("D122_PartAdd", "Universal Render Pipeline/Particles/Unlit", m => Transparent(m, true));
                Mat("D122_PartAlpha", "Universal Render Pipeline/Particles/Unlit", m => Transparent(m, false));
                // シーン：EtoGame を1つ置くだけ（舞台・UIは実行時に組む）
                var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("EtoGame").AddComponent<EtoGame>();
                EditorSceneManager.SaveScene(sc, Scene);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
                PlayerSettings.productName = "122 えとけし３";
                AssetDatabase.SaveAssets();
                Log("[D122] 組み直し完了 URP=" + (urp ? urp.name : "なし"));
            }
            catch (Exception e) { File.WriteAllText("Temp/d122_error.txt", e.ToString()); Debug.LogError("[D122] " + e); }
        }
        static void Transparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0); m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
        }
        static void Mat(string name, string shader, Action<Material> f)
        {
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            var s = Shader.Find(shader); if (!s) throw new Exception("shader not found: " + shader);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); }
            m.shader = s; f(m); EditorUtility.SetDirty(m);
        }
        static void Dir(string p) { if (!AssetDatabase.IsValidFolder(p)) { var parent = Path.GetDirectoryName(p).Replace('\\', '/'); Dir(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(p)); } }
        static void Log(string s) { Debug.Log(s); File.AppendAllText("Temp/d122_console.txt", DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); }

        [MenuItem("Day122/駒をプレハブに保存")]
        public static void SavePiecePrefab()
        {
            Dir(PrefabDir); Dir(GenDir);
            var pv = PieceView.Build(null);
            var go = pv.gameObject; go.name = "Piece";
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                string mp = GenDir + "/D122_" + mf.gameObject.name + ".asset";
                var mesh = UnityEngine.Object.Instantiate(mf.sharedMesh); AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp); mf.sharedMesh = mesh;
                var mr = mf.GetComponent<MeshRenderer>();
                string matp = GenDir + "/D122_" + mf.gameObject.name + ".mat";
                var mat = new Material(mr.sharedMaterial); AssetDatabase.DeleteAsset(matp); AssetDatabase.CreateAsset(mat, matp); mr.sharedMaterial = mat;
            }
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Piece.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            Log("[D122] 駒のプレハブを保存: " + PrefabDir + "/Piece.prefab");
        }

        // ---------- 自動テスト（盤ロジックが2と同じか） ----------
        [MenuItem("Day122/自動テスト")]
        public static void Test()
        {
            var sb = new StringBuilder(); int fail = 0;
            void Ok(bool c, string n) { sb.AppendLine((c ? "OK   " : "FAIL ") + n); if (!c) fail++; }
            Ok(EtoBoard.Trio(3, 3, 3), "同じ干支3つ");
            Ok(EtoBoard.Trio(0, 1, 2), "十二支の順（子丑寅）");
            Ok(EtoBoard.Trio(2, 1, 0), "逆順（寅丑子）");
            Ok(EtoBoard.Trio(11, 0, 1), "一周（亥子丑）");
            Ok(EtoBoard.Trio(0, 11, 10), "逆順一周（子亥戌）");
            Ok(!EtoBoard.Trio(0, 2, 4), "飛びは消えない");
            Ok(!EtoBoard.Trio(-1, -1, -1), "猫3つは消えない");
            Ok(EtoBoard.IsSeqTrio(4, 5, 6) && !EtoBoard.IsSeqTrio(4, 4, 4), "順消しの判定（ラッシュ用）");
            int boards = 30, all12 = 0, noMatch = 0, moves = 0;
            for (int s = 1; s <= boards; s++)
            {
                var b = new EtoBoard(s); b.Make();
                bool ok12 = true; for (int e = 0; e < 12; e++) if (b.CountKind(e) == 0) ok12 = false;
                if (ok12) all12++; if (b.FindMatches().cells.Count == 0) noMatch++; if (b.HasMoves()) moves++;
            }
            Ok(all12 == boards, $"開始盤に12種すべて ({all12}/{boards})");
            Ok(noMatch == boards, $"開始盤にそろいが無い ({noMatch}/{boards})");
            Ok(moves == boards, $"開始盤に手がある ({moves}/{boards})");
            {
                var b = new EtoBoard(7); b.Make(); var before = (int[,])b.k.Clone();
                for (int i = 0; i < 4; i++) b.Rotate(5, 4, +1); bool same = true;
                for (int r = 0; r < 12; r++) for (int c = 0; c < 8; c++) if (b.k[r, c] != before[r, c]) same = false;
                Ok(same, "4回まわすと元に戻る");
                int tl = b.k[4, 3]; b.Rotate(5, 4, +1); Ok(b.k[4, 4] == tl, "時計回り：左上→右上");
            }
            {
                var b = new EtoBoard(9); b.Make();
                for (int c = 0; c < 8; c++) b.k[11, c] = EtoBoard.EMPTY; b.k[3, 2] = EtoBoard.EMPTY;
                var f = b.Gravity(); bool full = true; for (int r = 0; r < 12; r++) for (int c = 0; c < 8; c++) if (b.k[r, c] == EtoBoard.EMPTY) full = false;
                Ok(full, "落下と補充で空きが無くなる（" + f.Count + "手）");
            }
            {
                var b = new EtoBoard(11); b.Make();
                for (int r = 0; r < 12; r++) for (int c = 0; c < 8; c++) b.k[r, c] = EtoBoard.CAT;
                b.k[0, 0] = 0; b.k[1, 1] = 1; b.k[2, 2] = 2; b.k[5, 5] = 7; b.k[5, 6] = 7; b.k[5, 7] = 7;
                var m = b.FindMatches(); Ok(m.cells.Count == 6 && m.seqCells.Count == 3, "斜めの順＋横の同種を検出（順は3マス）");
            }
            {
                var collection = new RushCollection();
                Ok(collection.Collect(0) && !collection.Collect(0) && collection.Count == 1, "同じ干支は二重加算しない");
                Ok(!collection.Collect(-1) && !collection.Collect(12) && collection.Count == 1, "猫と範囲外は収集しない");
                for (int k = 1; k < 11; k++) collection.Collect(k);
                Ok(collection.Count == 11 && !collection.Ready, "11種類では炎が発動しない");
                collection.Collect(11); Ok(collection.Ready && collection.Count == 12, "異なる12種類で発動");
                collection.Reset(); Ok(collection.Count == 0 && !collection.Has(0) && !collection.Ready, "発動後・再開時にリセット");
                bool images = true;
                for (int k = -1; k < 12; k++) if (!Art.Face(k) || !Art.Animal(k)) images = false;
                Ok(images, "干支12種類と猫のイラスト全13組を読み込める");
            }
            {
                Ok(!TouchGesture.SwapDirection(new Vector2(.1f,.1f), out _, out _), "指の小さな揺れは入替にしない");
                bool eight = true;
                for (int r=-1;r<=1;r++) for (int c=-1;c<=1;c++)
                {
                    if (r==0 && c==0) continue;
                    if (!TouchGesture.SwapDirection(new Vector2(c,r),out int dr,out int dc) || dr!=r || dc!=c) eight=false;
                }
                Ok(eight, "スワイプ8方向を正しく分類");
                Ok(TouchGesture.Corner(new Vector2(4.1f,6.05f),out int R,out int C) && R==6 && C==4, "交点をタッチして回す");
                Ok(!TouchGesture.Corner(new Vector2(.01f,1),out _,out _) && !TouchGesture.Corner(new Vector2(8,1),out _,out _), "盤外の交点では回さない");
                Ok(TouchGesture.QuarterTurns(30)==0 && TouchGesture.QuarterTurns(70)==1 && TouchGesture.QuarterTurns(-70)==-1, "回転の吸着と正逆方向");
                Ok(Mathf.Abs(TouchGesture.ArcDelta(Vector2.right,Vector2.up)-90)<.01f && Mathf.Abs(TouchGesture.ArcDelta(Vector2.right,Vector2.down)+90)<.01f, "弧の方向を判定");
                Ok(TouchGesture.ArcDelta(Vector2.zero,Vector2.right)==0, "交点中心の微動で角度が暴れない");
                Ok(Mathf.Abs(TouchGesture.ArcDelta(new Vector2(-1,.01f),new Vector2(-1,-.01f)))<2, "角度の180度境界を跨いでも飛ばない");
            }
            string res = (fail == 0 ? "ALL PASS" : "FAIL " + fail) + "\n" + sb;
            File.WriteAllText("Temp/d122_test.txt", res); Log("[D122] 自動テスト " + (fail == 0 ? "ALL PASS" : "FAIL " + fail));
        }

        // ---------- Play中の確認 ----------
        [MenuItem("Day122/撮影（Play中）")]
        public static void Shot()
        {
            Dir("Assets"); string p = Path.GetFullPath("../Shots/shot_" + DateTime.Now.ToString("HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(p); Log("[D122] 撮影 " + p);
        }
        [MenuItem("Day122/デモ：はじめる")] public static void DemoStart() { if (EtoGame.I) EtoGame.I.DebugStart(); }
        [MenuItem("Day122/デモ：1手指す")] public static void DemoMove() { if (EtoGame.I) Log("[D122] 1手 " + EtoGame.I.DebugMove()); }
        [MenuItem("Day122/デモ：ラッシュ満タン")] public static void DemoRush() { if (EtoGame.I) EtoGame.I.DebugFillRush(); }
        [MenuItem("Day122/デモ：4つ浮かせる")] public static void DemoLift() { if (EtoGame.I) EtoGame.I.DebugLift(); }

        // ---------- Web書き出し ----------
        [MenuItem("Day122/WebGLビルド")]
        public static void Build()
        {
            string id = "d122-" + DateTime.Now.ToString("yyyyMMdd-HHmm");
            PlayerSettings.productName = "122 えとけし３";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = false;
            var scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            string outDir = Path.GetFullPath("../Builds/Web");
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = outDir, target = BuildTarget.WebGL, options = BuildOptions.None });
            var s = rep.summary;
            if (s.result == BuildResult.Succeeded) PatchIndex(Path.Combine(outDir, "index.html"));
            File.WriteAllText("Temp/d122_build_result.txt", $"{s.result}\nid={id}\nerrors={s.totalErrors}\nsize={s.totalSize}\ntime={s.totalTime}\n");
            Log("[D122] WebGL build " + s.result + " " + id);
        }
        static void PatchIndex(string path)
        {
            var h = File.ReadAllText(path);
            h = System.Text.RegularExpressions.Regex.Replace(h, "<title>.*?</title>", "<title>122 えとけし３</title>\n    <meta name=\"apple-mobile-web-app-capable\" content=\"yes\">\n    <style>html,body{margin:0;height:100%;overflow:hidden;background:#140806;-webkit-touch-callout:none;-webkit-user-select:none;user-select:none;touch-action:none}#unity-container.d122{position:fixed;inset:0;width:100%;height:100%;transform:none;left:0;top:0}#unity-canvas.d122{width:100%!important;height:100%!important}#unity-footer{display:none}</style>");
            h = h.Replace("// config.devicePixelRatio = 1;", "config.devicePixelRatio = Math.min(window.devicePixelRatio || 1, 2);");
            h = h.Replace("canvas.style.width = \"960px\";\n        canvas.style.height = \"600px\";", "document.querySelector(\"#unity-container\").className = \"d122\";\n        canvas.className = \"d122\";");
            File.WriteAllText(path, h);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(path), ".nojekyll"), "");
        }
    }

    [InitializeOnLoad]
    static class D122ConsoleLog
    {
        static D122ConsoleLog() { Application.logMessageReceivedThreaded -= On; Application.logMessageReceivedThreaded += On; }
        static void On(string msg, string stack, LogType type)
        {
            if (type == LogType.Log && !msg.StartsWith("[D122]")) return;
            try { File.AppendAllText("Temp/d122_console.txt", $"{DateTime.Now:HH:mm:ss} {type}: {msg}\n{(type == LogType.Log ? "" : stack)}\n"); } catch { }
        }
    }
}
