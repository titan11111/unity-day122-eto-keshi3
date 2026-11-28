// 干支けし3 盤ロジック（Unity非依存）。ルールは 077-eto-keshi2 の index.html と同じ。
// 盤 8列×12行／同じ干支3つ or 十二支の順3つ（逆順・一周可）を縦・横・斜めで消す／猫は別確率
using System;
using System.Collections.Generic;

namespace D122
{
    public sealed class EtoBoard
    {
        public const int COLS = 8, ROWS = 12, ETO_COUNT = 12;
        public const int CAT = -1, EMPTY = -2;
        public const float CAT_RATE = 0.09f;
        static readonly int[,] DIRS4 = { { 0, 1 }, { 1, 0 }, { 1, 1 }, { 1, -1 } };

        public readonly int[,] k = new int[ROWS, COLS];
        readonly List<int> bag = new List<int>();
        readonly bool[] seen = new bool[ETO_COUNT];
        readonly Random rng;

        public EtoBoard(int seed = 0) { rng = seed == 0 ? new Random() : new Random(seed); }

        public int Get(int r, int c) => (r < 0 || r >= ROWS || c < 0 || c >= COLS) ? EMPTY : k[r, c];
        public static bool IsEto(int v) => v >= 0 && v < ETO_COUNT;

        public static bool Trio(int a, int b, int c)
        {
            if (!IsEto(a) || !IsEto(b) || !IsEto(c)) return false;
            if (a == b && b == c) return true;
            int d1 = (b - a + 12) % 12, d2 = (c - b + 12) % 12;
            return (d1 == 1 && d2 == 1) || (d1 == 11 && d2 == 11);
        }
        public static bool IsSeqTrio(int a, int b, int c) => Trio(a, b, c) && !(a == b && b == c);

        // ---- 袋方式の補充 ----
        void RefillBag(int per = 3)
        {
            bag.Clear();
            for (int e = 0; e < ETO_COUNT; e++) for (int i = 0; i < per; i++) bag.Add(e);
            for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
        }
        int PreviewKind()
        {
            var miss = new List<int>();
            for (int e = 0; e < ETO_COUNT; e++) if (!seen[e]) miss.Add(e);
            if (miss.Count > 0) return miss[rng.Next(miss.Count)];
            if (bag.Count == 0) RefillBag();
            return bag[rng.Next(bag.Count)];
        }
        void Consume(int e)
        {
            if (!IsEto(e)) return;
            if (bag.Count == 0) RefillBag();
            int i = bag.IndexOf(e);
            if (i >= 0) bag.RemoveAt(i); else if (bag.Count > 0) bag.RemoveAt(bag.Count - 1);
            seen[e] = true;
        }
        void ScanSeen() { for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) if (IsEto(k[r, c])) seen[k[r, c]] = true; }

        public int PickKindForCell(int r, int c)
        {
            for (int g = 0; g < 80; g++)
            {
                int v = rng.NextDouble() < CAT_RATE ? CAT : PreviewKind();
                if (v == CAT || !WouldTripleAt(r, c, v)) { Consume(v); return v; }
            }
            int w = rng.NextDouble() < CAT_RATE ? CAT : PreviewKind();
            if (IsEto(w) && !WouldTripleAt(r, c, w)) Consume(w);
            return w;
        }

        public bool WouldTripleAt(int r, int c, int v)
        {
            if (v == CAT) return false;
            for (int d = 0; d < 4; d++)
            {
                int dr = DIRS4[d, 0], dc = DIRS4[d, 1];
                for (int o = -2; o <= 0; o++)
                {
                    int a = 0, b = 0, cc3 = 0; bool ok = true;
                    for (int i = 0; i < 3; i++)
                    {
                        int t = o + i, rr = r + t * dr, cc = c + t * dc;
                        int x = t == 0 ? v : Get(rr, cc);
                        if (rr < 0 || rr >= ROWS || cc < 0 || cc >= COLS || x == EMPTY) { ok = false; break; }
                        if (i == 0) a = x; else if (i == 1) b = x; else cc3 = x;
                    }
                    if (ok && Trio(a, b, cc3)) return true;
                }
            }
            return false;
        }

