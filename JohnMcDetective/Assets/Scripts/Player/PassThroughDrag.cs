using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class PassThroughDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private GameObject currentDragTarget;
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();

    public void OnBeginDrag(PointerEventData eventData)
    {
        currentDragTarget = FindTargetUnderneath<IBeginDragHandler>(eventData);
        if (currentDragTarget != null)
        {
            eventData.pointerDrag = currentDragTarget;
            ExecuteEvents.Execute(currentDragTarget, eventData, ExecuteEvents.beginDragHandler);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (currentDragTarget != null)
        {
            ExecuteEvents.Execute(currentDragTarget, eventData, ExecuteEvents.dragHandler);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (currentDragTarget != null)
        {
            ExecuteEvents.Execute(currentDragTarget, eventData, ExecuteEvents.endDragHandler);
            currentDragTarget = null;
        }
    }

    private GameObject FindTargetUnderneath<T>(PointerEventData eventData) where T : IEventSystemHandler
    {
        raycastResults.Clear();
        EventSystem.current.RaycastAll(eventData, raycastResults);

        foreach (var result in raycastResults)
        {
            if (result.gameObject == gameObject || result.gameObject.transform.IsChildOf(transform))
                continue;

            GameObject handlerObj = ExecuteEvents.GetEventHandler<T>(result.gameObject);
            if (handlerObj != null)
                return handlerObj;
        }

        return null;
    }
}