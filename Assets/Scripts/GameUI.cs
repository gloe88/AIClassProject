using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GameUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI artifactCountText;
    private int artifactCount = 0;

    void Start()
    {
        updateArtifactCount();
    }

    public void updateArtifactCount()
    {
        if(artifactCountText != null)
        {
            artifactCountText.text = "Artifacts Found: " + GameManager.Manager.artifacts.Count.ToString();
        } else
        {
            Debug.LogWarning("artifact count text is unassigned in editor");
        }

    }
}
