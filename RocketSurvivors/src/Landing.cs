using System;

namespace RocketSurvivors
{
    // A negative height marks any column without a suitable exposed surface.
    internal sealed class Landing
    {
        internal readonly int Center;
        internal readonly int Radius;
        internal readonly int Lowest;
        internal readonly int Highest;
        internal readonly int Deck;
        private readonly int[] ground;

        private Landing(int[] ground, int center, int radius, int low, int high, int sky)
        {
            this.ground = ground;
            Center = center;
            Radius = radius;
            Lowest = low;
            Highest = high;
            Deck = Math.Min(sky - 6, high + 20);
        }

        internal int Height(int dx) => ground[Center + dx];

        internal int Seat(int index, int count)
        {
            if (count == 1) return 0;
            int spread = Math.Min(3, Radius);
            return -spread + (int)Math.Round((2.0 * spread * index) / (count - 1));
        }

        internal static Landing Find(int[] heights, int sky, int people, int preferred)
        {
            if (people < 1 || people > 3) return null;
            // Prefer a full-width stretch. A narrow ridge can still support the same crew.
            foreach (int radius in new[] { 5, 4, 3, 2, 1 })
            {
                Landing best = null;
                int bestCost = int.MaxValue;
                for (int center = 8; center < heights.Length - 8; center++)
                {
                    int low = int.MaxValue, high = -1;
                    bool good = true;
                    for (int j = center - radius; j <= center + radius; j++)
                    {
                        int h = heights[j];
                        if (h < 0 || sky - h < 12 ||
                            (j > center - radius && Math.Abs(h - heights[j - 1]) > 1))
                        {
                            good = false;
                            break;
                        }
                        low = Math.Min(low, h);
                        high = Math.Max(high, h);
                    }
                    if (!good || high - low > 3) continue;
                    int cost = 16 * (high - low) + Math.Abs(center - preferred)
                        + Math.Max(0, 26 - (sky - high)) * 3;
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    best = new Landing(heights, center, radius, low, high, sky);
                }
                if (best != null) return best;
            }
            return null;
        }
    }
}
