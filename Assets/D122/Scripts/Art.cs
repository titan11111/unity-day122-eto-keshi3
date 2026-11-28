// 干支けし3 見た目の素材（メッシュ・テクスチャ・マテリアル）を実行時に作る
using System.Collections.Generic;
using UnityEngine;

namespace D122
{
    public static class Art
    {
        // 干支: 漢字・よみ・漆の地色（飛鳥の顔料寄り、2と同じ系統）
        public static readonly string[] Kanji = { "子", "丑", "寅", "卯", "辰", "巳", "午", "未", "申", "酉", "戌", "亥" };
        public static readonly string[] Yomi = { "ね", "うし", "とら", "う", "たつ", "み", "うま", "ひつじ", "さる", "とり", "いぬ", "い" };
        public static readonly string[] Hex = { "#527bbd", "#8a513a", "#df9a18", "#d8709d", "#258875", "#8063b5", "#c33c32", "#b5a063", "#c77735", "#b84a72", "#3f94ba", "#6c853d" };
        public static readonly Color Gold = new Color(0.96f, 0.80f, 0.42f);
        public static readonly Color GoldDeep = new Color(0.72f, 0.52f, 0.20f);
        public static readonly Color Ink = new Color(0.10f, 0.05f, 0.03f);
        public static readonly Color Urushi = new Color(0.16f, 0.035f, 0.025f);
        public static readonly Color Shu = new Color(0.62f, 0.12f, 0.07f);

        public static Color EtoColor(int k) { if (k < 0) return new Color(.14f,.13f,.23f); ColorUtility.TryParseHtmlString(Hex[k], out var c); return c; }

        static Material lit, unlit, add, alpha;
        static Font font;
        public static Font Font => font ? font : (font = Resources.Load<Font>("Fonts/MPLUS1p-Regular"));

