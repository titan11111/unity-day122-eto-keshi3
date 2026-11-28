// 駒1枚の見た目と動き（漆塗りの木駒＋金の縁＋顔）
using UnityEngine;

namespace D122
{
    public class PieceView : MonoBehaviour
    {
        public int kind;
        public Vector3 target;
        public bool dying, held;
        public float lift;          // 浮かせる高さ（回転用）
        public float glow;          // 0..1 光らせる（ヒント・自分の干支・猫）
        float vz, age, squash, spin;
        public bool touching;
        public Vector3 dragOffset;
        bool sliding;
        float slideTime, touchScale;
        Vector3 slideFrom;
        public void SlideTo(Vector3 position)
        {
            target = position; slideFrom = transform.position; slideTime = 0; sliding = true; vz = 0;
        }
        public void ReleaseTouch() { touching = false; dragOffset = Vector3.zero; lift = 0; }

        MeshRenderer face, body, rim, statusFrame, selectionFrame;
        static Material frameMaterial;
        bool nearOwn;
        public bool HasSelectionFrame=>selectionFrame && selectionFrame.enabled;
        public Color StatusFrameColor {get;private set;}
        public void SetFrames(bool selected,bool own,bool catReady){
            nearOwn=catReady;
            if(!statusFrame){
                if(!frameMaterial)frameMaterial=Art.Unlit(Color.white);
                statusFrame=Part(visual,"状態枠",Art.StatusFrame,frameMaterial,new Vector3(0,Art.PieceTop+.018f,0),false);
                selectionFrame=Part(visual,"選択枠",Art.SelectionFrame,frameMaterial,new Vector3(0,Art.PieceTop+.022f,0),false);
            }
            statusFrame.enabled=kind==EtoBoard.CAT || own;
            selectionFrame.enabled=selected;
            StatusFrameColor=kind==EtoBoard.CAT ? (catReady?new Color(1f,.82f,.25f):new Color(.95f,.23f,.14f)) : Art.Gold;
            mpb.Clear();mpb.SetColor("_BaseColor",StatusFrameColor);statusFrame.SetPropertyBlock(mpb);
            mpb.Clear();mpb.SetColor("_BaseColor",new Color(1f,.96f,.81f));selectionFrame.SetPropertyBlock(mpb);
        }
        MaterialPropertyBlock mpb;
        Transform visual;
        static Material bodyMat, rimMat;
        static readonly System.Collections.Generic.Dictionary<int, Material> faceMats = new System.Collections.Generic.Dictionary<int, Material>();

        static GameObject prefab; static bool prefabChecked;
        /// 駒の型。Resources/D122Prefabs/Piece.prefab があればそれを量産し、無ければコードで組む
        public static PieceView Create(Transform parent)
        {
            if (!prefabChecked) { prefab = Resources.Load<GameObject>("D122Prefabs/Piece"); prefabChecked = true; }
            if (prefab)
            {
                var go = Instantiate(prefab, parent, false); go.name = "piece";
                var p = go.GetComponent<PieceView>() ?? go.AddComponent<PieceView>();
                p.visual = go.transform.Find("v");
                p.body = p.visual.Find("body").GetComponent<MeshRenderer>();
                p.rim = p.visual.Find("rim").GetComponent<MeshRenderer>();
                p.face = p.visual.Find("face").GetComponent<MeshRenderer>();
                p.mpb = new MaterialPropertyBlock();
                return p;
            }
            return Build(parent);
        }
        /// コードで駒を組む（エディタの「駒をプレハブに保存」もこれを使う）
        public static PieceView Build(Transform parent)
        {
            if (!bodyMat) { bodyMat = Art.Lit(new Color(0.20f, 0.045f, 0.03f), 0.88f, 0f); rimMat = Art.Lit(Art.Gold, .58f, .35f); }
            var g = new GameObject("piece"); g.transform.SetParent(parent, false);
            var pv = g.AddComponent<PieceView>();
            pv.visual = new GameObject("v").transform; pv.visual.SetParent(g.transform, false);
            pv.body = Part(pv.visual, "body", Art.PieceBody, bodyMat, Vector3.zero, true);
            pv.rim = Part(pv.visual, "rim", Art.PieceRim, rimMat, new Vector3(0, Art.PieceTop - .116f, 0), false);
            pv.face = Part(pv.visual, "face", Art.PieceFace, bodyMat, new Vector3(0, Art.PieceTop + 0.002f, 0), false);
            pv.mpb = new MaterialPropertyBlock();
            return pv;
        }
        static MeshRenderer Part(Transform p, string n, Mesh m, Material mat, Vector3 pos, bool shadow)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        public void SetKind(int k)
        {
            kind = k;
            if (!faceMats.TryGetValue(k, out var m)) { m = Art.BallFace(Art.Face(k)); faceMats[k] = m; }
            face.sharedMaterial = m;
            body.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", Color.Lerp(Art.EtoColor(k), Art.Ink, .38f)); body.SetPropertyBlock(mpb);
            lastGlow = -1;
            gameObject.name = k < 0 ? "猫" : Art.Kanji[k];
        }

