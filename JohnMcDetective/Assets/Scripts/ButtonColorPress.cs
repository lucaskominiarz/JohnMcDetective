using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonColorPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Color savedColor;
    public Color pressedColor;
    private TextMeshProUGUI texte;

    private void Start()
    {
        texte = GetComponent<TextMeshProUGUI>();
        if(texte == null ) texte = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void OnPointerDown(PointerEventData data)
    {
        savedColor = texte.color;
        texte.color = pressedColor;
    }

    public void OnPointerUp(PointerEventData data)
    {
        texte.color = savedColor;
    }
}
