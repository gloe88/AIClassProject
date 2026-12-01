using UnityEngine;
using Unity.Cinemachine;
using System.Linq;
using UnityEngine.Events;

public class RoomControl : MonoBehaviour
{
    public static RoomControl roomCtrl;
    public static UnityEvent<int>NextRoom = new UnityEvent<int>();

    [SerializeField] CinemachineCamera[] cam;
    [SerializeField] int curCam;

    [SerializeField] GameObject[] enemyHolders;

    public static Transform curRoom;

    public Transform allArtifactLocs;

    void Awake()
    {
        if (roomCtrl != null && roomCtrl != this) Destroy(gameObject);
        roomCtrl = this;
        NextRoom.AddListener(SwitchCam);
    }

    void Start()
    {
        //https://stackoverflow.com/questions/67427748/unity-is-storing-the-gameobjects-in-my-arrays-out-of-order
        cam = FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include).OrderBy(cm => cm.gameObject.transform.parent.name).ToArray();
        enemyHolders = GameObject.FindGameObjectsWithTag("EnemyHolder").OrderBy(eh => eh.gameObject.transform.parent.name).ToArray();

        foreach (GameObject holder in enemyHolders) holder.SetActive(false);
        SwitchCam(0);
    }

    void SwitchCam(int num)
    {
        allArtifactLocs = null;
        GameManager.Manager.ResetTracking();
        if ((num < 0 && curCam > 0) || (num > 0 && curCam < cam.Length) || num == 0)
        {
            curCam += num;
            for (int i = 0; i < cam.Length; i++)
            {
                if (i != curCam) 
                {
                    cam[i].enabled = false; 
                    enemyHolders[i].SetActive(false);
                }
                else 
                {
                    cam[i].enabled = true;
                    enemyHolders[i].SetActive(true);
                    curRoom = cam[curCam].gameObject.transform.parent;
                    allArtifactLocs = curRoom.transform.Find("Artifacts");
                }
            }
        }
    }
}
