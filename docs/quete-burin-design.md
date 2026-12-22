# Quête du Burin de récupération : design court (2026-12-18)

## Intention
Le burin (outil jaune de l'emblème Architecte) doit se mériter : une enquête chez quatre PNJ mène à un mini-boss pilleur, qui laisse la panoplie d'outils volés. Le joueur la rapporte à l'Architecte, qui lui laisse le burin. Source du contenu : note du Brain « Mod Silksong Architecte » (dialogues validés, quête, boss).

## Objectifs
- Faire avancer l'enquête dans l'ordre : Architecte, forgeronne, assistant, Grindle, boss, retour à l'Architecte.
- Dialogue de chaque PNJ adapté à l'étape de progression.
- Progression sauvegardée avec la partie.
- Pouvoir tester toute la chaîne sans le boss (commande de debug qui donne l'outil).

## Hors périmètre
- Entrée dans le journal de quêtes du jeu (décision : suivi invisible).
- Boss, arène, animations : attendent Unity sur la tour.
- Icône finale du burin : traitée à part.

## Anti-objectif
Casser les dialogues ou les boutiques vanilla des PNJ quand la quête n'est pas active.

## Contraintes
- Pas d'Unity (portable) : que du C# compilable avec le SDK .NET.
- Pas de code de quête existant dans les mods trouvés : tout est à vérifier en lisant le jeu décompilé (`ref/decomp`).
- Noms des PNJ et des FSM dans le jeu non vérifiés.
- Grindle : sa boutique demande le double saut, à vérifier côté code.

## Approches
- **A, suivi invisible (choisie)** : un drapeau de progression propre au mod, sauvegardé avec la partie ; les dialogues des PNJ changent selon ce drapeau. Peu risqué, indépendant des données de quêtes du jeu.
- B, vraie quête dans `QuestManager` : entrée dans le journal, mais il faut enregistrer des fiches de quête et leur état de sauvegarde ; risque de corrompre ou casser une sauvegarde.
- C, mixte plus tard : A d'abord, entrée de journal ajoutée ensuite si voulue.

## Design
1. **État** : une valeur de progression (0 = pas commencée … 5 = terminée) dans la sauvegarde du mod.
2. **Dialogues** : modification des textes (Text Modder, ou texte de la feuille de langue du mod) et des FSM PlayMaker des PNJ via FsmUtil, selon l'état.
3. **Avancement** : chaque PNJ fait passer l'état à l'étape suivante à la fin de son dialogue.
4. **Fin** : à la mort du pilleur, drop de la panoplie ; au rapport, l'Architecte laisse le burin (`ToolItem.Unlock()`), et l'option `UnlockedAtStart` ne s'applique plus.
5. **Test** : commande de debug pour fixer l'état et donner l'outil.

## À la charge du constructeur (appels déjà faits)
- Premier PNJ implémenté : l'Architecte seule, sans le boss.
- Comment stocker l'état dans la sauvegarde, et les noms des FSM : à déterminer en lisant le code du jeu.
