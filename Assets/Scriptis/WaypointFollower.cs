using UnityEngine;

public class WaypointFollower : MonoBehaviour
{
    [SerializeField] GameObject[] waypoints;
    int currentWaypointIndex = 0;

    [SerializeField] float speed = 1f;
    [SerializeField] float waitAtWaypointSeconds = 0f;

    float waitTimer = 0f;

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            return;
        }

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        GameObject target = waypoints[currentWaypointIndex];
        if (target == null)
        {
            return;
        }

        if (Vector3.Distance(transform.position, target.transform.position) < 0.05f)
        {
            transform.position = target.transform.position;
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            if (waitAtWaypointSeconds > 0f)
            {
                waitTimer = waitAtWaypointSeconds;
                return;
            }
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            waypoints[currentWaypointIndex].transform.position,
            speed * 10f * Time.deltaTime
        );
    }
}
