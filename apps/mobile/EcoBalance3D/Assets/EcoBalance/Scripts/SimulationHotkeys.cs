using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class SimulationHotkeys : MonoBehaviour
{
    private const string SimulationScene = "HimalayaSimulation";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneListener()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SimulationScene)
            return;

        if (FindFirstObjectByType<SimulationHotkeys>() != null)
            return;

        GameObject controller = new GameObject("[SimulationHotkeys]");
        SceneManager.MoveGameObjectToScene(controller, scene);
        controller.AddComponent<SimulationHotkeys>();
    }

    /// <summary>Test key (Editor and Development builds only): 5 in Guided ends the story now and shows the next
    /// ending, so all 5 endings can be checked. Holiday: the M3 demo keys 1-4 (breeding / hunting / eating /
    /// drinking camera demos, sheep and leopard only) were removed.</summary>
    private void Update()
    {
        if (Keyboard.current == null || !Debug.isDebugBuild)
            return;

        if (Keyboard.current.digit5Key.wasPressedThisFrame && ScreenFlow.GuidedMode)
            RunGuidedEndingDemo();
    }

    private void RunGuidedEndingDemo()
    {
        if (!ScreenFlow.GuidedMode)
            return;

        GuidedChallenge challenge =
            FindFirstObjectByType<GuidedChallenge>();

        if (challenge == null)
        {
            Debug.LogWarning("[Hotkey] GuidedChallenge not found.");
            return;
        }

        Debug.Log("[Hotkey] Triggering Guided Exploration ending!");

        challenge.FinishForPresentation();
    }
}
