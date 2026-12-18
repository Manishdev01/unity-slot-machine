using System;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>Pacing of a spin sequence. Exposed in the inspector so game feel can be tuned without code.</summary>
    [Serializable]
    public sealed class SpinTiming
    {
        [Tooltip("Delay between each reel starting.")]
        public float reelStartStagger = 0.08f;

        [Tooltip("Minimum time all reels spin before the first one stops.")]
        public float minimumSpinTime = 0.7f;

        [Tooltip("Delay between consecutive reels stopping.")]
        public float reelStopInterval = 0.3f;

        [Tooltip("Extra spin time on the last reel when the first reels already line up a bonus symbol.")]
        public float anticipationTime = 1.2f;

        [Tooltip("Symbols each reel scrolls through while slowing down.")]
        [Min(0)] public int stopExtraSymbols = 3;

        public float winCelebrationTime = 1.6f;
        public float jackpotCelebrationTime = 3.2f;

        [Tooltip("Pause before the next free spin starts automatically.")]
        public float freeSpinAutoDelay = 0.6f;
    }
}
