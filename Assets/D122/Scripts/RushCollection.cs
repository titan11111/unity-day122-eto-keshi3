namespace D122
{
    // 同じ干支は重複加算せず、猫・空マスを除外する。
    public sealed class RushCollection
    {
        int mask;
        public int Count { get; private set; }
        public bool Ready => Count == 12;
        public bool Has(int kind) => kind >= 0 && kind < 12 && (mask & (1 << kind)) != 0;
        public bool Collect(int kind)
        {
            if (kind < 0 || kind >= 12 || Has(kind)) return false;
            mask |= 1 << kind; Count++; return true;
        }
        public void Reset() { mask = 0; Count = 0; }
    }
}
