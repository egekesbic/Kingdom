using UnityEngine;
using UnityEngine.SceneManagement;

public static class CursorManager
{
    public static void ShowCursor() => SetCursor(true);
    public static void HideCursor() => SetCursor(false);
    public static void SetCursor(bool visible)
    {
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = visible;
    }
    public static void ToggleCursor() => SetCursor(!Cursor.visible);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "GameScene") ShowCursor();
        else if (scene.name == "MenuScene" || scene.name == "LobbyScene") ShowCursor();
    }
}