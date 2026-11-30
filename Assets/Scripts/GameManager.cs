using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;

public enum State {idle, wary, know}
public enum Target {player, artifact, other}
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

        StartCoroutine(TestTimer()); //temp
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
        //temp
        if (playerTr != null) Debug.Log("Player loc is known");
        else Debug.Log("---");

        //figure out triangulation and prediction here?
        // Random rand = new Random();
        float chance = Random.value; //rep a %
        if (playerTr == null) sincePlayerSeen += Time.deltaTime;
        if (state == State.wary)
        {
            if (chance > randThreshold)
            {
                //utility function for which choice to make
                //length of recent artifacts / time since player was last spotted; smaller number = go for artifacts?
                float util = recentlyStolen.Count - sincePlayerSeen;
                if (util >= utilThreshold) 
                {
                    target = Target.artifact;
                    Debug.Log("Going after artifact loc");
                }
                else if (util < utilThreshold) 
                {
                    target = Target.player;
                    Debug.Log("Going after player loc");
                }
            }
            else
            {
                //something randomized
                target = Target.other; //unsure if this one is needed; might just randomize between the main 2, or this might be going after a randomized old artifact or random loc in the room? (check if camera hits floor layer in that spot to make sure it's not a pillar. But it'll only hit exposed areas so idk)
            }
            //add some stochastic stuff here too
            // // if (playerLoc) //should it be based around JUST cut-and-dry which was known more recently, or should there be a utility function to choose which it prioritizes? Keep track of times since certain events happened?
            // {
            //     //predict new location based on direction of movement; agents either guard artifacts/exits in that direction or swarm to that area
            // }
            // else
            // {
            //     //predict general area; take centralized point between first 2-3 recently stolen artifacts + last known player loc if there is one; agents can take that and decide to spread out or smth from there
            // }
        }
    }

    IEnumerator TestTimer()
    {
        KnownTransf(GameObject.Find("Player").transform);
        yield return new WaitForSeconds(1);
        KnownTransf(GameObject.Find("Player").transform);
    }

    public void KnownTransf(Transform detTr) //called by any security guards and mouse
    {
        if (curTimer != null) StopCoroutine(curTimer);
        lastKnownLoc = playerTr.position;
        playerTr = detTr;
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

    public void SeeStolen(Vector3 artifactLoc)
    {
        if (state == State.idle)
        {
            // StopCoroutine(curTimer);
            // lastKnownLoc = artifactLoc;
            // playerLoc = false;
            state = State.wary;
            curTimer = BackToIdle();
            StartCoroutine(curTimer);
        }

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
        curTimer = null;
        lastKnownLoc = Vector3.zero;
    }


    IEnumerator StaleArtifact() //artifacts stolen a while ago will not make the system wary
    {
        yield return new WaitForSeconds(staleTime);
        recentlyStolen.Dequeue();
    }
}