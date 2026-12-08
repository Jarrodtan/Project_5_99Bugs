// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Shared taps for the play-through tests, kept in step with the holiday game flow.
/// Holiday 3c-2b: a due Guided event is no longer opened at once. The run pauses and the mascot announces it
/// with one "Look" button; the card opens only when the player taps Look. Hiding the mascot instead (what the
/// tests used to do) makes the game announce the event again, so the card never opened and the tests timed out.
/// </summary>
public static class PlayTestSteps
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Taps "Look" when the mascot is announcing a Guided event. True if it did.</summary>
    public static bool TapLook()
    {
        var challenge = Object.FindAnyObjectByType<GuidedChallenge>();
        if (challenge == null || !challenge.enabled) return false;
        if (typeof(GuidedChallenge).GetField("pending", Private)?.GetValue(challenge) == null) return false;
        Mascot.Hide();   // the announcement bubble goes away, as after a real tap on Look
        typeof(GuidedChallenge).GetMethod("OpenPending", Private).Invoke(challenge, null);
        return true;
    }

    /// <summary>Gets the mascot out of the way like a child would: Look on an event announcement, otherwise Got It.</summary>
    public static void TapMascot()
    {
        if (TapLook()) return;
        if (Mascot.Showing) Mascot.Hide();
    }

    /// <summary>
    /// True once the Field Journal is open on its Observations page. If the journal opened on another page
    /// (e.g. after a discovery made it open on Investigations), it turns to Observations like a tap on that tab.
    /// </summary>
    public static bool JournalOnObservations()
    {
        var screen = Object.FindAnyObjectByType<FieldJournalScreen>();
        if (screen == null) return false;
        if (GameObject.Find("ObservationsPage") == null) screen.Show(FieldJournalScreen.Page.Observations);
        return GameObject.Find("ObservationsPage") != null;
    }

    /// <summary>What was on screen, added to a timeout message so a failure says where the flow stopped.</summary>
    public static string Where()
    {
        var scenes = new System.Text.StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            scenes.Append(i == 0 ? "" : ", ").Append(s.name).Append(s.isLoaded ? "" : " (loading)");
        }
        return $" [scenes: {scenes}; active: {SceneManager.GetActiveScene().name}; HUD active: {SimHud.Active}; " +
               $"before Start: {SimHud.BeforeStart}; Guided intro pending: {GuidedChallenge.IntroPending}; " +
               $"mascot showing: {Mascot.Showing}; journal open: {ScreenFlow.JournalOpen}; resume save: {GuidedChallenge.HasSave}]";
    }
}
