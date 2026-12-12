using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] private Canvas mainCanvas;
    [SerializeField] private GameObject interactionPanel;
    [SerializeField] private TMP_Text interactionText;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private GameObject letterPanel;
    [SerializeField] private TMP_Text letterTitleText;
    [SerializeField] private TMP_Text letterContentText;
    [SerializeField] private GameObject pausePanel;

    public bool IsMenuOpen => (letterPanel != null && letterPanel.activeInHierarchy) ||
                              (pausePanel != null && pausePanel.activeInHierarchy);
    private PlayerInteraction player;
    private GameObject createdCanvas;
    private GameObject createdEventSystem;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= CreateForGameScene;
        SceneManager.sceneLoaded += CreateForGameScene;
    }

    private static void CreateForGameScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "GameScene" && Instance == null)
            new GameObject("Game UI").AddComponent<UIManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildMissingUI();
        HideAllPanels();
        SetCrosshairVisible(true);
        PlayerInteraction.LocalPlayerChanged += BindPlayer;
        BindPlayer(PlayerInteraction.LocalPlayer);
        SceneManager.sceneLoaded += SceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        BindPlayer(null);
        PlayerInteraction.LocalPlayerChanged -= BindPlayer;
        SceneManager.sceneLoaded -= SceneLoaded;
        if (createdCanvas != null) Destroy(createdCanvas);
        if (createdEventSystem != null) Destroy(createdEventSystem);
        Instance = null;
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "GameScene") Destroy(gameObject);
    }

    private void BindPlayer(PlayerInteraction next)
    {
        if (player != null) player.OnInteractionPromptChanged -= OnPromptChanged;
        player = next;
        HideInteraction();
        if (player != null) player.OnInteractionPromptChanged += OnPromptChanged;
    }

    private void OnPromptChanged(string prompt)
    {
        if (string.IsNullOrEmpty(prompt)) HideInteraction();
        else ShowInteraction(prompt);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (letterPanel.activeSelf) HideLetter();
        else if (pausePanel.activeSelf) HidePauseMenu();
        else ShowPauseMenu();
    }

    public void ShowInteraction(string message) { interactionText.text = message; interactionPanel.SetActive(true); }
    public void HideInteraction() { interactionPanel.SetActive(false); }
    public void SetCrosshairVisible(bool visible) { crosshair.SetActive(visible); }
    public void SetObjective(string objective) { objectiveText.text = objective; ShowObjective(); }
    public void ShowObjective() { objectivePanel.SetActive(true); }
    public void HideObjective() { objectivePanel.SetActive(false); }
    public void ShowLetter(string title, string content)
    {
        letterTitleText.text = title;
        letterContentText.text = content;
        letterPanel.SetActive(true);
        HideInteraction();
        SetCrosshairVisible(false);
        CursorManager.ShowCursor();
    }
    public void HideLetter()
    {
        letterPanel.SetActive(false);
        UpdateCursor();
    }
    public void ShowPauseMenu()
    {
        pausePanel.SetActive(true);
        HideInteraction();
        SetCrosshairVisible(false);
        CursorManager.ShowCursor();
    }
    public void HidePauseMenu()
    {
        pausePanel.SetActive(false);
        UpdateCursor();
    }
    public void HideAllPanels()
    {
        interactionPanel.SetActive(false);
        objectivePanel.SetActive(false);
        letterPanel.SetActive(false);
        pausePanel.SetActive(false);
    }
    private void UpdateCursor()
    {
        SetCrosshairVisible(!IsMenuOpen);
        CursorManager.SetCursor(IsMenuOpen);
    }

    private void BuildMissingUI()
    {
        if (mainCanvas == null)
        {
            createdCanvas = new GameObject("Interaction UI Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            mainCanvas = createdCanvas.GetComponent<Canvas>();
            mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = createdCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        if (EventSystem.current == null)
            createdEventSystem = new GameObject("Interaction EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        if (interactionPanel == null) interactionPanel = Panel("Interaction", mainCanvas.transform, new Vector2(0, -135), new Vector2(620, 70));
        if (interactionText == null) interactionText = Text("Interaction Text", interactionPanel.transform, "", Vector2.zero, Vector2.zero, true);
        if (crosshair == null) crosshair = Text("Crosshair", mainCanvas.transform, "+", Vector2.zero, new Vector2(50, 50)).gameObject;
        if (objectivePanel == null) objectivePanel = Panel("Objective", mainCanvas.transform, new Vector2(0, 420), new Vector2(900, 70));
        if (objectiveText == null) objectiveText = Text("Objective Text", objectivePanel.transform, "", Vector2.zero, Vector2.zero, true);
        if (letterPanel == null) letterPanel = Panel("Letter", mainCanvas.transform, Vector2.zero, new Vector2(900, 650));
        if (letterTitleText == null) letterTitleText = Text("Letter Title", letterPanel.transform, "", new Vector2(0, 245), new Vector2(780, 80));
        if (letterContentText == null) letterContentText = Text("Letter Content", letterPanel.transform, "", new Vector2(0, -15), new Vector2(780, 400));
        if (pausePanel == null)
        {
            pausePanel = Panel("Pause", mainCanvas.transform, Vector2.zero, new Vector2(650, 400));
            Text("Pause Text", pausePanel.transform, "Paused\nPress ESC to resume", Vector2.zero, Vector2.zero, true);
        }
    }

    private static GameObject Panel(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        obj.GetComponent<Image>().color = new Color(0, 0, 0, .8f);
        return obj;
    }

    private static TMP_Text Text(string name, Transform parent, string value, Vector2 position, Vector2 size, bool stretch = false)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        if (stretch) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        else { rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size; }
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.fontSize = 28;
        text.alignment = TextAlignmentOptions.Center;
        text.text = value;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }
}