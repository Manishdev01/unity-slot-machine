using System.Collections;
using UnityEngine;

namespace SlotGame.Audio
{
    public enum SoundId
    {
        Click,
        LeverPull,
        ReelStop,
        Anticipation,
        Win,
        Jackpot,
        Coin,
        Error
    }

    /// <summary>Central place for all sound effects: one-shot SFX plus the looping reel-spin sound.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource loopSource;

        [Header("Clips")]
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip leverPull;
        [SerializeField] private AudioClip reelSpinLoop;
        [SerializeField] private AudioClip reelStop;
        [SerializeField] private AudioClip anticipation;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip jackpot;
        [SerializeField] private AudioClip coin;
        [SerializeField] private AudioClip error;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float loopVolume = 0.35f;
        [SerializeField] private float coinInterval = 0.09f;

        private Coroutine coinRoutine;

        private void Awake()
        {
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            if (loopSource == null) loopSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            loopSource.playOnAwake = false;
            loopSource.loop = true;
        }

        public void Play(SoundId id)
        {
            AudioClip clip = Resolve(id);
            if (clip != null) sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void StartReelLoop()
        {
            if (reelSpinLoop == null || loopSource.isPlaying) return;
            loopSource.clip = reelSpinLoop;
            loopSource.volume = loopVolume;
            loopSource.Play();
        }

        public void StopReelLoop() => loopSource.Stop();

        /// <summary>Rapid coin ticks while the win counter rolls up.</summary>
        public void PlayCoinShower(float duration)
        {
            if (coinRoutine != null) StopCoroutine(coinRoutine);
            coinRoutine = StartCoroutine(CoinShower(duration));
        }

        private IEnumerator CoinShower(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                Play(SoundId.Coin);
                yield return new WaitForSeconds(coinInterval);
                elapsed += coinInterval;
            }
            coinRoutine = null;
        }

        private AudioClip Resolve(SoundId id)
        {
            switch (id)
            {
                case SoundId.Click: return click;
                case SoundId.LeverPull: return leverPull;
                case SoundId.ReelStop: return reelStop;
                case SoundId.Anticipation: return anticipation;
                case SoundId.Win: return win;
                case SoundId.Jackpot: return jackpot;
                case SoundId.Coin: return coin;
                case SoundId.Error: return error;
                default: return null;
            }
        }
    }
}
