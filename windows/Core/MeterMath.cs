using System;

namespace WinMix.Core
{
    public static class MeterMath
    {
        public static float DbScale(float linearPeak)
        {
            if (linearPeak <= 0.0001f)
            {
                return 0.0f;
            }
            float db = 20.0f * MathF.Log10(MathF.Min(linearPeak, 1.5f));
            return Math.Clamp(1.0f + db / 50.0f, 0.0f, 1.0f);
        }

        public static float SmoothMeter(float previous, float target)
        {
            return target > previous ? target : MathF.Max(previous * 0.78f, target);
        }
    }
}
