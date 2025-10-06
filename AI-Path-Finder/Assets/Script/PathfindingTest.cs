using UnityEngine;
// ============================================
// Simple setup script to test pathfinding
// ============================================

public class PathfindingTest : MonoBehaviour
{
    public PlatformerPathfinder pathfinder;
    public Transform player;
    public Transform goal;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            var path = pathfinder.FindPath(player.position, goal.position);
            if (path != null)
            {
                Debug.Log($"Path found with {path.Count} nodes");
            }
            else
            {
                Debug.Log("No path found");
            }
        }
    }
}