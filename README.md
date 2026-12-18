# Drag Batteries from Chargers

Left-drag a visible battery straight out of the standard 2×4 recharger in [Probably Stolen](https://store.steampowered.com/app/4348910/). Grab the casing, a gap, an empty bay or an indicator light to move the whole charger. A click without dragging keeps the game's usual behavior.

## License

The mod's source code is available under the [MIT License](LICENSE). Game artwork shown in screenshots belongs to its respective owners.

## Enable and configure

From the main menu, enable **Drag Batteries from Chargers** in **Mods**, then restart the game. To keep plain dragging for the whole charger, open the mod's gear menu, turn on **Require Shift** and press **Apply**. Either Shift key works. This setting takes effect immediately.

The mod checks the pixel where you pressed the mouse. It follows the battery artwork through rotation and flipping. The game handles the actual move and checks the destination. Cancel a drag or release over an invalid destination to leave the battery in the charger.

No extra permissions or custom save fields are needed. Disabling the mod and restarting restores the game's controls. Batteries you already moved stay where you put them.

## Build and verify

Set `PROBABLY_STOLEN_DIR` to the folder containing the game executable. Run these commands from this directory with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```sh
dotnet build -c Release
dotnet run --project tests -c Release
```

The build installs only the DLL and manifest into `Mods/BetterBatteryCharger`. Pass `-p:InstallMod=false` to skip installation. The checks use the installed copy and [Harmony for .NET](https://www.nuget.org/packages/Lib.Harmony/2.4.2) in a separate process. They run the game's manifest parser, scanner and inventory transfer code, with simulated input, rendering and drag lifecycle. They do not launch the game or access saves.

For a live check, put batteries with different charge levels into a recharger on a disposable save. Close it and drag the second visible battery to an empty counter space. Only that battery should move. Cancel another drag and check that the battery and its light return. Rotate and flip the charger, then check a battery, a gap and the casing again. Enable **Require Shift** and confirm that plain drag moves the charger and Shift-drag moves the selected battery. Save, disable the mod, restart and reload the copy to check the battery locations and original controls.

## Diagnostics

On Windows, logs and settings live under `%USERPROFILE%/AppData/LocalLow/Questing Goose Studio/Probably Stolen/`. Check `Player.log` and `Player-prev.log` for `[Drag Batteries from Chargers]` and exception stacks, `mod-audit.log` for scanner results and `ModConfigs/better_battery_charger.json` for settings. Preserve the logs before restarting. If the Unity crash handler produces a dump, check `%TEMP%/Questing Goose Studio/Probably Stolen/Crashes/`. No native dump folder was present on the test machine.
