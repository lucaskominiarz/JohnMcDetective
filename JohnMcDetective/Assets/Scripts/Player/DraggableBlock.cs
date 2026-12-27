using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableBlock : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public bool useStatement = false;

    [ShowIf("useStatement")] [SerializeField] private Statement statement;
    [ShowIf("useStatement")] [TextArea] [SerializeField] private string statementText;
    [ShowIf("useStatement")] [SerializeField] private Sprite statementSprite;
    [ShowIf("useStatement")] [SerializeField] private bool updateOnHover = true;
    [ShowIf("useStatement")] [SerializeField] private bool updateOnPress = true;

    [Header("Drag & Drop Settings")]
    public bool isInfiniteSpawner = false;
    public bool destroyWhenDroppedInVoid = false;
    public string lineTag = "Untagged";
    public int maxBlocPerLines = 1;

    [Header("Role & Suspicion Link")]
    public bool canSpawnInnocentInSuspicion = false;
    [ShowIf("canSpawnInnocentInSuspicion")] [SerializeField] private GameObject innocentBlockPrefab;
    public bool isLockedInnocent = false;

    public bool CanSpawnInnocent => canSpawnInnocentInSuspicion;
    public GameObject InnocentPrefab => innocentBlockPrefab;

    private static readonly HashSet<GameObject> ProtectedObjects = new HashSet<GameObject>();

    private readonly Dictionary<Transform, (Transform parent, Vector3 position, Vector3 scale)> _children = new Dictionary<Transform, (Transform, Vector3, Vector3)>();

    private RectTransform _rectTransform;
    private Canvas _canvas;
    private CanvasGroup _canvasGroup;

    private Transform _initialParent;
    private Vector2 _initialAnchoredPosition;
    private int _initialSiblingIndex;
    private ScrollView _cameraScrollView;

    private DraggableBlock _spawnerOwner;
    private GameObject _activeSpawnedInstance;
    private bool _isDraggedCopy = false;
    private bool _spawnedFromInfinite = false;

    private void Awake()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform)
                _children[child] = (child.parent, child.localPosition, child.localScale);
        }

        _rectTransform = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_cameraScrollView == null && Camera.main != null)
            _cameraScrollView = Camera.main.GetComponent<ScrollView>();
        if (_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (innocentBlockPrefab != null && innocentBlockPrefab.scene.IsValid())
            ProtectedObjects.Add(innocentBlockPrefab);

        if (isLockedInnocent)
            ApplyLockedInnocentState();
    }

    private void Start()
    {
        SaveOriginalPosition();
    }

    private void OnDestroy()
    {
        if (_isDraggedCopy && _spawnerOwner != null)
            _spawnerOwner.NotifyInstanceDestroyed(gameObject);

        if (!isLockedInnocent && transform.parent != null)
        {
            CharacterLine line = transform.parent.GetComponentInParent<CharacterLine>();
            if (line != null) line.MarkDirty();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isLockedInnocent) return;
        if (useStatement && updateOnHover)
            TryUpdateStatement();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isLockedInnocent) return;
        if (useStatement && updateOnPress)
            TryUpdateStatement();
    }

    private void TryUpdateStatement()
    {
        if (!useStatement || statement == null) return;
        statement.ChangeStatement(statementText, statementSprite);
    }

    public void SaveOriginalPosition()
    {
        _initialParent = transform.parent;
        _initialAnchoredPosition = _rectTransform.anchoredPosition;
        _initialSiblingIndex = transform.GetSiblingIndex();
    }

    public void RestoreChildren()
    {
        foreach (var pair in _children)
        {
            Transform child = pair.Key;
            var original = pair.Value;
            if (child == null || original.parent == null || child.parent == original.parent) continue;

            child.SetParent(original.parent, false);
            child.localPosition = original.position;
            child.localScale = original.scale;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isLockedInnocent) return;

        RestoreChildren();
        TryUpdateStatement();

        if (isInfiniteSpawner)
        {
            GameObject clone = Instantiate(gameObject, transform.parent);
            clone.transform.SetSiblingIndex(transform.GetSiblingIndex());

            DraggableBlock cloneScript = clone.GetComponent<DraggableBlock>();
            CopySettingsTo(cloneScript);
            cloneScript.isInfiniteSpawner = true;
            cloneScript.destroyWhenDroppedInVoid = false;
            cloneScript._spawnedFromInfinite = false;
            cloneScript.SaveOriginalPosition();

            isInfiniteSpawner = false;
            destroyWhenDroppedInVoid = true;
            _spawnedFromInfinite = true;
        }
        else if (!_isDraggedCopy && !_spawnedFromInfinite)
        {
            if (_activeSpawnedInstance != null) return;

            GameObject clone = Instantiate(gameObject, transform.parent);
            clone.transform.SetSiblingIndex(transform.GetSiblingIndex());

            DraggableBlock cloneScript = clone.GetComponent<DraggableBlock>();
            CopySettingsTo(cloneScript);
            cloneScript.isInfiniteSpawner = false;
            cloneScript.destroyWhenDroppedInVoid = destroyWhenDroppedInVoid;
            cloneScript._spawnedFromInfinite = false;
            cloneScript._spawnerOwner = this;
            cloneScript._isDraggedCopy = true;
            cloneScript.SaveOriginalPosition();

            _activeSpawnedInstance = clone;
            SetPlaceholderActive(false);

            eventData.pointerDrag = clone;
            cloneScript.OnBeginDrag(eventData);
            return;
        }

        Transform previousParent = transform.parent;

        transform.SetParent(_canvas.transform, true);
        transform.SetAsLastSibling();

        _canvasGroup.blocksRaycasts = false;
        UpdateMousePosition(eventData);

        RefreshLineOf(previousParent);
    }

    private void CopySettingsTo(DraggableBlock target)
    {
        if (target == null) return;
        target.useStatement = useStatement;
        target.statement = statement;
        target.statementText = statementText;
        target.statementSprite = statementSprite;
        target.updateOnHover = updateOnHover;
        target.updateOnPress = updateOnPress;
        target.lineTag = lineTag;
        target.maxBlocPerLines = maxBlocPerLines;
        target.canSpawnInnocentInSuspicion = canSpawnInnocentInSuspicion;
        target.innocentBlockPrefab = innocentBlockPrefab;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isLockedInnocent) return;

        UpdateMousePosition(eventData);
        if (_cameraScrollView != null)
            _cameraScrollView.ChangeCanDragState(0);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isLockedInnocent) return;

        _canvasGroup.blocksRaycasts = true;
        if (_cameraScrollView != null)
            _cameraScrollView.ChangeCanDragState(1);

        Transform targetLine = FindTargetLineUnderPointer(eventData);

        if (targetLine == null || IsPanelFullOfLockedBlocks(targetLine))
        {
            RejectDrop();
            return;
        }

        RemoveExistingBlocksImmediate(targetLine, gameObject);

        bool hasLayout = targetLine.GetComponent<LayoutGroup>() != null;
        transform.SetParent(targetLine, !hasLayout);
        transform.SetAsLastSibling();
        _rectTransform.localScale = Vector3.one;

        if (hasLayout)
        {
            _rectTransform.anchoredPosition = Vector2.zero;
            LayoutRebuilder.ForceRebuildLayoutImmediate(targetLine as RectTransform);
        }

        RefreshLineOf(targetLine);

        SaveOriginalPosition();
    }

    private void RejectDrop()
    {
        if (destroyWhenDroppedInVoid)
            DestroyBlockImmediate(gameObject);
        else
            ReturnToInitialPosition();
    }

    private static void RefreshLineOf(Transform panel)
    {
        if (panel == null) return;
        CharacterLine line = panel.GetComponentInParent<CharacterLine>();
        if (line != null) line.Refresh();
    }

    private bool HasValidTag(Transform target, string tagToCheck)
    {
        if (target == null || string.IsNullOrEmpty(tagToCheck) || tagToCheck == "Untagged")
            return false;

        try
        {
            return target.CompareTag(tagToCheck);
        }
        catch (UnityException)
        {
            return false;
        }
    }

    private int CountLockedBlocks(Transform panel)
    {
        int count = 0;
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);
            if (!child.gameObject.activeSelf) continue;

            DraggableBlock block = child.GetComponent<DraggableBlock>();
            if (block != null && block.isLockedInnocent && block != this)
                count++;
        }
        return count;
    }

    private bool IsPanelFullOfLockedBlocks(Transform panel)
    {
        return CountLockedBlocks(panel) >= Mathf.Max(1, maxBlocPerLines);
    }

    private void RemoveExistingBlocksImmediate(Transform lineTransform, GameObject keepObject)
    {
        List<GameObject> removableBlocks = new List<GameObject>();
        int lockedCount = 0;

        for (int i = 0; i < lineTransform.childCount; i++)
        {
            GameObject childObj = lineTransform.GetChild(i).gameObject;
            if (childObj == keepObject) continue;
            if (!childObj.activeSelf) continue;

            DraggableBlock block = childObj.GetComponent<DraggableBlock>();
            if (block == null) continue;

            if (block.isLockedInnocent)
            {
                lockedCount++;
                continue;
            }

            removableBlocks.Add(childObj);
        }

        int allowedRemovable = Mathf.Max(0, maxBlocPerLines - 1 - lockedCount);
        int removeCount = Mathf.Max(0, removableBlocks.Count - allowedRemovable);

        for (int i = 0; i < removeCount; i++)
            DestroyBlockImmediate(removableBlocks[i]);
    }

    public static void DestroyBlockImmediate(GameObject obj)
    {
        if (obj == null) return;

        DraggableBlock block = obj.GetComponent<DraggableBlock>();
        if (block != null) block.RestoreChildren();

        obj.SetActive(false);
        if (ProtectedObjects.Contains(obj)) return;

        obj.transform.SetParent(null);
        Destroy(obj);
    }

    public static GameObject SpawnLockedInnocent(GameObject prefab, Transform panel)
    {
        if (prefab == null || panel == null) return null;

        GameObject obj = Instantiate(prefab, panel);
        obj.SetActive(true);
        obj.transform.localScale = Vector3.one;

        RectTransform rt = obj.transform as RectTransform;
        if (rt != null)
        {
            if (rt.anchorMin == rt.anchorMax)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
            }
            rt.anchoredPosition = Vector2.zero;
        }

        DraggableBlock block = obj.GetComponent<DraggableBlock>();
        if (block == null)
            block = obj.AddComponent<DraggableBlock>();

        block.isLockedInnocent = true;
        block.isInfiniteSpawner = false;
        block.destroyWhenDroppedInVoid = false;
        block.canSpawnInnocentInSuspicion = false;
        block.ApplyLockedInnocentState();

        return obj;
    }

    private void ApplyLockedInnocentState()
    {
        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
    }

    private Transform FindTargetLineUnderPointer(PointerEventData eventData)
    {
        if (EventSystem.current == null || string.IsNullOrEmpty(lineTag))
            return null;

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            Transform current = result.gameObject.transform;
            if (current == transform || current.IsChildOf(transform))
                continue;

            while (current != null)
            {
                if (HasValidTag(current, lineTag))
                    return current;
                current = current.parent;
            }
        }

        return null;
    }

    private void SetPlaceholderActive(bool active)
    {
        _canvasGroup.interactable = active;
        _canvasGroup.blocksRaycasts = active;
        _canvasGroup.alpha = active ? 1f : 0.35f;
    }

    public void NotifyInstanceDestroyed(GameObject destroyedInstance)
    {
        if (_activeSpawnedInstance == destroyedInstance)
        {
            _activeSpawnedInstance = null;
            SetPlaceholderActive(true);
        }
    }

    public void ReturnToInitialPosition()
    {
        transform.SetParent(_initialParent);
        transform.SetSiblingIndex(_initialSiblingIndex);
        _rectTransform.localScale = Vector3.one;

        if (_initialParent != null && _initialParent.GetComponent<LayoutGroup>() != null)
        {
            _rectTransform.anchoredPosition = Vector2.zero;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_initialParent as RectTransform);
        }
        else
        {
            _rectTransform.anchoredPosition = _initialAnchoredPosition;
        }

        RefreshLineOf(_initialParent);
    }

    private void UpdateMousePosition(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            _canvas.transform as RectTransform,
            eventData.position,
            _canvas.worldCamera,
            out Vector3 globalMousePos
        );
        _rectTransform.position = globalMousePos;
    }
}