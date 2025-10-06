using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Main Pathfinding Manager
public class PlatformerPathfinder : MonoBehaviour
{
    [Header("Grid Settings")]
    public int gridWidth = 40;
    public int gridHeight = 25;
    public float cellSize = 1f;
    public Vector2 gridOrigin = Vector2.zero;

    [Header("Pathfinding Settings")]
    public LayerMask obstacleLayer;
    public float jumpHeight = 3f;
    public float maxFallDistance = 10f;

    [Header("Visualization")]
    public bool drawGrid = true;
    public bool drawPath = true;
    public Color gridColor = Color.green;
    public Color pathColor = Color.magenta;
    public Color obstacleColor = Color.black;

    private bool[,] grid;
    private List<Vector2Int> currentPath;

    void Start()
    {
        InitializeGrid();
    }

    void InitializeGrid()
    {
        grid = new bool[gridWidth, gridHeight];

        // Scan for obstacles
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                Vector2 worldPos = GridToWorld(x, y);
                Collider2D hit = Physics2D.OverlapBox(worldPos, Vector2.one * cellSize * 0.9f, 0f, obstacleLayer);
                grid[x, y] = (hit != null);
            }
        }
    }

    public List<Vector2Int> FindPath(Vector2 startWorld, Vector2 endWorld)
    {
        Vector2Int start = WorldToGrid(startWorld);
        Vector2Int end = WorldToGrid(endWorld);

        if (!IsValidCell(start) || !IsValidCell(end))
            return null;

        currentPath = AStar(start, end);
        return currentPath;
    }

    List<Vector2Int> AStar(Vector2Int start, Vector2Int goal)
    {
        var openSet = new List<Node>();
        var closedSet = new HashSet<Vector2Int>();
        var allNodes = new Dictionary<Vector2Int, Node>();

        Node startNode = new Node(start, null, 0, Heuristic(start, goal));
        openSet.Add(startNode);
        allNodes[start] = startNode;

        while (openSet.Count > 0)
        {
            // Get node with lowest F score
            Node current = openSet.OrderBy(n => n.F).First();

            if (current.position == goal)
            {
                return ReconstructPath(current);
            }

            openSet.Remove(current);
            closedSet.Add(current.position);

            foreach (Vector2Int neighbor in GetNeighbors(current.position))
            {
                if (closedSet.Contains(neighbor))
                    continue;

                float tentativeG = current.G + GetMoveCost(current.position, neighbor);

                Node neighborNode;
                if (!allNodes.ContainsKey(neighbor))
                {
                    neighborNode = new Node(neighbor, current, tentativeG, Heuristic(neighbor, goal));
                    allNodes[neighbor] = neighborNode;
                    openSet.Add(neighborNode);
                }
                else
                {
                    neighborNode = allNodes[neighbor];
                    if (tentativeG < neighborNode.G)
                    {
                        neighborNode.G = tentativeG;
                        neighborNode.parent = current;
                    }
                }
            }
        }

        return null; // No path found
    }

    List<Vector2Int> GetNeighbors(Vector2Int pos)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();

        // Horizontal movement (left/right)
        Vector2Int[] horizontal = { new Vector2Int(1, 0), new Vector2Int(-1, 0) };
        foreach (var dir in horizontal)
        {
            Vector2Int newPos = pos + dir;
            if (IsWalkable(newPos))
                neighbors.Add(newPos);
        }

        // Jump up
        for (int jumpDist = 1; jumpDist <= jumpHeight; jumpDist++)
        {
            Vector2Int jumpPos = new Vector2Int(pos.x, pos.y + jumpDist);
            if (IsValidCell(jumpPos) && !grid[jumpPos.x, jumpPos.y])
            {
                neighbors.Add(jumpPos);
            }
            else
            {
                break; // Can't jump through obstacles
            }
        }

        // Fall down
        for (int fallDist = 1; fallDist <= maxFallDistance; fallDist++)
        {
            Vector2Int fallPos = new Vector2Int(pos.x, pos.y - fallDist);
            if (IsValidCell(fallPos))
            {
                if (!grid[fallPos.x, fallPos.y])
                {
                    // Check if there's ground below or we can stand here
                    if (fallPos.y == 0 || (fallPos.y > 0 && grid[fallPos.x, fallPos.y - 1]))
                    {
                        neighbors.Add(fallPos);
                        break;
                    }
                }
                else
                {
                    break; // Hit an obstacle
                }
            }
        }

        return neighbors;
    }

    bool IsWalkable(Vector2Int pos)
    {
        if (!IsValidCell(pos))
            return false;

        // Cell must be empty
        if (grid[pos.x, pos.y])
            return false;

        // Must have ground below (unless at bottom)
        if (pos.y > 0 && !grid[pos.x, pos.y - 1])
            return false;

        return true;
    }

    bool IsValidCell(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < gridWidth && pos.y >= 0 && pos.y < gridHeight;
    }

    float Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    float GetMoveCost(Vector2Int from, Vector2Int to)
    {
        float cost = Vector2Int.Distance(from, to);

        // Add extra cost for vertical movement
        if (to.y > from.y)
            cost += 0.5f; // Jumping costs more

        return cost;
    }

    List<Vector2Int> ReconstructPath(Node endNode)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Node current = endNode;

        while (current != null)
        {
            path.Add(current.position);
            current = current.parent;
        }

        path.Reverse();
        return path;
    }

    public Vector2 GridToWorld(int x, int y)
    {
        return new Vector2(gridOrigin.x + x * cellSize, gridOrigin.y + y * cellSize);
    }

    public Vector2Int WorldToGrid(Vector2 worldPos)
    {
        int x = Mathf.RoundToInt((worldPos.x - gridOrigin.x) / cellSize);
        int y = Mathf.RoundToInt((worldPos.y - gridOrigin.y) / cellSize);
        return new Vector2Int(x, y);
    }

    void OnDrawGizmos()
    {
        if (grid == null)
            return;

        // Draw grid
        if (drawGrid)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    Vector2 worldPos = GridToWorld(x, y);
                    Gizmos.color = grid[x, y] ? obstacleColor : gridColor;
                    Gizmos.DrawWireCube(worldPos, Vector2.one * cellSize * 0.9f);
                }
            }
        }

        // Draw path
        if (drawPath && currentPath != null && currentPath.Count > 1)
        {
            Gizmos.color = pathColor;
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                Vector2 start = GridToWorld(currentPath[i].x, currentPath[i].y);
                Vector2 end = GridToWorld(currentPath[i + 1].x, currentPath[i + 1].y);
                Gizmos.DrawLine(start, end);
                Gizmos.DrawSphere(start, 0.2f);
            }

            // Draw last point
            Vector2 lastPos = GridToWorld(currentPath[currentPath.Count - 1].x, currentPath[currentPath.Count - 1].y);
            Gizmos.DrawSphere(lastPos, 0.2f);
        }
    }

    public  class Node
    {
        public Vector2Int position;
        public Node parent;
        public float G; // Cost from start
        public float H; // Heuristic to goal
        public float F => G + H; // Total cost

        public Node(Vector2Int pos, Node parent, float g, float h)
        {
            this.position = pos;
            this.parent = parent;
            this.G = g;
            this.H = h;
        }
    }
}
