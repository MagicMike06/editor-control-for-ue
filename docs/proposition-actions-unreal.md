# Editor Controls for Unreal — analyse et proposition d'actions

Sources : le dépôt [Valentinchik/editor-controls-for-unity](https://github.com/Valentinchik/editor-controls-for-unity) (v0.6.4),
la doc du [Logi Actions SDK](https://logitech.github.io/actions-sdk-docs/llms.txt) et `PluginApi.xml` (Logi Plugin Service).

---

## 1. Comment fonctionne le plugin Unity

### 1.1 Deux composants

| Composant | Rôle |
|---|---|
| **Plugin Logi** (C#, .NET 10, `src/`) | Plugin *Application* lié au process `Unity` / bundle `com.unity3d.UnityEditor5.x`. Déclare ~106 actions, 6 dossiers dynamiques, des profils par défaut et des événements haptiques. |
| **Package Unity optionnel** (`unity/`, `com.valentinchik.editor-controls`) | Code éditeur qui se connecte au plugin et exécute les commandes via l'API éditeur, renvoie l'état live, les listes (scènes, layouts, outils, menus…). |

### 1.2 Exécution d'une action : double chemin

`UnityShortcut.Send()` est le cœur du système :

1. **Si le package est connecté** → envoi de l'id Shortcut Manager (ex. `"Main Menu/Edit/Play Mode/Play"`) via le bridge ;
   Unity l'exécute avec son API (`EditorApplication.isPlaying = …`). Fonctionne **même si Unity est en arrière-plan**,
   indépendant du layout clavier.
2. **Sinon** → raccourci clavier : lit le profil de raccourcis actif de Unity (EditorPrefs + fichiers `.shortcut`, chaîne de
   parents) pour respecter les rebinds de l'utilisateur, sinon binding par défaut Unity 6, puis
   `ClientApplication.SendKeyboardShortcut()`. Unity doit être au premier plan.

Les actions qui n'ont pas de raccourci Unity (time scale, tests, reload domain…) sont des `BridgeCommand` : sans package, la
touche affiche une prise barrée et un appui ouvre la page d'installation.

### 1.3 Le bridge

- **Le plugin est le serveur** TCP sur `127.0.0.1` (port préféré 47190), pour survivre aux *domain reloads* de Unity.
- Adresse + token aléatoire écrits dans un fichier lisible par l'utilisateur seul ; l'éditeur se connecte comme client.
- Protocole : **une ligne JSON par message**. Hello (pid, projet, version) → état (`EditorState` : playing, paused,
  compiling, errors, tool, pivot, drawMode, snap, timeScale, tests, sélection…) → catalogues (scènes, outils, menus,
  layouts, bookmarks, favoris).
- Multi-instances : l'éditeur au premier plan est la cible ; en arrière-plan, le dernier utilisé.

### 1.4 Briques SDK utilisées

| Brique | Usage |
|---|---|
| `PluginDynamicCommand` | Touches simples (une classe d'une ligne par action). |
| `LiveCommand` (maison) | Touche qui se redessine (`ActionImageChanged`) à chaque changement d'état : couleur / icône / libellé. |
| `PluginDynamicAdjustment` | Molettes : une paire de raccourcis par direction, limitée à 8 ticks/événement. |
| `PluginDynamicFolder` | Dossiers dynamiques (Scenes, Project Tools, Layouts, Camera Bookmarks, Recent Assets, Favorites). |
| Paramètres (`AddParameter`) | *Project Tools* : chaque outil du projet devient une action du panneau latéral, mémorisée en plugin setting. |
| `ActionEditorCommand` | *Run Menu Item* : liste déroulante de tous les menus Unity dans les réglages de l'action. |
| `PluginEvents` + `eventMapping.yaml` | Haptique MX Master 4 (compile ok/échec, play on/off, erreur console, tests). |
| `OnPluginStatusChanged` | Statut dans Options+ (« Connected to Unity: projet » / invite à installer le package). |
| Profils `.lp5` | Générés depuis JSON pour Keypad (`Loupedeck70`), Dialpad (`71`), Actions Ring (`72`). |
| Icônes | Tabler Icons → `actionicons/` + `actionsymbols/`, glyphes recolorés à la volée par `KeyRenderer`. |
| Localisation | 9 langues via XLIFF. |

### 1.5 Les actions Unity (106) par groupe

| Groupe | Actions |
|---|---|
| Play Mode | Play/Stop, Pause, Step, Reload Domain, Clean Play, Time Scale 0.25×/1×/2×, Slow Down, Speed Up |
| Status | Compile (état live), Errors (compteur), Test Vibration |
| Tests | Run EditMode Tests, Run PlayMode Tests (progression puis passed/total) |
| Scene View | Frame Selected, Lock View, Maximize View, 2D/3D, Shaded, Wireframe, Shaded Wireframe, Unlit, Vertex Snap, Overlays, Isolate, Hide/Show, Picking |
| Grid & Snap | Grid Snap, Push To Grid, Grid Size +/− |
| GameObject | Create Empty / Child / Parent, Toggle Active, Duplicate, Delete, Move To View, Align With View, Add Component, First/Last Sibling |
| Selection | Select All, Deselect All, Invert, Select Children, Prefab Root, Previous/Next Selection |
| Tools | Hand, Move, Rotate, Scale, Rect, Transform, Pivot/Center, Local/Global |
| Windows | Scene, Game, Inspector, Hierarchy, Project, Console, Animation, Profiler, Audio Mixer, Lighting, Package Manager, Undo History |
| Edit | Undo, Redo, Cut, Copy, Paste, Paste As Child, Save, Refresh, Search, Find |
| Project | New Scene, Open Scene, Build Profiles, Build And Run, Generate Lighting, Profiler Record, Run Menu Item |
| Animation | Play Animation, Previous/Next Frame, Previous/Next/First/Last Key, Add Key, Key Modified |
| Dials | Undo/Redo, Animation Frames, Animation Keys, Selection History, Grid Size, Navigate List, Frame Step, Tool (cycle), Time Scale |
| Folders | Scenes, Project Tools, Layouts, Camera Bookmarks, Recent Assets, Favorites |

---

## 2. Ce qui est possible côté Unreal

### 2.1 Lien avec l'application

- Process Windows : `UnrealEditor` (UE5), `UE4Editor` (UE4) ; bundle macOS `com.epicgames.UnrealEditor`.
- `applicationPatterns` : `processNamePattern: ^(UnrealEditor|UE4Editor)$`, `executablePathPattern: \\Binaries\\Win64\\UnrealEditor\.exe$`.
- Comme pour Unity, Options+ distingue les applis, pas les projets : un seul jeu de touches pour tous les projets UE.

### 2.2 Trois moyens de piloter l'éditeur

| Moyen | Avantages | Limites |
|---|---|---|
| **Raccourcis clavier** (`SendKeyboardShortcut`) | Zéro installation côté UE. Couvre une grosse partie des actions (UE a beaucoup de raccourcis par défaut). | UE doit être au premier plan ; le bon panneau doit avoir le focus (viewport, Sequencer…) ; rebinds utilisateur à lire dans `EditorKeyBindings.ini` (emplacement selon la version, à confirmer) ; aucun état live. |
| **Plugin éditeur UE compagnon en C++** (équivalent du package Unity) | Accès complet : exécution des `FUICommandInfo` par nom (`FInputBindingManager` + `FUICommandList::TryExecuteAction` sur les listes du Level Editor / `FPlayWorldCommands`), `GEditor`, subsystems éditeur, console, délégués d'événements (`FEditorDelegates::BeginPIE/EndPIE/PausePIE`, Live Coding, sélection, map ouverte…). État live + contrôle en arrière-plan + haptique. | À installer dans chaque projet (ou dans le moteur via Fab / dossier `Engine/Plugins`) ; à compiler par version d'UE (5.3 → 5.7) et par plateforme. |
| **Remote Control API** (plugin Epic intégré, HTTP 30010 / WebSocket 30020) | Pas de C++ : appel des `UFUNCTION` BlueprintCallable (`LevelEditorSubsystem`, `EditorActorSubsystem`, `KismetSystemLibrary::ExecuteConsoleCommand`…), lecture/écriture de propriétés. | Plugin à activer par projet ; pas d'accès aux commandes UI ; pas de push d'état général (seulement les presets) ; sécurité à configurer. |

**Recommandation :** reprendre l'architecture Unity — **raccourcis par défaut + plugin compagnon C++ optionnel** relié
par un bridge TCP loopback JSON-lines, le plugin Logi restant serveur (il survit aux redémarrages d'éditeur / Live
Coding). Remote Control peut servir de prototype rapide mais n'est pas une bonne cible finale.

### 2.3 Correspondances et différences importantes

| Concept Unity | Équivalent Unreal |
|---|---|
| Play Mode / Pause / Step | PIE (Play In Editor) / Pause / Advance Single Frame, plus **Simulate** et **Possess/Eject** |
| Compilation de scripts | **Live Coding** (Ctrl+Alt+F11) et compilation Blueprint (F7 dans l'éditeur Blueprint) |
| Domain reload / Clean Play | Pas d'équivalent → abandonné |
| `Time.timeScale` | Commande console `slomo X` (time dilation) en PIE |
| Scene / Scenes folder | Level / Maps du projet |
| GameObject / Prefab | Actor / Blueprint, Level Instance |
| Scene View render modes | View Modes (Lit, Unlit, Wireframe, Detail Lighting, Lighting Only, Shader Complexity…) |
| 2D / 3D | Vues orthographiques Top/Front/Side ↔ Perspective |
| Camera Bookmarks (ajout du package) | **Natif dans UE** (Ctrl+0..9 pour poser, 0..9 pour y aller) |
| Animation window | **Sequencer** |
| Profiler Record | Unreal Insights (`Trace.Start` / `Trace.Stop`), commandes `stat` |
| EditMode / PlayMode tests | Automation tests (`Automation RunTests …`) |
| Run Menu Item | Run Console Command, Run Editor Command, Run Python Script |
| `[EditorControlsAction]` | Fonctions statiques marquées dans une Blueprint Function Library éditeur + Editor Utility Blueprints/Widgets |
| Compteur d'erreurs console | Erreurs de l'Output Log / Message Log |
| Pivot/Center, Isolate, Add Component, Paste As Child, Vertex Snap toggle | Pas d'équivalent direct → abandonnés ou remplacés |

En plus, Unreal a des besoins qu'Unity n'avait pas : **compilation des shaders** (compteur de jobs restants, très utile en
touche live), **build de l'éclairage / HLOD / navigation**, **vitesse de caméra du viewport**, **snap de rotation et
d'échelle**, **modes d'édition** (Landscape, Foliage, Modeling…), **show flags** (collision, navigation).

---

## 3. Actions proposées

Légende **Moyen** : ⌨ raccourci par défaut UE5 (fonctionne sans plugin compagnon) · 🔌 nécessite le plugin compagnon ·
⌨/🔌 raccourci, enrichi (état live / arrière-plan) par le plugin compagnon.
**Prio** : P1 = MVP, P2 = avec le bridge, P3 = plus tard.
Les raccourcis notés *(à vérifier)* doivent être confirmés dans *Editor Preferences → Keyboard Shortcuts* sur UE 5.x.

### 3.1 Play (PIE)

| Action | Moyen | Raccourci UE5 | État live (🔌) | Prio |
|---|---|---|---|---|
| Play / Stop | ⌨/🔌 | Alt+P / Échap | Devient Stop pendant le PIE | P1 |
| Simulate | ⌨/🔌 | Alt+S | Surligné en simulation | P1 |
| Pause / Resume | ⌨/🔌 | Pause | Allumé en pause | P1 |
| Advance Frame | 🔌 | — | | P2 |
| Possess / Eject | ⌨/🔌 | F8 | Icône selon le mode | P1 |
| Time Dilation 0.25× / 1× / 2× | 🔌 (`slomo`) | — | Valeur courante | P2 |
| Slow Down / Speed Up | 🔌 | — | Valeur courante | P2 |
| Play Mode (sélecteur : viewport / nouvelle fenêtre / standalone) | 🔌 | — | Mode courant | P3 |

### 3.2 Status & build

| Action | Moyen | Raccourci UE5 | État live (🔌) | Prio |
|---|---|---|---|---|
| Live Coding Compile | ⌨/🔌 | Ctrl+Alt+F11 | En cours / OK / échec | P1 |
| Errors (Output Log) | 🔌 | — | Compteur d'erreurs, ouvre l'Output Log | P2 |
| Shaders Compiling | 🔌 | — | Nombre de shaders restants | P2 |
| Build Lighting | 🔌 | — | Progression | P2 |
| Build All | 🔌 | — | Progression | P3 |
| Compile All Blueprints / Blueprint courant | ⌨/🔌 | F7 (dans l'éditeur Blueprint) | OK / erreurs | P2 |
| Test Vibration | SDK | — | | P2 |

### 3.3 Viewport

| Action | Moyen | Raccourci UE5 | État live (🔌) | Prio |
|---|---|---|---|---|
| Focus Selected | ⌨/🔌 | F | | P1 |
| Game View | ⌨/🔌 | G | Allumé | P1 |
| Immersive (maximize) | ⌨ | F11 | | P1 |
| Realtime | ⌨/🔌 | Ctrl+R | Allumé | P2 |
| Lit / Unlit / Wireframe | ⌨/🔌 | Alt+4 / Alt+3 / Alt+2 | Mode courant surligné | P1 |
| Detail Lighting / Lighting Only / Shader Complexity | ⌨/🔌 | Alt+5 / Alt+6 / Alt+0 *(à vérifier)* | Mode courant | P2 |
| Perspective / Top / Front / Side | ⌨/🔌 | Alt+G / Alt+J / Alt+H / Alt+K | Vue courante | P1 |
| Show Collision / Show Navigation | ⌨/🔌 | Alt+C / P | Allumé | P2 |
| Hide Selected / Unhide All | ⌨ | H / Ctrl+H | | P1 |
| Pilot Selected Actor / Stop Piloting | 🔌 | — | Allumé pendant le pilotage | P3 |

### 3.4 Transform & snap

| Action | Moyen | Raccourci UE5 | État live (🔌) | Prio |
|---|---|---|---|---|
| Select / Translate / Rotate / Scale | ⌨/🔌 | Q / W / E / R | Outil actif surligné | P1 |
| Cycle Transform | ⌨ | Espace | | P1 |
| Local / World | ⌨/🔌 | Ctrl+` | Icône cube / globe | P1 |
| Grid Snap (position) on/off | 🔌 | — | Allumé | P2 |
| Rotation Snap / Scale Snap on/off | 🔌 | — | Allumé | P2 |
| Grid Size + / − | ⌨/🔌 | ] / [ | Taille courante | P1 |
| Snap to Floor | ⌨ | Fin | | P1 |

### 3.5 Actors & sélection

| Action | Moyen | Raccourci UE5 | Prio |
|---|---|---|---|
| Duplicate | ⌨/🔌 | Ctrl+D | P1 |
| Delete | ⌨/🔌 | Suppr | P1 |
| Group / Ungroup | ⌨ | Ctrl+G / Maj+G | P1 |
| Select All / Select None | ⌨/🔌 | Ctrl+A / Échap | P1 |
| Select All of Same Class | ⌨/🔌 | Ctrl+Maj+A *(à vérifier)* | P2 |
| Browse to Asset (Content Browser) | ⌨ | Ctrl+B | P1 |
| Edit Asset of selected actor | ⌨ | Ctrl+E | P1 |
| Attach / Detach | 🔌 | — | P3 |
| Convert to Blueprint / Level Instance | 🔌 | — | P3 |
| Toggle Actor Hidden in Game / Visible | 🔌 (état live de la sélection) | — | P3 |

### 3.6 Edit & fichiers

| Action | Moyen | Raccourci UE5 | Prio |
|---|---|---|---|
| Undo / Redo | ⌨/🔌 | Ctrl+Z / Ctrl+Y | P1 |
| Cut / Copy / Paste | ⌨ | Ctrl+X / C / V | P1 |
| Save Current Level | ⌨/🔌 | Ctrl+S | P1 |
| Save All | ⌨/🔌 | Ctrl+Maj+S | P1 |
| New Level / Open Level | ⌨ | Ctrl+N / Ctrl+O | P1 |
| Open Asset (recherche) | ⌨ | Ctrl+P | P1 |

### 3.7 Fenêtres / onglets

Ouverture via `FGlobalTabmanager::TryInvokeTab` (🔌). Sans bridge, seules certaines ont un raccourci.

| Action | Moyen | Prio |
|---|---|---|
| Content Drawer | ⌨ Ctrl+Espace | P1 |
| Console | ⌨ ` | P1 |
| Outliner, Details, Content Browser, Output Log, World Settings, Sequencer, Project Settings, Editor Preferences, Plugins, Message Log, Undo History | 🔌 | P2 |

### 3.8 Modes d'édition

| Action | Moyen | Raccourci UE5 | Prio |
|---|---|---|---|
| Select / Landscape / Foliage / Mesh Paint / Modeling / Fracture | ⌨/🔌 | Maj+1 … Maj+6 *(à vérifier par version)* | P2 |

### 3.9 Sequencer (remplace « Animation »)

| Action | Moyen | Raccourci | Prio |
|---|---|---|---|
| Play / Pause | ⌨ | Espace (Sequencer focus) | P2 |
| Previous / Next Frame | ⌨/🔌 | ← / → *(à vérifier)* | P2 |
| Previous / Next Key | ⌨/🔌 | *(à vérifier)* | P2 |
| Jump to Start / End | ⌨/🔌 | *(à vérifier)* | P2 |
| Add Key | ⌨/🔌 | *(à vérifier)* | P2 |

### 3.10 Profilage

| Action | Moyen | Prio |
|---|---|---|
| Insights Trace Start/Stop | 🔌 (`Trace.Start` / `Trace.Stop`), état live | P3 |
| stat fps / stat unit / stat gpu (bascule) | 🔌 console | P2 |

### 3.11 Actions configurables (profile actions / Action Editor)

| Action | Description | Prio |
|---|---|---|
| **Run Console Command** | Texte libre saisi dans les réglages de l'action (`stat unit`, `r.ScreenPercentage 50`…). | P2 |
| **Run Editor Command** | Liste de toutes les commandes UI enregistrées (contextes LevelEditor, PlayWorld, …), exécutées par nom. Équivalent du *Run Menu Item* Unity. | P2 |
| **Run Python Script** | Chemin d'un script `.py` (plugin Python Editor Script activé). | P3 |
| **Project Tool** | Fonctions marquées dans le projet (voir dossier *Project Tools*), chacune comme action du panneau latéral. | P3 |

### 3.12 Molettes (Dialpad, Live, CT, Actions Ring)

| Molette | Rotation | Appui | Moyen | Prio |
|---|---|---|---|---|
| Undo / Redo | Annuler / rétablir | — | ⌨/🔌 | P1 |
| Transform Tool | Cycle Select → Translate → Rotate → Scale | — | ⌨/🔌 | P1 |
| Grid Size | ] / [ | Toggle snap | ⌨/🔌 | P1 |
| Camera Speed | Vitesse caméra viewport (1–8), valeur affichée | Reset | 🔌 | P2 |
| Field of View | FOV du viewport | Reset 90° | 🔌 | P3 |
| Time Dilation | Paliers 0.05 … 8× en PIE | Reset 1× | 🔌 | P2 |
| Frame Step | Avance image par image en PIE pausé | — | 🔌 | P2 |
| Sequencer Scrub | Image précédente / suivante | Play / Pause | ⌨/🔌 | P2 |
| Camera Bookmarks | Parcourt les bookmarks 0–9 | — | ⌨/🔌 | P2 |
| **Nudge X / Y / Z** (paramètre d'axe) | Déplace la sélection d'un pas de grille, une transaction d'undo | Snap to floor | 🔌 | P3 |
| **Rotate Yaw** | Rotation de la sélection par pas de snap | Reset rotation | 🔌 | P3 |
| Navigate List | ↑ / ↓ (Outliner, Content Browser) | — | ⌨ | P2 |

### 3.13 Dossiers dynamiques (🔌)

| Dossier | Contenu | Prio |
|---|---|---|
| **Levels** | Maps du projet, celle ouverte surlignée ; appui = ouvrir | P2 |
| **Camera Bookmarks** | 10 slots du niveau courant ; slot vide = enregistrer, plein = y aller (bookmarks natifs UE) | P2 |
| **Project Tools** | Fonctions/Editor Utilities du projet, par groupe | P3 |
| **Editor Modes** | Modes d'édition disponibles (y compris ceux des plugins) | P3 |
| **Recent Assets** | Assets ouverts récemment ; appui = ouvrir l'éditeur | P3 |
| **Favorites** | Dossiers favoris du Content Browser | P3 |
| **Layouts** | Layouts d'éditeur enregistrés | P3 |

### 3.14 Haptique MX Master 4 (🔌)

PIE démarré / arrêté · Live Coding réussi / échoué · compilation Blueprint en erreur · shaders terminés · build
d'éclairage terminé · nouvelle erreur dans l'Output Log · packaging terminé.

---

## 4. Profils par défaut proposés

**MX Creative Keypad (9 touches × pages)**

1. *Play & Build* : Play/Stop, Simulate, Pause, Possess/Eject, Live Coding, Errors, Undo, Redo, Save All
2. *Transform* : Select, Translate, Rotate, Scale, Local/World, Grid Snap, Grid −, Grid +, Snap to Floor
3. *Actors* : Duplicate, Delete, Group, Ungroup, Focus, Hide, Unhide All, Browse to Asset, Edit Asset
4. *Viewport* : Lit, Unlit, Wireframe, Perspective, Top, Front, Game View, Immersive, Realtime
5. *Windows* : Content Drawer, Outliner, Details, Output Log, Console, Sequencer, World Settings, Project Settings, Levels (dossier)

**MX Creative Dialpad** : touches Play/Stop, Pause, Focus, Save All ; dial = Undo/Redo ; roller = Transform Tool
(ou Camera Speed en P2).

**Actions Ring** : Play/Stop, Live Coding, Focus, Save All, Content Drawer, Game View + dossiers *Create* et *Windows*.

---

## 5. Plan de mise en œuvre

| Phase | Contenu |
|---|---|
| **1 — MVP sans plugin UE** | Plugin C# (.NET 10, `LogiPluginTool`), `ClientApplication` UnrealEditor, ~60 actions P1 en raccourcis UE5, 3 molettes P1, icônes, profils Keypad/Dialpad/Ring, packaging `.lplug4`. |
| **2 — Bridge** | Plugin éditeur C++ `EditorControls` (module Editor, Win64 + Mac), client TCP JSON-lines + token, exécution des commandes par nom, état live (PIE, outil, snap, view mode, Live Coding, shaders, erreurs), contrôle en arrière-plan, haptique, actions/molettes P2, dossiers Levels et Camera Bookmarks, Run Console/Editor Command. |
| **3 — Confort** | Project Tools, dossiers restants, nudge/rotate, Insights, automation tests, lecture des rebinds `EditorKeyBindings.ini` pour le mode sans bridge, localisation. |
| **4 — Diffusion** | Plugin UE publié sur Fab (plusieurs versions moteur), plugin Logi sur le Marketplace Logitech. |

### Points à trancher

- **Versions UE ciblées** (ex. 5.4 → 5.7) : le plugin C++ doit être compilé pour chacune.
- **Windows seul ou aussi macOS** pour le MVP.
- **Installation du plugin UE** : par projet (`Plugins/`) ou au niveau du moteur.
- **Licence** : le projet Unity a une EULA propriétaire pour le plugin Logi et MIT pour le package. On réimplémente
  (on ne copie pas le code) en s'inspirant de l'architecture.

---

## Avancement

- **Phase 1 — fait (v0.1).** Plugin Logi avec les raccourcis UE 5.8 lus dans les sources du moteur, profils par défaut,
  et lecture des raccourcis modifiés par l'utilisateur (`EditorKeyBindings.ini`).
- **Phase 2 — fait (v0.2).** Plugin éditeur `unreal/EditorControlsBridge` + serveur bridge côté Logi
  ([protocole](bridge-protocol.md)) : commandes exécutées directement, état live sur les touches, contrôle en
  arrière-plan, haptique MX Master 4, dossier Levels, Console Command, dilatation du temps, vitesse caméra, onglets.
  Vérifié de bout en bout avec UE 5.8 (`tests/BridgeProbe`) ; pas encore essayé avec un appareil Logitech réel.
- **Phase 3 — fait (v0.3).** Project Tools (fonctions C++ marquées `EditorControlsAction`, Editor Utility
  Blueprints et Widgets ; dossier + une action par outil), dossier Recent Assets, molettes Nudge (X/Y/Z) et Rotate
  (Yaw/Pitch/Roll) avec une transaction d'annulation par événement, touche Trace Insights, localisation française.
  Vérifié de bout en bout avec UE 5.8 (29 vérifications de `tests/BridgeProbe`).
- **Écarté.** Favorites (les favoris du Content Browser sont des dossiers, déjà accessibles) et Layouts (le chargement
  d'un layout recrée toute l'interface, peu utile depuis une touche). Les tests d'automatisation passent par l'action
  *Console Command* (`Automation RunTests <filtre>`).
