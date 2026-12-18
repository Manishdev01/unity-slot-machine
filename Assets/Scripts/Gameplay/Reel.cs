using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// A single reel drawn as an endless strip of <see cref="SymbolView"/>s inside a masked window.
    ///
    /// The strip scrolls downwards. Instead of moving a long texture, a small ring of symbol views is
    /// re-used: every time the strip moves one "pitch", the bottom symbol is dropped and a new one is
    /// inserted at the top. To stop on a pre-decided symbol, the exact remaining distance is computed
    /// and the symbols that will scroll in are queued, so the target always lands precisely on the payline.
    ///
    /// Motion: wind-up nudge -> ease-in acceleration -> constant speed -> ease-out cubic deceleration whose
    /// starting velocity matches the spin speed (no visible jerk) -> small overshoot bounce.
    /// </summary>
    public sealed class Reel : MonoBehaviour
    {
        [Serializable]
        public sealed class MotionSettings
        {
            [Tooltip("Vertical distance between symbol centres (in reel-local units).")]
            public float symbolPitch = 100f;
            public Vector2 symbolSize = new Vector2(96f, 96f);

            [Header("Spin")]
            public float maxSpeed = 2400f;
            public float accelerationTime = 0.25f;
            public float windUpDistance = 16f;
            public float windUpTime = 0.12f;

            [Header("Stop")]
            [Tooltip("Lower bound for the speed the deceleration starts from (fraction of max speed).")]
            [Range(0.1f, 1f)] public float minStopSpeedFactor = 0.4f;
            public float bounceDistance = 40f;
            public float bounceTime = 0.3f;
        }

        public enum ReelState
        {
            Idle,
            Spinning,
            Stopping
        }

        /// <summary>Number of symbols kept above and below the payline symbol.</summary>
        private const int Buffer = 2;
        private const int SlotCount = Buffer * 2 + 1;

        [SerializeField] private SymbolView symbolPrefab;
        [SerializeField] private RectTransform symbolContainer;
        [SerializeField] private MotionSettings motion = new MotionSettings();

        private readonly List<SymbolView> views = new List<SymbolView>(SlotCount);
        private readonly List<SymbolDefinition> strip = new List<SymbolDefinition>(SlotCount);
        private readonly Queue<SymbolDefinition> incoming = new Queue<SymbolDefinition>();

        private WeightedSymbolPicker fillerPicker;
        private Coroutine activeRoutine;
        private float phase;     // 0..pitch, how far the strip has moved past the last whole step
        private float offsetY;   // extra visual offset for wind-up / bounce
        private float speed;     // current scroll speed (units per second)

        public ReelState State { get; private set; } = ReelState.Idle;
        public bool IsIdle => State == ReelState.Idle;
        public SymbolDefinition PaylineSymbol => strip.Count > Buffer ? strip[Buffer] : null;
        public SymbolView PaylineView => views.Count > Buffer ? views[Buffer] : null;

        /// <summary>Raised the moment the reel lands (before the settle bounce) - used for the stop "thunk".</summary>
        public event Action<Reel> Landed;

        /// <param name="picker">Used to generate the cosmetic symbols that scroll past.</param>
        public void Initialize(WeightedSymbolPicker picker)
        {
            fillerPicker = picker ?? throw new ArgumentNullException(nameof(picker));
            if (symbolContainer == null) symbolContainer = (RectTransform)transform;
            if (symbolPrefab == null)
            {
                Debug.LogError($"{name}: Symbol prefab is not assigned.", this);
                return;
            }

            foreach (SymbolView v in views)
            {
                if (v != null) Destroy(v.gameObject);
            }
            views.Clear();
            strip.Clear();

            for (int i = 0; i < SlotCount; i++)
            {
                SymbolView view = Instantiate(symbolPrefab, symbolContainer);
                view.name = $"Symbol_{i}";
                RectTransform r = view.Rect;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = motion.symbolSize;
                views.Add(view);
                strip.Add(fillerPicker.Pick());
            }

            phase = 0f;
            offsetY = 0f;
            RefreshSprites();
            Layout();
        }

        public void StartSpin()
        {
            if (State != ReelState.Idle || fillerPicker == null) return;
            foreach (SymbolView v in views) v.StopWinPulse();
            incoming.Clear();
            RestartRoutine(SpinRoutine());
        }

        /// <summary>Begins decelerating so that <paramref name="target"/> lands on the payline.</summary>
        /// <param name="extraSymbols">Additional symbols to scroll through while slowing down (0 = slam stop).</param>
        public void StopAt(SymbolDefinition target, int extraSymbols)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));

            if (State == ReelState.Idle)
            {
                // Not spinning (should not normally happen) - just show the result.
                strip[Buffer] = target;
                RefreshSprites();
                return;
            }
            if (State == ReelState.Stopping) return;

            RestartRoutine(StopRoutine(target, Mathf.Max(0, extraSymbols)));
        }

        private void RestartRoutine(IEnumerator routine)
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = StartCoroutine(routine);
        }

        private IEnumerator SpinRoutine()
        {
            State = ReelState.Spinning;
            speed = 0f;

            // Wind-up: the strip nudges up a little before it starts falling, like a real reel being kicked.
            float t = 0f;
            while (t < motion.windUpTime)
            {
                t += Time.deltaTime;
                offsetY = motion.windUpDistance * Mathf.Sin(Mathf.Clamp01(t / motion.windUpTime) * Mathf.PI);
                Layout();
                yield return null;
            }
            offsetY = 0f;

            // Accelerate, then hold full speed until StopAt() takes over.
            t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float k = motion.accelerationTime > 0f ? Mathf.Clamp01(t / motion.accelerationTime) : 1f;
                speed = motion.maxSpeed * k * k; // ease-in
                Advance(speed * Time.deltaTime);
                SetBlur(speed / motion.maxSpeed);
                yield return null;
            }
        }

        private IEnumerator StopRoutine(SymbolDefinition target, int extraSymbols)
        {
            State = ReelState.Stopping;
            offsetY = 0f;
            float pitch = motion.symbolPitch;

            // Symbols that will scroll in from the top from now on, in order. The target must be followed by
            // `Buffer` more symbols so that it ends up exactly in the middle (payline) slot.
            incoming.Clear();
            for (int i = 0; i < extraSymbols; i++) incoming.Enqueue(fillerPicker.Pick());
            incoming.Enqueue(target);
            for (int i = 0; i < Buffer; i++) incoming.Enqueue(fillerPicker.Pick());

            // Finish the current partial step, then one full step per queued symbol after the first.
            float distance = (pitch - phase) + (incoming.Count - 1) * pitch;

            // Ease-out cubic: x(p) = D * (1 - (1 - p)^3). Its start velocity is 3D / T, so choosing
            // T = 3D / v0 continues seamlessly from the current spin speed.
            float v0 = Mathf.Max(speed, motion.maxSpeed * motion.minStopSpeedFactor);
            float duration = 3f * distance / v0;
            float travelled = 0f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                float inv = 1f - p;
                float x = distance * (1f - inv * inv * inv);
                Advance(x - travelled);
                travelled = x;
                SetBlur(v0 * inv * inv / motion.maxSpeed);
                yield return null;
            }

            // Absorb floating-point error: complete any step that is still pending and land exactly on zero.
            while (incoming.Count > 0)
            {
                phase = pitch;
                Advance(0f);
            }
            phase = 0f;
            speed = 0f;
            SetBlur(0f);

            if (strip[Buffer] != target)
            {
                Debug.LogWarning($"{name}: landing correction applied.", this);
                strip[Buffer] = target;
                RefreshSprites();
            }
            Layout();
            Landed?.Invoke(this);

            // Settle bounce: overshoot downwards slightly and spring back.
            t = 0f;
            while (t < motion.bounceTime)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / motion.bounceTime);
                offsetY = -motion.bounceDistance * Mathf.Sin(p * Mathf.PI) * (1f - p);
                Layout();
                yield return null;
            }
            offsetY = 0f;
            Layout();

            State = ReelState.Idle;
            activeRoutine = null;
        }

        /// <summary>Scrolls the strip down by <paramref name="distance"/>, recycling symbols as they wrap.</summary>
        private void Advance(float distance)
        {
            float pitch = motion.symbolPitch;
            phase += distance;
            bool wrapped = false;
            while (phase >= pitch)
            {
                phase -= pitch;
                strip.RemoveAt(strip.Count - 1);
                strip.Insert(0, incoming.Count > 0 ? incoming.Dequeue() : fillerPicker.Pick());
                wrapped = true;
            }
            if (wrapped) RefreshSprites();
            Layout();
        }

        private void Layout()
        {
            float pitch = motion.symbolPitch;
            for (int i = 0; i < views.Count; i++)
            {
                // Index 0 is the top of the strip; index Buffer sits on the payline when phase == 0.
                float y = (Buffer - i) * pitch - phase + offsetY;
                views[i].Rect.anchoredPosition = new Vector2(0f, y);
            }
        }

        private void RefreshSprites()
        {
            for (int i = 0; i < views.Count; i++) views[i].SetSymbol(strip[i]);
        }

        private void SetBlur(float amount)
        {
            for (int i = 0; i < views.Count; i++) views[i].SetMotionBlur(amount);
        }
    }
}