        // ---- 盤づくり（開始盤に12種すべて） ----
        public void Make()
        {
            Array.Clear(seen, 0, seen.Length);
            RefillBag();
            var coords = new List<(int r, int c)>();
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) coords.Add((r, c));
            for (int i = coords.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (coords[i], coords[j]) = (coords[j], coords[i]); }
            bool built = false;
            for (int att = 0; att < 80 && !built; att++)
            {
                Fill(EMPTY);
                var order = new List<int>(); for (int e = 0; e < ETO_COUNT; e++) order.Add(e);
                for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
                bool fail = false;
                for (int i = 0; i < ETO_COUNT; i++) { var p = coords[i]; if (WouldTripleAt(p.r, p.c, order[i])) { fail = true; break; } k[p.r, p.c] = order[i]; }
                if (fail) continue;
                RefillBag(4);
                for (int i = ETO_COUNT; i < coords.Count; i++) { var p = coords[i]; k[p.r, p.c] = PickKindForCell(p.r, p.c); }
                if (FindMatches().cells.Count == 0 && HasMoves()) built = true;
            }
            if (!built) { Fill(EMPTY); RefillBag(); for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) k[r, c] = PickKindForCell(r, c); }
            ScanSeen();
            if (!HasMoves()) Shuffle();
        }
        void Fill(int v) { for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) k[r, c] = v; }

        public struct Match { public HashSet<int> cells; public HashSet<int> seqCells; }

        public Match FindMatches()
        {
            var m = new Match { cells = new HashSet<int>(), seqCells = new HashSet<int>() };
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++)
                for (int d = 0; d < 4; d++)
                {
                    int dr = DIRS4[d, 0], dc = DIRS4[d, 1];
                    int a = Get(r, c), b = Get(r + dr, c + dc), e = Get(r + 2 * dr, c + 2 * dc);
                    if (!Trio(a, b, e)) continue;
                    bool seq = !(a == b && b == e);
                    for (int i = 0; i < 3; i++) { int idx = (r + i * dr) * COLS + c + i * dc; m.cells.Add(idx); if (seq) m.seqCells.Add(idx); }
                }
            return m;
        }

        public void Swap(int r1, int c1, int r2, int c2) { (k[r1, c1], k[r2, c2]) = (k[r2, c2], k[r1, c1]); }

        public bool HasMoves() => FindHint() != null;

        /// 1手で消せる組（交換2マス＋そろう3マス）。無ければnull
        public List<int> FindHint()
        {
            for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++)
                for (int d = 0; d < 4; d++)
                {
                    int r2 = r + DIRS4[d, 0], c2 = c + DIRS4[d, 1];
                    if (r2 >= ROWS || c2 < 0 || c2 >= COLS) continue;
                    if (k[r, c] == EMPTY || k[r2, c2] == EMPTY) continue;
                    Swap(r, c, r2, c2);
                    var m = FindMatches();
                    Swap(r, c, r2, c2);
                    if (m.cells.Count > 0) { m.cells.Add(r * COLS + c); m.cells.Add(r2 * COLS + c2); return new List<int>(m.cells); }
                }
            return null;
        }

        /// 交点(R,C)まわりの4駒 [R-1,C-1],[R-1,C],[R,C],[R,C-1] を dir(+1=時計) 回す
        public static (int r, int c)[] Group(int R, int C) => new[] { (R - 1, C - 1), (R - 1, C), (R, C), (R, C - 1) };
        public void Rotate(int R, int C, int dir)
        {
            var g = Group(R, C); var vals = new int[4];
            for (int i = 0; i < 4; i++) vals[i] = k[g[i].r, g[i].c];
            for (int i = 0; i < 4; i++) k[g[i].r, g[i].c] = vals[(i - dir + 4) % 4];
        }

        /// 消えたマス(EMPTY)を詰めて補充。戻り値: 各列の (from行→to行) の移動と新規駒
        public struct Fall { public int c, fromR, toR, kind; public bool spawned; }
        public List<Fall> Gravity()
        {
            var res = new List<Fall>();
            for (int c = 0; c < COLS; c++)
            {
                int w = ROWS - 1;
                for (int r = ROWS - 1; r >= 0; r--)
                {
                    if (k[r, c] == EMPTY) continue;
                    if (w != r) { k[w, c] = k[r, c]; k[r, c] = EMPTY; }
                    res.Add(new Fall { c = c, fromR = r, toR = w, kind = k[w, c] });
                    w--;
                }
                int gap = w + 1;
                for (int r = w; r >= 0; r--)
                {
                    int v = PickKindForCell(r, c); k[r, c] = v;
                    res.Add(new Fall { c = c, fromR = r - gap, toR = r, kind = v, spawned = true });
                }
            }
            return res;
        }

        public void Shuffle(int depth = 0)
        {
            for (int t = 0; t < 60; t++)
            {
                var ks = new List<int>();
                for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) ks.Add(k[r, c]);
                for (int i = ks.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (ks[i], ks[j]) = (ks[j], ks[i]); }
                int n = 0; for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) k[r, c] = ks[n++];
                if (FindMatches().cells.Count == 0 && HasMoves()) { ScanSeen(); return; }
            }
            if (depth > 6) { Make(); return; }
            int moved = 0; // 猫が多すぎて詰んだら、猫に少しどいてもらう
            for (int r = 0; r < ROWS && moved < 4; r++) for (int c = 0; c < COLS && moved < 4; c++)
                if (k[r, c] == CAT) { k[r, c] = PickKindForCell(r, c); moved++; }
            Shuffle(depth + 1);
        }

        public int CountKind(int v) { int n = 0; for (int r = 0; r < ROWS; r++) for (int c = 0; c < COLS; c++) if (k[r, c] == v) n++; return n; }
    }
}
