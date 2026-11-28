// 効果音はすべて合成（律音階の鈴・木の駒音・猫・太鼓）。BGMは Resources/Audio/bgm
using System.Collections.Generic;
using UnityEngine;

namespace D122
{
    public class Sfx : MonoBehaviour
    {
        const int SR = 44100;
        static readonly int[] RITSU = { 0, 2, 3, 7, 8, 12, 14, 15, 19, 20 };
        AudioClip bell, wood, woodHi, bad, lift, nya, taiko, kira, tick, swish, roll, clack, fire;
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource bgm, nextBgm, fireSource;
        readonly AudioClip[] phases=new AudioClip[4];
        int musicPhase=-1; float crossfade=1, musicGain=.24f; bool musicPaused;
        static bool muted=true;
        public static bool Muted { get=>muted; set { muted=value;AudioListener.volume=value?0:1; } }
        public static int PhaseFor(float seconds)=>seconds>120?0:seconds>60?1:seconds>15?2:3;
        public int MusicPhase=>musicPhase;

        void Awake()
        {
            AudioListener.volume = Muted ? 0 : 1;
            bell = Make(1.6f, t => Bell(t, 587.33f));
            wood = Make(0.12f, t => Wood(t, 520));
            woodHi = Make(0.10f, t => Wood(t, 880));
            bad = Make(0.35f, t => 0.35f * Mathf.Sin(2 * Mathf.PI * (t < .15f ? 196 : 165) * t) * Env(t % .15f, .004f, .12f));
            lift = Make(0.18f, t => 0.25f * Mathf.Sin(2 * Mathf.PI * (420 + 900 * t) * t) * Env(t, .01f, .16f));
            nya = Make(0.42f, Nya);
            taiko = Make(0.9f, Taiko);
            kira = Make(1.4f, Kira);
            swish = Make(.13f, t => ((float)nr.NextDouble()*2-1) * .25f * Env(t,.004f,.075f) + .055f*Mathf.Sin(2*Mathf.PI*(1400-6500*t)*t)*Env(t,.003f,.06f));
            roll = Make(.19f, RollSample); roll.name = "ころっ";
            clack = Make(.15f, ClackSample); clack.name = "カシャッ";
            fire = Make(.88f, FireSample); fire.name = "ゴゴゴ・炎";
            tick = Make(0.05f, t => 0.25f * Mathf.Sin(2 * Mathf.PI * 1600 * t) * Env(t, .001f, .04f));
            for (int i = 0; i < 10; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; pool.Add(s); }
            fireSource = gameObject.AddComponent<AudioSource>(); fireSource.playOnAwake = false; fireSource.clip = fire; fireSource.volume = .78f;
            bgm = MusicSource();nextBgm=MusicSource();
            for(int i=0;i<4;i++)phases[i]=Resources.Load<AudioClip>("Audio/WaPhase"+i);
        }
        AudioSource MusicSource(){var s=gameObject.AddComponent<AudioSource>();s.loop=true;s.playOnAwake=false;s.volume=0;return s;}
        public void StartBgm(){bgm.Stop();nextBgm.Stop();musicPaused=false;musicPhase=-1;musicGain=.24f;Pace(180);}
        public void StopBgm(){bgm.Stop();nextBgm.Stop();musicPhase=-1;}
        public void BgmVolume(float v){musicGain=v;}
        public void Pace(float seconds){
            int phase=PhaseFor(seconds);if(phase==musicPhase)return;
            var old=bgm;bgm=nextBgm;nextBgm=old;bgm.Stop();bgm.clip=phases[phase];bgm.volume=0;
            if(bgm.clip)bgm.Play();musicPhase=phase;crossfade=0;
        }

        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d * 3f);
        static AudioClip Make(float len, System.Func<float, float> f)
        {
            int n = (int)(SR * len); var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f((float)i / SR), -1, 1);
            var c = AudioClip.Create("sfx", n, 1, SR, false); c.SetData(data, 0); return c;
        }
        static float Bell(float t, float f)
        {
            float e = Env(t, .002f, .55f);
            return 0.30f * e * (Mathf.Sin(2 * Mathf.PI * f * t) + 0.45f * Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 6) + 0.25f * Mathf.Sin(2 * Mathf.PI * f * 5.40f * t) * Mathf.Exp(-t * 10));
        }
        static readonly System.Random nr = new System.Random(5);
        static float Wood(float t, float f)
        {
            float n = (float)(nr.NextDouble() * 2 - 1);
            return 0.45f * Env(t, .0008f, .03f) * (0.6f * Mathf.Sin(2 * Mathf.PI * f * t) + 0.4f * n * Mathf.Exp(-t * 90));
        }
        static float Nya(float t)
        {
            float p = t / 0.42f;
            float f = Mathf.Lerp(620, 980, Mathf.Sin(Mathf.PI * Mathf.Min(1, p * 1.6f))) * (1 + 0.02f * Mathf.Sin(2 * Mathf.PI * 7 * t));
            if (p > .6f) f = Mathf.Lerp(980, 560, (p - .6f) / .4f);
            float ph = 2 * Mathf.PI * f * t;
            float v = Mathf.Sin(ph) + 0.5f * Mathf.Sin(2 * ph) + 0.25f * Mathf.Sin(3 * ph);
            return 0.18f * v * Env(t, .03f, .30f) * Mathf.Clamp01((0.42f - t) * 20);
        }
        static float Taiko(float t)
        {
            float f = 58 + 60 * Mathf.Exp(-t * 18);
            float n = (float)(nr.NextDouble() * 2 - 1);
            return 0.9f * (Mathf.Sin(2 * Mathf.PI * f * t) * Env(t, .002f, .35f) + 0.25f * n * Env(t, .001f, .04f));
        }
        static float Kira(float t)
        {
            float v = 0; float[] fs = { 1567.98f, 2093f, 2637f, 3136f };
            for (int i = 0; i < fs.Length; i++) { float tt = t - i * 0.07f; if (tt > 0) v += Mathf.Sin(2 * Mathf.PI * fs[i] * tt) * Env(tt, .002f, .5f); }
            return 0.12f * v;
        }

        // ころっ：転がる木駒の3つの当たり。後ろほど低く、小さくする。
        static float RollSample(float t)
        {
            float v = 0;
            for (int i = 0; i < 3; i++)
            {
                float q = t - i * .047f; if (q < 0) continue;
                float f = 430 - i * 65;
                float noise = (float)nr.NextDouble() * 2 - 1;
                v += (.34f - i * .075f) * Env(q,.0015f,.045f) *
                    (.75f * Mathf.Sin(2*Mathf.PI*f*q) + .2f * Mathf.Sin(2*Mathf.PI*f*1.71f*q) + .18f*noise*Mathf.Exp(-q*100));
            }
            return v * Mathf.Clamp01((.19f-t)/.02f);
        }
        // カシャッ：短い接触音と金属の縁の共鳴。高音の尾を短く抑える。
        static float ClackSample(float t)
        {
            float v = 0;
            for(int i=0;i<2;i++)
            {
                float q=t-i*.027f;if(q<0)continue;
                float noise=(float)nr.NextDouble()*2-1;
                v += (i==0 ? .32f : .18f)*Env(q,.001f,.035f)*
                    (.6f*noise*Mathf.Exp(-q*100)+.40f*Mathf.Sin(2*Mathf.PI*1120*q)+.23f*Mathf.Sin(2*Mathf.PI*1897*q));
            }
            return v*Mathf.Clamp01((.15f-t)/.02f);
        }
        static float fireLow;
        // ゴゴゴ：低域の揺れ＋帯域を丸めた炎。極低音だけに頼らず携帯でも聞こえる倍音を足す。
        static float FireSample(float t)
        {
            float noise=(float)nr.NextDouble()*2-1;
            fireLow += .065f*(noise-fireLow);
            float pulse=.64f+.24f*Mathf.Sin(2*Mathf.PI*18*t)+.12f*Mathf.Sin(2*Mathf.PI*29*t);
            float body=.24f*Mathf.Sin(2*Mathf.PI*94*t)+.12f*Mathf.Sin(2*Mathf.PI*188*t);
            float env=Mathf.Clamp01(t/.025f)*Mathf.Clamp01((.88f-t)/.26f);
            return env*(body*pulse + fireLow*.65f + noise*.045f);
        }
        void Update()
        {
            if(musicPaused)return;
            crossfade=Mathf.Min(1,crossfade+Time.unscaledDeltaTime/.7f);
            float gain=musicGain*(fireSource && fireSource.isPlaying?.50f:1f);
            bgm.volume=gain*Mathf.Sin(crossfade*Mathf.PI*.5f);
            nextBgm.volume=gain*Mathf.Cos(crossfade*Mathf.PI*.5f);
            if(crossfade>=1 && nextBgm.isPlaying)nextBgm.Stop();
        }
        public void Roll() { Play(roll, Random.Range(.96f,1.04f), .82f); Play(swish,1,.24f); }
        public void Cinder(int step) => Play(woodHi, 1 + step*.05f, .15f);
        public void RushHit() => Play(taiko, 1, .38f);
        public void Fire() { fireSource.Stop(); fireSource.Play(); }
        public void StopFire() { if(fireSource) fireSource.Stop(); }
        public void PauseFire(bool paused) {
            musicPaused=paused;if(paused){fireSource.Pause();bgm.Pause();nextBgm.Pause();}
            else {fireSource.UnPause();bgm.UnPause();nextBgm.UnPause();}
        }

        AudioSource Src() { foreach (var s in pool) if (!s.isPlaying) return s; return pool[0]; }
        void Play(AudioClip c, float pitch = 1, float vol = 1) { var s = Src(); s.pitch = pitch; s.volume = vol; s.clip = c; s.Play(); }

        public void Pop(int combo, int size)
        {
            int n = RITSU[Mathf.Clamp(combo - 1, 0, RITSU.Length - 1)];
            Play(bell, Mathf.Pow(2, n / 12f), 0.9f);
            if (size >= 5) Play(bell, Mathf.Pow(2, (RITSU[Mathf.Clamp(combo + 1, 0, RITSU.Length - 1)] + 12) / 12f), 0.5f);
        }
        public void Touch() => Play(woodHi, 1.25f, .23f);
        public void Swish(int dir = 1) { Play(swish, dir > 0 ? 1.1f : .95f, .8f); Play(woodHi, 1.1f, .28f); }
        public void Reject() => Play(wood, .65f, .4f);
        public void Swap() => Play(wood, 1, .9f);
        public void Bad() => Play(bad, 1, .7f);
        public void Lift() => Play(lift, 1, .8f);
        public void Turn(int dir) { Play(clack, dir > 0 ? 1.05f : .96f, .80f); Play(swish, 1, .28f); }
        public void Drop() => Play(clack, .80f, .68f);
        public void Nya() => Play(nya, Random.Range(0.92f, 1.12f), .9f);
        public void Taiko() => Play(taiko, 1, 1f);
        public void Kira() => Play(kira, 1, .8f);
        public void Tick() => Play(tick, 1, .6f);
    }
}
