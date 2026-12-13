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

    [Header("Father's Will")]
    [SerializeField] private GameObject willPanel;
    [SerializeField] private Image willDisplayImage;
    [SerializeField] private TMP_Text willTitleText;
    [SerializeField] private TMP_Text willContentText;
    [SerializeField] private TMP_Text willCloseHintText;
    [SerializeField] private Button willCloseButton;
    private GameObject willPaper;
    private bool previousCursorVisible, previousCrosshairVisible;
    public bool IsWillOpen => willPanel != null && willPanel.activeInHierarchy;
    private System.Action externalPanelClose;
    public bool IsMenuOpen => externalPanelClose != null || IsWillOpen || (letterPanel != null && letterPanel.activeInHierarchy) ||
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
        if (willCloseButton != null) willCloseButton.onClick.RemoveListener(HideWill);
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
        if (externalPanelClose != null) externalPanelClose.Invoke();
        else if (IsWillOpen) HideWill();
        else if (letterPanel.activeSelf) HideLetter();
        else if (pausePanel.activeSelf) HidePauseMenu();
        else ShowPauseMenu();
    }

    public bool TryOpenExternalPanel(System.Action close)
    {
        if (IsMenuOpen || close == null) return false;
        externalPanelClose = close;
        HideInteraction();
        SetCrosshairVisible(false);
        CursorManager.ShowCursor();
        return true;
    }

    public void CloseExternalPanel(System.Action close)
    {
        if (externalPanelClose != close) return;
        externalPanelClose = null;
        UpdateCursor();
    }

    public void ShowInteraction(string message) { interactionText.text = message; interactionPanel.SetActive(true); }
    public void HideInteraction() { interactionPanel.SetActive(false); }
    public void SetCrosshairVisible(bool visible) { crosshair.SetActive(visible); }
    public void SetObjective(string objective) { objectiveText.text = objective; ShowObjective(); }
    public void ShowObjective() { objectivePanel.SetActive(true); }
    public void HideObjective() { objectivePanel.SetActive(false); }
    public void ShowWill(Sprite image, string title, string content)
    {
        if (IsWillOpen) return;
        previousCursorVisible = Cursor.visible;
        previousCrosshairVisible = crosshair.activeSelf;
        willTitleText.text = string.IsNullOrEmpty(title) ? "Father's Last Will" : title;
        willContentText.text = content ?? string.Empty;
        willDisplayImage.sprite = image;
        willDisplayImage.preserveAspect = true;
        willDisplayImage.gameObject.SetActive(image != null);
        if (willPaper != null) willPaper.SetActive(image == null);
        willPanel.SetActive(true);
        HideInteraction(); SetCrosshairVisible(false); CursorManager.ShowCursor();
    }
    public void HideWill()
    {
        if (!IsWillOpen) return;
        willPanel.SetActive(false);
        if (IsMenuOpen) { CursorManager.ShowCursor(); return; }
        SetCrosshairVisible(previousCrosshairVisible);
        CursorManager.SetCursor(previousCursorVisible);
    }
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
        if (willPanel != null) willPanel.SetActive(false);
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
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.isRootCanvas && canvas.GetComponent<ResonancePuzzleUI>() == null)
                {
                    mainCanvas = canvas;
                    break;
                }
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
        BuildWillUI();
        if (pausePanel == null)
        {
            pausePanel = Panel("Pause", mainCanvas.transform, Vector2.zero, new Vector2(650, 400));
            Text("Pause Text", pausePanel.transform, "Paused\nPress ESC to resume", Vector2.zero, Vector2.zero, true);
        }
    }

    private static void Stretch(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }
    private void BuildWillUI()
    {
        if (willPanel == null)
        {
            willPanel = Panel("Father's Will", mainCanvas.transform, Vector2.zero, Vector2.zero);
            Stretch((RectTransform)willPanel.transform, Vector2.zero, Vector2.one);
        }
        if (willTitleText == null)
        {
            willTitleText = Text("Will Title", willPanel.transform, "Father's Last Will", Vector2.zero, Vector2.zero);
            Stretch((RectTransform)willTitleText.transform, new Vector2(.1f, .87f), new Vector2(.9f, .98f));
        }
        if (willDisplayImage == null)
        {
            var go = new GameObject("Will Image", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(willPanel.transform, false);
            Stretch((RectTransform)go.transform, new Vector2(.1f, .15f), new Vector2(.9f, .86f));
            willDisplayImage = go.GetComponent<Image>(); willDisplayImage.preserveAspect = true;
        }
        if (willContentText == null)
        {
            willPaper = Panel("Will Paper", willPanel.transform, Vector2.zero, Vector2.zero);
            Stretch((RectTransform)willPaper.transform, new Vector2(.15f, .15f), new Vector2(.85f, .86f));
            willPaper.GetComponent<Image>().color = new Color(.88f, .82f, .68f, 1);
            var viewport = new GameObject("Will Scroll", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            viewport.transform.SetParent(willPaper.transform, false);
            Stretch((RectTransform)viewport.transform, new Vector2(.04f, .04f), new Vector2(.96f, .96f));
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            willContentText = Text("Will Content", viewport.transform, "", Vector2.zero, Vector2.zero);
            var rect = (RectTransform)willContentText.transform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = Vector2.zero;
            willContentText.alignment = TextAlignmentOptions.TopLeft; willContentText.color = new Color(.18f, .12f, .08f);
            willContentText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.GetComponent<ScrollRect>(); scroll.viewport = (RectTransform)viewport.transform; scroll.content = rect; scroll.horizontal = false;
        }
        if (willCloseHintText == null)
        {
            willCloseHintText = Text("Will Close Hint", willPanel.transform, "[ESC] Close", Vector2.zero, Vector2.zero);
            Stretch((RectTransform)willCloseHintText.transform, new Vector2(.2f, .03f), new Vector2(.65f, .12f));
        }
        if (willCloseButton == null)
        {
            var go = Panel("Close Will", willPanel.transform, Vector2.zero, Vector2.zero);
            Stretch((RectTransform)go.transform, new Vector2(.68f, .03f), new Vector2(.85f, .12f));
            willCloseButton = go.AddComponent<Button>();
            Text("Close Label", go.transform, "Close", Vector2.zero, Vector2.zero, true);
        }
        willCloseButton.onClick.RemoveListener(HideWill); willCloseButton.onClick.AddListener(HideWill);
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