        static Material Base(ref Material m, string res, string shader)
        {
            if (m) return m;
            m = Resources.Load<Material>(res);
            if (!m) { var s = Shader.Find(shader); m = new Material(s ? s : Shader.Find("Sprites/Default")); }
            return m;
        }
        public static Material Lit(Color c, float smooth = 0.5f, float metal = 0f, Texture tex = null, Color? emis = null)
        {
            var m = new Material(Base(ref lit, "D122Mats/D122_Lit", "Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Cull", 0);
            if (emis.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emis.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            return m;
        }
        public static Material Unlit(Color c, Texture tex = null)
        {
            var m = new Material(Base(ref unlit, "D122Mats/D122_Unlit", "Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c); if (tex) m.SetTexture("_BaseMap", tex);
            return m;
        }
        public static Material ParticleAdd(Texture tex)
        {
            var m = new Material(Base(ref add, "D122Mats/D122_PartAdd", "Universal Render Pipeline/Particles/Unlit"));
            if (tex) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            return m;
        }
        public static Material ParticleAlpha(Texture tex)
        {
            var m = new Material(Base(ref alpha, "D122Mats/D122_PartAlpha", "Universal Render Pipeline/Particles/Unlit"));
            if (tex) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            return m;
        }

        // ---------- メッシュ ----------
        /// 回転体（profile: x=半径, y=高さ を上から順に）
        public static Mesh Lathe(Vector2[] prof, int seg = 56)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int P = prof.Length;
            for (int s = 0; s <= seg; s++)
            {
                float a = s * Mathf.PI * 2 / seg; float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (int i = 0; i < P; i++)
                {
                    v.Add(new Vector3(prof[i].x * ca, prof[i].y, prof[i].x * sa));
                    var d = (i == 0 ? prof[1] - prof[0] : i == P - 1 ? prof[P - 1] - prof[P - 2] : prof[i + 1] - prof[i - 1]);
                    var nn = new Vector2(-d.y, d.x).normalized; // 輪郭の外向き
                    n.Add(new Vector3(nn.x * ca, nn.y, nn.x * sa).normalized);
                    uv.Add(new Vector2((float)s / seg, (float)i / (P - 1)));
                }
            }
            for (int s = 0; s < seg; s++) for (int i = 0; i < P - 1; i++)
                {
                    int a0 = s * P + i, a1 = a0 + 1, b0 = a0 + P, b1 = b0 + 1;
                    t.Add(a0); t.Add(b0); t.Add(a1); t.Add(a1); t.Add(b0); t.Add(b1);
                }
            var m = new Mesh { name = "lathe" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
        public static Mesh Disc(float r, int seg = 56)
        {
            var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { new Vector2(.5f, .5f) }; var t = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float a = s * Mathf.PI * 2 / seg; v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                uv.Add(new Vector2(.5f + Mathf.Cos(a) * .5f, .5f + Mathf.Sin(a) * .5f));
                if (s > 0) { t.Add(0); t.Add(s + 1); t.Add(s); }
            }
            var m = new Mesh { name = "disc" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            var nn = new Vector3[v.Count]; for (int i = 0; i < nn.Length; i++) nn[i] = Vector3.up; m.normals = nn; m.RecalculateBounds();
            return m;
        }
        public static Mesh Torus(float R, float r, int seg = 56, int tube = 10)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float a = s * Mathf.PI * 2 / seg; var c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int j = 0; j <= tube; j++)
                {
                    float b = j * Mathf.PI * 2 / tube; var d = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c * R + d * r); n.Add(d);
                }
            }
            int T = tube + 1;
            for (int s = 0; s < seg; s++) for (int j = 0; j < tube; j++)
                { int a0 = s * T + j, a1 = a0 + 1, b0 = a0 + T, b1 = b0 + 1; t.Add(a0); t.Add(a1); t.Add(b0); t.Add(a1); t.Add(b1); t.Add(b0); }
            var m = new Mesh { name = "torus" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        static Mesh frameInner,frameOuter;
        public static Mesh StatusFrame=>frameInner?frameInner:(frameInner=Frame(.463f,.027f,.08f));
        public static Mesh SelectionFrame=>frameOuter?frameOuter:(frameOuter=Frame(.495f,.032f,.09f));
        static Mesh Frame(float half,float width,float radius){
            var v=new List<Vector3>();var t=new List<int>();
            for(int corner=0;corner<4;corner++){
                float start=corner*90;float cx=corner==0||corner==3?1:-1,cz=corner<2?1:-1;
                var center=new Vector3(cx*(half-radius),0,cz*(half-radius));
                for(int j=0;j<=5;j++){
                    float a=(start+j*18)*Mathf.Deg2Rad;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    v.Add(center+dir*radius);v.Add(center+dir*(radius-width));
                }
            }
            for(int i=0;i<v.Count/2;i++){int a=i*2,b=((i+1)%(v.Count/2))*2;t.AddRange(new[]{a,b+1,b,a,a+1,b+1});}
            var m=new Mesh{name="rounded state border"};m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }

        static Mesh pieceBody, pieceFace, pieceRim;
        public const float PieceTop = 0.37f;
        public static Mesh PieceBody => pieceBody ? pieceBody : (pieceBody = Lathe(new[] {
            new Vector2(0,.34f),new Vector2(.2f,.32f),new Vector2(.35f,.27f),new Vector2(.43f,.23f),
            new Vector2(.474f,.18f),new Vector2(.475f,.12f),new Vector2(.45f,.055f),new Vector2(.39f,.008f),new Vector2(0,0) }));
        public static Mesh PieceFace => pieceFace ? pieceFace : (pieceFace = Dome());
        public static Mesh PieceRim => pieceRim ? pieceRim : (pieceRim = Torus(.446f,.015f));
        static Mesh Dome()
        {
            const int rings=12, segments=56; const float radius=.44f, depth=.12f;
            var vertices=new List<Vector3>(); var normals=new List<Vector3>(); var uvs=new List<Vector2>(); var tris=new List<int>();
            for(int j=0;j<=rings;j++) for(int i=0;i<=segments;i++) {
                float r=(float)j/rings, a=i*Mathf.PI*2/segments, x=Mathf.Cos(a)*r, z=Mathf.Sin(a)*r;
                vertices.Add(new Vector3(x*radius,-depth*r*r,z*radius));
                normals.Add(new Vector3(2*depth*x/radius,1,2*depth*z/radius).normalized);
                uvs.Add(new Vector2(.5f+x*.5f,.5f+z*.5f));
                if(j>0 && i>0){int k=j*(segments+1)+i; tris.AddRange(new[]{k,k-1,k-segments-2,k,k-segments-2,k-segments-1});}
            }
            var m=new Mesh{name="rounded illustrated jewel"};m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uvs);m.SetTriangles(tris,0);m.RecalculateBounds();return m;
        }
        static Material ball;
        public static Material BallFace(Texture texture) {
            var m=new Material(Base(ref ball,"D122Mats/D122_BallFace","D122/BallFace"));m.SetTexture("_BaseMap",texture);return m;
        }

        // ---------- テクスチャ ----------
        public static Texture2D SoftDot(int s = 64)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                { float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(s / 2f, s / 2f)) / (s / 2f); float a = Mathf.Clamp01(1 - d); a = a * a; px[y * s + x] = new Color(1, 1, 1, a); }
            t.SetPixels32(px); t.Apply(); return t;
        }
        public static Texture2D RingTex(int s = 128)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                { float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(s / 2f, s / 2f)) / (s / 2f); float a = Mathf.Clamp01(1 - Mathf.Abs(d - 0.85f) / 0.12f); px[y * s + x] = new Color(1, 1, 1, a * a); }
            t.SetPixels32(px); t.Apply(); return t;
        }
        /// 桜の花びら形（パーティクル用）
        public static Texture2D PetalTex(int s = 64)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float u = (x + .5f) / s * 2 - 1, v = (y + .5f) / s * 2 - 1;
                    float w = 0.55f * (1 - v * v) * (1 - 0.35f * Mathf.Max(0, v)); // 涙形
                    float notch = v > 0.75f ? Mathf.Abs(u) < (v - 0.75f) * 1.2f ? 1 : 0 : 0;
                    float a = Mathf.Clamp01((w - Mathf.Abs(u)) * 12f) * (1 - notch);
                    px[y * s + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels32(px); t.Apply(); return t;
        }

        // 原作077のanimals.jsから焼き出したイラスト。光量に依存しない顔と立体の縁を分離。
        public static Texture2D Face(int k) => Resources.Load<Texture2D>("Faces/eto_" + (k < 0 ? 12 : k).ToString("00"));
        static readonly Dictionary<int, Sprite> icons = new Dictionary<int, Sprite>();
        public static Sprite Animal(int k)
        {
            if (icons.TryGetValue(k, out var icon) && icon) return icon;
            var tex = Resources.Load<Texture2D>("Animals/eto_" + (k < 0 ? 12 : k).ToString("00"));
            if (!tex) return null;
            icon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100);
            icons[k] = icon; return icon;
        }
        public static Sprite FlameIcon()
        {
            var tex = Resources.Load<Texture2D>("flame");
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100);
        }

        // ---------- 盤・畳 ----------
        public static Texture2D BoardTex(int cols, int rows, int ppc = 64)
        {
            int W = cols * ppc, H = rows * ppc;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            var px = new Color[W * H]; var rnd = new System.Random(7);
            float[] noise = new float[W]; for (int i = 0; i < W; i++) noise[i] = (float)rnd.NextDouble();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float gx = (float)x / ppc, gy = (float)y / ppc;
                    float fx = gx - Mathf.Floor(gx), fy = gy - Mathf.Floor(gy);
                    // 漆の地：朱をわずかに透かした黒漆
                    float grain = 0.04f * Mathf.Sin(y * 0.05f + noise[x] * 2f);
                    var c = Color.Lerp(Urushi, Shu * 0.55f, 0.18f + grain + 0.10f * Mathf.Sin(gx * 0.7f + gy * 0.4f));
                    // マスの升目：細い金線
                    float line = Mathf.Max(Mathf.Clamp01(1 - Mathf.Min(fx, 1 - fx) * ppc / 1.4f), Mathf.Clamp01(1 - Mathf.Min(fy, 1 - fy) * ppc / 1.4f));
                    c = Color.Lerp(c, GoldDeep, line * 0.55f);
                    // 交点の◇（回転の目印）
                    float ix = Mathf.Round(gx), iy = Mathf.Round(gy);
                    if (ix > 0 && ix < cols && iy > 0 && iy < rows)
                    {
                        float dd = (Mathf.Abs(gx - ix) + Mathf.Abs(gy - iy)) * ppc;
                        if (dd < 9) c = Color.Lerp(c, Gold, Mathf.Clamp01((9 - dd) / 2f) * 0.90f);
                    }
                    c.a = 1; px[y * W + x] = c;
                }
            t.SetPixels(px); t.Apply(true); return t;
        }
        public static Texture2D TatamiTex(int s = 512)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var px = new Color[s * s]; var rnd = new System.Random(3);
            var a = new Color(.055f,.095f,.13f); var b = new Color(.18f,.23f,.25f);
            for (int y=0;y<s;y++) for(int x=0;x<s;x++) {
                float wave=0;
                for(int row=-1;row<6;row++) for(int col=-1;col<6;col++) {
                    float dx=x-(col*128+(row%2)*64),dy=y-row*64;
                    if(dy<0)continue; float d=Mathf.Sqrt(dx*dx+dy*dy);
                    for(int r=16;r<=64;r+=16) wave=Mathf.Max(wave,Mathf.Clamp01(1-Mathf.Abs(d-r)/1.25f));
                }
                float grain=(float)rnd.NextDouble()*.018f;
                px[y*s+x]=Color.Lerp(a,b,wave*.45f)+new Color(grain,grain,grain,0);
            }
            t.SetPixels(px); t.Apply(true); return t;
        }

        // ---------- UI用 ----------
        public static Sprite Rounded(int s, int r, Color fill, Color? border = null, int bw = 0)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float qx = Mathf.Max(0, Mathf.Max(r - x, x - (s - 1 - r))), qy = Mathf.Max(0, Mathf.Max(r - y, y - (s - 1 - r)));
                    float d = Mathf.Sqrt(qx * qx + qy * qy); // 角からの距離
                    float inside = Mathf.Clamp01(r - d + 0.5f);
                    var c = fill;
                    if (border.HasValue && bw > 0)
                    {
                        float edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                        float distEdge = (qx > 0 || qy > 0) ? r - d : edge;
                        c = Color.Lerp(border.Value, fill, Mathf.Clamp01(distEdge - bw + 0.5f));
                    }
                    c.a *= inside; px[y * s + x] = c;
                }
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
        }
    }
}
