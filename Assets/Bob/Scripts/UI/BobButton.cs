using UnityEngine;

public class BobButton : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void OnClickStartButton()
    {
        GameAudioManager.PlayUiConfirm();
        UnityEngine.SceneManagement.SceneManager.LoadScene("BobGameScene");
    }

    public void OnClickRestartButton()
    {
        GameAudioManager.PlayUiConfirm();
        UnityEngine.SceneManagement.SceneManager.LoadScene("BobGameScene");
    }

    public void OnClickTitleButton()
    {
        GameAudioManager.PlayUiConfirm();
        UnityEngine.SceneManagement.SceneManager.LoadScene("BobTitleScene");
    }
}
