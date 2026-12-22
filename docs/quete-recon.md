# Quête du Burin : repères vérifiés dans les fichiers du jeu (1.1.33404)

| Étape | Scène | Objet | Condition |
|---|---|---|---|
| 1 et 6. Architecte | `Under_17` | `Architect NPC` | `MetArchitect` ; si `ArchitectLeft`, une note sur son établi |
| 2. Fille de la forge | `Room_Forge` | `Talk Prompt` (la boutique est `Shop Prompt`) | `MetForgeDaughter` |
| 3. Assistant | `Room_Forge` | `Forge Worker` | |
| 4. Grindle | `Coral_42` | `Thief NPC Shop` | `SeenGrindleShop` |
| 5. Pilleur | `Bone_East_08` (80.3, 9.5) | créé par le mod | `defeatedSongGolem` |

- Étape sauvegardée : `SceneData.PersistentInts`, scène `RecycleItem`, id `QuestStep` (0 à 6).
- Sprites de Grindle : `thief_assets_all.bundle`, `Thief Anim.prefab`. Le même bundle contient le petit voleur du jeu, avec ses animations d'attaque.
- `Silksong.GameLibs` s'arrête à 1.0.30000 : ce qui compile peut manquer dans le jeu réel. Déjà vu : `CollectableUIMsg.Spawn` (signature changée) et `HeroController.transform` (champ privé, utiliser `Plugin.Hero`).
