
using System.Collections.Generic;
using UnityEngine;

public class PatrollerAI : MonoBehaviour
{
    [Header("References")]
    public AStarPathfinder pathfinder;

    [Header("Movement")]
    public float moveSpeed = 2.5f;
    public float arrivalDistance = 0.3f;

    [Header("Patrol")]
    public Vector2 patrolOffset = new Vector2(6f, 0f);
    public float pauseDuration = 1f;

    private Rigidbody2D rb;

    private Vector2 homePosition;
    private Vector2 secondPosition;
    private Vector2 patrolTarget;

    private List<Vector2> currentPath = new List<Vector2>();

    private int pathIndex;
    private bool movingToSecondPoint = true;
    private bool waiting;

    private float waitTimer;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        homePosition = rb.position;
        secondPosition = homePosition + patrolOffset;
        patrolTarget = secondPosition;

        if (pathfinder == null)
        {
            Debug.LogError("Patroller is missing its Pathfinding reference.");
            enabled = false;
            return;
        }

        UpdatePath();
    }

    private void Update()
    {
        if (waiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                waiting = false;

                movingToSecondPoint = !movingToSecondPoint;

                if (movingToSecondPoint)
                    patrolTarget = secondPosition;
                else
                    patrolTarget = homePosition;

                UpdatePath();
            }
        }
    }

    private void FixedUpdate()
    {
        if (waiting || currentPath == null ||
            pathIndex >= currentPath.Count)
        {
            rb.linearVelocity = Vector2.zero;

            if (!waiting)
            {
                waiting = true;
                waitTimer = pauseDuration;
            }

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

    private void UpdatePath()
    {
        currentPath = pathfinder.FindPath(
            rb.position, patrolTarget);

        pathIndex = 0;

        Debug.Log("Patroller calculated path. Path Points: "
            + currentPath.Count);
    }
}
