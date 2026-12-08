// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Holiday (frame spikes): NavMeshSurface.BuildNavMesh() bakes the whole map on the main thread and froze the game
/// for 0.5-2 s. UpdateNavMesh() collects the ground on the main thread (quick) and bakes the tiles on worker
/// threads, so the game keeps drawing frames while it bakes. Use it from a coroutine: yield return NavBakeAsync.Bake(s).
/// </summary>
public static class NavBakeAsync
{
    /// <param name="fresh">True: start from an empty NavMesh (a new world). False: update the current one in place
    /// (only the changed tiles rebuild, e.g. after a terrain edit).</param>
    public static IEnumerator Bake(NavMeshSurface surface, bool fresh)
    {
        if (surface == null) yield break;
        if (fresh || surface.navMeshData == null)
        {
            surface.RemoveData();
            // A new empty NavMesh, so a pre-baked asset loaded earlier is never changed by this bake.
            surface.navMeshData = new NavMeshData(surface.agentTypeID)
            {
                name = surface.name + " NavMesh",
                position = surface.transform.position,
                rotation = surface.transform.rotation
            };
            surface.AddData();
        }

        Physics.SyncTransforms();
        var op = surface.UpdateNavMesh(surface.navMeshData);
        while (op != null && !op.isDone) yield return null;
    }
}
