# Nector for iPhone (built by GitHub, no Mac needed)

This repository holds the whole Nector system:

- `Nector/`, `project.yml`, `.github/` : the iPhone app (SwiftUI) and the GitHub build file
- `WindowsApp/NectorPC/` : your Windows app (Visual Studio 2013), kept as it is. GitHub does not build it.

## Get the iPhone app

1. Create a **private** repository on GitHub (private, because the files contain your worker key).
2. Upload everything in this folder to it (keep the folder names). The hidden `.github` folder must be included.
3. Open the **Actions** tab. The workflow "Build iPhone app (unsigned IPA)" starts by itself. If not, press **Run workflow**.
4. When it is green (about 5 to 10 minutes), open the run and download **Nector-ipa**. Unzip it to get `Nector.ipa`.
5. Install `Nector.ipa` on the iPhone with Sideloadly, the same way as your other apps.

If the run fails, open the red step, copy the first error line and send it to me.

## What is the same as the PC app

Learn (56 lessons, 15 practical lessons, illustrated pages), Quiz (79 questions), Calculator, Trade (practice terminal),
Signals chat (same commands and same Nector bot), Olymp Trade and MetaTrader 5 tabs with Auto scan, GET READY then ENTER NOW,
Signals only, Pairs, Won / Lost, History, Telegram alerts, Twelve Data key rotation, strict and fast signal modes.
Both trading sites open when the app starts, stay open, and each keeps its own login.
When a signal comes, its pair opens by itself on both sites. The app never presses Buy or Sell.

## What has to be different on an iPhone

- Progress, history and your name are saved on the phone (no MySQL, no login password).
- The scan checks Twelve Data prices only. Reading candles from a screenshot of the chart is not possible on iPhone.
- Screenshot chat and the Anthropic key command are left out because they depend on that screen reading.
- The scan only runs while the app is open on screen (iOS stops apps in the background).
- The pair set-up on Olymp Trade and MetaTrader 5 is untested on the live sites. If it cannot find the pair it says so.

First steps in the app: Signals tab, type `key YOUR_TWELVE_DATA_KEY`. Then log in to Olymp Trade and MetaTrader 5 once.
