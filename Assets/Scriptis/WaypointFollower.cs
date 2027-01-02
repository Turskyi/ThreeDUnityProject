using UnityEngine;

public class WaypointFollower : MonoBehaviour
{
    [SerializeField] private GameObject[] waypoints;
    private int currentWaypointIndex = 0;

    [SerializeField] private float speed = 1f;
    [SerializeField] private float waitAtWaypointSeconds = 0f;

    private float waitTimer = 0f;
    private Rigidbody platformBody;

    public Vector3 Velocity { get; private set; }

    private void Start()
    {
        platformBody = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (platformBody == null || !platformBody.isKinematic)
        {
            Move(Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (platformBody != null && platformBody.isKinematic)
        {
            Move(Time.fixedDeltaTime);
        }
    }

    private void Move(float deltaTime)
    {
        Velocity = Vector3.zero;
        if (deltaTime <= 0f || waypoints == null || waypoints.Length == 0) return;

        if (waitTimer > 0f)
        {
            waitTimer -= deltaTime;
            return;
        }

        if (currentWaypointIndex < 0 || currentWaypointIndex >= waypoints.Length)
        {
            currentWaypointIndex = 0;
        }

        GameObject target = waypoints[currentWaypointIndex];
        if (target == null) return;

        Vector3 currentPos = platformBody != null && platformBody.isKinematic
            ? platformBody.position
            : transform.position;
        Vector3 targetPos = target.transform.position;
        Vector3 startPos = currentPos;

        if (Vector3.Distance(currentPos, targetPos) < 0.05f)
        {
            currentPos = targetPos;
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;

            if (waitAtWaypointSeconds > 0f)
            {
                waitTimer = waitAtWaypointSeconds;
                MoveTo(targetPos, startPos, deltaTime);
                return;
            }

            target = waypoints[currentWaypointIndex];
            if (target == null)
            {
                MoveTo(targetPos, startPos, deltaTime);
                return;
            }

            targetPos = target.transform.position;
        }

        Vector3 nextPos = Vector3.MoveTowards(
            currentPos,
            targetPos,
            speed * 10f * deltaTime
        );
        MoveTo(nextPos, startPos, deltaTime);
    }

    private void MoveTo(Vector3 nextPos, Vector3 startPos, float deltaTime)
    {
        Velocity = (nextPos - startPos) / deltaTime;
        if (platformBody != null && platformBody.isKinematic)
        {
            platformBody.MovePosition(nextPos);
        }
        else
        {
            transform.position = nextPos;
        }
    }
}
