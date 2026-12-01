using UnityEngine;
using UnityEngine.SceneManagement;

// the pause screen: Esc in the map scene loads the pause scene on top of it and freezes time,
// Continue (or Esc again) closes it, and Quit goes back to the title screen
// the static half is called from the map scene, the component sits on the pause scene's canvas for its buttons
// the canvas and buttons are made by FPSmaps > Build Menu Scenes
public class PauseMenu : MonoBehaviour
{
    public const string SceneName = "PauseScene";

    public static bool IsPaused { get; private set; }

    // static values survive leaving Play mode when domain reload is off, so start every run unpaused
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        IsPaused = false;
    }

    public static void Toggle()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public static void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        Time.timeScale = 0f;
        SceneManager.LoadScene(SceneName, LoadSceneMode.Additive);
        RefreshPlayer();
    }

    public static void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.UnloadSceneAsync(SceneName);
        RefreshPlayer();
    }

    // the map decides who gets the mouse: the player, the panel, the designer view or this menu
    static void RefreshPlayer()
    {
        var map = FindAnyObjectByType<baseMap>();
        if (map != null) map.RefreshPlayerInput();
    }

    // BUTTONS

    public void Continue()
    {
        Resume();
    }

    // loading the title replaces every open scene, the pause scene included
    public void Quit()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(TitleMenu.SceneName);
    }
}
