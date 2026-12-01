using UnityEngine;
using UnityEngine.SceneManagement;

// the title screen's canvas: Create opens the map scene
// the canvas and button are made by FPSmaps > Build Menu Scenes
public class TitleMenu : MonoBehaviour
{
    public const string SceneName = "TitleScene";

    [Tooltip("Scene the Create button opens.")]
    public string mapScene = "MapBuilder";

    // coming back from the map's pause menu leaves the cursor locked, so free it for the buttons
    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Create()
    {
        SceneManager.LoadScene(mapScene);
    }
}
