namespace Rift.Yamato
{
    public sealed class TechniqueState
    {
        public const int Count = 4;
        public static readonly string[] Titles = { "Judgement Cut", "Lunar Slash", "Mirage Blades", "Judgement Cut End" };
        public static readonly string[] Details = {
            "Unleash a flurry of cuts at the target.",
            "Send a cutting wave through targets in a line.",
            "Summon five spectral blades around the target.",
            "Mark a wide area, then slash everything inside."
        };
        public static readonly string[] English = { "FOCUSED STRIKE", "TRAVELLING WAVE", "SUMMON", "AREA ATTACK" };
        public static readonly float[] Cooldown = { 1.6f, 2.4f, 3.8f, 10f };
        public static readonly float[] Range = { 1.45f, 12f, 1.05f, 4.8f };
        private readonly float[] next = new float[Count];
        public int Selected { get; private set; }
        public bool Open { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }

        public void Show(float x, float y) { X = x; Y = y; Open = true; }
        public void Close() { Open = false; }
        public void Select(int slot) { if (slot >= 0 && slot < Count) Selected = slot; }
        public void Cycle(int step) { Select((Selected + step + Count) % Count); }
        public float Left(int index, float now) { return next[index] > now ? next[index] - now : 0f; }

        public bool TryCast(float now, bool paused, float cursorX, float cursorY)
        {
            if (paused || Left(Selected, now) > 0) return false;
            if (!Open) { X = cursorX; Y = cursorY; }
            next[Selected] = now + Cooldown[Selected];
            Close();
            return true;
        }
    }
}
