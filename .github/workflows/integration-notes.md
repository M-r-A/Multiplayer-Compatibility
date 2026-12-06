This snapshot is built automatically from the `integration` branch for RimWorld 1.7.

Download the stamped ZIP under **Assets** and extract it into RimWorld's `Mods` folder. Enable **Multiplayer Compatibility [Integration]** with the RimWorld 1.7 version of Multiplayer. Use the same ZIP for everyone in the session.

**Live tests (optional).** The `Multiplayer-Compatibility-livetests-…` file for your OS runs compat against one mod in
two muted RimWorld 1.7 windows and writes a report you can attach to an issue: `--help` lists the suites, and
`--suite <name>` runs one. It carries this compat build and a pinned Multiplayer build; the suite's mod must be
installed. Windows: run the `.exe`; if SmartScreen warns, choose **More info → Run anyway**. macOS: unzip and run
`multiplayer-compat-livetests` from a terminal; the first time, allow it under **System Settings → Privacy &
Security**. Close RimWorld first; your saves, settings and mod list are not changed.
