using System;
using Cysharp.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class MultiplayerUI : MonoBehaviour
{
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private TMP_Text joinCodeText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button copyCodeButton;
    [SerializeField] private GameObject menuPanel;

    [SerializeField] private Button disconnectButton;
    [SerializeField] private Button startGameButton;
    [SerializeField] private TMP_Text playerCountText;
    private bool startingGame;
    private GameObject fallbackRoot;
    private readonly HostGameManager host = new HostGameManager();
    private readonly ClientGameManager client = new ClientGameManager();
    private NetworkManager network;
    private string code;
    private bool busy;
    private bool waitingForClient;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureUI()
    {
        if (FindFirstObjectByType<MultiplayerUI>(FindObjectsInactive.Include) == null)
            new GameObject("MultiplayerUI").AddComponent<MultiplayerUI>();
    }

    private void Awake()
    {
        if (hostButton == null || joinButton == null || joinCodeInput == null ||
            joinCodeText == null || statusText == null || copyCodeButton == null ||
            menuPanel == null || disconnectButton == null) CreateFallbackUI();
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "GameScene") CursorManager.ShowCursor();
        EnsureLobbyControls();
        hostButton.onClick.AddListener(HostClicked);
        startGameButton.onClick.AddListener(StartGame);
        joinButton.onClick.AddListener(JoinClicked);
        copyCodeButton.onClick.AddListener(CopyCode);
        disconnectButton.onClick.AddListener(Disconnect);
        copyCodeButton.interactable = false;
        disconnectButton.interactable = false;
    }

    private void OnDestroy()
    {
        startGameButton.onClick.RemoveListener(StartGame);
        hostButton.onClick.RemoveListener(HostClicked);
        joinButton.onClick.RemoveListener(JoinClicked);
        copyCodeButton.onClick.RemoveListener(CopyCode);
        disconnectButton.onClick.RemoveListener(Disconnect);
        if (fallbackRoot != null) Destroy(fallbackRoot);
        if (network != null)
        {
            network.OnClientConnectedCallback -= Connected;
            network.OnClientDisconnectCallback -= Disconnected;
        }
    }

    private void HostClicked() { StartHost().Forget(); }
    private void JoinClicked() { StartJoin().Forget(); }
    private void CopyCode() { if (!string.IsNullOrEmpty(code)) { GUIUtility.systemCopyBuffer = code; statusText.text = "Kod kopyalandı."; } }

    private void SetBusy(bool value)
    {
        busy = value;
        hostButton.interactable = !value && !waitingForClient;
        joinButton.interactable = !value && !waitingForClient;
        joinCodeInput.interactable = !value && !waitingForClient;
        copyCodeButton.interactable = !value && !string.IsNullOrEmpty(code);
    }

    private async UniTask<bool> Prepare()
    {
        network = NetworkManager.Singleton;
        if (network == null) throw new Exception("NetworkManager bulunamadı.");
        if (network.IsListening) throw new Exception("Zaten bir bağlantı açık.");
        network.OnClientConnectedCallback -= Connected;
        network.OnClientDisconnectCallback -= Disconnected;
        network.OnClientConnectedCallback += Connected;
        network.OnClientDisconnectCallback += Disconnected;
        if (!await client.InitAsync()) throw new Exception("Unity kimlik doğrulaması başarısız.");
        return true;
    }

    private async UniTaskVoid StartHost()
    {
        if (busy) return;
        SetBusy(true);
        try
        {
            statusText.text = "Host oluşturuluyor...";
            await Prepare();
            await host.StartHostAsync();
            code = host.GetRoomCode();
            if (!network.IsHost || string.IsNullOrEmpty(code)) throw new Exception("Host başlatılamadı; Console ayrıntılarını kontrol et.");
            waitingForClient = true;
            disconnectButton.interactable = true;
            joinCodeText.text = code;
            statusText.text = "Kod hazır. Diğer oyuncu bekleniyor...";
            UpdateLobby();
        }
        catch (Exception ex) { statusText.text = ex.Message; if (network != null && network.IsListening) network.Shutdown(); }
        finally { if (this != null) SetBusy(false); }
    }

    private async UniTaskVoid StartJoin()
    {
        if (busy) return;
        string entered = joinCodeInput.text.Trim();
        if (string.IsNullOrEmpty(entered)) { statusText.text = "Bağlantı kodunu gir."; return; }
        SetBusy(true);
        try
        {
            statusText.text = "Bağlanılıyor...";
            await Prepare();
            await client.StartClientAsync(entered);
            if (!network.IsClient || !network.IsListening) throw new Exception("Bağlantı başlatılamadı; kodu ve Console'u kontrol et.");
            float deadline = Time.realtimeSinceStartup + 20f;
            while (network != null && network.IsListening && !network.IsConnectedClient && Time.realtimeSinceStartup < deadline)
                await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
            if (network == null || !network.IsConnectedClient) throw new Exception("Bağlantı kurulamadı veya zaman aşımına uğradı.");
            disconnectButton.interactable = true;
            statusText.text = "Bağlandı.";
            UpdateLobby();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (this != null) statusText.text = ex.Message; if (network != null && network.IsListening) network.Shutdown(); }
        finally { if (this != null) SetBusy(false); }
    }

    private void Connected(ulong clientId)
    {
        if (network == null) return;
        if (network.IsHost && clientId != NetworkManager.ServerClientId)
            statusText.text = "Oyuncu bağlandı.";
        UpdateLobby();
    }

    private void Disconnect()
    {
        CursorManager.ShowCursor();
        if (network != null && network.IsListening) network.Shutdown();
        waitingForClient = false;
        code = null;
        joinCodeText.text = "";
        menuPanel.SetActive(true);
        statusText.text = "Bağlantı kapatıldı.";
        disconnectButton.interactable = false;
        SetBusy(false);
    }

    private void CreateFallbackUI()
    {
        var existingCanvas = FindFirstObjectByType<Canvas>();
        Transform parent;
        if (existingCanvas == null)
        {
            var canvasObject = new GameObject("Multiplayer Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            parent = canvasObject.transform;
            fallbackRoot = canvasObject;
        }
        else
        {
            var root = new GameObject("Multiplayer Fallback", typeof(RectTransform));
            root.transform.SetParent(existingCanvas.transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            fallbackRoot = root; parent = root.transform;
        }
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("Multiplayer EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(fallbackRoot.transform, false);
        }
        menuPanel = new GameObject("Menu Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        menuPanel.transform.SetParent(parent, false);
        var panelRect = menuPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(600, 580);
        menuPanel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 0.9f);
        var layout = menuPanel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(25, 25, 25, 25); layout.spacing = 10;
        layout.childControlHeight = true; layout.childForceExpandHeight = false;
        hostButton = MakeButton(menuPanel.transform, "Host Game");
        joinCodeInput = MakeInput(menuPanel.transform);
        joinButton = MakeButton(menuPanel.transform, "Join Game");
        joinCodeText = MakeText(menuPanel.transform, "Kod: -");
        statusText = MakeText(menuPanel.transform, "Host oluştur veya kod gir.");
        copyCodeButton = MakeButton(menuPanel.transform, "Copy Code");
        disconnectButton = MakeButton(parent, "Disconnect");
        var disconnectRect = disconnectButton.GetComponent<RectTransform>();
        disconnectRect.anchorMin = disconnectRect.anchorMax = new Vector2(1f, 1f);
        disconnectRect.pivot = new Vector2(1f, 1f);
        disconnectRect.anchoredPosition = new Vector2(-20, -20);
        disconnectRect.sizeDelta = new Vector2(200, 55);
    }

    private static TMP_Text MakeText(Transform parent, string value)
    {
        var obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.text = value; text.fontSize = 25; text.alignment = TextAlignmentOptions.Center;
        obj.GetComponent<LayoutElement>().preferredHeight = 45;
        return text;
    }

    private static Button MakeButton(Transform parent, string label)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);
        obj.GetComponent<Image>().color = new Color(0.2f, 0.3f, 0.45f);
        obj.GetComponent<LayoutElement>().preferredHeight = 55;
        var text = MakeText(obj.transform, label);
        var rect = (RectTransform)text.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return obj.GetComponent<Button>();
    }

    private static TMP_InputField MakeInput(Transform parent)
    {
        var obj = new GameObject("Join Code", typeof(RectTransform), typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);
        obj.GetComponent<Image>().color = Color.white;
        obj.GetComponent<LayoutElement>().preferredHeight = 55;
        var viewport = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(obj.transform, false);
        var area = viewport.GetComponent<RectTransform>();
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(12, 4); area.offsetMax = new Vector2(-12, -4);
        var text = MakeText(viewport.transform, "");
        text.color = Color.black;
        var textRect = (RectTransform)text.transform;
        textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        var placeholder = MakeText(viewport.transform, "Join code");
        placeholder.color = Color.gray;
        var placeholderRect = (RectTransform)placeholder.transform;
        placeholderRect.anchorMin = Vector2.zero; placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = placeholderRect.offsetMax = Vector2.zero;
        var input = obj.GetComponent<TMP_InputField>();
        input.textViewport = area; input.textComponent = (TextMeshProUGUI)text;
        input.placeholder = placeholder;
        input.lineType = TMP_InputField.LineType.SingleLine;
        return input;
    }
    private void EnsureLobbyControls()
    {
        if (startGameButton != null && playerCountText != null)
        {
            UpdateLobby();
            return;
        }

        Transform parent = menuPanel.transform;
        if (startGameButton == null)
            startGameButton = MakeButton(parent, "Oyuna Başla");
        if (playerCountText == null)
            playerCountText = MakeText(parent, "0/2");
        UpdateLobby();
    }

    private void UpdateLobby()
    {
        if (playerCountText == null || startGameButton == null) return;
        int count = 0;
        if (network != null && network.IsListening)
        {
            if (network.IsServer) count = network.ConnectedClientsIds.Count;
            else if (network.IsConnectedClient) count = 2;
        }
        playerCountText.text = $"{Mathf.Clamp(count, 0, 2)}/2";
        startGameButton.interactable = network != null && network.IsHost &&
                                       count == 2 && !startingGame;
        if (network != null && network.IsConnectedClient && !network.IsHost)
            statusText.text = "Host'un oyunu başlatması bekleniyor...";
    }

    private void StartGame()
    {
        if (network == null || !network.IsHost || !network.IsServer ||
            startingGame || network.ConnectedClientsIds.Count != 2) return;
        if (network.SceneManager == null)
        {
            statusText.text = "Network Scene Management etkin değil.";
            return;
        }

        startingGame = true;
        startGameButton.interactable = false;
        var result = network.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        if (result != SceneEventProgressStatus.Started)
        {
            startingGame = false;
            statusText.text = "Sahne yüklenemedi: " + result;
            UpdateLobby();
        }
    }
    private void Disconnected(ulong clientId)
    {
        if (network != null && clientId == network.LocalClientId) CursorManager.ShowCursor();
        if (network != null && !network.IsHost && clientId == network.LocalClientId && this != null)
            statusText.text = "Bağlantı kesildi. " + network.DisconnectReason;
        if (network != null && network.IsHost && clientId != NetworkManager.ServerClientId)
        {
            startingGame = false;
            startGameButton.interactable = false;
            playerCountText.text = "1/2";
            statusText.text = "Oyuncu ayrıldı; yeni oyuncu bekleniyor...";
        }
    }
}