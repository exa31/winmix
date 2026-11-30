using System;

namespace WinMix.Core
{
    /// <summary>
    /// Smooth bidirectional Anti-Ducking state machine &amp; external volume drop guard.
    /// </summary>
    public sealed class DuckingController
    {
        public bool AntiDuckingEnabled { get; set; } = true;
        public bool IsTestingDucking { get; set; }
        public float CurrentMultiplier { get; private set; } = 1.0f;

        public float TargetMultiplier(bool isCallActive)
        {
            if (!AntiDuckingEnabled && (isCallActive || IsTestingDucking))
            {
                return 0.25f;
            }
            return 1.0f;
        }

        /// <summary>
        /// Advances volume ramp smoothly so transitions between 100% and 25% never stutter:
        /// ~250ms fade UP back to 100%, ~350ms fade DOWN to 25%.
        /// </summary>
        public float Step(bool isCallActive, float dtSeconds)
        {
            float target = TargetMultiplier(isCallActive);
            float dt = Math.Clamp(dtSeconds, 0.0f, 0.2f);
            float diff = target - CurrentMultiplier;

            if (MathF.Abs(diff) < 0.002f)
            {
                CurrentMultiplier = target;
                return CurrentMultiplier;
            }

            float speed = diff > 0.0f ? (0.75f / 0.25f) : (0.75f / 0.35f);
            float maxStep = speed * dt;
            if (MathF.Abs(diff) <= maxStep)
            {
                CurrentMultiplier = target;
            }
            else
            {
                CurrentMultiplier += MathF.Sign(diff) * maxStep;
            }
            return CurrentMultiplier;
        }

        public float EffectiveVolume(float userGain, bool isCallApp)
        {
            float clamped = Math.Clamp(userGain, 0.0f, 1.0f);
            return isCallApp ? clamped : Math.Clamp(clamped * CurrentMultiplier, 0.0f, 1.0f);
        }

        /// <summary>
        /// Returns true if Windows / WhatsApp Communications ducked a non-call app session behind our back
        /// while Anti-Ducking Bypass is ON, signaling the engine to restore the full volume immediately.
        /// </summary>
        public bool ShouldLockRestore(float observedWasapiVol, float expectedUserGain, bool isCallApp, bool isCallOrDuckActive)
        {
            if (!AntiDuckingEnabled || isCallApp || !isCallOrDuckActive)
            {
                return false;
            }
            return expectedUserGain > 0.05f && observedWasapiVol < (expectedUserGain - 0.03f);
        }

        public static bool IsBluetoothHandsFreeDeviceName(string? deviceName)
        {
            if (string.IsNullOrWhiteSpace(deviceName))
            {
                return false;
            }

            string low = deviceName.Trim().ToLowerInvariant();
            return low.Contains("hands-free")
                || low.Contains("handsfree")
                || low.Contains("ag audio")
                || low.Contains("(hfp)")
                || low.Contains(" hfp");
        }
    }
}
