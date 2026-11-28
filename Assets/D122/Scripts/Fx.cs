// 演出：火花・花びら・波紋・金箔の舞い・画面の揺れ
using System.Collections.Generic;
using UnityEngine;

namespace D122
{
    public class Fx : MonoBehaviour
    {
        ParticleSystem sparks, petals, leaf, flame;
        readonly List<Transform> rings = new List<Transform>();
        readonly List<float> ringLife = new List<float>();
        Material ringMat;
        public float shake;
        Transform rowRibbon; Material rowMaterial; Coroutine rowRoutine;
        LineRenderer touchTrail;
        readonly List<Vector3> touchPoints = new List<Vector3>(24);
        float trailFade;
        bool trailHeld;
        public void TouchBegin(Vector3 p)
        {
            if (!touchTrail)
            {
                var go = new GameObject("指の軌跡"); go.transform.SetParent(transform, false);
                touchTrail = go.AddComponent<LineRenderer>(); touchTrail.sharedMaterial = Art.ParticleAdd(Art.SoftDot());
                touchTrail.useWorldSpace = true; touchTrail.numCapVertices = 4; touchTrail.numCornerVertices = 3;
                touchTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                touchTrail.startColor = new Color(1f,.75f,.35f,.25f); touchTrail.endColor = new Color(1f,.95f,.65f,.8f);
            }
            touchPoints.Clear(); touchPoints.Add(p); touchTrail.positionCount = 1; touchTrail.SetPosition(0,p);
            trailHeld = true; trailFade = .16f; Ring(p, .65f);
        }
        public void TouchMove(Vector3 p)
        {
            if (!trailHeld || !touchTrail || (touchPoints[touchPoints.Count-1] - p).sqrMagnitude < .0036f) return;
            if (touchPoints.Count == 24) touchPoints.RemoveAt(0);
            touchPoints.Add(p); touchTrail.positionCount = touchPoints.Count;
            for (int i=0; i<touchPoints.Count; i++) touchTrail.SetPosition(i,touchPoints[i]);
        }
        public void TouchEnd() { trailHeld = false; }


