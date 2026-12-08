using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Old main-menu button hooks: switch to simulation music and open the configuration screen.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public void GoToConfiguration()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SwitchToSimu();
        }
        SceneManager.LoadScene("ConfigurationScreen");
    }

    public void StartSimu()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SwitchToSimu();
        }
    }

}
