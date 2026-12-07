using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.InputSystem;//temp
using UnityEngine.EventSystems;


public enum ManaState {idle, wary, know} //optional; for agent states
public enum Target {player, artifact, other} //for the agents to access the current target
public class GameManager : MonoBehaviour
{
    public static GameManager Manager;
    [SerializeField] GameUI gameUI;

    [System.NonSerialized] public List<Artifact> artifacts = new List<Artifact>();

    public ManaState state {get; private set;} = ManaState.idle;
    public Target target {get; private set;} = Target.other;
    public Transform playerTr {get; private set;} = null;
    public Vector3 broadcastLoc {get; private set;} = Vector3.zero; //predicted position of player
    Vector3 lastKnownLoc = Vector3.zero; //last known location of player; should not reset on idle
    IEnumerator curTimer;
    float sincePlayerSeen;

    Queue<Vector3> recentlyStolen = new Queue<Vector3>(); //stores recently stolen artifacts, removes the first after certain amount of time
    List<Vector3> prevStolen = new List<Vector3>() {new Vector3(0,1,1), new Vector3(0,2,4), new Vector3(0,3,7)}; //temp values

    [SerializeField] float forgetTime;
    [SerializeField] float toIdleTime;
    [SerializeField] float staleTime;
    [SerializeField] float randThreshold;
    [SerializeField] float utilThreshold;


    GameObject pauseMenu;
    GameObject inGame;

    void Awake()
    {
        if (Manager != null) Destroy(this);
        Manager = this;

        SceneManager.sceneLoaded += delegate{GetPause();};
    }

    void GetPause()
    {
        try {pauseMenu = GameObject.Find("PauseMenu"); pauseMenu.SetActive(false);}
        catch{}
        try{inGame = GameObject.Find("Ingame UI");}
        catch{Debug.Log("couldn't find it");}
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
        gameUI.updateArtifactCount();
    }

    public void LoseArtifact()
    {
        artifacts.RemoveAt(artifacts.Count - 1);
        gameUI.updateArtifactCount();
    }

    void Update()
    {
        //temp
        if (Keyboard.current.spaceKey.wasPressedThisFrame) StartCoroutine(TestTimer());
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame) for (int i = 0; i < 3; i++) ReportStolen(new Vector3(0,0,0));
        if (Keyboard.current.rightShiftKey.wasPressedThisFrame) for (int i = 0; i < 3; i++) Debug.Log(recentlyStolen.Count + " recently stolen");

