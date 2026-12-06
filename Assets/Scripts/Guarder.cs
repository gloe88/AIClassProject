using System.Collections.Generic;
using UnityEngine;

public class Guarder : MonoBehaviour
{
    enum State { Patrol, Guard, Chase, LookAtMouse, InvestigateMouse }

    [SerializeField] Transform artifact;
    [SerializeField] float patrolRadius = 8f;   //how far from the artifact it can roam
    [SerializeField] float speed = 3f;
    [SerializeField] float chaseSpeed = 4.5f;
    [SerializeField] float turnSpeed = 90f;     //degrees per second while scanning
    [SerializeField] float viewRange;// = 10f;
    [SerializeField] float viewAngle = 90f;     //full cone angle
    [SerializeField] int numCandidates = 6;     //how many random points it checks
    [SerializeField] float bodyRadius = 0.6f;   //how much room a point needs around it
    [SerializeField] float distWeight = 1f;     //penalty for being far from the artifact
    [SerializeField] float guardTime = 6f;
    [SerializeField] float loseSightTime = 3f;
    [SerializeField] float mouseLookTime = 1f;
    [SerializeField] float mouseMinSpeedToNotice = 0.1f;

    public bool seesPlayer;

    State state = State.Patrol;
    GameObject player;
    Vector3 artifactHome;
    Vector3 target;
    Vector3 lastKnownPlayerPos;
    Vector3 lastKnownMousePos;
    float timer;
    float lostTimer;
    float distractedTimer;

    //remembers where it has been recently so it prefers new areas
    List<Vector3> recentPoints = new List<Vector3>();

    Animator anim;

    bool distracted = false;
    readonly Collider[] sightBuffer = new Collider[16];

    void Start()
    {
        player = GameObject.FindWithTag("Player");
        artifactHome = artifact.position;
        anim = transform.GetChild(0).gameObject.GetComponent<Animator>();
        PickPatrolPoint();
    }

    //triggered by mouse
    public void GetDistracted(int time)
    {
        SetDistracted(time);
    }

    void SetDistracted(float duration)
    {
        distracted = true;
        distractedTimer = Mathf.Max(distractedTimer, duration);
        anim.SetBool("Distracted", true);
    }

    void Update()
    {
        seesPlayer = CanSee(player.transform);
        CheckArtifact();

        if (distracted)
        {
            distractedTimer -= Time.deltaTime;
            if (distractedTimer <= 0f)
            {
                distracted = false;
                anim.SetBool("Distracted", false);
            }
        }

        if (!distracted && (state == State.Patrol || state == State.Guard) &&
            !seesPlayer && GameManager.Manager.state != ManaState.know &&
            TrySeeMouse(out Vector3 mousePosition))
        {
            lastKnownMousePos = mousePosition;
            lastKnownMousePos.y = transform.position.y;
            state = State.LookAtMouse;
            timer = mouseLookTime;
            SetDistracted(mouseLookTime);
        }

        if (state == State.LookAtMouse)
        {
            FaceToward(lastKnownMousePos);
            timer -= Time.deltaTime;
            if (timer <= 0f) state = State.InvestigateMouse;
        }

        if ((state == State.LookAtMouse || state == State.InvestigateMouse) &&
            (seesPlayer || GameManager.Manager.state == ManaState.know))
        {
            state = State.Chase;
        }

        if (!distracted)
        {
            switch (state)
            {
                case State.Patrol: Patrol(); break;
                case State.Guard:  Guard();  break;
                case State.Chase:  Chase();  break;
                case State.InvestigateMouse: InvestigateMouse(); break;
            }

            if (state != State.Chase) anim.SetBool("Active", false);
            else anim.SetBool("Active", true); 
        }
        
    }

    void Patrol()
    {
        if (seesPlayer || GameManager.Manager.state == ManaState.know)
        {
            state = State.Guard;
            timer = guardTime;
            return;
        }

        MoveToward(target, speed);

        if (Vector3.Distance(transform.position, target) < 0.2f)
        {
            //scan on the spot for a moment then pick a new point
            transform.Rotate(0, turnSpeed * Time.deltaTime, 0);
            timer += Time.deltaTime;
            if (timer > 2f)
            {
                timer = 0;
                PickPatrolPoint();
            }
        }
    }

    //utility = how new the spot is - how far it is from the artifact
    void PickPatrolPoint()
    {
        float bestUtility = float.MinValue;
        Vector3 best = transform.position; //if nothing is valid just scan where it is

        for (int i = 0; i < numCandidates; i++)
        {
            Vector2 r = Random.insideUnitCircle * patrolRadius;
            Vector3 point = new Vector3(artifactHome.x + r.x, transform.position.y, artifactHome.z + r.y);

            if (!IsValidPoint(point)) continue; //skip walls and out of bounds spots

            float novelty = 10f; //if no history, everything is new
            foreach (Vector3 old in recentPoints)
                novelty = Mathf.Min(novelty, Vector3.Distance(point, old));

            float utility = novelty - distWeight * Vector3.Distance(point, artifactHome);

            if (utility > bestUtility)
            {
                bestUtility = utility;
                best = point;
            }
        }

        target = best;
        recentPoints.Add(best);
        if (recentPoints.Count > 5) recentPoints.RemoveAt(0); //only remember the last few
    }

