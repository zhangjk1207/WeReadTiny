namespace WeReadStealth
{
    internal static class OpacityPolicy
    {
        internal const int MinimumPercent = 30;
        internal const int MaximumPercent = 100;

        internal static readonly int[] Presets = { 100, 80, 60, 40 };

        internal static int Next(int currentPercent)
        {
            foreach (int preset in Presets)
            {
                if (preset < currentPercent)
                {
                    return preset;
                }
            }

            return Presets[0];
        }

        internal static int Clamp(int percentage)
        {
            if (percentage < MinimumPercent)
            {
                return MinimumPercent;
            }

            if (percentage > MaximumPercent)
            {
                return MaximumPercent;
            }

            return percentage;
        }
    }
}
