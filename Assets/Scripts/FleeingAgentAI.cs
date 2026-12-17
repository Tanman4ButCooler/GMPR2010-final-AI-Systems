
using System.Collections.Generic;
using UnityEngine;

public class FleeingAgentAI : MonoBehaviour
{
    private enum FleeingState
    {
        Idle,
        Detect,
        Flee,
        Recover
    }

    [Header("References")]
    public Transform player;
    public AStarPathfinder pathfinder;

    [Header("Movement")]
    public float moveSpeed = 4f;
    public float detectSpeed = 1.5f;
    public float arrivalDistance = 0.3f;

    [Header("Detection")]
    public float detectionRange = 8f;
    public float fleeRange = 4f;
    public float safeDistance = 10f;

    [Header("Pathfinding")]
    public float fleeDistance = 8f;
    public float pathRefreshRate = 1f;

    private Rigidbody2D rb;

    private FleeingState currentState = FleeingState.Idle;

    private Vector2 homePosition;

    private List<Vector2> currentPath = new List<Vector2>();
    private int pathIndex;

    private float pathTimer;
    private float detectTimer;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        homePosition = rb.position;

        if (player == null || pathfinder == null)
        {
            Debug.LogError("FleeingAgent is missing its Player or Pathfinding reference.");
            enabled = false;
        }
    }

    private void Update()
    {
        float playerDistance = Vector2.Distance(
            rb.position, player.position);

        switch (currentState)
        {
            case FleeingState.Idle:

                if (playerDistance <= detectionRange)
                {
                    ChangeState(FleeingState.Detect);
                }

                break;
            case FleeingState.Detect:

                detectTimer += Time.deltaTime;

                if (playerDistance > detectionRange)
                {
                    ChangeState(FleeingState.Idle);
                }
                else if (detectTimer >= 0.5f)
                {
                    ChangeState(FleeingState.Flee);
                }

                break;

            case FleeingState.Flee:

                if (playerDistance >= safeDistance)
                {
                    ChangeState(FleeingState.Idle);
                }

                break;

            case FleeingState.Recover:

                if (playerDistance <= fleeRange)
                {
                    ChangeState(FleeingState.Flee);
                }
                else if (playerDistance <= detectionRange)
                {
                    ChangeState(FleeingState.Detect);
                }
                else if (Vector2.Distance(rb.position, homePosition)
                    <= arrivalDistance)
                {
                    ChangeState(FleeingState.Idle);
                }

                break;
        }

        if (currentState == FleeingState.Flee ||
            currentState == FleeingState.Recover)
        {
            pathTimer += Time.deltaTime;

            if (pathTimer >= pathRefreshRate)
            {
                if (currentState == FleeingState.Flee)
                    UpdateFleePath();
                else
                    UpdateReturnPath();

                pathTimer = 0f;
            }
        }
    }

    private void FixedUpdate()
    {
        if (currentState == FleeingState.Flee ||
            currentState == FleeingState.Recover)
        {
            FollowPath();
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }
    private void ChangeState(FleeingState newState)
    {
        currentState = newState;

        currentPath.Clear();
        pathIndex = 0;

        pathTimer = pathRefreshRate;

        if (newState == FleeingState.Detect)
        {
            detectTimer = 0f;
        }

        Debug.Log("FleeingAgent State: " + currentState);
    }

    private void DetectMovement()
    {
        Vector2 direction = ((Vector2)player.position - rb.position).normalized;

        rb.linearVelocity = direction * detectSpeed;
    }

    private void UpdateFleePath()
    {
        Vector2 awayDirection =
            (rb.position - (Vector2)player.position).normalized;

        float[] angles = { 0, 45, -45, 90, -90, 135, -135, 180 };

        float bestDistance = -1f;
        List<Vector2> bestPath = new List<Vector2>();

        // Try different directions and choose the furthest reachable destination.
        foreach (float angle in angles)
        {
            float radians = angle * Mathf.Deg2Rad;

            Vector2 direction = new Vector2(
                awayDirection.x * Mathf.Cos(radians)
                    - awayDirection.y * Mathf.Sin(radians),
                awayDirection.x * Mathf.Sin(radians)
                    + awayDirection.y * Mathf.Cos(radians)
            );

            Vector2 targetPosition = rb.position
                + direction * fleeDistance;

            List<Vector2> testPath = pathfinder.FindPath(
                rb.position, targetPosition);

            float distanceFromPlayer = Vector2.Distance(
                targetPosition, player.position);

            if (testPath.Count > 0 &&
                distanceFromPlayer > bestDistance)
            {
                bestDistance = distanceFromPlayer;
                bestPath = testPath;
            }
        }

        currentPath = bestPath;
        pathIndex = 0;

        Debug.Log("FleeingAgent calculated flee path. Path Points: "
            + currentPath.Count);
    }

    private void UpdateReturnPath()
    {
        currentPath = pathfinder.FindPath(
            rb.position, homePosition);

        pathIndex = 0;

        Debug.Log("FleeingAgent returning home. Path Points: "
            + currentPath.Count);
    }

    private void FollowPath()
    {
        if (currentPath == null || pathIndex >= currentPath.Count)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 targetPosition = currentPath[pathIndex];

        Vector2 direction = (targetPosition - rb.position).normalized;

        rb.linearVelocity = direction * moveSpeed;

        if (Vector2.Distance(rb.position, targetPosition)
            <= arrivalDistance)
        {
            pathIndex++;
        }
    }
}