    void Guard()
    {
        if (seesPlayer || GameManager.Manager.state == ManaState.know)
        {
            state = State.Chase;
            lostTimer = 0;
            return;
        }

        if (Vector3.Distance(transform.position, artifactHome) > 1.5f)
        {
            MoveToward(artifactHome, speed);
        }
        else
        {
            transform.Rotate(0, turnSpeed * Time.deltaTime, 0); //scan around the artifact
            timer -= Time.deltaTime;
            if (timer <= 0)
            {
                state = State.Patrol;
                timer = 0;
                PickPatrolPoint();
            }
        }
    }

    void Chase()
    {
        if (seesPlayer || GameManager.Manager.state == ManaState.know)
        {
            lastKnownPlayerPos = player.transform.position;
            lostTimer = 0;
        }
        else
        {
            lostTimer += Time.deltaTime;
            if (lostTimer > loseSightTime)
            {
                state = State.Guard;
                timer = guardTime;
                return;
            }
        }
        MoveToward(lastKnownPlayerPos, chaseSpeed);
    }

    void InvestigateMouse()
    {
        if (Vector3.Distance(transform.position, lastKnownMousePos) < 0.2f)
        {
            state = State.Guard;
            timer = guardTime;
            return;
        }

        MoveToward(lastKnownMousePos, speed);
    }

    //only finds out the artifact is gone if it actually looks at its spot
    void CheckArtifact()
    {
        if (!InCone(artifactHome)) return;

        bool stolen = artifact == null
                   || !artifact.gameObject.activeInHierarchy
                   || Vector3.Distance(artifact.position, artifactHome) > 1f;

        if (stolen) // 
        {
            GameManager.Manager.ReportStolen(artifactHome);
            // Disabled for now
            // BecomeOtherGuard();
        }
    }

    // Disabled for now
    void BecomeOtherGuard()
    {
        if (Random.value < 0.5f)
        {
            gameObject.AddComponent<Blocker>(); //needs an object tagged Finish in the scene
        }
        else
        {
            Debug.Log("Guarder -> Prowler"); //add prowler script here when it exists
        }
        enabled = false;
    }

    //checks that a point is in bounds
    bool IsValidPoint(Vector3 point)
    {
        //not inside or touching a wall
        Collider[] nearby = Physics.OverlapSphere(point, bodyRadius);
        foreach (Collider c in nearby)
        {
            if (c.CompareTag("Wall")) return false;
        }

        //there has to be floor under it
        if (!Physics.Raycast(point + Vector3.up * 2f, Vector3.down, 5f)) return false;

        //nothing blocking the way from where the guard is
        RaycastHit hit;
        if (Physics.Linecast(transform.position, point, out hit))
        {
            if (hit.collider.CompareTag("Wall")) return false;
        }

        return true;
    }

    void MoveToward(Vector3 dest, float s)
    {
        dest.y = transform.position.y;
        transform.LookAt(dest);
        transform.position = Vector3.MoveTowards(transform.position, dest, s * Time.deltaTime);
    }

    bool InCone(Vector3 pos)
    {
        Vector3 to = pos - transform.position;
        to.y = 0;
        return to.magnitude <= viewRange && Vector3.Angle(transform.forward, to) <= viewAngle / 2f;
    }

    bool TrySeeMouse(out Vector3 mousePosition)
    {
        int colliderCount = Physics.OverlapSphereNonAlloc(transform.position, viewRange, sightBuffer);
        for (int i = 0; i < colliderCount; i++)
        {
            Mouse mouse = sightBuffer[i].GetComponentInParent<Mouse>();
            if (mouse == null) continue;

            // This is a workaround to stop the guard from noticing the mouse if it's in the mouse spawn
            Rigidbody mouseBody = mouse.GetComponent<Rigidbody>();
            if (mouseBody == null ||
                mouseBody.linearVelocity.sqrMagnitude < mouseMinSpeedToNotice * mouseMinSpeedToNotice)
            {
                continue;
            }

            Vector3 position = mouse.transform.position;
            if (!InCone(position)) continue;

            Vector3 direction = position - transform.position;
            float distance = direction.magnitude;
            if (Physics.Raycast(transform.position, direction.normalized, out RaycastHit hit, distance) &&
                hit.collider.GetComponentInParent<Mouse>() == mouse)
            {
                mousePosition = position;
                return true;
            }
        }

        mousePosition = Vector3.zero;
        return false;
    }

    void FaceToward(Vector3 position)
    {
        Vector3 direction = position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, turnSpeed * Time.deltaTime);
        }
    }

    bool CanSee(Transform t)
    {
        if (!InCone(t.position)) return false;
        RaycastHit hit;
        Vector3 dir = t.position - transform.position;
        if (Physics.Raycast(transform.position, dir, out hit, viewRange))
        {
            if (hit.collider.gameObject.CompareTag("Player"))
            {
                GameManager.Manager.KnownTransf(player.transform);
                return true;
            }
            // return hit.collider.gameObject.CompareTag("Player");
        }
        return false;
    }
}