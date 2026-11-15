namespace Loupedeck.UnrealEditorControlsPlugin
{
    using static UnrealModifiers;

    // Default Unreal Editor chords, read from the UI_COMMAND declarations of Unreal Engine 5.8 (Windows):
    // DebuggerCommands.cpp (PlayWorld), LevelEditorActions.cpp, LevelViewportActions.cpp, EditorViewportCommands.cpp,
    // GenericCommands.cpp, MainFrameActions.cpp, GlobalEditorCommonCommands.cpp, BlueprintEditorCommands.cpp.
    // Live Coding's Ctrl+Alt+F11 is a global hotkey of the LiveCoding module.
    public static class UnrealShortcuts
    {
        private static UnrealKey K(VirtualKeyCode key, System.String name) => UnrealKey.Vk(key, name);

        private static readonly UnrealKey A = K(VirtualKeyCode.KeyA, "A"), B = K(VirtualKeyCode.KeyB, "B"), C = K(VirtualKeyCode.KeyC, "C"),
            D = K(VirtualKeyCode.KeyD, "D"), E = K(VirtualKeyCode.KeyE, "E"), F = K(VirtualKeyCode.KeyF, "F"), G = K(VirtualKeyCode.KeyG, "G"),
            H = K(VirtualKeyCode.KeyH, "H"), J = K(VirtualKeyCode.KeyJ, "J"), Kk = K(VirtualKeyCode.KeyK, "K"), N = K(VirtualKeyCode.KeyN, "N"),
            O = K(VirtualKeyCode.KeyO, "O"), P = K(VirtualKeyCode.KeyP, "P"), Q = K(VirtualKeyCode.KeyQ, "Q"), R = K(VirtualKeyCode.KeyR, "R"),
            S = K(VirtualKeyCode.KeyS, "S"), V = K(VirtualKeyCode.KeyV, "V"), W = K(VirtualKeyCode.KeyW, "W"), X = K(VirtualKeyCode.KeyX, "X"),
            Y = K(VirtualKeyCode.KeyY, "Y"), Z = K(VirtualKeyCode.KeyZ, "Z");

        private static readonly UnrealKey Escape = K(VirtualKeyCode.Escape, "Esc"), Pause = K(VirtualKeyCode.Pause, "Pause"),
            Space = K(VirtualKeyCode.Space, "Space"), End = K(VirtualKeyCode.End, "End"), Delete = K(VirtualKeyCode.Delete, "Delete"),
            Tab = K(VirtualKeyCode.Tab, "Tab"), Up = K(VirtualKeyCode.ArrowUp, "Up"), Down = K(VirtualKeyCode.ArrowDown, "Down");

        private static readonly UnrealKey F2 = K(VirtualKeyCode.F2, "F2"), F4 = K(VirtualKeyCode.F4, "F4"), F7 = K(VirtualKeyCode.F7, "F7"),
            F8 = K(VirtualKeyCode.F8, "F8"), F9 = K(VirtualKeyCode.F9, "F9"), F11 = K(VirtualKeyCode.F11, "F11");

        private static readonly UnrealKey Two = K(VirtualKeyCode.Key2, "2"), Three = K(VirtualKeyCode.Key3, "3"), Four = K(VirtualKeyCode.Key4, "4"),
            Five = K(VirtualKeyCode.Key5, "5"), Six = K(VirtualKeyCode.Key6, "6"), Seven = K(VirtualKeyCode.Key7, "7"),
            Eight = K(VirtualKeyCode.Key8, "8"), Zero = K(VirtualKeyCode.Key0, "0");

        private static readonly UnrealKey LeftBracket = UnrealKey.Char('['), RightBracket = UnrealKey.Char(']'), Tilde = UnrealKey.Char('`'),
            Semicolon = UnrealKey.Char(';'), Comma = UnrealKey.Char(','), Period = UnrealKey.Char('.');

        private static UnrealShortcut New(System.String id, UnrealKey key, UnrealModifiers modifiers = None, System.String note = null) =>
            new(id, new UnrealChord(key, modifiers), note);

        // Play (PIE / Simulate)
        public static readonly UnrealShortcut Play = New("PlayWorld.RepeatLastPlay", P, Alt);
        public static readonly UnrealShortcut Simulate = New("PlayWorld.Simulate", S, Alt);
        public static readonly UnrealShortcut Stop = New("PlayWorld.StopPlaySession", Escape, note: "while the game runs");
        public static readonly UnrealShortcut PlayPause = New("PlayWorld.TogglePlayPauseOfPlaySession", Pause);
        public static readonly UnrealShortcut PossessEject = New("PlayWorld.PossessEjectPlayer", F8);
        // No default shortcut: bridge only.
        public const System.String AdvanceFrameId = "PlayWorld.SingleFrameAdvance";

        public static readonly UnrealShortcut PlayFromHere = New("LevelEditor.PlayFromHere", P, Alt | Shift);

        // Build
        public static readonly UnrealShortcut LiveCoding = new("LiveCoding.Compile", new UnrealChord(F11, Control | Alt), "Live Coding enabled", rebindable: false);
        public static readonly UnrealShortcut RecompileShaders = New("LevelEditor.RecompileShaders", Period, Control | Shift);
        public static readonly UnrealShortcut BuildLighting = New("LevelEditor.BuildLightingOnly", Semicolon, Control | Shift);
        public static readonly UnrealShortcut ProfileGpu = New("LevelEditor.ProfileGPU", Comma, Control | Shift);
        public static readonly UnrealShortcut CompileBlueprint = New("BlueprintEditor.CompileBlueprint", F7, note: "in the Blueprint editor");

        // Viewport
        public static readonly UnrealShortcut FocusSelected = New("EditorViewport.FocusViewportToSelection", F);
        public static readonly UnrealShortcut GameView = New("LevelViewport.ToggleGameView", G);
        public static readonly UnrealShortcut Immersive = New("LevelViewport.ToggleImmersive", F11);
        public static readonly UnrealShortcut Realtime = New("EditorViewport.ToggleRealTime", R, Control);
        public static readonly UnrealShortcut ShowFps = New("EditorViewport.ToggleFPS", H, Control | Shift);
        public static readonly UnrealShortcut Screenshot = New("EditorViewport.ScreenCapture", F9);
        public static readonly UnrealShortcut PilotSelected = New("LevelViewport.PilotSelectedActor", P, Control | Shift);
        public static readonly UnrealShortcut Perspective = New("EditorViewport.Perspective", G, Alt);
        public static readonly UnrealShortcut Top = New("EditorViewport.Top", J, Alt);
        public static readonly UnrealShortcut Bottom = New("EditorViewport.Bottom", J, Alt | Shift);
        public static readonly UnrealShortcut Front = New("EditorViewport.Front", H, Alt);
        public static readonly UnrealShortcut Back = New("EditorViewport.Back", H, Alt | Shift);
        public static readonly UnrealShortcut Left = New("EditorViewport.Left", Kk, Alt);
        public static readonly UnrealShortcut Right = New("EditorViewport.Right", Kk, Alt | Shift);
        public static readonly UnrealShortcut NextView = New("EditorViewport.Next", Space, Control | Shift);

        // View modes
        public static readonly UnrealShortcut Wireframe = New("EditorViewport.WireframeMode", Two, Alt);
        public static readonly UnrealShortcut Unlit = New("EditorViewport.UnlitMode", Three, Alt);
        public static readonly UnrealShortcut Lit = New("EditorViewport.LitMode", Four, Alt);
        public static readonly UnrealShortcut DetailLighting = New("EditorViewport.DetailLightingMode", Five, Alt);
        public static readonly UnrealShortcut LightingOnly = New("EditorViewport.LightingOnlyMode", Six, Alt);
        public static readonly UnrealShortcut LightComplexity = New("EditorViewport.LightComplexityMode", Seven, Alt);
        public static readonly UnrealShortcut ShaderComplexity = New("EditorViewport.ShaderComplexityMode", Eight, Alt);
        public static readonly UnrealShortcut LightmapDensity = New("EditorViewport.LightmapDensityMode", Zero, Alt);

        // Transform & snapping
        public static readonly UnrealShortcut SelectMode = New("EditorViewport.SelectMode", Q);
        public static readonly UnrealShortcut TranslateMode = New("EditorViewport.TranslateMode", W);
        public static readonly UnrealShortcut RotateMode = New("EditorViewport.RotateMode", E);
        public static readonly UnrealShortcut ScaleMode = New("EditorViewport.ScaleMode", R);
        public static readonly UnrealShortcut CycleTransform = New("EditorViewport.CycleTransformGizmos", Space);
        public static readonly UnrealShortcut CycleCoordSystem = New("EditorViewport.CycleTransformGizmoCoordSystem", Tilde, Control);
        public static readonly UnrealShortcut ToggleSnap = New("EditorViewport.CurrentTRSSnapToggle", X, note: "snapping of the current transform mode");
        public static readonly UnrealShortcut SurfaceSnapping = New("EditorViewport.SurfaceSnapping", Z);
        public static readonly UnrealShortcut GridSizeUp = New("EditorViewport.IncrementPositionGridSize", RightBracket);
        public static readonly UnrealShortcut GridSizeDown = New("EditorViewport.DecrementPositionGridSize", LeftBracket);
        public static readonly UnrealShortcut RotationGridUp = New("EditorViewport.IncrementRotationGridSize", RightBracket, Shift);
        public static readonly UnrealShortcut RotationGridDown = New("EditorViewport.DecrementRotationGridSize", LeftBracket, Shift);
        public static readonly UnrealShortcut SnapToFloor = New("LevelEditor.SnapToFloor", End);
        public static readonly UnrealShortcut SnapPivotToFloor = New("LevelEditor.SnapPivotToFloor", End, Alt);
        public static readonly UnrealShortcut SnapOriginToGrid = New("LevelEditor.SnapOriginToGrid", End, Control);

        // Actors
        public static readonly UnrealShortcut Duplicate = New("GenericCommands.Duplicate", D, Control);
        public static readonly UnrealShortcut Delete_ = New("GenericCommands.Delete", Delete);
        public static readonly UnrealShortcut Rename = New("GenericCommands.Rename", F2);
        public static readonly UnrealShortcut Group = New("LevelEditor.RegroupActors", G, Control);
        public static readonly UnrealShortcut Ungroup = New("LevelEditor.UngroupActors", G, Shift);
        public static readonly UnrealShortcut Attach = New("LevelEditor.AttachSelectedActors", B, Alt, "to the last selected actor");
        public static readonly UnrealShortcut ToggleVisibility = New("LevelEditor.ToggleSelectedHierarchyVisibility", H);
        public static readonly UnrealShortcut ShowAll = New("LevelEditor.ShowAll", H, Control);
        public static readonly UnrealShortcut EditAsset = New("LevelEditor.EditAsset", E, Control);
        public static readonly UnrealShortcut BrowseToAsset = New("SystemWideCommands.FindInContentBrowser", B, Control);
        public static readonly UnrealShortcut ActorDetails = New("LevelEditor.ShowSelectedDetails", F4);

        // Selection
        public static readonly UnrealShortcut SelectAll = New("GenericCommands.SelectAll", A, Control);
        public static readonly UnrealShortcut SelectNone = New("LevelEditor.SelectNone", Escape);
        public static readonly UnrealShortcut SelectSameClass = New("LevelEditor.SelectAllActorsOfSameClass", A, Control | Shift);
        public static readonly UnrealShortcut SelectChildren = New("LevelEditor.SelectImmediateChildren", D, Control | Alt);
        public static readonly UnrealShortcut SelectDescendants = New("LevelEditor.SelectAllDescendants", D, Control | Shift);

        // Edit & files
        public static readonly UnrealShortcut Undo = New("GenericCommands.Undo", Z, Control);
        public static readonly UnrealShortcut Redo = New("GenericCommands.Redo", Y, Control);
        public static readonly UnrealShortcut Cut = New("GenericCommands.Cut", X, Control);
        public static readonly UnrealShortcut Copy = New("GenericCommands.Copy", C, Control);
        public static readonly UnrealShortcut Paste = New("GenericCommands.Paste", V, Control);
        public static readonly UnrealShortcut Save = New("LevelEditor.Save", S, Control);
        public static readonly UnrealShortcut SaveAll = New("MainFrame.SaveAll", S, Control | Shift);
        public static readonly UnrealShortcut NewLevel = New("LevelEditor.NewLevel", N, Control);
        public static readonly UnrealShortcut OpenLevel = New("SystemWideCommands.OpenLevel", O, Control);
        public static readonly UnrealShortcut OpenAsset = New("SystemWideCommands.SummonOpenAssetDialog", P, Control);

        // Windows
        public static readonly UnrealShortcut ContentDrawer = New("SystemWideCommands.OpenContentBrowserDrawer", Space, Control);
        public static readonly UnrealShortcut ContentBrowser = New("LevelEditor.OpenContentBrowser", F, Control | Shift);
        public static readonly UnrealShortcut Console = New("SystemWideCommands.OpenConsoleCommandBox", Tilde);
        public static readonly UnrealShortcut OutputLog = New("SystemWideCommands.OpenOutputLogDrawer", Tilde, Alt);
        public static readonly UnrealShortcut ProjectSettings = New("SystemWideCommands.OpenProjectSettings", P, Control | Alt);
        public static readonly UnrealShortcut EditorPreferences = New("SystemWideCommands.OpenEditorPreferences", E, Control | Alt);
        public static readonly UnrealShortcut TabNavigation = New("SystemWideCommands.SummonControlTabNavigation", Tab, Control);
        public static readonly UnrealShortcut Fullscreen = New("MainFrame.ToggleFullscreen", F11, Shift);

        // Raw keys for lists (Outliner, Content Browser)
        public static readonly UnrealShortcut ArrowUp = new("Key.Up", new UnrealChord(Up), rebindable: false, viaBridge: false);
        public static readonly UnrealShortcut ArrowDown = new("Key.Down", new UnrealChord(Down), rebindable: false, viaBridge: false);

        // Camera bookmarks: 0–9 jump, Ctrl+0–9 set (LevelViewport.JumpToBookmarkN / SetBookmarkN).
        public static UnrealShortcut JumpToBookmark(System.Int32 index) => New($"LevelViewport.JumpToBookmark{index}", Digit(index));

        public static UnrealShortcut SetBookmark(System.Int32 index) => New($"LevelViewport.SetBookmark{index}", Digit(index), Control);

        private static UnrealKey Digit(System.Int32 index) => K((VirtualKeyCode)((System.Int32)VirtualKeyCode.Key0 + index), index.ToString());
    }
}
