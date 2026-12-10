using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuSceneLoader : MonoBehaviour
{
    [SerializeField] private string destinationScene = "Library Hub";

    public void LoadLibraryHub()
    {
        if (string.IsNullOrEmpty(destinationScene)) return;
        SceneManager.LoadScene(destinationScene);
    }
}
