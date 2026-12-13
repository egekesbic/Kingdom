using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;
using Unity.Netcode;

public sealed class EclipseEndingController : MonoBehaviour
{
    public GameObject victory;
    public TMP_Text message,creditsLabel,title;
    public Button returnButton,creditsButton;
    [TextArea] public string credits="ECLIPSE: THE LAST BOND\nA story of two siblings • Environment by Synty Studios\nThank you for playing together.";
    const string Final="You were never meant to defeat each other. You were meant to complete each other.";
    bool returning,showingCredits;
    public void Show()
    {
        if(victory.activeSelf||returning) return;
        if(UIManager.Instance&&!UIManager.Instance.TryOpenExternalPanel(Back)) return;
        victory.SetActive(true);
        CursorManager.ShowCursor();
        message.text=Final;
        title.gameObject.SetActive(false);
        Invoke(nameof(Reveal),2.5f);
    }
    void Reveal()=>title.gameObject.SetActive(true);
    void Back(){if(showingCredits) Credits();}
    public void Credits()
    {
        showingCredits=!showingCredits;
        message.text=showingCredits?credits:Final;
        creditsLabel.text=showingCredits?"Back":"Credits";
    }
    public void ReturnToMenu()
    {
        if(returning||!Application.isPlaying) return;
        returning=true;
        if(UIManager.Instance) UIManager.Instance.CloseExternalPanel(Back);
        CursorManager.ShowCursor();
        Exit(NetworkManager.Singleton).Forget();
    }
    static async UniTask Exit(NetworkManager network)
    {
        await UniTask.NextFrame();
        if(network&&network.IsListening&&!network.ShutdownInProgress) network.Shutdown();
        while(network&&(network.ShutdownInProgress||network.IsListening)) await UniTask.NextFrame();
        if(!Application.isPlaying) return;
        CursorManager.ShowCursor();
        var client=Object.FindFirstObjectByType<ClientSingleton>();
        if(client&&client.ClientGameManager!=null) client.ClientGameManager.GoToMainMenu();
        else UnityEngine.SceneManagement.SceneManager.LoadScene("MenuScene");
    }
}
