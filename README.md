# RecycleItem (mod Hollow Knight: Silksong)

Ajoute le **Burin de récupération**, un outil jaune : frapper un ennemi peut faire jaillir des éclats de carapace.

L'outil se gagne par une quête (en test) : l'Architecte, la fille de la forge, son assistant, Grindle, puis un pilleur à battre là où est tombé le grand golem, et retour à l'Architecte. Le pilleur reprend les sprites de Grindle, recolorés en vert-de-gris. Pour l'instant il vit, encaisse et meurt, mais n'attaque pas.

## Installer
1. Installer [BepInExPack Silksong](https://thunderstore.io/c/hollow-knight-silksong/), Needleforge, FsmUtil, I18N et SilksongPrepatcher.
2. Compiler, puis copier `RecycleItem.dll` et le dossier `Languages` dans `BepInEx/plugins/RecycleItem`.

## Compiler
```
dotnet build RecycleItem -c Release
dotnet run --project RecycleItem.Tests
```

## Tester
- **F9** : fait apparaître le pilleur près de Hornet.
- **F10** : passe la quête à l'étape suivante (revient au début après la fin).
- `DebugKeys = false` désactive ces touches, `UnlockedAtStart = true` donne l'outil sans la quête.

Réglages : `BepInEx/config/local.recycleitem.cfg` (créé au premier lancement).
Conception : `docs/quete-burin-design.md`, repères dans le jeu : `docs/quete-recon.md`.