        public void Place(Vector3 pos) { target = pos; transform.position = pos; vz = 0; dying = false; age = 0; sliding = touching = false; dragOffset = Vector3.zero; touchScale = 0; visual.localScale = Vector3.one; visual.localRotation = Quaternion.identity; gameObject.SetActive(true); }

        public bool Settled => dying || held || (!sliding && (transform.position - target).sqrMagnitude < 0.0004f && Mathf.Abs(vz) < 0.01f);

        public void Die() { dying = true; age = 0; spin = Random.Range(-1f, 1f) * 540; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dying)
            {
                age += dt;
                float p = age / 0.26f;
                float s = p < .35f ? Mathf.Lerp(1, 1.25f, p / .35f) : Mathf.Lerp(1.25f, 0, (p - .35f) / .65f);
                visual.localScale = Vector3.one * Mathf.Max(0, s);
                visual.localRotation = Quaternion.Euler(0, spin * age, 0);
                transform.position += Vector3.up * dt * 1.2f;
                if (p >= 1) gameObject.SetActive(false);
                ApplyGlow(1.6f);
                return;
            }
            if (!held && sliding)
            {
                slideTime += dt; float p = Mathf.Clamp01(slideTime / .14f);
                float ease = 1 - Mathf.Pow(1-p, 3);
                transform.position = Vector3.Lerp(slideFrom, target, ease) + Vector3.up * (.09f * Mathf.Sin(p*Mathf.PI));
                if (p >= 1) { sliding = false; transform.position = target; }
            }
            else if (!held)
            {
                var desired = target + dragOffset;
                var pos = transform.position;
                // 盤の上を「下（-z）」へ落ちる：重力で加速、着地で少し潰れる
                if (!touching && desired.z < pos.z - 0.001f)
                {
                    vz = Mathf.Min(vz + 55f * dt, 26f);
                    pos.z = Mathf.Max(desired.z, pos.z - vz * dt);
                    if (pos.z <= desired.z + 0.0001f) { squash = Mathf.Clamp01(vz / 18f); vz = 0; }
                }
                else { vz = 0; pos.z = Mathf.Lerp(pos.z, desired.z, 1 - Mathf.Exp(-dt * 42)); }
                pos.x = Mathf.Lerp(pos.x, desired.x, 1 - Mathf.Exp(-dt * 42));
                float ty = desired.y + lift;
                pos.y = Mathf.Lerp(pos.y, ty, 1 - Mathf.Exp(-dt * 42));
                transform.position = pos;
            }
            squash = Mathf.MoveTowards(squash, 0, dt * 5);
            float sq = Mathf.Sin(squash * Mathf.PI) * 0.18f;
            touchScale = Mathf.Lerp(touchScale, touching || held ? .07f : 0, 1 - Mathf.Exp(-dt * 30));
            visual.localScale = new Vector3(1 + sq + touchScale, 1 - sq * 1.4f, 1 + sq + touchScale);
            var motion=target-slideFrom;
            var axis=Vector3.Cross(Vector3.up,motion).normalized;
            float rollAngle=sliding ? Mathf.Sin(Mathf.Clamp01(slideTime/.14f)*Mathf.PI)*11f : 0;
            visual.localRotation=Quaternion.AngleAxis(rollAngle,axis);
            ApplyGlow(glow);
        }

        float lastGlow = -1;
        void ApplyGlow(float g)
        {
            if (Mathf.Abs(g - lastGlow) < 0.01f) return; lastGlow = g;

            rim.GetPropertyBlock(mpb); var baseRim=kind==EtoBoard.CAT ? (nearOwn?Art.Gold:new Color(.95f,.23f,.14f)) : Art.Gold; mpb.SetColor("_BaseColor", Color.Lerp(baseRim, Color.white, Mathf.Clamp01(g * .35f))); rim.SetPropertyBlock(mpb);
        }
    }
}
