# Build Hearth Sizes

Use a .NET 8 SDK or newer, a local Valheim installation, and a Valheim profile with BepInEx and Jötunn. From the repository root, run:

```powershell
dotnet build .\HearthSizes.csproj -c Release `
  "-p:ValheimPath=C:\path\to\Valheim" `
  "-p:BepInExCore=C:\path\to\BepInEx\core" `
  "-p:JotunnDll=C:\path\to\Jotunn.dll"
```

You can keep those paths in an ignored `HearthSizes.local.props` file.

The output is `bin/Release/netstandard2.1/HearthSizes.dll`. For a Thunderstore local-import ZIP, put the DLL under `plugins/` and put the root README, changelog, license, and the files from `release/` at the archive root. Save test ZIPs under `dist/`.

## Release checks

- Import the ZIP in a test profile. Check the three default sizes, then add a size through ConfigurationManager and confirm it appears after returning to the main menu and loading the world again.
- On a disposable world, place a custom size and save. Remove it from the config and restart Valheim. Confirm the placed hearth survives and its Hammer entry is hidden. Dismantle the last one, save, and restart again.
- Join a test server as a non-admin with a different local list. With sync on, confirm that the server's entries and costs appear, the setting is locked, and saved server-only sizes load. With sync off, confirm the local menu is used and the setting is editable.
- Check that the plugin, project, manifest, and ZIP filename use the same version. Verify the archive contains the manifest, README, changelog, license, 256 × 256 PNG icon, and plugin DLL.

Enable **Advanced** settings in ConfigurationManager to reveal **Debug → Logging level**. Set it to **Verbose** for release testing and search the profile's `BepInEx/LogOutput.log` for `Hearth Sizes`. The buildable size list includes stone costs. Compare the save snapshot and loaded size lists before and after dismantling the last retired hearth. The multiplayer client logs whether it used the server or local list.
