using UnityEngine;
namespace D122
{
    // 判定はセル単位。端末解像度やDPRによらない。操作中の指だけが利用する。
    public static class TouchGesture
    {
        public const float SwapThreshold = .28f;
        public const float TapSlop=.18f, CornerRadius=.42f;
        public const float SlashThreshold = .56f;
        public static bool SwapDirection(Vector2 delta, out int dr, out int dc)
        {
            dr = dc = 0;
            if (delta.magnitude < SwapThreshold) return false;
            int octant = Mathf.RoundToInt(Mathf.Atan2(delta.y, delta.x) / (Mathf.PI / 4));
            dc = Mathf.RoundToInt(Mathf.Cos(octant * Mathf.PI / 4));
            dr = Mathf.RoundToInt(Mathf.Sin(octant * Mathf.PI / 4));
            return true;
        }
        public static int QuarterTurns(float degrees) => Mathf.RoundToInt(degrees / 90f);
        public static float ArcDelta(Vector2 previous, Vector2 current)
        {
            if (previous.sqrMagnitude < .0256f || current.sqrMagnitude < .0256f) return 0;
            return Vector2.SignedAngle(previous, current);
        }
        public static bool Corner(Vector2 p, out int r, out int c)
        {
            c = Mathf.RoundToInt(p.x); r = Mathf.RoundToInt(p.y);
            return c > 0 && c < 8 && r > 0 && r < 12 && Vector2.Distance(p,new Vector2(c,r)) < CornerRadius;
        }
    }
}
