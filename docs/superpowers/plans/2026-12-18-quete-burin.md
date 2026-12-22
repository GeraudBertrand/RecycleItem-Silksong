# Quête du Burin (suivi invisible) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Faire avancer l'enquête du burin (Architecte, forgeronne, assistant, Grindle, boss, retour) par un état de progression propre au mod, sauvegardé avec la partie, qui change les dialogues des PNJ.

**Architecture:** Un état entier de 0 à 5 (`QuestStep`), géré par une classe pure testable (`QuestProgress`) et persisté via la sauvegarde du jeu. Chaque PNJ est modifié par un patch Harmony / FsmUtil qui lit l'état et affiche le texte de la feuille de langue du mod. Le boss n'est pas dans ce plan.

**Tech Stack:** C# netstandard2.1, BepInEx 5.4.75304, HarmonyX, Needleforge 0.11.0, FsmUtil 0.3.17, I18N 1.1.1. Tests : projet console `RecycleItem.Tests`.

**Spec:** `D:\Project\RecycleItem_Silksong\docs\quete-burin-design.md` (dialogues et quête : note du Brain « Mod Silksong Architecte »).

## Global Constraints

- Pas d'Unity : tout doit compiler avec le SDK .NET (`dotnet build -c Release` dans `RecycleItem`).
- Le projet n'est pas un dépôt git : pas d'étape de commit, le point de contrôle est une compilation réussie et le test console.
- Suivi invisible : aucune entrée dans `QuestManager` ni dans le journal de quêtes.
- Ne jamais modifier le comportement vanilla d'un PNJ quand l'état est 0 (quête non commencée) ou 5 (terminée), sauf le dialogue de fin de l'Architecte.
- Textes : clés dans `Languages/fr.json` et `en.json`, feuille `Mods.local.recycleitem`; paragraphes séparés par `<br><br>`.
- Les noms de GameObject, de FSM, d'état et de variable de sauvegarde ne sont pas encore vérifiés : la tâche 1 les fixe, les tâches suivantes les reprennent.

## Review Focus

- Une ancienne sauvegarde sans état : `QuestProgress` doit lire 0, jamais planter.
- Retour en arrière : l'état ne doit jamais diminuer (relire un dialogue ne doit pas remettre la quête à zéro).
- Quête non active (état 0) : les dialogues vanilla de l'Architecte, de la forgeronne, de l'assistant et de Grindle restent intacts.
- Architecte morte (note laissée) : la variante « note » doit lancer la quête à la place du dialogue vivant.
- Grindle : la quête n'avance que si l'état est 2 et que sa boutique est débloquée (double saut).

---

### Task 1: Reconnaissance des noms dans le jeu (spike)

**Files:**
- Create: `RecycleItem/Recon.cs` (journalisation, supprimée en fin de tâche 5)
- Create: `docs/quete-recon.md` (noms vérifiés, à remplir)

**Interfaces:**
- Produces: dans `docs/quete-recon.md`, pour chaque PNJ (Architecte, forgeronne, assistant, Grindle) : nom du GameObject, nom du `PlayMakerFSM` de dialogue, nom de l'état FSM qui affiche le texte, scène. Plus : le mécanisme de sauvegarde retenu pour un entier de mod (nom de la variable, méthode de lecture et d'écriture).

- [ ] **Step 1: Écrire `Recon` : un `[HarmonyPostfix]` sur `PlayMakerFSM.Awake` qui journalise `name`, `FsmName` et les noms d'états quand `name` contient `Architect`, `Forge`, `Smith`, `Grindle` ou `Toolmaster` (insensible à la casse).**
- [ ] **Step 2: Compiler et copier la DLL ; lancer le jeu, parler à chacun des 4 PNJ ; lire `BepInEx/LogOutput.log`.** Attendu : une ligne par FSM concerné.
- [ ] **Step 3: Lire `Needleforge/Patches/SaveDataSetup.cs` et `PlayerDataVariableEvents` (SilksongPrepatcher) pour choisir comment sauvegarder un `int` ; consigner le choix dans `docs/quete-recon.md`.** Vérification : un petit test en jeu qui écrit puis relit la valeur après rechargement de la sauvegarde.
- [ ] **Step 4: Compléter `docs/quete-recon.md`.** Attendu : les 4 PNJ et le mécanisme de sauvegarde y sont tous renseignés.

### Task 2: État de la quête (logique pure)

**Files:**
- Create: `RecycleItem/QuestProgress.cs`
- Modify: `RecycleItem.Tests/Program.cs`

**Interfaces:**
- Produces: `public enum QuestStep { NotStarted = 0, ArchitectMet = 1, ForgeMet = 2, AssistantMet = 3, GrindleMet = 4, LootReturned = 5 }` ; `public static class QuestProgress { public static QuestStep Current { get; } ; public static bool TryAdvance(QuestStep expectedCurrent, QuestStep next); public static Func<int> Read; public static Action<int> Write; }`. `Read` et `Write` sont branchés sur la sauvegarde en tâche 3.

