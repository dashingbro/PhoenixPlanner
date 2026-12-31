# Phoenix Planner

<p align="center">
   <img width="300" height="300" alt="Phoenix Planner icon" src=".github/icon.png"/><br><br>
   A customized fork of <a href="https://github.com/ArduPilot/MissionPlanner">Mission Planner</a> based on
   <a href="https://github.com/Titan-Dynamics/TitanPlanner">TitanPlanner</a> by Titan Dynamics, with a new
   Phoenix Planner identity (icon, splash screen and menu logo) and enhanced UI/UX.
</p>

---

## Enhancements

This fork builds on TitanPlanner and implements every feature we've always yearned for with considerable UI/UX upgrades, a reworked HUD, a real-time 3D map with vehicle rendering (and ADSB), an overhauled parameter editor and tab layout, a Betaflight-style motor setup, USB auto-connect, offline map packs for air-gapped planning, a one-click fixed wing autoland sequence, several aircraft flown from one ground station with a stacked orbit command, and dozens of large improvements throughout the app.

**See [CHANGES.md](CHANGES.md) for the full list of features and fixes in this fork.**

---

## Installation

### Windows (Recommended)

Grab the latest installer from [Releases](https://github.com/dashingbro/PhoenixPlanner/releases/latest). The app will notify you on updates from then on.


> **Builds:** GitHub Actions (`.github/workflows/main.yml`) builds and publishes the installer
> (`PhoenixPlanner-Installer.msi`) and `PhoenixPlanner.zip` to Releases on every push to `master`.

### Building from Source

Requires Visual Studio 2022.

```bash
git clone https://github.com/dashingbro/PhoenixPlanner.git
cd PhoenixPlanner
git submodule update --init
```

Open `MissionPlanner.sln` in Visual Studio 2022 and Build.

### Linux (Mono)

```bash
sudo apt install mono-complete mono-runtime libmono-system-windows-forms4.0-cil \
    libmono-system-core4.0-cil libmono-winforms4.0-cil libmono-corlib4.0-cil \
    libmono-system-management4.0-cil libmono-system-xml-linq4.0-cil

mono MissionPlanner.exe
```

See [Linux/README.md](Linux/README.md) for the upstream build (`./Linux/build.sh`) and launch (`./Linux/run.sh`) scripts. The prebuilt Linux and macOS downloads that document links to are published by upstream only; this fork ships Windows releases.

---

## Platform Support

| Platform | Status |
|----------|--------|
| Windows | ✅ Full Support |
| Linux (Mono) | ⚠️ WIP |
| macOS | ⚠️ WIP |
| Android | ⚠️ WIP |
| iOS | ⚠️ WIP |

---

## Data Sources

- Live ADS-B traffic: [adsb.fi](https://adsb.fi) open data (personal, non-commercial use)
- Motor frame diagrams: [ArduPilot documentation](https://ardupilot.org/copter/docs/connect-escs-and-motors.html) (CC BY-SA 3.0), shipped in `MotorFrames/`

## Upstream & Credits

- Upstream repository: [ArduPilot/MissionPlanner](https://github.com/ArduPilot/MissionPlanner)
- TitanPlanner fork: [Titan-Dynamics/TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner) by Titan Dynamics
- ArduPilot website: http://ardupilot.org/planner/
- Forum: http://discuss.ardupilot.org/c/ground-control-software/mission-planner

Phoenix Planner is a rebrand of TitanPlanner. The Phoenix Planner name, icon, splash screen and menu logo
are its own branding; all credit for the underlying fork and Mission Planner belongs to their authors.

## License

See [COPYING.txt](COPYING.txt) (GPL-3.0).