        void Awake()
        {
            var dot = Art.SoftDot(); var petal = Art.PetalTex();
            sparks = Make("sparks", Art.ParticleAdd(dot), 900, 0.5f, 0.09f);
            petals = Make("petals", Art.ParticleAlpha(petal), 500, 1.0f, 0.16f);
            flame = Make("flame", Art.ParticleAdd(dot), 900, 0.45f, 0.35f);
            leaf = Make("leaf", Art.ParticleAlpha(petal), 160, 9f, 0.12f);
            // 金箔と花びらがゆっくり舞い落ちる（常時）
            var em = leaf.emission; em.rateOverTime = 7;
            var sh = leaf.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(14, 0.1f, 18);
            leaf.transform.position = new Vector3(0, 7, 1);
            var main = leaf.main; main.startSpeed = 0; main.gravityModifier = 0.04f; main.startLifetime = 11;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .82f, .42f, .95f), new Color(.98f, .66f, .74f, .9f));
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startRotation3D = true; main.startRotationX = new ParticleSystem.MinMaxCurve(0, 6.28f); main.startRotationY = new ParticleSystem.MinMaxCurve(0, 6.28f); main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var rot = leaf.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = new ParticleSystem.MinMaxCurve(-2, 2); rot.y = new ParticleSystem.MinMaxCurve(-2, 2); rot.z = new ParticleSystem.MinMaxCurve(-1, 1);
            var noise = leaf.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.25f;
            var lr = leaf.GetComponent<ParticleSystemRenderer>(); lr.renderMode = ParticleSystemRenderMode.Mesh; lr.mesh = Quad(); lr.alignment = ParticleSystemRenderSpace.Local;
            leaf.Play();
            ringMat = Art.ParticleAdd(Art.RingTex());
        }
        static Mesh quad;
        static Mesh Quad()
        {
            if (quad) return quad;
            quad = new Mesh(); quad.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; quad.RecalculateNormals(); return quad;
        }
        ParticleSystem Make(string n, Material mat, int max, float life, float size)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false);
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.maxParticles = max; main.startLifetime = life; main.startSize = size; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false; main.loop = true;
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        public void Burst(Vector3 p, Color c, int n)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * 1.6f + .4f;
                ep.position = p + Vector3.up * .3f; ep.velocity = d * Random.Range(2.5f, 6f);
                ep.startColor = Color.Lerp(c, new Color(1f, .9f, .6f), Random.value * .6f); ep.startSize = Random.Range(.05f, .14f); ep.startLifetime = Random.Range(.35f, .7f);
                sparks.Emit(ep, 1);
            }
            for (int i = 0; i < n / 3 + 2; i++)
            {
                var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + .6f;
                ep.position = p + Vector3.up * .3f; ep.velocity = d * Random.Range(1.5f, 3.5f);
                ep.startColor = Color.Lerp(c, Color.white, .25f); ep.startSize = Random.Range(.12f, .22f); ep.startLifetime = Random.Range(.6f, 1.1f);
                ep.rotation = Random.Range(0, 360);
                petals.Emit(ep, 1);
            }
        }
        public void Flame(Vector3 p, Color c)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < 6; i++)
            {
                ep.position = p + Random.insideUnitSphere * .25f; ep.velocity = new Vector3(Random.Range(-.5f, .5f), Random.Range(1.5f, 3.5f), Random.Range(-.8f, .2f));
                ep.startColor = Color.Lerp(c, new Color(1f, .75f, .3f), Random.value); ep.startSize = Random.Range(.25f, .55f); ep.startLifetime = Random.Range(.3f, .6f);
                flame.Emit(ep, 1);
            }
        }
        // 横一列の予告線→白熱した芯→橙の余韻。板上に置き、対象列を明示。
        public void RowFlash(float z) {
            if(rowRoutine!=null)StopCoroutine(rowRoutine);
            rowRoutine=StartCoroutine(RowFlashRoutine(z));
        }
        System.Collections.IEnumerator RowFlashRoutine(float z)
        {
            if(!rowRibbon){
                var g=new GameObject("炎の一閃・絵巻");g.transform.SetParent(transform,false);
                g.AddComponent<MeshFilter>().sharedMesh=Quad();
                rowMaterial=Art.ParticleAlpha(Resources.Load<Texture2D>("flame-slash"));
                var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=rowMaterial;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                rowRibbon=g.transform;
            }
            rowRibbon.gameObject.SetActive(true);
            float t=0, nextEmber=0;
            while(t<.78f){
                if(Time.timeScale<=0){yield return null;continue;}
                t+=Time.unscaledDeltaTime;float p=Mathf.Clamp01(t/.78f);
                float travel=Mathf.Clamp01(t/.48f);
                float width=Mathf.Lerp(.3f,Stage.W+1.1f,Mathf.SmoothStep(0,1,travel));
                rowRibbon.position=new Vector3(-Stage.W*.5f+width*.5f,.72f,z);
                rowRibbon.localScale=new Vector3(width,1,Mathf.Lerp(.25f,2.2f,Mathf.Sin(p*Mathf.PI)));
                float alpha=Mathf.Clamp01(t/.055f)*Mathf.Clamp01((.78f-t)/.26f);
                rowMaterial.SetColor("_BaseColor",new Color(1.22f,1.08f,.92f,alpha));
                if(t>=nextEmber && t<.55f){
                    nextEmber=t+.025f;
                    var ep=new ParticleSystem.EmitParams();
                    ep.position=new Vector3(-Stage.W*.5f+width,.8f,z);
                    ep.velocity=new Vector3(Random.Range(-2f,.5f),Random.Range(.3f,1.2f),Random.Range(-1.4f,1.4f));
                    ep.startColor=new Color(1,.55f,.10f,.9f);ep.startSize=Random.Range(.025f,.075f);ep.startLifetime=.38f;sparks.Emit(ep,3);
                }
                yield return null;
            }
            rowRibbon.gameObject.SetActive(false);rowRoutine=null;
        }
        public void Ring(Vector3 p, float size = 1.2f)
        {
            Transform t = null; int idx = -1;
            for (int i = 0; i < rings.Count; i++) if (ringLife[i] <= 0) { t = rings[i]; idx = i; break; }
            if (!t)
            {
                var g = new GameObject("ring"); g.transform.SetParent(transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = Quad(); g.AddComponent<MeshRenderer>().sharedMaterial = ringMat;
                t = g.transform; rings.Add(t); ringLife.Add(0); idx = rings.Count - 1;
            }
            t.gameObject.SetActive(true); t.position = p + Vector3.up * .3f; t.localScale = Vector3.one * 0.2f; ringLife[idx] = 0.0001f;
            t.name = size.ToString("0.00");
        }
        void Update()
        {
            if (touchTrail)
            {
                if (!trailHeld) trailFade = Mathf.Max(0, trailFade-Time.unscaledDeltaTime);
                touchTrail.startWidth = .022f * trailFade/.16f; touchTrail.endWidth = .065f * trailFade/.16f;
                if (trailFade <= 0) touchTrail.positionCount = 0;
            }
            for (int i = 0; i < rings.Count; i++)
            {
                if (ringLife[i] <= 0) continue;
                ringLife[i] += Time.deltaTime; float p = ringLife[i] / 0.5f;
                float size = float.TryParse(rings[i].name, out var s) ? s : 1.2f;
                rings[i].localScale = Vector3.one * Mathf.Lerp(0.3f, size, 1 - (1 - p) * (1 - p));
                if (p >= 1) { ringLife[i] = 0; rings[i].gameObject.SetActive(false); }
            }
            shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 30);
        }
    }
}
