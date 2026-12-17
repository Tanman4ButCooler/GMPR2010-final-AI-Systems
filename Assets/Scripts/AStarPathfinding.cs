
using System.Collections.Generic;
using UnityEngine;

public class AStarPathfinder : MonoBehaviour
{
    #region Private Variables

    public Vector2 gridWorldSize = new Vector2(16, 10);
    public float nodeRadius = 0.5f;
    public LayerMask obstacleMask;

    private Node[,] grid;
    private float nodeDiameter;
    private int gridSizeX;
    private int gridSizeY;

    #endregion

    #region Node Class

    private class Node
    {
        public bool IsWalkable;
        public Vector2 WorldPosition;

        public int GCost;
        public int HCost;
        public int FCost;

        public Node Parent;

        public Node(bool walkable, Vector2 position)
        {
            IsWalkable = walkable;
            WorldPosition = position;
        }

        /// <summary>
        /// Calculates the total estimated cost of this node.
        /// </summary>
        public void CalculateFCost()
        {
            FCost = GCost + HCost;
        }
    }

    #endregion

    #region Initialization

    private void Awake()
    {
        nodeDiameter = nodeRadius * 2;

        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);

        CreateGrid();
    }

    /// <summary>
    /// Creates the grid and checks which nodes are walkable.
    /// </summary>
    private void CreateGrid()
    {
        grid = new Node[gridSizeX, gridSizeY];

        Vector2 bottomLeft = (Vector2)transform.position
            - Vector2.right * gridWorldSize.x / 2
            - Vector2.up * gridWorldSize.y / 2;

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2 worldPoint = bottomLeft
                    + Vector2.right * (x * nodeDiameter + nodeRadius)
                    + Vector2.up * (y * nodeDiameter + nodeRadius);

                bool walkable = !Physics2D.OverlapCircle(
                    worldPoint, nodeRadius * 0.9f, obstacleMask);

                grid[x, y] = new Node(walkable, worldPoint);
            }
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Finds the lowest-cost path between the starting and target positions.
    /// </summary>
    /// <param name="startPosition">The starting position.</param>
    /// <param name="targetPosition">The destination position.</param>
    /// <returns>A list of positions representing the completed path.</returns>
    public List<Vector2> FindPath(Vector2 startPosition, Vector2 targetPosition)
    {
        // Create a list to store the completed path.
        List<Vector2> path = new List<Vector2>();

        // Check if the grid has been created.
        if (grid == null)
        {
            Debug.LogError("A*: Grid has not been created.");
            return path;
        }

        // Get the starting and target nodes.
        Node startNode = GetNodeFromWorldPoint(startPosition);
        Node targetNode = GetNodeFromWorldPoint(targetPosition);

        // Check if the start and target nodes are valid.
        if (startNode == null || targetNode == null)
        {
            Debug.LogWarning("A*: Start or target is outside the grid."
                + " Start: " + startPosition
                + " Target: " + targetPosition);

            return path;
        }

        // Check if either node is blocked.
        if (!startNode.IsWalkable || !targetNode.IsWalkable)
        {
            Debug.LogWarning("A*: Start Walkable: " + startNode.IsWalkable
                + " | Target Walkable: " + targetNode.IsWalkable);

            return path;
        }

        // Reset the search information before starting a new search.
        ResetGridCosts();

        // Create a list of nodes that need to be evaluated.
        List<Node> openNodes = new List<Node>();

        // Store nodes that have already been evaluated.
        HashSet<Node> closedNodes = new HashSet<Node>();

        // Initialize the starting node.
        startNode.GCost = 0;
        startNode.HCost = GetDistance(startNode, targetNode);
        startNode.CalculateFCost();

        openNodes.Add(startNode);

        // Continue searching while there are nodes to evaluate.
        while (openNodes.Count > 0)
        {
            // Get the node with the lowest estimated total cost.
            Node currentNode = GetLowestCostNode(openNodes);

            // Remove the current node from the open list.
            openNodes.Remove(currentNode);

            // Mark the current node as evaluated.
            closedNodes.Add(currentNode);

            // Check if the destination has been reached.
            if (currentNode == targetNode)
            {
                return RetracePath(startNode, targetNode);
            }

            // Get all neighbouring nodes.
            List<Node> neighbours = GetNeighbours(currentNode);

            // Check each neighbouring node.
            foreach (Node neighbour in neighbours)
            {
                // Skip blocked or already evaluated nodes.
                if (!neighbour.IsWalkable || closedNodes.Contains(neighbour))
                {
                    continue;
                }

                // Calculate the cost of travelling to this neighbour.
                int newGCost = currentNode.GCost
                    + GetDistance(currentNode, neighbour);

                // Check if this is a cheaper route.
                if (newGCost < neighbour.GCost)
                {
                    // Update the node's search information.
                    neighbour.GCost = newGCost;
                    neighbour.HCost = GetDistance(neighbour, targetNode);
                    neighbour.CalculateFCost();

                    // Store the node that led to this neighbour.
                    neighbour.Parent = currentNode;

                    // Add the neighbour to the open list if necessary.
                    if (!openNodes.Contains(neighbour))
                    {
                        openNodes.Add(neighbour);
                    }
                }
            }
        }

        // Return an empty path if the destination cannot be reached.
        Debug.LogWarning("A*: No reachable path found."
            + " Start: " + startPosition
            + " Target: " + targetPosition);

        return path;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Resets the search information before a new pathfinding request.
    /// </summary>
    private void ResetGridCosts()
    {
        foreach (Node node in grid)
        {
            node.GCost = int.MaxValue;
            node.HCost = 0;
            node.FCost = int.MaxValue;
            node.Parent = null;
        }
    }

    /// <summary>
    /// Returns the node with the lowest F Cost from the open list.
    /// </summary>
    /// <param name="openNodes">The nodes waiting to be evaluated.</param>
    /// <returns>The node with the lowest estimated total cost.</returns>
    private Node GetLowestCostNode(List<Node> openNodes)
    {
        // Start by assuming the first node has the lowest cost.
        Node lowestCostNode = openNodes[0];

        // Check the remaining nodes in the open list.
        foreach (Node node in openNodes)
        {
            // Compare the total costs of the nodes.
            if (node.FCost < lowestCostNode.FCost)
            {
                lowestCostNode = node;
            }
            // Use the estimated distance to break ties.
            else if (node.FCost == lowestCostNode.FCost &&
                     node.HCost < lowestCostNode.HCost)
            {
                lowestCostNode = node;
            }
        }

        return lowestCostNode;
    }

    /// <summary>
    /// Reconstructs the completed path by following Parent references.
    /// </summary>
    /// <param name="startNode">The starting node.</param>
    /// <param name="endNode">The destination node.</param>
    /// <returns>The completed path from start to destination.</returns>
    private List<Vector2> RetracePath(Node startNode, Node endNode)
    {
        List<Vector2> path = new List<Vector2>();

        // Start at the destination and follow the Parent references.
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode.WorldPosition);
            currentNode = currentNode.Parent;

            if (currentNode == null)
                return new List<Vector2>();
        }

        // Reverse the path so it starts at the starting position.
        path.Reverse();

        return path;
    }

    /// <summary>
    /// Gets all neighbouring nodes surrounding the current node.
    /// </summary>
    /// <param name="node">The current node.</param>
    /// <returns>A list of valid neighbouring nodes.</returns>
    private List<Node> GetNeighbours(Node node)
    {
        List<Node> neighbours = new List<Node>();

        int nodeX = Mathf.RoundToInt(
            (node.WorldPosition.x - grid[0, 0].WorldPosition.x)
            / nodeDiameter);

        int nodeY = Mathf.RoundToInt(
            (node.WorldPosition.y - grid[0, 0].WorldPosition.y)
            / nodeDiameter);

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0)
                    continue;

                int checkX = nodeX + x;
                int checkY = nodeY + y;

                // Check if the neighbour is inside the grid.
                if (checkX >= 0 && checkX < gridSizeX &&
                    checkY >= 0 && checkY < gridSizeY)
                {
                    neighbours.Add(grid[checkX, checkY]);
                }
            }
        }

        return neighbours;
    }

    /// <summary>
    /// Calculates the estimated distance between two grid nodes.
    /// </summary>
    /// <param name="nodeA">The first node.</param>
    /// <param name="nodeB">The second node.</param>
    /// <returns>The estimated distance between the nodes.</returns>
    private int GetDistance(Node nodeA, Node nodeB)
    {
        int distanceX = Mathf.RoundToInt(
            Mathf.Abs(nodeA.WorldPosition.x - nodeB.WorldPosition.x)
            / nodeDiameter);

        int distanceY = Mathf.RoundToInt(
            Mathf.Abs(nodeA.WorldPosition.y - nodeB.WorldPosition.y)
            / nodeDiameter);

        // Diagonal movement costs 14 and straight movement costs 10.
        if (distanceX > distanceY)
            return 14 * distanceY + 10 * (distanceX - distanceY);

        return 14 * distanceX + 10 * (distanceY - distanceX);
    }

    /// <summary>
    /// Finds the grid node corresponding to a world position.
    /// </summary>
    /// <param name="worldPosition">The position in the Unity world.</param>
    /// <returns>The corresponding node, or null if outside the grid.</returns>
    private Node GetNodeFromWorldPoint(Vector2 worldPosition)
    {
        Vector2 bottomLeft = (Vector2)transform.position
            - gridWorldSize / 2;

        int x = Mathf.FloorToInt(
            (worldPosition.x - bottomLeft.x) / nodeDiameter);

        int y = Mathf.FloorToInt(
            (worldPosition.y - bottomLeft.y) / nodeDiameter);

        if (x < 0 || x >= gridSizeX || y < 0 || y >= gridSizeY)
            return null;

        return grid[x, y];
    }

    #endregion
}
