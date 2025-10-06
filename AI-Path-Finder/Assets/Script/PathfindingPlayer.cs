using UnityEngine;
using System.Collections.Generic;
// ============================================
// Player Controller with Pathfinding
// ============================================

public class PathfindingPlayer : MonoBehaviour
{
    [Header("References")]
    public PlatformerPathfinder pathfinder;
    public Transform goalTarget;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;

    [Header("Settings")]
    public bool autoFollow = false;
    public float waypointReachedDistance = 0.5f;

    private List<Vector2Int> path;
    private int currentWaypointIndex;
    private Rigidbody2D rb;
    private bool isFollowingPath = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (pathfinder == null)
            pathfinder = FindObjectOfType<PlatformerPathfinder>();
    }

    void Update()
    {
        // Manual pathfinding trigger
        if (/*Input.GetKeyDown(KeyCode.Space) &&*/ goalTarget != null)
        {
            FindAndFollowPath();
        }

        // Manual movement for testing
        if (!isFollowingPath)
        {
            float horizontal = Input.GetAxis("Horizontal");
            rb.velocity = new Vector2(horizontal * moveSpeed, rb.velocity.y);

            if (Input.GetKeyDown(KeyCode.W) && IsGrounded())
            {
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);
            }
        }
    }

    void FixedUpdate()
    {
        if (isFollowingPath && path != null && currentWaypointIndex < path.Count)
        {
            FollowPath();
        }
    }

    public void FindAndFollowPath()
    {
        if (pathfinder == null || goalTarget == null)
            return;

        path = pathfinder.FindPath(transform.position, goalTarget.position);

        if (path != null && path.Count > 0)
        {
            currentWaypointIndex = 0;
            isFollowingPath = true;
            Debug.Log($"Path found with {path.Count} waypoints");
        }
        else
        {
            Debug.Log("No path found!");
        }
    }

    void FollowPath()
    {
        Vector2 targetWorldPos = pathfinder.GridToWorld(path[currentWaypointIndex].x, path[currentWaypointIndex].y);
        Vector2 direction = (targetWorldPos - (Vector2)transform.position).normalized;
        float distance = Vector2.Distance(transform.position, targetWorldPos);

        // Check if waypoint reached
        if (distance < waypointReachedDistance)
        {
            currentWaypointIndex++;

            if (currentWaypointIndex >= path.Count)
            {
                isFollowingPath = false;
                rb.velocity = Vector2.zero;
                Debug.Log("Path completed!");
                return;
            }
        }

        // Move towards waypoint
        Vector2 nextWorldPos = pathfinder.GridToWorld(path[currentWaypointIndex].x, path[currentWaypointIndex].y);

        // Horizontal movement
        float horizontalDir = Mathf.Sign(nextWorldPos.x - transform.position.x);
        rb.velocity = new Vector2(horizontalDir * moveSpeed, rb.velocity.y);

        // Jump if next waypoint is higher
        if (nextWorldPos.y > transform.position.y + 0.5f && IsGrounded())
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        }
    }

    bool IsGrounded()
    {
        return Physics2D.Raycast(transform.position, Vector2.down, 1.1f, pathfinder.obstacleLayer);
    }

    void OnDrawGizmos()
    {
        if (path != null && path.Count > 0 && pathfinder != null)
        {
            Gizmos.color = Color.cyan;
            if (currentWaypointIndex < path.Count)
            {
                Vector2 targetPos = pathfinder.GridToWorld(path[currentWaypointIndex].x, path[currentWaypointIndex].y);
                Gizmos.DrawWireSphere(targetPos, 0.3f);
            }
        }
    }
}
