using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps music and UI sounds alive across scene changes.
public sealed class GameAudioManager : MonoBehaviour
{
    private static GameAudioManager instance;
    private AudioSource music;
    private AudioSource ui;
    private AudioClip uiConfirm;
    private float targetMusicVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (instance != null) return;
        var root = new GameObject("Game Audio");
        root.AddComponent<GameAudioManager>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = 0f;
        music.volume = 0f;
        music.clip = Resources.Load<AudioClip>("GameAudio/NormalGBM");

        ui = gameObject.AddComponent<AudioSource>();
        ui.playOnAwake = false;
        ui.spatialBlend = 0f;
        ui.volume = 0.55f;
        uiConfirm = Resources.Load<AudioClip>("GameAudio/ActionSwoosh");
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        switch (scene.name)
        {
            case "BobGameScene":
                targetMusicVolume = 0.45f;
                break;
            case "BobTitleScene":
                targetMusicVolume = 0.22f;
                break;
            default:
                targetMusicVolume = 0f;
                break;
        }

        if (targetMusicVolume > 0f && music.clip != null && !music.isPlaying)
            music.Play();
    }

    private void Update()
    {
        if (music == null) return;
        music.volume = Mathf.MoveTowards(music.volume, targetMusicVolume, Time.unscaledDeltaTime * 0.5f);
        if (targetMusicVolume == 0f && music.volume == 0f && music.isPlaying)
            music.Stop();
    }

    public static void PlayUiConfirm()
    {
        if (instance == null) Initialize();
        if (instance != null && instance.ui != null && instance.uiConfirm != null)
            instance.ui.PlayOneShot(instance.uiConfirm);
    }
}
