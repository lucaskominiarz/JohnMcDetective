using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class TutorialPanel : MonoBehaviour
{
    public List<GameObject> panels;
    public TextMeshProUGUI textZone;

    public List<string> textContents;
    public UnityEvent tutoEnded;

    private int panelIndex = 0;

    private void Start()
    {
        textZone.text = textContents[0];
        foreach (GameObject o in panels)
        {
            o.SetActive(false);
        }
        panels[panelIndex].SetActive(true);
    }

    public void nextPanel()
    {
        panelIndex++;
        if(panelIndex >= panels.Count)
        {
            gameObject.SetActive(false);
            return;
        }
        foreach(GameObject o in panels)
        {
            o.SetActive(false);
        }
        panels[panelIndex].SetActive(true);
        textZone.text = textContents[panelIndex];
    }


}
