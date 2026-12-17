
using System.Collections.Generic;
using UnityEngine;

public class ChaserAI : MonoBehaviour
{
    private enum ChaserState
    {
        Patrol,
        Chase,
        Search,
        Return
    }

    [Header("References")]
    public Transform player;
    public AStarPathfinder pathfinder;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float detectionRange = 12f;
    public float arrivalDistance = 0.2f;

    [Header("Patrol")]
    public Vector2 patrolOffset = new Vector2(0, -1.5f);

    [Header("Pathfinding")]
    public float pathRefreshRate = 0.5f;
    public float searchDuration = 3f;

    private Rigidbody2D rb;

    private ChaserState currentState = ChaserState.Patrol;

    private Vector2 homePosition;
    private Vector2 patrolTarget;
    private Vector2 lastKnownPosition;

    private bool movingToSecondPoint;

    private List<Vector2> currentPath = new List<Vector2>();
    private int pathIndex;

    private float pathTimer;
    private float searchTimer;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        homePosition = rb.position;
        patrolTarget = homePosition + patrolOffset;

        if (player == null || pathfinder == null)
        {
            Debug.LogError("Chaser is missing its Player or Pathfinding reference.");
            enabled = false;
        }
    }

    private void Update()
    {
        float playerDistance = Vector2.Distance(
            rb.position, player.position);

        switch (currentState)
        {
            case ChaserState.Patrol:

                if (playerDistance <= detectionRange)
                {
                    ChangeState(ChaserState.Chase);
                }

                break;

            case ChaserState.Chase:

                lastKnownPosition = player.position;

                if (playerDistance > detectionRange)
                {
                    ChangeState(ChaserState.Search);
                }

                break;

            case ChaserState.Search:

                searchTimer += Time.deltaTime;

                if (playerDistance <= detectionRange)
                {
                    ChangeState(ChaserState.Chase);
                }
                else if (searchTimer >= searchDuration)
                {
                    ChangeState(ChaserState.Return);
                }

                break;

            case ChaserState.Return:

                if (playerDistance <= detectionRange)
                {
                    ChangeState(ChaserState.Chase);
                }
                else if (Vector2.Distance(rb.position, homePosition)
                    <= arrivalDistance)
                {
                    ChangeState(ChaserState.Patrol);
                }

                break;
        }

        if (currentState != ChaserState.Patrol)
        {
            pathTimer += Time.deltaTime;

            if (pathTimer >= pathRefreshRate)
            {
                UpdatePath();
                pathTimer = 0f;
            }
        }
    }

    private void FixedUpdate()
    {
        if (currentState == ChaserState.Patrol)
        {
            PatrolMovement();
        }
        else
        {
            FollowPath();
        }
    }

    private void ChangeState(ChaserState newState)
    {
        currentState = newState;

        currentPath.Clear();
        pathIndex = 0;

        pathTimer = pathRefreshRate;

        if (newState == ChaserState.Search)
        {
            searchTimer = 0f;
        }
    }

    private void PatrolMovement()
    {
        Vector2 direction = (patrolTarget - rb.position).normalized;

        rb.linearVelocity = direction * moveSpeed;

        if (Vector2.Distance(rb.position, patrolTarget)
            <= arrivalDistance)
        {
            rb.linearVelocity = Vector2.zero;

            movingToSecondPoint = !movingToSecondPoint;

            if (movingToSecondPoint)
                patrolTarget = homePosition + patrolOffset;
            else
                patrolTarget = homePosition;
        }
    }

 private void UpdatePath()
    {
        Vector2 targetPosition = lastKnownPosition;

        if (currentState == ChaserState.Chase)
        {
            targetPosition = player.position;
        }
        else if (currentState == ChaserState.Return)
        {
            targetPosition = homePosition;
        }

        currentPath = pathfinder.FindPath(
            rb.position, targetPosition);

        pathIndex = 0;

        Debug.Log("Chaser State: " + currentState
            + " Path Points: " + currentPath.Count
            + " Start: " + rb.position
            + " Target: " + targetPosition);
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
