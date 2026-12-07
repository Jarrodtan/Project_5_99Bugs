using UnityEngine;

/// <summary>
/// Quit button: exports the run's CSV log, then stops Play mode (Editor) or quits the app.
/// </summary>
public class EndSimulation : MonoBehaviour
{
    public DataLogging Logging;

    public void Quit()
    {
        if (Logging != null)
        {
            Logging.ExportCSV();
        }
        else
        {
            Debug.LogWarning("[DATA LOG] Export skipped: Logging reference is missing!");
        }

        Debug.Log("[SYSTEM] Exiting simulation...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