- [ ] **Step 1: Test dans `Program.cs`.** Assertions : valeur lue 0 ou négative donne `NotStarted` ; `TryAdvance(NotStarted, ArchitectMet)` renvoie vrai et écrit 1 ; `TryAdvance(NotStarted, ForgeMet)` quand l'état est 1 renvoie faux et n'écrit rien (jamais de retour en arrière ni de saut) ; une valeur lue hors 0 à 5 est ramenée dans cette plage.
- [ ] **Step 2: Lancer `dotnet run --project RecycleItem.Tests`.** Attendu : échec (classe absente).
- [ ] **Step 3: Implémenter `QuestProgress` ; compiler `Roll.cs` et `QuestProgress.cs` dans le projet de test (même méthode que pour `Roll`).**
- [ ] **Step 4: Relancer le test.** Attendu : `OK`.

### Task 3: Sauvegarde et commande de debug

**Files:**
- Modify: `RecycleItem/Plugin.cs`
- Create: `RecycleItem/QuestSave.cs`

**Interfaces:**
- Consumes: `QuestProgress.Read`, `QuestProgress.Write` (tâche 2) ; le mécanisme choisi en tâche 1.
- Produces: `internal static class QuestSave { internal static void Install(); }` qui branche `Read` et `Write` sur la sauvegarde ; entrées de config `Testing/DebugQuestStep` (`int`, défaut -1) et `Testing/GiveToolNow` (`bool`, défaut false).

- [ ] **Step 1: Implémenter `QuestSave.Install()` et l'appeler depuis `Plugin.Awake`.**
- [ ] **Step 2: À chaque chargement de scène, si `DebugQuestStep` est entre 0 et 5, écrire cet état ; si `GiveToolNow` est vrai, appeler `Tool.Item.Unlock()` puis remettre `GiveToolNow` à faux.**
- [ ] **Step 3: Compiler, tester en jeu : fixer `DebugQuestStep = 3`, relancer, relire la valeur au journal ; recharger la sauvegarde et relire.** Attendu : la valeur persiste.

### Task 4: Dialogue de l'Architecte (vivante et morte)

**Files:**
- Create: `RecycleItem/Npc/Architect.cs`
- Modify: `RecycleItem/Languages/fr.json`, `RecycleItem/Languages/en.json`

**Interfaces:**
- Consumes: `QuestProgress.Current`, `QuestProgress.TryAdvance(QuestStep.NotStarted, QuestStep.ArchitectMet)` ; noms de FSM et d'état fixés dans `docs/quete-recon.md`.
- Produces: clés `Architect_Quest_Start` et `Architect_Note_Dead` (textes validés de la note du Brain), `Architect_Quest_End` (texte provisoire de fin).

- [ ] **Step 1: Ajouter les trois textes dans les deux feuilles de langue.** Les phrases viennent de la note du Brain, section « Dialogues (versions validées) ».
- [ ] **Step 2: Patch du FSM de l'Architecte :** quand `Current == NotStarted` et que le joueur lui parle vivante, afficher `Architect_Quest_Start` puis `TryAdvance(NotStarted, ArchitectMet)` ; si elle est morte, la note de l'établi affiche `Architect_Note_Dead` avec le même effet.
- [ ] **Step 3: Quand l'état est `GrindleMet` et que la panoplie est rapportée (simulée par `DebugQuestStep` tant que le boss n'existe pas), afficher `Architect_Quest_End`, appeler `Tool.Item.Unlock()`, puis `TryAdvance(GrindleMet, LootReturned)`.**
- [ ] **Step 4: Test en jeu :** état 0, parler à l'Architecte, lire l'état 1 au journal ; relire le dialogue ne change rien ; état 0 hors quête garde le dialogue vanilla.

### Task 5: Les trois autres PNJ

**Files:**
- Create: `RecycleItem/Npc/ForgeDaughter.cs`, `RecycleItem/Npc/Assistant.cs`, `RecycleItem/Npc/Grindle.cs`
- Modify: `RecycleItem/Languages/fr.json`, `RecycleItem/Languages/en.json`
- Delete: `RecycleItem/Recon.cs`

**Interfaces:**
- Consumes: même schéma que la tâche 4 ; transitions `ArchitectMet → ForgeMet`, `ForgeMet → AssistantMet`, `AssistantMet → GrindleMet`.
- Produces: clés `Forge_Quest`, `Assistant_Quest`, `Grindle_Quest_Before`, `Grindle_Quest_After` (textes validés de la note ; Grindle : le dialogue « après » n'apparaît qu'après paiement des chapelets, et le prix reste affiché à part).

- [ ] **Step 1: Ajouter les 4 textes aux deux feuilles.**
- [ ] **Step 2: Un patch par PNJ, sur le modèle de la tâche 4, avancé seulement depuis l'état attendu.**
- [ ] **Step 3: Pour Grindle, ne proposer le dialogue de la quête que si l'état est `AssistantMet` ; vérifier le blocage du double saut en jeu et consigner le résultat dans `docs/quete-recon.md`.**
- [ ] **Step 4: Parcours complet en jeu avec `DebugQuestStep = 0` :** Architecte, forgeronne, assistant, Grindle, puis rapport à l'Architecte. Attendu : états 1 à 5 dans l'ordre, burin débloqué à la fin.
- [ ] **Step 5: Supprimer `Recon.cs`, compiler en `Release`, copier la DLL et `Languages` dans le dossier du jeu.**
