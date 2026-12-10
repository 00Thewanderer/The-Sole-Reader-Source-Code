using UnityEngine;

namespace SlimUI.ModernMenu
{
    [DisallowMultipleComponent]
    public sealed class PersistentBackgroundMusic : MonoBehaviour
    {
        private static PersistentBackgroundMusic instance;
        private AudioSource musicSource;

private void Awake()
{
    if (instance != null && instance != this)
    {
        Destroy(gameObject);
        return;
    }

    instance = this;
    UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    DontDestroyOnLoad(gameObject);

    musicSource = GetComponent<AudioSource>();
    if (musicSource == null)
    {
        Debug.LogError("PersistentBackgroundMusic requires an AudioSource.", this);
        enabled = false;
        return;
    }

    if (musicSource.clip == null)
    {
        Debug.LogError("PersistentBackgroundMusic requires an AudioClip.", this);
        enabled = false;
        return;
    }

    musicSource.loop = true;
    musicSource.playOnAwake = false;
    musicSource.spatialBlend = 0f;
    musicSource.volume = PlayerPrefs.GetFloat("MusicVolume");
    if (!musicSource.isPlaying)
    {
        musicSource.Play();
    }
}

        public static void SetMusicVolume(float volume)
        {
            if (instance != null && instance.musicSource != null)
            {
                instance.musicSource.volume = Mathf.Clamp01(volume);
            }
        }

private void OnDestroy()
{
    UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    if (instance == this)
    {
        instance = null;
    }
}
    

private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
{
    if (musicSource == null)
    {
        return;
    }

    if (scene.name == "MainMenu" || scene.name == "Library Hub")
    {
        musicSource.UnPause();
        return;
    }

    musicSource.Pause();
}
}
}
