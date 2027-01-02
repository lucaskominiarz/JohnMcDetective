using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ScrollView : MonoBehaviour // code pas super propre mais marche donc on touche pas 
{
    public Action OnRoomChanged;
    
    [SerializeField] private Vector2 pageSize = new Vector2(4.5f, 10f);
    [SerializeField] private float snapSpeed = 15f;
    [SerializeField] private float velocityThreshold = 5f;
    [SerializeField] private float dragThresholdPixels = 20f;
    [SerializeField] private MapData mapData;
    [SerializeField] private float positionAccurancyThreshold = 0.2f;
    [SerializeField] private GameObject bookUi;
    [SerializeField] private float bookMultiplier = 1000f;
    [SerializeField] private Vector2 minMaxBookHeight;
    [SerializeField] private GameObject buttonClose;
    [SerializeField] private GameObject[] npcFields;
    [SerializeField] private GameObject otherFieldIndicator;
    [SerializeField] private float fieldHeight = 200f;
    [SerializeField] private GameObject tutoPanel;
    [SerializeField] private Image leftIndicator;
    [SerializeField] private Image rightIndicator;
    [SerializeField] private float fadeIndicatorTime = 0.2f;

    private Camera _cam;
    private Vector3 _targetPosition;
    private Vector2 _touchStartScreenPos;
    private Vector2 _lastScreenPos;
    private Vector2 _touchVelocity;
    private bool _isDragging = false;
    private Vector3 _targetUiPosition;
    private float _midpoint;
    private bool _canDrag = true;
    private bool _isCurrentlyOpen;
    private Vector3 _startCamPos;
    private Vector3 _startBookPos;
    private bool _isInOverWorld = true;
    private int _startGridX;
    private int _startGridY;
    private float _minDragX;
    private float _maxDragX;
    private bool _isTutoOpen = false;

    private enum DragDirection { None, Horizontal, Vertical }
    private DragDirection _currentDragDirection = DragDirection.None;
    
    //Temporaire pour le tuto bricolé 
    [Header("Temporaire tuto")] [SerializeField]
    private bool tutoPassed = false;
    public UnityEvent OnCameraMove;
    public Vector3 posToTrigger;
    
    private Vector3 _lastWorldChangedPosition;
    
    private void Awake()
    {
        _cam = GetComponent<Camera>();
        transform.position = new Vector3(mapData.startPosition.x * pageSize.x, 
            mapData.startPosition.y * pageSize.y, 
            transform.position.z);
        _targetPosition = transform.position;
        
        _midpoint = (minMaxBookHeight.x + minMaxBookHeight.y) * 0.5f;
        _lastWorldChangedPosition = new Vector3(mapData.spiritStartPosition.x * pageSize.x, mapData.spiritStartPosition.y * pageSize.y, transform.position.z);
        minMaxBookHeight.y -= fieldHeight * npcFields.Length;
    }

    private void Start()
    {
        if (bookUi != null)
        {
            _targetUiPosition = bookUi.transform.position;
        }

        OnRoomChanged?.Invoke();
        IndicatorUpdate(mapData.startPosition.x, mapData.startPosition.y);
    }

    private void Update()
    {
        HandleTouchInput();
        _isCurrentlyOpen = bookUi.transform.position.y > _midpoint;
        if (_isCurrentlyOpen && !buttonClose.activeSelf)
        {
            buttonClose.SetActive(true);
            if (tutoPanel != null)
            {
                if (_isTutoOpen == false)
                {
                    tutoPanel.SetActive(true);
                    _isTutoOpen = true;
                }
            }
                
        }
        else if(!_isCurrentlyOpen && buttonClose.activeSelf)
            buttonClose.SetActive(false);
        
        if (!_isDragging)
        {
            transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * snapSpeed);
            if (bookUi != null)
            {
                bookUi.transform.position = Vector3.Lerp(bookUi.transform.position, _targetUiPosition, Time.deltaTime * snapSpeed);
            }
        }
    }

    private void HandleTouchInput()
    {
        if (DraggableItem.IsDraggingAnyItem || !_canDrag)
        {
            _isDragging = false;
            return;
        }

        Pointer currentPointer = Pointer.current;
        if (currentPointer == null) return;

        if (Vector2.Distance(transform.position, _targetPosition) > positionAccurancyThreshold && !_isDragging) return;

        if (currentPointer.press.wasPressedThisFrame)
        {
            if (IsPointerOverItem() || (_isCurrentlyOpen && IsPointerOverBook()))
                return;

            _isDragging = true;
            _currentDragDirection = DragDirection.None;

            _touchStartScreenPos = currentPointer.position.ReadValue();
            _lastScreenPos = _touchStartScreenPos;
            _startCamPos = transform.position;
            _startGridX = Mathf.RoundToInt(_startCamPos.x / pageSize.x);
            _startGridY = Mathf.RoundToInt(_startCamPos.y / pageSize.y);

            bool canGoLeft = !mapData.GetRoom(_startGridX - 1, _startGridY).IsEmpty;
            bool canGoRight = !mapData.GetRoom(_startGridX + 1, _startGridY).IsEmpty;

            _minDragX = canGoLeft ? _startCamPos.x - pageSize.x : _startCamPos.x;
            _maxDragX = canGoRight ? _startCamPos.x + pageSize.x : _startCamPos.x;

            if (bookUi != null)
            {
                _startBookPos = bookUi.transform.position;
            }
        }

        if (currentPointer.press.isPressed && _isDragging)
        {
            Vector2 currentScreenPos = currentPointer.position.ReadValue();
            Vector2 deltaPixels = currentScreenPos - _touchStartScreenPos;

            if (_currentDragDirection == DragDirection.None)
            {
                if (!_isCurrentlyOpen && Mathf.Abs(deltaPixels.x) > dragThresholdPixels)
                {
                    _currentDragDirection = DragDirection.Horizontal;
                }
                else if (Mathf.Abs(deltaPixels.y) > dragThresholdPixels)
                {
                    _currentDragDirection = DragDirection.Vertical;
                }
            }

            float unitsPerPixel = (_cam.orthographicSize * 2f) / Screen.height;
            if (_currentDragDirection == DragDirection.Horizontal)
            {
                float deltaXWorld = deltaPixels.x * unitsPerPixel;
                float desiredX = Mathf.Clamp(_startCamPos.x - deltaXWorld, _minDragX, _maxDragX);
                transform.position = new Vector3(desiredX, _startCamPos.y, _startCamPos.z);
            }
            else if (_currentDragDirection == DragDirection.Vertical)
            {
                float deltaYWorld = deltaPixels.y * unitsPerPixel * bookMultiplier;
                if (bookUi != null)
                {
                    bookUi.transform.position = _startBookPos + new Vector3(0, deltaYWorld, 0);
                    bookUi.transform.position = new Vector3(bookUi.transform.position.x, 
                        Mathf.Clamp(bookUi.transform.position.y, minMaxBookHeight.x, minMaxBookHeight.y),
                        bookUi.transform.position.z);
                }
            }

            _touchVelocity = (currentScreenPos - _lastScreenPos) / Time.deltaTime;
            _lastScreenPos = currentScreenPos;
        }

        if (currentPointer.press.wasReleasedThisFrame && _isDragging)
        {
            _isDragging = false;
            SnapToSingleAxis();
            _currentDragDirection = DragDirection.None;
        }
    }

    private bool IsPointerOverItem()
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Pointer.current.position.ReadValue()
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            if (result.gameObject.GetComponentInParent<DraggableItem>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private void SnapToSingleAxis()
    {
        int startX = Mathf.RoundToInt(_startCamPos.x / pageSize.x);
        int startY = Mathf.RoundToInt(_startCamPos.y / pageSize.y);

        int targetX = startX;
        float targetY = bookUi != null ? bookUi.transform.position.y : 0f;

        float deltaX = transform.position.x - _startCamPos.x;

        if (_currentDragDirection == DragDirection.Horizontal)
        {
            if (Mathf.Abs(_touchVelocity.x) > velocityThreshold)
            {
                targetX += _touchVelocity.x < 0 ? 1 : -1;
            }
            else if (Mathf.Abs(deltaX) > pageSize.x * 0.35f)
            {
                targetX += deltaX > 0 ? 1 : -1;
            }

            if (mapData.GetRoom(targetX, startY).IsEmpty)
            {
                _targetPosition = new Vector3(startX * pageSize.x, startY * pageSize.y, transform.position.z);
                return;
            }
            
            _targetPosition = new Vector3(targetX * pageSize.x, startY * pageSize.y, transform.position.z);
        }
        else if (_currentDragDirection == DragDirection.Vertical && bookUi != null)
        {
            float midpoint = (minMaxBookHeight.x + minMaxBookHeight.y) * 0.5f;

            if (Mathf.Abs(_touchVelocity.y) > velocityThreshold)
            {
                targetY = _touchVelocity.y > 0 ? minMaxBookHeight.y : minMaxBookHeight.x;
            }
            else
            {
                targetY = bookUi.transform.position.y > midpoint ? minMaxBookHeight.y : minMaxBookHeight.x;
            }

            _targetUiPosition = new Vector3(bookUi.transform.position.x, targetY, bookUi.transform.position.z);
        }

        _targetPosition = new Vector3(targetX * pageSize.x, startY * pageSize.y, transform.position.z);

        //Temporaire pour le tuto bricolé GD
        if(_targetPosition == posToTrigger && tutoPassed == false)
        {
            OnCameraMove.Invoke();
            tutoPassed = true;
        }
        OnRoomChanged?.Invoke();
        IndicatorUpdate(targetX, startY);
    }

    private void IndicatorUpdate(int x, int y)
    {
        bool hasLeftRoom = mapData.GetRoom(x - 1, y).type != RoomType.Empty;
        bool hasRightRoom = mapData.GetRoom(x + 1, y).type != RoomType.Empty;

        leftIndicator.DOFade(hasLeftRoom ? 1f : 0f, fadeIndicatorTime);
        rightIndicator.DOFade(hasRightRoom ? 1f : 0f, fadeIndicatorTime);
    }

    public void ChangeWorld()
    {
        Vector3 newPos= _lastWorldChangedPosition;
        _lastWorldChangedPosition = transform.position;
        _targetPosition = newPos;
        transform.position = newPos;
        _lastScreenPos = newPos;
        _startCamPos = newPos;
        _isInOverWorld = !_isInOverWorld;
        int gridX = Mathf.RoundToInt(_targetPosition.x / pageSize.x);
        int gridY = Mathf.RoundToInt(_targetPosition.y / pageSize.y);
        OnRoomChanged?.Invoke();
        IndicatorUpdate(gridX, gridY);
    }

    public void ChangeCanDragState(int newState)
    {
        _canDrag = newState != 0;
    }
    
    public void ToggleBookUi()
    {
        if (bookUi == null) return;
        float targetY = _isCurrentlyOpen ? minMaxBookHeight.x : minMaxBookHeight.y;
        _targetUiPosition = new Vector3(bookUi.transform.position.x, targetY, bookUi.transform.position.z);
    }

    public void ForceCloseUi()
    {
        if (bookUi == null) return;
        float targetY =  minMaxBookHeight.x;
        _targetUiPosition = new Vector3(bookUi.transform.position.x, targetY, bookUi.transform.position.z);
    }

    public void UnlockNPCField(int index)
    {
        index = Mathf.Clamp(index, 0, npcFields.Length - 1);
        if (!npcFields[index].activeSelf)
        {
            npcFields[index].SetActive(true);
            minMaxBookHeight.y += fieldHeight;
        }
        
        foreach (GameObject elem in npcFields)
            if (!elem.activeSelf)
                return;
        
        otherFieldIndicator.SetActive(false);
    }
    private bool IsPointerOverBook()
    {
        if (bookUi == null || EventSystem.current == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Pointer.current.position.ReadValue()
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        return results.Count > 0 && results[0].gameObject.transform.IsChildOf(bookUi.transform);
    }

    public RoomData GetActualRoom()
    {
        int gridX = Mathf.RoundToInt(_targetPosition.x / pageSize.x);
        int gridY = Mathf.RoundToInt(_targetPosition.y / pageSize.y);
        return mapData.GetRoom(gridX, gridY);
    }
}