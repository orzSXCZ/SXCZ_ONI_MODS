using System;
namespace SXCZ.CNY {
    // Platform independent rules, also run by the command-line tests.
    internal static class Rules {
        public static readonly string[] Signs = { "鼠","牛","虎","兔","龙","蛇","马","羊","猴","鸡","狗","猪" };
        public static readonly string[] Names = { "Rat","Ox","Tiger","Rabbit","Dragon","Snake","Horse","Goat","Monkey","Rooster","Dog","Pig" };
        public static int Index(int n) { return (n % 12 + 12) % 12; }
        public static float Scale(float x) { return float.IsNaN(x) || float.IsInfinity(x) ? 1f : Math.Max(.65f,Math.Min(1.4f,x)); }
        public static string HeadClip(string state, bool moving) {
            var s = (state ?? "").ToLowerInvariant();
            if (s.Contains("sleep") || s.Contains("stun") || s.Contains("dead") || s.Contains("death") ||
                s.Contains("truss") || s.Contains("trap") || s.StartsWith("rest",StringComparison.Ordinal)) return "rest";
            if (s.StartsWith("eat",StringComparison.Ordinal) || s.Contains("_eat") || s.Contains("chew") ||
                s.Contains("tend") || s.Contains("pollinat") || s.Contains("graz") || s.Contains("feed")) return "tend";
            return moving ? "walk" : "idle";
        }
        public static string SegmentClip(bool tail, bool moving) {
            return tail ? (moving ? "tail_walk" : "tail_idle") : (moving ? "bead_walk" : "bead_idle");
        }
    }
}
