# Game menus and sound: implementation plan

**Goal:** the approved menus and sounds, in the real game.
**Spec:** `docs/superpowers/specs/2027-01-02-game-menus-design.md`
**Architecture:** rules and saved values in plain C# (`Scripts/Core`, tested); screens in UI Toolkit (`Scripts/Game`); `MenuBuilder` adds the new components to the scene.

## Review focus
- Esc on every screen goes back exactly one step, also Settings opened from pause.
- Round length changed in the middle of a bout must not change that bout.
- Saved values out of range (edited or old) are corrected, not obeyed.
- Reset progress clears scores and levels, not body size or settings.
- Leaving a menu for a fight puts the camera back exactly at the player's eyes.

## Tasks
- [ ] 1. `Core/Options.cs`: `RoundMinutes, KeyHints, Quality, HitFlash, Master, Crowd, Effects`, `Changed`. `SparMatch(int risesAt, float roundSeconds = RoundSeconds)`, `RoundLength`. Tests: `OptionsTests`, `SparMatchTests`. `Game/SavedOptions.cs` keeps them in PlayerPrefs and applies them.
- [ ] 2. `Core/SoundMaker.cs`: `float[]` for each sound. Tests: not silent, never above 1, crowd loop joins without a click. `Game/GameAudio.cs` plays them.
- [ ] 3. `TrainerGame`: screens `Title, Training, Versus`, `SettingsOpen`, `Back()`, `ResetProgress()`, `Preview(boxer)`.
- [ ] 4. `Game/Widgets.cs`, `MenuHud.cs`, `SettingsHud.cs`, `Portraits.cs`; restyle pause, results, body, warning and decision.
- [ ] 5. `Game/MenuCamera.cs`: a view for each screen, off in the headset.
- [ ] 6. `Editor/MenuBuilder.cs`, used by the scene builder too. Tests, pictures of every screen, Windows build.
