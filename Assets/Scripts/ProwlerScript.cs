using UnityEngine;
using System.Collections;

public class ProwlerScript : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float detectionRange;
    [SerializeField] private Transform[] waypoint;
    [SerializeField] private float patrolInterval = 15f;
    [SerializeField] private float rayDistance = 2f;
    [SerializeField] private float avoidanceStrength = 2f;
    [SerializeField] private LayerMask obstacleLayers;

    private bool intruderAlert = false;
    private int waypointIndex = 0;
    private float patrolTimer = 0f;

    bool distracted = false;

    Animator anim;

    void Start()
    {
        anim = transform.GetChild(0).gameObject.GetComponent<Animator>();
    }

    void Update()
    {
        if (!distracted)
        {
             if (target == null)
            {
                return;

            }

            float distance = Vector3.Distance(transform.position, target.position);

            Intruder_Detection();//distance);

            if (intruderAlert || GameManager.Manager.state == ManaState.know)
            {
                Player_Persue();
            }
            else
            {
                Patrol();
            }
        }
    }

    //triggered by mouse
    public void GetDistracted(int time)
    {
        StartCoroutine(DistractedTimer(time));
    }

    IEnumerator DistractedTimer(int time)
    {
        distracted = true;
        anim.SetBool("Distracted", true);
        yield return new WaitForSeconds(1);
        anim.SetBool("Distracted", false);
        distracted = false;
    }

    void Intruder_Detection()//float distance)
    {
        // if (distance < detectionRange)
        RaycastHit hit;
        if (Physics.Raycast(transform.position, transform.forward, out hit, detectionRange)) //now it responds to cover being in the way
        {
            if (hit.transform.gameObject.tag.Equals("Player")) 
            {
                intruderAlert = true;
                GameManager.Manager.KnownTransf(target); //hopefully the player position
            }
        }
        else
        {
            intruderAlert = false;
        }
    }


    void Player_Persue()
    {
        MoveWithAvoidance(target.position);
        anim.SetBool("Active", true);
    }


    void Patrol()
    {
        anim.SetBool("Active", false);
        if (waypoint == null || waypoint.Length == 0)
        {
            return;
        }

        MoveWithAvoidance(waypoint[waypointIndex].position);

        patrolTimer += Time.deltaTime;

        if (patrolTimer >= patrolInterval)
        {
            patrolTimer = 0f;

            waypointIndex++;

            if (waypointIndex >= waypoint.Length)
            {
                waypointIndex = 0;

            }


        }
    }


    void MoveWithAvoidance(Vector3 destination)
    {
        Vector3 direction = destination - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        direction.Normalize();
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        Debug.DrawRay(rayOrigin, direction * rayDistance, Color.red);

        if (Physics.Raycast(rayOrigin, direction, rayDistance, obstacleLayers))
        {

            Vector3 left = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 right = -left;
            Vector3 leftDirection = (direction + left * avoidanceStrength).normalized;
            Vector3 rightDirection = (direction + right * avoidanceStrength).normalized;

            bool leftBlocked = Physics.Raycast(rayOrigin, leftDirection, rayDistance, obstacleLayers);
            bool rightBlocked = Physics.Raycast(rayOrigin, rightDirection, rayDistance, obstacleLayers);

            if (!leftBlocked)
            {
                direction = leftDirection;
            }
            else if (!rightBlocked)
            {
                direction = rightDirection;
            }
            else
            {
                return;
            }

        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
        transform.position += direction * speed * Time.deltaTime;

    }


}
