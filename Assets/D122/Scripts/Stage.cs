// 舞台：夜の和室。漆の盤・畳・石灯籠・月明かり・ポストエフェクト・カメラ合わせ
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace D122
{
    public class Stage : MonoBehaviour
    {
        public Camera cam;
        public Rect viewRect = new Rect(0, 0.13f, 1, 0.745f); // 盤を収める画面の範囲（正規化）
        readonly List<Light> lanternLights = new List<Light>();
        readonly List<float> lanternBase = new List<float>();
        Vector3 camBase; Quaternion camRot;
        Transform seasonalBackdrop;
        float lastAspect, lastRectKey;
        public Fx fx;

        public const float W = EtoBoard.COLS, H = EtoBoard.ROWS;
        public static Vector3 CellPos(int r, int c) => new Vector3(c - (W - 1) / 2f, 0, (H - 1) / 2f - r);
        public static Vector3 CornerPos(int R, int C) => new Vector3(C - W / 2f, 0, H / 2f - R);

        public void Build()
        {
            // --- カメラ ---
            var cg = new GameObject("Main Camera"); cg.tag = "MainCamera"; cam = cg.AddComponent<Camera>();
            cam.allowMSAA=true; cam.orthographic = true; cam.fieldOfView = 30; cam.nearClipPlane = 0.3f; cam.farClipPlane = 120; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.015f, 0.03f);
            cg.AddComponent<AudioListener>();
            var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // --- 光 ---
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.22f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.13f, 0.08f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.03f, 0.02f);
            RenderSettings.fog = false; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.03f, 0.02f, 0.04f); RenderSettings.fogStartDistance = 26; RenderSettings.fogEndDistance = 60;
            var moon = new GameObject("月明かり").AddComponent<Light>(); moon.type = LightType.Directional; moon.color = new Color(0.72f, 0.80f, 1.0f); moon.intensity = 0.55f;
            moon.transform.rotation = Quaternion.Euler(58, -35, 0); moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.55f;
            var key = new GameObject("行灯").AddComponent<Light>(); key.type = LightType.Spot; key.color = new Color(1f, 0.80f, 0.55f); key.intensity = 38; key.range = 30; key.spotAngle = 70; key.innerSpotAngle = 35;
            key.transform.position = new Vector3(-3.5f, 11, -5); key.transform.LookAt(new Vector3(0, 0, 0.5f)); key.shadows = LightShadows.Soft;

            // --- 漆の盤 ---
            var board = Box("漆の盤", new Vector3(0, -0.22f, 0), new Vector3(W + 0.28f, 0.44f, H + 0.28f), Art.Lit(new Color(0.13f, 0.03f, 0.02f), 0.9f));
            var top = new GameObject("盤面"); top.transform.position = new Vector3(0, 0.002f, 0);
            top.AddComponent<MeshFilter>().sharedMesh = Plane(W, H);
            top.AddComponent<MeshRenderer>().sharedMaterial = Art.Lit(Color.white, 0.86f, 0f, Art.BoardTex(EtoBoard.COLS, EtoBoard.ROWS));
            var gold = Art.Lit(Art.Gold, 0.85f, 1f);
            float fw = 0.075f;
            Box("金縁上", new Vector3(0, 0.03f, H / 2f + 0.085f), new Vector3(W + 0.28f, 0.08f, fw), gold);
            Box("金縁下", new Vector3(0, 0.03f, -H / 2f - 0.085f), new Vector3(W + 0.28f, 0.08f, fw), gold);
            Box("金縁左", new Vector3(-W / 2f - 0.085f, 0.03f, 0), new Vector3(fw, 0.08f, H + 0.28f), gold);
            Box("金縁右", new Vector3(W / 2f + 0.085f, 0.03f, 0), new Vector3(fw, 0.08f, H + 0.28f), gold);
            // 盤の脚（猫足）
            var leg = Art.Lit(new Color(0.11f, 0.025f, 0.02f), 0.85f);
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
                    Box("脚", new Vector3(sx * (W / 2f - 0.2f), -0.75f, sz * (H / 2f - 0.3f)), new Vector3(0.7f, 0.7f, 0.7f), leg);

            // 朱漆と四季の絵巻。盤の後ろだけに置き、入力の対象にはしない。
            var backdrop=new GameObject("朱の四季・背景");seasonalBackdrop=backdrop.transform;
            backdrop.AddComponent<MeshFilter>().sharedMesh=Plane(2,2);
            var backdropRenderer=backdrop.AddComponent<MeshRenderer>();
            backdropRenderer.sharedMaterial=Art.Unlit(Color.white,Resources.Load<Texture2D>("Backgrounds/vermilion-seasons"));
            backdropRenderer.shadowCastingMode=ShadowCastingMode.Off;backdropRenderer.receiveShadows=false;

            // --- 石灯籠 ---
            var stone = Art.Lit(new Color(0.42f, 0.40f, 0.38f), 0.25f);
            var paper = Art.Lit(new Color(1f, 0.85f, 0.6f), 0.1f, 0, null, new Color(2.6f, 1.6f, 0.6f));
            Vector3[] lp = { new Vector3(-7.2f, -1.1f, 4.5f), new Vector3(7.2f, -1.1f, 4.5f), new Vector3(-7.2f, -1.1f, -4.5f), new Vector3(7.2f, -1.1f, -4.5f), new Vector3(-6f, -1.1f, 10.5f), new Vector3(6f, -1.1f, 10.5f) };
            foreach (var p in lp) Lantern(p, stone, paper);

            // --- 映り込み（漆の照り用。起動時に1回だけ撮る） ---
            var probeGo = new GameObject("映り込み"); probeGo.transform.position = new Vector3(0, 1.2f, 0);
            var probe = probeGo.AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(40, 20, 40); probe.resolution = 128; probe.intensity = 1.2f; probe.clearFlags = ReflectionProbeClearFlags.SolidColor; probe.backgroundColor = new Color(0.05f, 0.05f, 0.09f);
            probe.RenderProbe();

            // --- ポストエフェクト ---
            var vg = new GameObject("Post"); var vol = vg.AddComponent<Volume>(); vol.isGlobal = true;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = prof.Add<Bloom>(true); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.9f); bloom.scatter.Override(0.68f); bloom.tint.Override(new Color(1f, 0.86f, 0.62f));
            var tone = prof.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.18f); vig.smoothness.Override(0.5f); vig.color.Override(new Color(0.05f, 0.01f, 0.02f));
            var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.35f); ca.contrast.Override(12f); ca.saturation.Override(8f);
            var wb = prof.Add<WhiteBalance>(true); wb.temperature.Override(8f);
            vol.profile = prof;

            fx = new GameObject("Fx").AddComponent<Fx>();
            Fit(true);
        }

        void Lantern(Vector3 p, Material stone, Material paper)
        {
            var root = new GameObject("石灯籠").transform; root.position = p;
            Cyl(root, new Vector3(0, 0.15f, 0), new Vector3(1.2f, 0.15f, 1.2f), stone);
            Cyl(root, new Vector3(0, 1.0f, 0), new Vector3(0.38f, 0.75f, 0.38f), stone);
            Cyl(root, new Vector3(0, 1.85f, 0), new Vector3(1.0f, 0.12f, 1.0f), stone);
            var fire = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(fire.GetComponent<Collider>());
            fire.transform.SetParent(root, false); fire.transform.localPosition = new Vector3(0, 2.35f, 0); fire.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            fire.GetComponent<MeshRenderer>().sharedMaterial = paper;
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(roof.GetComponent<Collider>());
            roof.transform.SetParent(root, false); roof.transform.localPosition = new Vector3(0, 2.9f, 0); roof.transform.localScale = new Vector3(1.6f, 0.14f, 1.6f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = stone;
            Cyl(root, new Vector3(0, 3.15f, 0), new Vector3(0.35f, 0.18f, 0.35f), stone);
            var l = new GameObject("灯").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0, 2.35f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.28f); l.range = 9; l.intensity = 7; l.shadows = LightShadows.None;
            lanternLights.Add(l); lanternBase.Add(Random.value * 10);
        }
        static void Cyl(Transform p, Vector3 pos, Vector3 s, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = s; g.GetComponent<MeshRenderer>().sharedMaterial = m;
        }
        static GameObject Box(string n, Vector3 pos, Vector3 s, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; Destroy(g.GetComponent<Collider>());
            g.transform.position = pos; g.transform.localScale = s; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g;
        }
        static Mesh Plane(float w, float h)
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-w / 2, 0, -h / 2), new Vector3(w / 2, 0, -h / 2), new Vector3(w / 2, 0, h / 2), new Vector3(-w / 2, 0, h / 2) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        /// 盤（金縁込み）が viewRect の中に収まるようにカメラの距離と向きを決める
        public void Fit(bool force = false)
        {
            float aspect = (float)cam.pixelWidth / Mathf.Max(1, cam.pixelHeight);
            float key = viewRect.y * 7 + viewRect.height * 13 + viewRect.x;
            if (!force && Mathf.Approximately(aspect, lastAspect) && Mathf.Approximately(key, lastRectKey)) return;
            lastAspect = aspect; lastRectKey = key;
            cam.rect = new Rect(0, 0, 1, 1);
            const float tilt = 18f; // 真上から少し手前に倒す（駒の厚みが見える）
            var dir = Quaternion.Euler(-tilt, 0, 0) * Vector3.up; // 盤中心からカメラへの向き
            camRot = Quaternion.LookRotation(-dir, Vector3.forward);
            cam.transform.rotation = camRot;
            // 等角投影で奥の列のタッチ対象も同じ幅にする。18度の傾きと実メッシュの厚みは維持。
            float hw = W / 2f + .15f, hh = (H / 2f + .15f) * Mathf.Cos(tilt * Mathf.Deg2Rad);
            float availableWidth = Mathf.Max(.2f, viewRect.width - .018f);
            float availableHeight = Mathf.Max(.2f, viewRect.height - .006f);
            cam.orthographicSize = Mathf.Max(hw / (aspect * availableWidth), hh / availableHeight);
            float centerOffset = viewRect.center.y - .5f;
            var focus = new Vector3(0,0,-centerOffset * 2 * cam.orthographicSize / Mathf.Cos(tilt * Mathf.Deg2Rad));
            cam.transform.position = focus + dir * 28;
            camBase = cam.transform.position;
            if(seasonalBackdrop){
                seasonalBackdrop.position=camBase+cam.transform.forward*40;
                seasonalBackdrop.rotation=camRot*Quaternion.Euler(-90,0,0);
                // 伸縮を避け、画面全体を余白なしで覆う（横端だけをトリミング）。
                const float textureAspect=2f/3f;
                float halfHeight=Mathf.Max(cam.orthographicSize,cam.orthographicSize*aspect/textureAspect);
                seasonalBackdrop.localScale=new Vector3(halfHeight*textureAspect,1,halfHeight);
            }
        }

        void LateUpdate()
        {
            if (!cam) return;
            Fit();
            float t = Time.unscaledTime;
            for (int i = 0; i < lanternLights.Count; i++)
                lanternLights[i].intensity = 6.2f + 1.4f * Mathf.PerlinNoise(t * 2.2f, lanternBase[i]) + 0.4f * Mathf.Sin(t * 13 + lanternBase[i]);
            var s = fx ? fx.shake : 0;
            cam.transform.position = camBase + (s > 0 ? (Vector3)(Random.insideUnitCircle * s * 0.012f) : Vector3.zero);
        }

        /// 画面座標 → 盤上の連続座標（列c,行r）。盤面の高さ y=PieceTop で交差させる
        public bool ScreenToBoard(Vector2 sp, out float col, out float row)
        {
            var ray = cam.ScreenPointToRay(sp); col = row = 0;
            var pl = new UnityEngine.Plane(Vector3.up, new Vector3(0, Art.PieceTop, 0));
            if (!pl.Raycast(ray, out var dist)) return false;
            var p = ray.GetPoint(dist);
            col = p.x + W / 2f; row = H / 2f - p.z; // 0..W, 0..H（マスの左上が整数）
            return true;
        }
    }
}
