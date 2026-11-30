using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndMenu : MonoBehaviour
{
    [SerializeField] private int menuSceneIndex = 0;
    [SerializeField] private GameObject winVisual;
    [SerializeField] private GameObject looseVisual;
    [SerializeField] private GameObject commonVisual;

    private void OnEnable()
    {
        NPC.OnArrestAction += End;
    }

    private void OnDisable()
    {
        NPC.OnArrestAction -= End;
    }


    public void ReturnToMenu()
    {
        SceneManager.LoadScene(menuSceneIndex);
    }

    public void End(bool win)
    {
        commonVisual.SetActive(true);
        if (win)
        {
            winVisual.SetActive(true);
            return;
        }
        looseVisual.SetActive(true);
    }
    
}
