# Unity 2D Slot Machine

A playable 2D 3-reel arcade slot machine simulation built in **Unity 6.7 LTS (`6000.7.0f1`)** using virtual credits only, clean object-oriented C# architecture, responsive UGUI + TextMeshPro layout, procedural retro audio, and automated EditMode/PlayMode tests.

---

## Game Overview

- **Reels & Payline:** 3 vertical reels with 4 classic symbols (`7`, `BAR`, `Bell`, `Cherry`) scrolling behind `RectMask2D`-clipped windows over the supplied arcade cabinet artwork.
- **Win Condition:** Strict **three-of-a-kind** matching on the center horizontal payline (`a == b && b == c`).
- **Configurable Virtual Payouts (`DefaultSlotConfig.asset`):**
  - **3x `7`:** `50x` Bet (weight `1`)
  - **3x `BAR`:** `25x` Bet (weight `2`)
  - **3x `Bell`:** `15x` Bet (weight `3`)
  - **3x `Cherry`:** `10x` Bet (weight `4`)
- **Virtual Economy:** Starts with `1,000` virtual credits, selectable bet tiers (`10`, `25`, `50`, `100`), a manual **Reset Credits** confirmation dialog, and a **Free Refill (`+500`)** prompt when balance drops below the minimum bet.

---

## Controls & Features

- **Spin:** Click **SPIN**, click the cabinet **Lever**, or press **`Space` / `Enter`**.
- **Bet Adjustment:** Use **`<`** and **`>`** buttons to step between configured bet amounts (locked during active spins).
- **Paytable:** Click **PAYTABLE** to open the full modal rules & payout breakdown.
- **Bonus / QoL Features:**
  - **Auto-Spin (`AUTO: ON / OFF`):** Automatically chains spins while credits cover the active bet.
  - **Procedural Retro SFX (`SOUND: ON / OFF`):** Lightweight PCM `AudioClip.Create` synthesis for bet clicks, spin start, staggered reel stops, and win/jackpot fanfare (zero external audio dependencies, WebGL-compatible).
  - **Animated Win Presentation:** Smooth `Last Win` count-up, center payline pulse, and symbol highlight.

---

## Instructions to Run WebGL Build

A pre-built WebGL distribution is included in [`Build/WebGL/`](Build/WebGL/).

Because browsers restrict `file://` WebAssembly/Gzip loading, serve `Build/WebGL` over a local HTTP server:

```powershell
cd Build/WebGL
python -m http.server 8080
```

Then open **`http://localhost:8080`** in a modern desktop browser (Chrome, Edge, or Firefox).

---

## Architecture & Thought Process

- **Decoupled Domain Layer (`Assets/Scripts/Core/`):** `IRandomProvider`, `ReelStrip`, `SlotWallet`, `CenterPaylineEvaluator`, `SlotGameSession`, and `SlotMachineConfig` (`ScriptableObject`) have zero `MonoBehaviour` or UI dependencies, allowing deterministic unit testing and unbiased runtime RNG.
- **Presentation Layer (`Assets/Scripts/Runtime/`):** `SlotMachineController` coordinates `SlotGameSession` with `ReelView` (smooth wrap-around scrolling, ease-in acceleration, cubic ease-out deceleration with overshoot settle, and staggered left-to-right stopping), `LeverView`, `SlotHudView`, `PopupDialogView`, and `RetroSoundBank` using the **New Input System** (`InputSystemUIInputModule`).
- **Editor Automation (`Assets/Editor/`):** `AssetSetupUtility`, `PrefabAndSceneBuilder`, and `BuildPipelineUtility` automate sprite import configuration, prefab/scene generation, verification screenshots, and WebGL builds reproducibly via Unity batchmode.

---

## Project Structure

```text
Assets/
  Editor/              # AssetSetupUtility, PrefabAndSceneBuilder, BuildPipelineUtility, batch verification
  Prefabs/             # SymbolCell.prefab, ReelColumn.prefab, PaytableRow.prefab
  ProvidedAssets/      # Original supplied sprites (PNGs preserved untouched)
  Scenes/              # MainGame.unity (primary build scene)
  ScriptableObjects/   # DefaultSlotConfig.asset (weights, multipliers, bet steps, timing)
  Scripts/
    Core/              # Pure C# domain logic & ScriptableObject config (SlotMachine.Core)
    Runtime/           # MonoBehaviour controllers, reel/lever/HUD views, SFX (SlotMachine.Runtime)
  Tests/
    EditMode/          # 17 unit & 10,000-spin Monte Carlo regression tests
    PlayMode/          # 7 end-to-end scene, UI, animation, win, and polish tests
Build/
  WebGL/               # Playable WebGL build output (index.html + Build/ + TemplateData/)
```

---

## Automated Verification

- **EditMode (`SlotMachine.Tests.EditMode`):** 17/17 passing (RNG weights, wallet/bet clamping, strict 3-of-a-kind evaluation, state machine transitions, 10,000-spin Monte Carlo distribution).
- **PlayMode (`SlotMachine.Tests.PlayMode`):** 7/7 passing (Input System `EventSystem`, responsive scene/modal hierarchy, RNG-to-visual outcome parity, staggered reel stop ordering, win presentation, mute/auto-spin controls).
