using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Tooltip : MonoBehaviour
{
    [SerializeField] private string text;
    [SerializeField] private TMP_Text textObject;
    [SerializeField] private GameObject bubble;
    [SerializeField] private float minPressTime = 0.2f;

    private float _timeSincePress;
    private Coroutine _pressedCoroutine;
    private void Start()
    {
        textObject.text = text;
    }

    public void OnPointerDown()
    {
        bubble.SetActive(!bubble.activeSelf);
        _timeSincePress = 0f;
        _pressedCoroutine = StartCoroutine(Pressed());
    }

    public void OnPointerUp()
    {
        if (_timeSincePress > minPressTime)
        {
            bubble.SetActive(false);
        }
        StopCoroutine(_pressedCoroutine);
    }

    public void OnBeginDrag()
    {
        bubble.SetActive(false);
        StopCoroutine(_pressedCoroutine);
    }

    private IEnumerator Pressed()
    {
        while (true)
        {
            _timeSincePress += Time.deltaTime;
            yield return null;
        }
    }
}