        if (state == ManaState.wary) ChooseBroadcastLoc();
        if (playerTr == null) sincePlayerSeen += Time.deltaTime;
    }

    void ChooseBroadcastLoc()
    {
        float chance = Random.value; //reps a %
        if (chance > randThreshold)
        {
            float util = recentlyStolen.Count - sincePlayerSeen; //seems to be prioritizing artifact location right now
            if (util >= utilThreshold)
            {
                target = Target.artifact;
                Debug.Log("Going after artifact loc");

                Vector3[] recentlyStolenArray = recentlyStolen.ToArray();
                Vector3 pointA = Vector3.zero;
                Vector3 pointB = Vector3.zero;

                if (recentlyStolen.Count > 1)
                {
                    pointA = recentlyStolenArray[0];
                    pointB = recentlyStolenArray[1];
                }
                else if (recentlyStolen.Count > 0 && lastKnownLoc != Vector3.zero)
                {
                    pointA = recentlyStolenArray[0];
                    pointB = lastKnownLoc;
                }
                else if (prevStolen.Count > 1)
                {
                    pointA = prevStolen[-1];
                    pointB = prevStolen[prevStolen.Count - 2];
                }
                else
                {
                    //two random artifacts
                    if (RoomControl.roomCtrl.allArtifactLocs != null)
                    {
                        if (RoomControl.roomCtrl.allArtifactLocs.childCount > 1) //generally more than one artifact per room, but checking just in case
                        {
                            pointA = RoomControl.roomCtrl.allArtifactLocs.GetChild(Random.Range(0, RoomControl.roomCtrl.allArtifactLocs.childCount)).position;
                            pointB = RoomControl.roomCtrl.allArtifactLocs.GetChild(Random.Range(0, RoomControl.roomCtrl.allArtifactLocs.childCount)).position; 
                        }
                    }
                }

                broadcastLoc = Vector3.Lerp(pointA, pointB, 0.5f);

                // Debug.Log("In-between loc is " + broadcastLoc);
            }
            else if (util < utilThreshold) 
            {
                target = Target.player;
                Debug.Log("Going after player loc");
                broadcastLoc = Player.player.model.forward * sincePlayerSeen;
                // Debug.Log("Predicted loc is " + broadcastLoc);
            }
        }
        else
        {
            target = Target.other;
            Vector3 pointA = Vector3.zero;
            Vector3 pointB = Vector3.zero;
            if (prevStolen.Count > 1) //oldest stolen artifacts
            {
                pointA = prevStolen[0];
                pointB = prevStolen[1];
            }
            else //two random artifacts
            {
                //two random artifacts
                if (RoomControl.roomCtrl.allArtifactLocs != null)
                {
                    if (RoomControl.roomCtrl.allArtifactLocs.childCount > 1) //generally more than one artifact per room, but checking just in case
                    {
                        pointA = RoomControl.roomCtrl.allArtifactLocs.GetChild(Random.Range(0, RoomControl.roomCtrl.allArtifactLocs.childCount)).position;
                        pointB = RoomControl.roomCtrl.allArtifactLocs.GetChild(Random.Range(0, RoomControl.roomCtrl.allArtifactLocs.childCount)).position;
                    }
                }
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

    public void ResetTracking() //reset on room swap
    {
        playerTr = null;
        state = ManaState.idle;
        recentlyStolen = new Queue<Vector3>();
        prevStolen = new List<Vector3>();
    }

    public void KnownTransf(Transform detTr) //called by any security guards and mouse
    {
        Debug.Log("Player location is known, timer resetting.");
        if (curTimer != null) StopCoroutine(curTimer);
        playerTr = detTr;
        lastKnownLoc = playerTr.position;
        sincePlayerSeen = 0;
        // playerLoc = true;
        curTimer = LoseTrack();
        state = ManaState.know;
        StartCoroutine(curTimer);
    }

    IEnumerator LoseTrack()
    {
        yield return new WaitForSeconds(forgetTime);
        playerTr = null;
        state = ManaState.wary;
        curTimer = BackToIdle();
        StartCoroutine(curTimer);
    }

    public void ReportStolen(Vector3 artifactLoc)
    {
        // Debug.Log("There are now " + recentlyStolen.Count + " recently stolen.");
        if (state == ManaState.idle)
        {
            if (curTimer != null) StopCoroutine(curTimer);
            state = ManaState.wary;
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
        state = ManaState.idle;
        if (curTimer != null) curTimer = null;
    }


    IEnumerator StaleArtifact() //artifacts stolen a while ago will not make the system wary
    {
        yield return new WaitForSeconds(staleTime);
        recentlyStolen.Dequeue();
    }

    public void Pause()
    {
        if (pauseMenu != null) 
        {
            pauseMenu.SetActive(true);
            GameObject.Find("EventSystem").GetComponent<EventSystem>().SetSelectedGameObject(pauseMenu.transform.GetChild(0).gameObject);
        }
        if (inGame != null) {inGame.SetActive(false);}
        Time.timeScale = 0;
    }

    public void Resume()
    {
        Time.timeScale = 1;
        if (inGame != null)
        {
            inGame.SetActive(true);
            GameObject.Find("EventSystem").GetComponent<EventSystem>().SetSelectedGameObject(inGame.transform.GetChild(0).gameObject);
        }
        if (pauseMenu != null) pauseMenu.SetActive(false);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= delegate{GetPause();};
    }
}