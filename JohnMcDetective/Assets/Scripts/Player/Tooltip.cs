using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class Tooltip : MonoBehaviour
{
    [SerializeField] private string text;
    [SerializeField] private TMP_Text textObject;
    [SerializeField] private GameObject bubble;
    [SerializeField] private float minPressTime = 0.2f;

    private float _timeSincePress;
    private Coroutine _pressedCoroutine;
    private int _openedFrame = -1;

    private void Start()
    {
        textObject.text = text;
        if (bubble != null)
        {
            bubble.SetActive(false);
        }
    }

    private void Update()
    {
        if (bubble == null || !bubble.activeSelf)
            return;
        if (Time.frameCount == _openedFrame)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && IsPointerOverSelf())
                return;

            CloseBubble();
        }
    }

    public void OnPointerDown()
    {
        bool willOpen = !bubble.activeSelf;
        bubble.SetActive(willOpen);

        if (willOpen)
        {
            _openedFrame = Time.frameCount;
        }

        _timeSincePress = 0f;
        RestartPressCoroutine();
    }

    public void OnPointerUp()
    {
        if (_timeSincePress > minPressTime)
        {
            bubble.SetActive(false);
        }
        StopPressCoroutine();
    }

    public void OnBeginDrag()
    {
        CloseBubble();
    }

    private void CloseBubble()
    {
        bubble.SetActive(false);
        StopPressCoroutine();
    }

    private void RestartPressCoroutine()
    {
        StopPressCoroutine();
        _pressedCoroutine = StartCoroutine(Pressed());
    }

    private void StopPressCoroutine()
    {
        if (_pressedCoroutine != null)
        {
            StopCoroutine(_pressedCoroutine);
            _pressedCoroutine = null;
        }
    }

    private bool IsPointerOverSelf()
    {
        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        foreach (var result in results)
        {
            if (result.gameObject == gameObject || result.gameObject.transform.IsChildOf(transform))
                return true;
        }
        return false;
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