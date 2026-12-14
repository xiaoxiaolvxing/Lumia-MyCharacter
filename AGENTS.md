# Project Instructions

This project is a C# character mod generated from Alchyr's character template. Keep the template gameplay unchanged until the user asks to design or implement changes. For C# and game APIs, verify uncertain names and signatures against the installed game assemblies and BaseLib package. The project skill at `.agents/skills/sts2-character-mod/SKILL.md` contains the verified workflow.

## Verified Environment

- Game: Slay the Spire 2 `v0.114.0`, Steam build `26909018`
- Game directory: `D:/steam/steamapps/common/Slay the Spire 2`
- Godot: `4.5.1.stable.mono.official.f62fdbde1`
- Godot executable: `../Godot451/Godot_v4.5.1-stable_mono_win64/Godot_v4.5.1-stable_mono_win64.exe`
- .NET SDK: `9.0.321`
- Target framework: `net9.0`
- BaseLib: `3.4.9`, installed from Steam Workshop item `3737335127`
- Generated manifest: `MyCharacter.json`, with `BaseLib` minimum version `3.4.9`
- Minimum game version in the manifest: `0.114.0`, the game version used for this project's initial verification

## Build

Run commands from this directory. `NuGet.Config` provides the Godot SDK packages bundled with the matching Godot installation.

```powershell
dotnet restore .\MyCharacter.csproj
dotnet build .\MyCharacter.csproj
dotnet publish .\MyCharacter.csproj
```

Build copies the DLL and manifest to `D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter`. Publish also exports `MyCharacter.pck` with the `BasicExport` preset.

The same-directory `MyCharacter.sln` is required for Godot's C# export integration. The game assembly references use MSBuild Copy Local so Godot's C# scanner can inspect template types during PCK export. The template's deployment target copies only the mod assembly, manifest, and symbols to the game Mods folder.

## Template Placeholders

For character Mod design and implementation, also follow the project skill at `.agents/skills/sts2-character-mod/SKILL.md`. It records API verification and build/deploy procedures for this project.

- `MyCharacter.json` uses `Author` as a temporary author name.
- `MyCharacter/localization/eng/characters.json` and `ancients.json` contain placeholder English text to satisfy the template localization analyzer. Replace it when the character concept is defined.
- The starter deck, Burning Blood, character assets, and model pools are template content. Do not treat them as the final design.
