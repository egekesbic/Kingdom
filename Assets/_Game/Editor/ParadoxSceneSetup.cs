using System;
using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ParadoxSceneSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/GameScene.unity";
    private const string Folder = "Assets/_Game/Settings/Paradox";
    private static readonly Color Gold = new(.85f, .65f, .32f);
    private static readonly Color Violet = new(.65f, .54f, .91f);
    private static readonly Color Ink = new(.09f, .075f, .14f);

    [MenuItem("Tools/Mansion/Install Paradox")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the installer in Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open GameScene first.");
        if (scene.GetRootGameObjects().Any(root => root.name == "ParadoxCanvas" || root.name == "Paradox Puzzle"))
        {
            Debug.Log("Paradox already installed. Existing scene objects and profiles were kept.");
            return;
        }

        var data = CreateStages();
        Validate(data);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Install Paradox");
        try
        {
            var puzzle = Node("Paradox Puzzle", null, typeof(NetworkObject), typeof(ParadoxController))
                .GetComponent<ParadoxController>();
            puzzle.Configure(data);

            var root = Node("ParadoxCanvas", null, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(ParadoxPastUI), typeof(ParadoxFutureUI));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            if (!All(scene).Any(t => t.GetComponent<EventSystem>() != null))
                Node("EventSystem", null, typeof(EventSystem), typeof(InputSystemUIInputModule));

            var overlay = Image("BackgroundOverlay", root.transform, new Color(0, 0, 0, .76f), 0, 0, 1, 1).gameObject;
            var past = root.GetComponent<ParadoxPastUI>();
            var future = root.GetComponent<ParadoxFutureUI>();
            var pastPanel = Screen("PastPanel", root.transform, Gold, "THE PAST", out var pastStage);
            var futurePanel = Screen("FuturePanel", root.transform, Violet, "THE FUTURE", out var futureStage);
            var finished = Image("CompletionPanel", root.transform, Ink, .24f, .34f, .76f, .68f).gameObject;
            Image("EclipseImage", finished.transform, Gold, .42f, .67f, .58f, .91f);
            Text("CompletionText", finished.transform, "PARADOX RESOLVED", Gold, .05f, .39f, .95f, .65f);
            Text("CompletionHint", finished.transform, "Both timelines are stable. Press ESC to close.", Color.white, .05f, .06f, .95f, .38f);

            Image("Decorative Frame", pastPanel.transform, Gold, .02f, .755f, .98f, .76f);
            Image("Decorative Frame", futurePanel.transform, Violet, .02f, .755f, .98f, .76f);
            var lines = Node("ConnectionImages", pastPanel.transform);
            Stretch(lines, .11f, .45f, .89f, .48f);
            Image("Timeline Connection", lines.transform, Gold, 0, 0, 1, 1);
            var states = new TMP_Text[3];
            var stateImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = .06f + i * .30f;
                var mechanism = Image("Mechanism" + (char)('A' + i), pastPanel.transform, Ink, x, .28f, x + .27f, .72f);
                Image("IconImage", mechanism.transform, Gold, .38f, .74f, .62f, .92f);
                Text("LabelText", mechanism.transform, "Mechanism " + (char)('A' + i), Gold, .02f, .49f, .98f, .71f);
                stateImages[i] = Image("StateImage", mechanism.transform, Ink, .08f, .1f, .92f, .43f);
                states[i] = Text("StateText", stateImages[i].transform, "Inactive", Color.white, 0, 0, 1, 1);
                var button = MakeButton("Button", mechanism.transform, "", new Color(0, 0, 0, 0), 0, 0, 1, 1);
                UnityEventTools.AddIntPersistentListener(button.onClick, past.Mechanism, i);
            }
            var stability = Text("StabilityPanel", pastPanel.transform, "", Gold, .05f, .17f, .95f, .26f);
            var undo = MakeButton("Undo", pastPanel.transform, "Undo", Gold, .06f, .05f, .26f, .14f);
            UnityEventTools.AddPersistentListener(undo.onClick, past.Undo);
            ActionButton("Reset", pastPanel.transform, Gold, .30f, .50f, past.ResetStage);
            ActionButton("Close", pastPanel.transform, Gold, .74f, .94f, past.Close);
            past.Configure(puzzle, overlay, pastPanel, finished, pastStage, stability, states, stateImages, undo);

            var container = Node("MazeContainer", futurePanel.transform);
            Stretch(container, .05f, .22f, .69f, .74f);
            var orb = Image("EnergyOrbImage", container.transform, new Color(1f, .84f, .44f), .38f, .32f, .62f, .68f);
            orb.raycastTarget = false;
            var views = new ParadoxFutureUI.MazeView[data.Length];
            for (int i = 0; i < data.Length; i++) views[i] = CreateMaze(container.transform, data[i], i, future);

            var gatePanel = Node("GateStatusPanel", futurePanel.transform, typeof(VerticalLayoutGroup));
            Stretch(gatePanel, .72f, .22f, .96f, .74f);
            gatePanel.GetComponent<VerticalLayoutGroup>().spacing = 5;
            var gates = new ParadoxGateUI[6];
            for (int i = 0; i < gates.Length; i++)
            {
                var image = Image("G" + (i + 1), gatePanel.transform, Ink, 0, 0, 1, 1);
                gates[i] = Undo.AddComponent<ParadoxGateUI>(image.gameObject);
                var pin = Image("Anchor Lock", image.transform, Gold, .02f, .29f, .09f, .65f);
                Image("Shackle", pin.transform, Gold, .17f, .8f, .83f, 1.55f);
                Image("Keyhole", pin.transform, Ink, .42f, .2f, .58f, .7f);
                pin.gameObject.SetActive(false);
                gates[i].Configure(image, Text("Gate State", image.transform, "", Color.white, .11f, 0, .98f, 1), pin);
            }
            var status = Text("AnchorStatusText", futurePanel.transform, "", Violet, .05f, .145f, .95f, .22f);
            var anchor = ActionButton("Temporal Anchor", futurePanel.transform, Violet, .06f, .31f, future.ToggleAnchor);
            ActionButton("Reset", futurePanel.transform, Violet, .36f, .53f, future.ResetStage);
            ActionButton("Close", futurePanel.transform, Violet, .74f, .94f, future.Close);
            future.Configure(puzzle, overlay, futurePanel, finished, futureStage, status, orb, anchor, views, gates);

            BindCrystals(scene, puzzle, past, future);
            foreach (var panel in new[] { overlay, pastPanel, futurePanel, finished }) panel.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("GameScene could not be saved.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Paradox installed. All three stage layouts passed route validation.", puzzle);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static Transform[] All(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

    private static void BindCrystals(Scene scene, ParadoxController puzzle, ParadoxPastUI past, ParadoxFutureUI future)
    {
        var all = All(scene);
        var config = new SerializedObject(puzzle);
        foreach (var role in new[] { CharacterRole.Light, CharacterRole.Dark })
        {
            string pedestalName = "Mansion_Generated/01_EntranceHall/Puzzle/" + role + "OnlyVisuals";
            var matches = all.Where(t => t.name == "Crystal" && t.parent != null && AnimationUtility.CalculateTransformPath(t.parent, null) == pedestalName).ToArray();
            if (matches.Length != 1)
            {
                Debug.LogWarning($"Assign {role} crystal manually. Found {matches.Length} matches for {pedestalName}/Crystal.");
                continue;
            }

            var crystal = matches[0];
            string prefix = role == CharacterRole.Light ? "light" : "dark";
            config.FindProperty(prefix + "Crystal").objectReferenceValue = crystal;
            config.FindProperty(prefix + "CrystalRenderer").objectReferenceValue = crystal.GetComponent<Renderer>();
            if (crystal.GetComponent<Collider>() == null) Undo.AddComponent<BoxCollider>(crystal.gameObject);
            var interactable = crystal.GetComponent<ParadoxInteractable>();
            if (interactable == null) interactable = Undo.AddComponent<ParadoxInteractable>(crystal.gameObject);
            Undo.RecordObject(interactable, "Connect Paradox crystal");
            interactable.Configure(puzzle, past, future, role);
        }
        var moons = all.Where(t => t.name == "Obsidian Moon").ToArray();
        if (moons.Length == 1) config.FindProperty("eclipseSymbolRenderer").objectReferenceValue = moons[0].GetComponent<Renderer>();
        config.ApplyModifiedProperties();
    }

    private static ParadoxPuzzleData[] CreateStages()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Settings", "Paradox");
        var data = new[]
        {
            Stage(1, "The First Change", 3, "###########", "#S..1#....#", "##.#.#.##.#", "#4..2X..E.#", "#3#..#.#5.#", "#6...#....#", "###########"),
            Stage(2, "Butterfly Effect", 12, "###########", "#1..S#..2.#", "#.##.#.##.#", "#3..4X....#", "##.#.#.##.#", "#56..#...E#", "###########"),
            Stage(3, "The Final Paradox", 58, "###########", "#S.2.#.##E#", "#.##.#....#", "#6..4X..#.#", "##.#.#.##.#", "#1.35#....#", "###########")
        };
        AssetDatabase.SaveAssets();
        return data;
    }

    private static ParadoxPuzzleData Stage(int index, string title, int mask, params string[] rows)
    {
        string path = $"{Folder}/Stage{index}.asset";
        var data = AssetDatabase.LoadAssetAtPath<ParadoxPuzzleData>(path);
        if (data != null) return data;
        data = ScriptableObject.CreateInstance<ParadoxPuzzleData>();
        data.Configure(title, rows, mask);
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    private static void Validate(ParadoxPuzzleData[] stages)
    {
        int[] bits = { 1, 1, 3 };
        int[] anchor = { 0, 3, 5 };
        for (int i = 0; i < stages.Length; i++)
        {
            var stage = stages[i];
            if (stage.Start < 0 || stage.Exit < 0 ||
                !Reachable(stage, ParadoxPuzzleData.OpenGates(bits[i], anchor[i])))
                throw new InvalidOperationException($"Stage {i + 1} has no route with the documented solution.");
            for (int mechanisms = 0; mechanisms < 8; mechanisms++)
                if (Reachable(stage, ParadoxPuzzleData.OpenGates(mechanisms, -1)))
                    throw new InvalidOperationException($"Stage {i + 1} can be bypassed without the Anchor.");
        }
    }

    private static bool Reachable(ParadoxPuzzleData stage, int gates)
    {
        var seen = new bool[stage.Width * stage.Height];
        var pending = new System.Collections.Generic.Queue<int>();
        pending.Enqueue(stage.Start);
        seen[stage.Start] = true;
        while (pending.TryDequeue(out int current))
        {
            if (current == stage.Exit) return true;
            foreach (int next in new[] { current - 1, current + 1, current - stage.Width, current + stage.Width })
            {
                if (next < 0 || next >= seen.Length || seen[next] ||
                    Mathf.Abs(next % stage.Width - current % stage.Width) + Mathf.Abs(next / stage.Width - current / stage.Width) != 1 ||
                    !ParadoxMazeController.Walkable(stage.Tile(next), gates, stage.RequiredGates)) continue;
                seen[next] = true;
                pending.Enqueue(next);
            }
        }
        return false;
    }

    private static ParadoxFutureUI.MazeView CreateMaze(Transform parent, ParadoxPuzzleData data, int index, ParadoxFutureUI view)
    {
        var root = Node("Stage" + (index + 1) + "Maze", parent);
        Stretch(root, 0, 0, 1, 1);
        var buttons = new Button[data.Width * data.Height];
        var labels = new TMP_Text[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            char tile = data.Tile(i);
            float x = (float)(i % data.Width) / data.Width;
            float y = 1f - (float)(i / data.Width + 1) / data.Height;
            string label = tile == 'S' ? "Start" : tile == 'E' ? "Exit" : "";
            buttons[i] = MakeButton("Tile " + i, root.transform, label, tile == '#' ? Ink : Violet,
                x + .002f, y + .003f, x + 1f / data.Width - .002f, y + 1f / data.Height - .003f);
            labels[i] = buttons[i].GetComponentInChildren<TMP_Text>();
            labels[i].color = Color.white;
            buttons[i].transition = Selectable.Transition.None;
            buttons[i].interactable = tile != '#';
            if (tile != '#') UnityEventTools.AddIntPersistentListener(buttons[i].onClick, view.ClickTile, i);
        }
        root.SetActive(false);
        return new ParadoxFutureUI.MazeView { root = root, tiles = buttons, labels = labels };
    }

    private static GameObject Screen(string name, Transform parent, Color accent, string title, out TMP_Text stage)
    {
        var panel = Image(name, parent, Ink, .12f, .12f, .88f, .88f).gameObject;
        Image("HeaderImage", panel.transform, new Color(accent.r, accent.g, accent.b, .15f), 0, .77f, 1, 1);
        Text("TitleText", panel.transform, title, accent, .05f, .89f, .95f, .98f);
        stage = Text("StageText", panel.transform, "", Color.white, .05f, .83f, .95f, .89f);
        string hint = name == "PastPanel" ? "Change the mechanisms and coordinate with Dark." :
            "Click an adjacent tile or use the arrow keys. Anchor a gate to keep it open.";
        Text("InstructionsText", panel.transform, hint, Color.white, .05f, .77f, .95f, .83f);
        return panel;
    }

    private static Button ActionButton(string name, Transform parent, Color color, float left, float right, UnityEngine.Events.UnityAction action)
    {
        var button = MakeButton(name + "Button", parent, name, color, left, .05f, right, .14f);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static Button MakeButton(string name, Transform parent, string label, Color color, float x, float y, float right, float top)
    {
        var image = Image(name, parent, color, x, y, right, top);
        Text("LabelText", image.transform, label, Ink, .06f, .06f, .94f, .94f);
        var button = Undo.AddComponent<Button>(image.gameObject);
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    private static Image Image(string name, Transform parent, Color color, float x, float y, float right, float top)
    {
        var go = Node(name, parent, typeof(Image));
        Stretch(go, x, y, right, top);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text Text(string name, Transform parent, string label, Color color, float x, float y, float right, float top)
    {
        var go = Node(name, parent, typeof(TextMeshProUGUI));
        Stretch(go, x, y, right, top);
        var text = go.GetComponent<TMP_Text>();
        text.text = label;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = 36;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject Node(string name, Transform parent, params Type[] components)
    {
        var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(components).ToArray());
        if (parent != null) go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Install Paradox");
        return go;
    }

    private static void Stretch(GameObject go, float x, float y, float right, float top)
    {
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

