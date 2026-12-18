using System.Collections;
using System.Collections.Generic;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Orchestrates the game: takes the bet, asks the <see cref="SlotEngine"/> for an outcome, plays the reel
    /// animation towards that outcome, then pays out and celebrates. Game rules live in SlotGame.Core;
    /// this class only sequences them and drives the views.
    /// </summary>
    public sealed class SlotMachineController : MonoBehaviour
    {
        private const string CreditsKey = "SlotGame.Credits";
        private const string JackpotKey = "SlotGame.Jackpot";
        private const string FreeSpinsKey = "SlotGame.FreeSpins";
        private const string BetIndexKey = "SlotGame.BetIndex";

        private enum MachineState
        {
            Idle,
            Spinning,
            Celebrating
        }

        [Header("Data")]
        [SerializeField] private SlotConfig config;

        [Header("Machine")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private LeverView lever;
        [SerializeField] private AudioManager audioManager;

        [Header("UI")]
        [SerializeField] private HudView hud;
        [SerializeField] private WinBanner winBanner;
        [SerializeField] private PopupView popup;
        [SerializeField] private PaytableView paytable;
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;
        [SerializeField] private Button exitButton;

        [Header("Feel")]
        [SerializeField] private SpinTiming timing = new SpinTiming();
        [Tooltip("Save credits, bet, free spins and jackpot between sessions (PlayerPrefs / IndexedDB on WebGL).")]
        [SerializeField] private bool persistProgress = true;

        private SlotEngine engine;
        private Wallet wallet;
        private BetSelector betSelector;
        private JackpotPool jackpot;
        private MachineState state = MachineState.Idle;
        private int freeSpins;
        private bool quickStopRequested;

        private void Awake()
        {
            if (!Validate())
            {
                enabled = false;
                return;
            }

            // Outcome RNG and the cosmetic "filler" RNG are separate streams, so the symbols that merely
            // scroll past can never influence (or be correlated with) the real results.
            engine = new SlotEngine(new WeightedSymbolPicker(config.Symbols, new SystemRandomProvider()), reels.Length);
            var fillerPicker = new WeightedSymbolPicker(config.Symbols, new SystemRandomProvider());

            wallet = new Wallet(LoadInt(CreditsKey, config.StartingCredits));
            betSelector = new BetSelector(config.BetOptions, LoadInt(BetIndexKey, 0));
            jackpot = new JackpotPool(config.JackpotSeed, config.JackpotContribution,
                persistProgress ? PlayerPrefs.GetFloat(JackpotKey, -1f) : -1f);
            freeSpins = LoadInt(FreeSpinsKey, 0);

            foreach (Reel reel in reels)
            {
                reel.Initialize(fillerPicker);
                reel.Landed += HandleReelLanded;
            }
        }

        private void Start()
        {
            betSelector.Changed += HandleBetChanged;
            jackpot.Changed += hud.SetJackpot;

            spinButton.onClick.AddListener(OnSpinPressed);
            betUpButton.onClick.AddListener(OnBetUp);
            betDownButton.onClick.AddListener(OnBetDown);
            exitButton.onClick.AddListener(OnExitPressed);
            lever.Pulled += OnSpinPressed;
            popup.ButtonPressed += PlayClick;

            paytable.Populate(config.Symbols, reels.Length);
            hud.SetCredits(wallet.Credits, false);
            hud.SetBet(betSelector.Current);
            hud.SetWin(0, false);
            hud.SetJackpot(jackpot.Value);
            hud.SetFreeSpins(freeSpins);
            hud.SetStatus(freeSpins > 0 ? "You have free spins! Press SPIN" : "Pull the lever or press SPIN");
            winBanner.Hide();
            RefreshInteractable();

            if (freeSpins == 0 && !wallet.CanAfford(betSelector.Minimum)) ShowOutOfCredits();
        }

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) OnSpinPressed();
#endif
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit() => Save();

        // ---------------------------------------------------------------- input

        /// <summary>SPIN button, lever and Space all land here. Pressing again while spinning slams the reels.</summary>
        public void OnSpinPressed()
        {
            ClearUiSelection();
            if (!enabled || popup.IsOpen) return;

            switch (state)
            {
                case MachineState.Spinning:
                    quickStopRequested = true;
                    return;
                case MachineState.Celebrating:
                    return;
                default:
                    TryStartSpin();
                    return;
            }
        }

        private void OnBetUp()
        {
            ClearUiSelection();
            if (!CanChangeBet()) return;
            betSelector.Increase();
            PlayClick();
        }

        private void OnBetDown()
        {
            ClearUiSelection();
            if (!CanChangeBet()) return;
            betSelector.Decrease();
            PlayClick();
        }

        private void OnExitPressed()
        {
            ClearUiSelection();
            if (state != MachineState.Idle) return;
            PlayClick();
            popup.Show("Leave the slot machine?\nYour credits are saved.", QuitGame, null);
        }

        // ---------------------------------------------------------------- spin flow

        private void TryStartSpin()
        {
            bool isFreeSpin = freeSpins > 0;
            int stake = betSelector.Current;

            if (isFreeSpin)
            {
                freeSpins--;
                hud.SetFreeSpins(freeSpins);
            }
            else
            {
                if (!wallet.TrySpend(stake))
                {
                    audioManager.Play(SoundId.Error);
                    ShowOutOfCredits();
                    return;
                }
                jackpot.Contribute(stake);
                hud.SetCredits(wallet.Credits, false);
            }

            StartCoroutine(SpinSequence(stake, isFreeSpin));
        }

        private IEnumerator SpinSequence(int stake, bool isFreeSpin)
        {
            state = MachineState.Spinning;
            quickStopRequested = false;
            RefreshInteractable();
            Save();

            // The result is decided here, before anything moves. The reels are only told where to land.
            SpinOutcome outcome = engine.Spin(stake);

            winBanner.Hide();
            hud.SetWin(0, false);
            hud.SetStatus(isFreeSpin ? $"FREE SPIN!  ({freeSpins} left)" : "Good luck!");
            lever.PlayPull();
            audioManager.Play(SoundId.LeverPull);
            audioManager.StartReelLoop();

            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].StartSpin();
                if (i < reels.Length - 1) yield return WaitUnlessQuickStop(timing.reelStartStagger);
            }

            yield return WaitUnlessQuickStop(timing.minimumSpinTime);

            for (int i = 0; i < reels.Length; i++)
            {
                if (i > 0) yield return WaitUnlessQuickStop(timing.reelStopInterval);

                if (!quickStopRequested && IsAnticipationReel(outcome.Symbols, i))
                {
                    hud.SetStatus("Come on...!");
                    audioManager.Play(SoundId.Anticipation);
                    yield return WaitUnlessQuickStop(timing.anticipationTime);
                }

                reels[i].StopAt(outcome.Symbols[i], quickStopRequested ? 0 : timing.stopExtraSymbols);
            }

            while (!AllReelsIdle()) yield return null;
            audioManager.StopReelLoop();

            yield return ResolveOutcome(outcome);

            state = MachineState.Idle;
            RefreshInteractable();
            Save();

            if (freeSpins > 0)
            {
                yield return new WaitForSeconds(timing.freeSpinAutoDelay);
                if (state == MachineState.Idle && !popup.IsOpen) TryStartSpin();
            }
            else if (!wallet.CanAfford(betSelector.Minimum))
            {
                ShowOutOfCredits();
            }
        }

        private IEnumerator ResolveOutcome(SpinOutcome outcome)
        {
            if (!outcome.IsWin)
            {
                hud.SetStatus(freeSpins > 0 ? $"{freeSpins} free spins left" : "No win this time - try again!");
                yield break;
            }

            state = MachineState.Celebrating;
            RefreshInteractable();

            int total = outcome.Payout;
            if (outcome.IsJackpot) total += jackpot.Claim();
            wallet.Add(total);

            if (outcome.FreeSpinsAwarded > 0)
            {
                freeSpins += outcome.FreeSpinsAwarded;
                hud.SetFreeSpins(freeSpins);
            }

            foreach (Reel reel in reels) reel.PaylineView.PlayWinPulse();

            string banner = outcome.IsJackpot
                ? $"JACKPOT!\n+{NumberFormat.Credits(total)}"
                : $"WIN  +{NumberFormat.Credits(total)}";
            if (outcome.FreeSpinsAwarded > 0) banner += $"\n+{outcome.FreeSpinsAwarded} FREE SPINS";
            winBanner.Show(banner);

            hud.SetStatus(outcome.IsJackpot
                ? "JACKPOT! Three 7s!"
                : $"Three {outcome.WinningSymbol.DisplayName}s!  x{outcome.WinningSymbol.PayoutMultiplier}");
            hud.SetWin(total, true);
            hud.SetCredits(wallet.Credits, true);

            audioManager.Play(outcome.IsJackpot ? SoundId.Jackpot : SoundId.Win);
            audioManager.PlayCoinShower(hud.CountUpDuration);

            yield return new WaitForSeconds(outcome.IsJackpot ? timing.jackpotCelebrationTime : timing.winCelebrationTime);
        }

        /// <summary>
        /// Builds suspense on the last reel when every earlier reel already shows the same bonus symbol
        /// (BAR or 7) - one more and it's free spins or the jackpot.
        /// </summary>
        private static bool IsAnticipationReel(IReadOnlyList<SymbolDefinition> symbols, int reelIndex)
        {
            if (reelIndex != symbols.Count - 1 || reelIndex < 1) return false;
            SymbolDefinition first = symbols[0];
            if (first.Bonus == SymbolBonus.None) return false;
            for (int i = 1; i < reelIndex; i++)
            {
                if (symbols[i] != first) return false;
            }
            return true;
        }

        private IEnumerator WaitUnlessQuickStop(float seconds)
        {
            float t = 0f;
            while (t < seconds && !quickStopRequested)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        private bool AllReelsIdle()
        {
            foreach (Reel reel in reels)
            {
                if (!reel.IsIdle) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- helpers

        private void HandleReelLanded(Reel reel) => audioManager.Play(SoundId.ReelStop);

        private void HandleBetChanged(int bet)
        {
            hud.SetBet(bet);
            RefreshInteractable();
            Save();
        }

        private bool CanChangeBet() => state == MachineState.Idle && freeSpins == 0 && !popup.IsOpen;

        private void RefreshInteractable()
        {
            bool idle = state == MachineState.Idle;
            spinButton.interactable = state != MachineState.Celebrating;
            betUpButton.interactable = idle && freeSpins == 0 && betSelector.CanIncrease;
            betDownButton.interactable = idle && freeSpins == 0 && betSelector.CanDecrease;
            exitButton.interactable = idle;
        }

        private void ShowOutOfCredits()
        {
            string message = $"Out of credits!\nRefill {NumberFormat.Credits(config.RefillCredits)} credits?";
            popup.Show(message,
                () =>
                {
                    wallet.Add(config.RefillCredits);
                    hud.SetCredits(wallet.Credits, true);
                    hud.SetStatus("Credits refilled - good luck!");
                    audioManager.PlayCoinShower(hud.CountUpDuration);
                    Save();
                },
                () => hud.SetStatus("Not enough credits - lower your bet or refill."));
        }

        private void QuitGame()
        {
            Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            popup.Show("Thanks for playing!\nClose the browser tab to exit.", null, null, false);
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Buttons stay "selected" after a click, and the EventSystem would then also submit them when Space is
        /// pressed - firing a second spin input. Clearing the selection keeps Space handled in one place.
        /// </summary>
        private static void ClearUiSelection()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void PlayClick() => audioManager.Play(SoundId.Click);

        private int LoadInt(string key, int fallback) => persistProgress ? PlayerPrefs.GetInt(key, fallback) : fallback;

        private void Save()
        {
            if (!persistProgress || wallet == null) return;
            PlayerPrefs.SetInt(CreditsKey, wallet.Credits);
            PlayerPrefs.SetInt(BetIndexKey, betSelector.Index);
            PlayerPrefs.SetInt(FreeSpinsKey, freeSpins);
            PlayerPrefs.SetFloat(JackpotKey, jackpot.Value);
            PlayerPrefs.Save();
        }

        private bool Validate()
        {
            var missing = new List<string>();
            if (config == null) missing.Add(nameof(config));
            else if (config.Symbols.Count == 0) missing.Add("config.Symbols");
            if (reels == null || reels.Length == 0) missing.Add(nameof(reels));
            if (lever == null) missing.Add(nameof(lever));
            if (audioManager == null) missing.Add(nameof(audioManager));
            if (hud == null) missing.Add(nameof(hud));
            if (winBanner == null) missing.Add(nameof(winBanner));
            if (popup == null) missing.Add(nameof(popup));
            if (paytable == null) missing.Add(nameof(paytable));
            if (spinButton == null) missing.Add(nameof(spinButton));
            if (betUpButton == null) missing.Add(nameof(betUpButton));
            if (betDownButton == null) missing.Add(nameof(betDownButton));
            if (exitButton == null) missing.Add(nameof(exitButton));

            if (missing.Count > 0)
            {
                Debug.LogError($"SlotMachineController is missing references: {string.Join(", ", missing)}. " +
                               "Run 'Slot Game > Setup Project' to rebuild the scene.", this);
                return false;
            }
            if (config.ReelCount != reels.Length)
            {
                Debug.LogWarning($"Config expects {config.ReelCount} reels but the scene has {reels.Length}; using the scene's reels.", this);
            }
            return true;
        }
    }
}
