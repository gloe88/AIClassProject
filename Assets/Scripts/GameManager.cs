using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.InputSystem;//temp

public enum State {idle, wary, know} //optional; for agent states
public enum Target {player, artifact, other} //for the agents to access the current target
public class GameManager : MonoBehaviour
{
    public static GameManager Manager;
    [SerializeField] GameUI gameUI;

    List<Artifact> artifacts = new List<Artifact>();

    public State state {get; private set;} = State.idle;
    public Target target {get; private set;} = Target.other;
    public Transform playerTr {get; private set;} = null;
    public Vector3 broadcastLoc {get; private set;} = Vector3.zero; //predicted position of player
    // public bool playerLoc {get; private set;} = false; //if the stored loc is player pos or artifact pos; different behavior for each
    Vector3 lastKnownLoc = Vector3.zero; //last known location of player
    IEnumerator curTimer;
    float sincePlayerSeen;

    Queue<Vector3> recentlyStolen = new Queue<Vector3>(); //stores recently stolen artifacts, removes the first after certain amount of time
    List<Vector3> prevStolen = new List<Vector3>();

    [SerializeField] float forgetTime;
    [SerializeField] float toIdleTime;
    [SerializeField] float staleTime;
    [SerializeField] float randThreshold;
    [SerializeField] float utilThreshold;

    void Awake()
    {
        if (Manager != null) Destroy(this);
        Manager = this;

        //temp
        // StartCoroutine(TestTimer());
        // for (int i = 0; i < 3; i++) AddArtifact(new Vector3(0,0,0));
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene(0);
    }

    public void StartGame()
    {
        SceneManager.LoadScene(1);
    }

    public void AddArtifact(Artifact newArt)
    {
        artifacts.Add(newArt);
        gameUI.artifactCollected();
        Debug.Log("Added new artifact");
    }

    void Update()
    {
        // //temp
        // if (playerTr != null) Debug.Log("Player loc is known");
        // else Debug.Log("---");

        //temp
        if (Keyboard.current.spaceKey.wasPressedThisFrame) StartCoroutine(TestTimer());
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame) for (int i = 0; i < 3; i++) ReportStolen(new Vector3(0,0,0));
        // if (Keyboard.current.rightShiftKey.wasPressedThisFrame) for (int i = 0; i < 3; i++) Debug.Log(recentlyStolen.Count + " recently stolen");

        float chance = Random.value; //rep a %
        if (playerTr == null) sincePlayerSeen += Time.deltaTime;
        if (state == State.wary)
        {
            if (chance > randThreshold)
            {
                //utility function for which choice to make
                //length of recent artifacts / time since player was last spotted; smaller number = go for artifacts?
                float util = recentlyStolen.Count - sincePlayerSeen; //seems to be prioritizing artifact location right now
                // Debug.Log("The current utility is " + util);
                if (util >= utilThreshold) 
                {
                    target = Target.artifact;
                    Debug.Log("Going after artifact loc");
                    if (playerLoc != Vector3.zero)
                    {
                        //use player loc as one point
                    }
                    else
                    {
                        //only use recently stolen item points
                    }
                    //supplement missing points with stale points, then with random local points

                    //finding formula on this
                }
                else if (util < utilThreshold) 
                {
                    target = Target.player;
                    Debug.Log("Going after player loc");
                    //predict next location based on movement angle, player speed, and time (frames) since last seen
                    //get speed (speed var) and movement angle (model angle) from player script
                    //use time last seen that's calculated here
                }
            }
            else
            {
                target = Target.other;
                //randomly pick last known loc + 1 found artifact position or 2 found artifact positions; fill in anything else with a random local coordinate based on currently active room object
            }
        }
    }

    //temp
    IEnumerator TestTimer()
    {
        KnownTransf(GameObject.Find("Player").transform);
        yield return new WaitForSeconds(1);
        KnownTransf(GameObject.Find("Player").transform);
    }

    public void KnownTransf(Transform detTr) //called by any security guards and mouse
    {
        // Debug.Log("Player location is known, timer resetting.");
        if (curTimer != null) StopCoroutine(curTimer);
        playerTr = detTr;
        lastKnownLoc = playerTr.position;
        sincePlayerSeen = 0;
        // playerLoc = true;
        curTimer = LoseTrack();
        StartCoroutine(curTimer);
    }

    IEnumerator LoseTrack()
    {
        yield return new WaitForSeconds(forgetTime);
        playerTr = null;
        state = State.wary;
        curTimer = BackToIdle();
        StartCoroutine(curTimer);
    }

    public void ReportStolen(Vector3 artifactLoc)
    {
        // Debug.Log("There are now " + recentlyStolen.Count + " recently stolen.");
        if (state == State.idle)
        {
            if (curTimer != null) StopCoroutine(curTimer);
            state = State.wary;
            curTimer = BackToIdle();
            StartCoroutine(curTimer);
        }

        //can report recently stolen even if not in idle or wary state?
        if (!prevStolen.Contains(artifactLoc))
        {
            recentlyStolen.Enqueue(artifactLoc);
            StartCoroutine(StaleArtifact());
        }
    }

    IEnumerator BackToIdle()
    {
        yield return new WaitForSeconds(toIdleTime);
        state = State.idle;
        if (curTimer != null) curTimer = null;
        // lastKnownLoc = Vector3.zero; //keep or no?
    }


    IEnumerator StaleArtifact() //artifacts stolen a while ago will not make the system wary
    {
        yield return new WaitForSeconds(staleTime);
        recentlyStolen.Dequeue();
    }
}