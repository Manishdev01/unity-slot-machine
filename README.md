# Unity Slot Machine

A classic 3-reel slot machine built in Unity (C#, uGUI) using the art pack provided with the assignment.
Pull the lever (or press **SPIN** / **Space**), line up three matching symbols on the payline, and chase the
progressive jackpot.

> **Play it:** open the WebGL build in [`Build/WebGL`](Build/WebGL) - see [Running the WebGL build](#running-the-webgl-build).

---

## Game overview

| | |
|---|---|
| **Reels** | 3 reels, 1 payline (the middle row, marked by the arrows) |
| **Win rule** | The player wins when **all reels show the same symbol** on the payline |
| **Bets** | 10 / 50 / 100 credits, changed with the arrow buttons |
| **Start balance** | 1,000 credits (saved between sessions; refill offered when you run out) |
| **Controls** | Click the lever, click **SPIN**, or press **Space / Enter**. Press again while spinning to slam-stop the reels |

### Paytable

| Symbols | Pays | Bonus | Weight per reel | P(win) |
|---|---|---|---|---|
| 7 7 7 | 50 x bet | **+ progressive jackpot** | 10 % | 0.10 % |
| BAR BAR BAR | 30 x bet | **+ 5 free spins** | 15 % | 0.34 % |
| Bell Bell Bell | 10 x bet | - | 30 % | 2.70 % |
| Cherry Cherry Cherry | 5 x bet | - | 45 % | 9.11 % |

Hit frequency is about **12 %** and the line return-to-player is **87.7 %**; free spins and the jackpot bring the total
to roughly **95-99 %** depending on bet size. These numbers come from the data assets and can be checked in the editor with
**Slot Game > Simulate RTP** (exact maths + 1,000,000-spin Monte-Carlo run of the real engine).

---

## Running the WebGL build

WebGL builds must be served over HTTP (browsers block `file://` loading), so double-clicking `index.html` will not work.

```bash
# from the repository root - any static server works, e.g. Python 3:
cd Build/WebGL
python -m http.server 8000
# then open http://localhost:8000 in Chrome, Edge or Firefox
```

Alternatives: `npx http-server Build/WebGL`, or the VS Code "Live Server" extension.
The build is exported **uncompressed**, so it also works on GitHub Pages or any static host with no server configuration.

## Opening the project in Unity

1. Install **Unity 2022.3 LTS or Unity 6** with the **WebGL Build Support** module (Unity Hub > Installs > Add modules).
2. Unity Hub > **Add > Add project from disk** > select this folder.
3. In the editor menu run **Slot Game > Setup Project**. This generates the prefabs, animation clips/controllers and the
   scene `Assets/Scenes/SlotGame.unity` from code, then opens it.
4. Press **Play**.
5. **Slot Game > Build WebGL** writes the build to `Build/WebGL`.

Steps 3 and 5 can also be run headless: `Tools\build-webgl.bat "C:\...\Unity.exe"`.

Unit tests: **Window > General > Test Runner > EditMode > Run All**.

---

## Bonus features

- **Progressive jackpot** - 5 % of every paid bet feeds a pool shown on the machine; three 7s pay the line win *plus* the whole pool, which then re-seeds.
- **Free spins** - three BARs award 5 free spins that play automatically at the current bet (more BARs during free spins add more).
- **Anticipation** - when the first two reels already show a bonus symbol (BAR or 7), the last reel spins longer with a rising sound.
- **Pull-lever interaction** - the lever is clickable and animates a pull (sprite-swap Animator clip).
- **Slam stop** - pressing spin again while the reels move stops them quickly (on the same, pre-decided result).
- **Win celebration** - pulsing winning symbols, animated banner, credit/win count-up with coin sounds.
- **Persistence** - credits, bet, free spins and jackpot are saved (PlayerPrefs; IndexedDB on WebGL).
- **Sound effects** - lever, reel loop, reel stop, anticipation, win, jackpot, coins (synthesized for this project, since the art pack had no audio).
- **RTP simulator** and **unit tests** to prove the maths is what the paytable says.

---

## Thought process / approach

**1. Decide first, animate second.** A spin asks the pure-C# `SlotEngine` for the outcome *before* anything moves.
Each reel then animates towards its pre-decided symbol. Animation timing, frame rate, slam-stops or anticipation can
therefore never change a result - the same way real machines work.

**2. Fair, testable RNG.** Every reel is an independent weighted draw (`WeightedSymbolPicker`: a cumulative-weight
table and one uniform roll in `[0, totalWeight)`). The random source sits behind `IRandomProvider`, so the game uses a
GUID-seeded `System.Random` (works on WebGL, where the crypto RNG does not), while tests and the RTP simulator use fixed
seeds or scripted rolls. Cosmetic symbols that scroll past use a *separate* random stream, so they can never influence
the real outcome.

**3. Data-driven rules.** Symbols (sprite, weight, multiplier, bonus) and the economy (bets, starting credits, jackpot
seed/contribution) are ScriptableObjects in `Assets/Data`. The paytable UI is generated from that data, so what the
player reads always matches what the code pays.

**4. Reel feel.** Each reel is a ring of 5 recycled symbol views in a `RectMask2D` window. The strip scrolls down and,
on each wrap, the bottom symbol is re-used at the top. To stop, the remaining distance to the target is computed
exactly and the incoming symbols are queued, so the target always lands on the payline. Motion:
wind-up nudge > ease-in acceleration > constant speed (with vertical stretch as fake motion blur) > **ease-out cubic
deceleration whose starting velocity equals the spin speed** (no visible jerk) > small overshoot bounce, with staggered
starts/stops between reels.

**5. Clean separation.**
- `SlotGame.Core` - pure rules (engine, RNG, evaluator, wallet, bets, jackpot). No MonoBehaviours; unit-tested.
- `SlotGame.Gameplay` - `Reel`, `SymbolView`, `LeverView` and `SlotMachineController`, which sequences a spin as a small state machine (Idle > Spinning > Celebrating).
- `SlotGame.UI` - HUD, popup, win banner, paytable (views only, no game rules).
- `SlotGame.Audio` - one `AudioManager`.
- `SlotGame.EditorTools` - setup, WebGL build and RTP tools. Assembly definitions keep these layers separate.

**6. Reproducible scene.** Instead of a hand-made scene that is hard to review in a diff, `Slot Game > Setup Project`
builds the scene, prefabs and animations from code and places the reels and lever using pixel coordinates measured from
the provided machine artwork. Re-running it always gives the same result, and data assets are preserved.

---

## Project structure

```
Assets/
  Scripts/
    Core/          SymbolDefinition, SlotConfig, SlotEngine, WeightedSymbolPicker, PaytableEvaluator,
                   SpinOutcome, Wallet, BetSelector, JackpotPool, IRandomProvider
    Gameplay/      SlotMachineController, Reel, SymbolView, LeverView, SpinTiming
    UI/            HudView, PopupView, WinBanner, PaytableView, PaytableRow, NumberFormat
    Audio/         AudioManager
    Editor/        SlotGameSetup, SceneFactory, PrefabFactory, AnimationFactory, UiFactory,
                   SpriteImportSettings, WebGLBuilder, RtpSimulator
  Prefabs/         Symbol, Reel, PaytableRow, WinBanner, Popup            (generated)
  Animations/      Lever, WinBanner, Popup controllers + clips            (generated)
  UI/Sprites/      Provided art (button sheets sliced into per-state sprites)
  Sounds/          Sound effects
  Data/            Symbol and SlotConfig assets                          (generated, then tunable)
  Scenes/          SlotGame.unity                                         (generated)
  Tests/EditMode/  Unit tests for the slot maths
Build/WebGL/       WebGL build
Tools/             Headless setup + build script
```

## Credits

- Art: asset pack supplied with the assignment.
- Sound effects: synthesized procedurally for this project.
- Code: Manish Kumar.
