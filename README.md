<p align="center"><img src="images/icon.png" width="160" alt="Afterimage icon"></p>

<h1 align="center">Afterimage</h1>

A Dalamud plugin for FINAL FANTASY XIV that remembers every boss pull and uses it on the next one: a combat radar and boss memory for [VBM (Boss Mod)](https://github.com/awgil/ffxiv_bossmod).

![The radar during a fight: danger zones in red, the way out in green](images/radar.gif)

> Early release (0.2). It has seen a lot of dungeons, trials and normal raids, and very little savage or ultimate. If something looks wrong, please open an issue with the boss and what happened.

## What it does

- **Remembers.** Every boss pull leaves a small recording on your own PC (a few KB). On the next pull it knows what comes next, how hard it hits and where people got hurt, and shows it before the cast bar does.
- **A radar of its own.** It opens when a boss fight starts and closes when it is over. Zones that hit now are red, later ones orange, the way out is green. Stacks and towers say how many people are in and how many they need. One line in large letters says what to do right now. Clicks go through it.
- **Shows the fight as figures.** Every boss gets one of 124 models, a different one each pull, and players get one of 455 looks for their job. They cast, strike, run and fall as it happens in the fight. Their effects stay underneath the danger zones, and the floor goes quiet while there is something to dodge.
- **Marks what VBM misses.** When earlier pulls have proven that an attack hits an area VBM does not show, it marks that area. Until it is proven, it only writes it down. On a first encounter it goes by two signs in the game's own data: attacks that get weaker with distance, and attacks you can hide from.
- **Helps on bosses VBM does not know yet.** It reads cast bars, head markers and what your earlier pulls showed, and gives you a simple radar and warnings.
- **Stops you from rooting yourself in a danger zone.** It holds limit breaks and Ten Chi Jin that a rotation queued while a zone is about to go off on you. Limit breaks you press yourself are left alone.

![The window in a fight: red pillars where people got hurt on earlier pulls, and a list of what lands next](images/memory.gif)

*The red pillars are where people got hurt by the next attack on earlier pulls, green is where nobody was. Below: what lands next, how much of your HP it costs, and how sure it is.*

![Twelve of the 124 boss models, striking and casting](images/bosses.gif)

The window also keeps your last pulls, the fights that need work, and how each job is doing:

![A walk through the pages of the window](images/window.gif)

## What you need

- **VBM (Boss Mod)**, from its own repository: `https://puni.sh/api/repository/veyn`

Afterimage does not press your buttons. VBM does that, with its own rotation modules. BossMod Reborn is a different plugin and is not supported.

## Install

1. In game, type `/xlsettings` and open **Experimental**.
2. Under **Custom Plugin Repositories**, paste this URL, press **+**, tick **Enabled**, then **Save and Close**:
   ```
   https://raw.githubusercontent.com/CalebFrums/Afterimage/main/repo.json
   ```
3. Type `/xlplugins`, search for **Afterimage** and install it.
4. Type `/afterimage`, open **Settings** and press **Install** next to **VBM module**. That copies one file into `%APPDATA%\vbm\modules`, where VBM loads it by itself. **Remove** takes it out again.
5. In VBM, open the autorotation preset you use and add **Afterimage Guard** (under *AI*). Put it after your job and AI modules and **before Automatic movement**.

Step 5 matters: the memory only records while a preset with Afterimage Guard in it is active.

## How to use it

- `/afterimage` opens or closes the window.
- `/afterimage radar` switches the radar in fights on or off.
- `/afterimage move` unlocks the radar so you can drag and resize it; the same command locks it again.
- **Pulls**: mark a pull good or bad. Bad ones go to the top of **Needs work**.
- **Settings**: colours, turning with the camera, job names, 3D and motion.

What Afterimage Guard does in a fight can be switched off one by one in the VBM preset: *Hold lock-ins*, *Your own limit breaks*, *Leave zones early* (off by default), *Mitigate predicted hits*, *No casts in due zones*, *Learn from what hurt you*, *Mark what VBM misses*, *Bosses without a module*, *Learned warnings*.

## Good to know

- **VBM's custom combos** (a hotbar button bound to a preset) see the hits Afterimage predicts, but not the danger zones it adds, and it cannot hold casts for them. For that, run a normal active preset with Afterimage Guard in it.
- **Mitigation is basic.** Afterimage Guard uses a few actions itself (Third Eye / Tengentsu, Feint, Troubadour, Shade Shift). Everything else depends on the VBM rotation module you use, and those do not know how hard a hit will be.
- **Made for dungeons, trials and raids.** Everywhere else it stays out of the way.
- **Your recordings stay on your PC**, in `%APPDATA%\vbm\afterimage`. The plugin makes no network requests.
- **VBM updates can break it** until it is built again for the new version. If fights stop being recorded after a VBM update, look for an Afterimage update.
- Please report problems **here**, not to VBM. If VBM itself misbehaves, press **Remove** first and try again.
- This is a hobby project, shared as it is. Like every Dalamud plugin it is outside the game's terms of service, so use it at your own risk.

## Build it yourself

With XIVLauncher and VBM installed and the .NET 10 SDK:

```powershell
./build.ps1
```

It builds the VBM module (`Brain`) first and then the plugin (`Plugin`) that carries it. The result is `Plugin\bin\Release\Afterimage\latest.zip`.

## Credits

- [VBM (Boss Mod)](https://github.com/awgil/ffxiv_bossmod) by awgil, xan and contributors: everything here stands on it.
- [BossMod Reborn](https://github.com/FFXIV-CombatReborn/BossmodReborn) and VBM: their boss modules were the reference for which attacks can be hidden from behind cover.
- [cactbot](https://github.com/OverlayPlugin/cactbot): the boss timelines, so that a first pull is not a blind one.

None of them made, checked or endorsed Afterimage. Licences: [THIRD-PARTY.md](THIRD-PARTY.md). Afterimage itself is under the [MIT licence](LICENSE); fork it, change it, build on it.
