using UnityEngine;

public class BobButton : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void OnClickStartButton()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("BobGameScene");
    }

    public void OnClickRestartButton()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("BobGameScene");
    }

    public void OnClickTitleButton()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("BobTitleScene");
    }
}
