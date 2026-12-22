# RecycleItem (mod Hollow Knight: Silksong)

Ajoute le **Burin de récupération**, un outil jaune : frapper un ennemi peut faire jaillir des éclats de carapace.

## Installer
1. Installer [BepInExPack Silksong](https://thunderstore.io/c/hollow-knight-silksong/), Needleforge, FsmUtil, I18N et SilksongPrepatcher.
2. Compiler, puis copier `RecycleItem.dll` et le dossier `Languages` dans `BepInEx/plugins/RecycleItem`.

## Compiler
```
dotnet build RecycleItem -c Release
dotnet run --project RecycleItem.Tests
```

Réglages : `BepInEx/config/local.recycleitem.cfg` (créé au premier lancement).
Conception : `docs/quete-burin-design.md`.
