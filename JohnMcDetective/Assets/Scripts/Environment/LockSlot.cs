using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LockSlot : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image background;
    [SerializeField] private RectTransform[] staticElements;
    [SerializeField] private float duration = 0.3f;
    [SerializeField, Range(0.05f, 1f)] private float distance = 0.5f;

    private class Ghost
    {
        public RectTransform Rect;
        public CanvasGroup Group;
    }

    private readonly List<int[]> _staticPaths = new List<int[]>();
    private CanvasGroup _contentGroup;
    private float _contentAlpha = 1f;
    private RectTransform _viewport;
    private Coroutine _routine;
    private Ghost _outgoing;
    private Ghost _incoming;
    private bool _ready;

    private void Awake()
    {
        Init();
    }

    private void OnDisable()
    {
        if (_ready)
        {
            Finish();
        }
    }

    private void Init()
    {
        if (_ready) return;

        if (!content.TryGetComponent(out _contentGroup))
        {
            _contentGroup = content.gameObject.AddComponent<CanvasGroup>();
        }

        _contentAlpha = _contentGroup.alpha;

        if (staticElements != null)
        {
            foreach (RectTransform element in staticElements)
            {
                if (element == null) continue;

                int[] path = GetPath(element);
                if (path == null) continue;

                _staticPaths.Add(path);

                if (!element.TryGetComponent(out CanvasGroup elementGroup))
                {
                    elementGroup = element.gameObject.AddComponent<CanvasGroup>();
                }

                elementGroup.ignoreParentGroups = true;
            }
        }

        _ready = true;
    }

    private int[] GetPath(Transform target)
    {
        List<int> path = new List<int>();
        Transform current = target;

        while (current != null && current != content)
        {
            path.Add(current.GetSiblingIndex());
            current = current.parent;
        }

        if (current == null || path.Count == 0) return null;

        path.Reverse();
        return path.ToArray();
    }

    public void Show(string value, Sprite sprite, int direction)
    {
        Init();
        Finish();

        if (direction == 0 || !isActiveAndEnabled)
        {
            Apply(value, sprite);
            return;
        }

        CreateViewport();
        _outgoing = CreateGhost();
        Apply(value, sprite);
        _incoming = CreateGhost();
        _contentGroup.alpha = 0f;
        _routine = StartCoroutine(Slide(direction));
    }

    private void Apply(string value, Sprite sprite)
    {
        label.text = value;

        if (background != null && sprite != null)
        {
            background.sprite = sprite;
        }
    }

    private void CreateViewport()
    {
        GameObject viewportObject = new GameObject("LockViewport", typeof(RectTransform), typeof(LayoutElement));
        viewportObject.layer = content.gameObject.layer;
        viewportObject.GetComponent<LayoutElement>().ignoreLayout = true;

        _viewport = (RectTransform)viewportObject.transform;
        _viewport.SetParent(content.parent, false);
        _viewport.anchorMin = content.anchorMin;
        _viewport.anchorMax = content.anchorMax;
        _viewport.pivot = content.pivot;
        _viewport.sizeDelta = content.sizeDelta;
        _viewport.anchoredPosition = content.anchoredPosition;
        _viewport.localScale = content.localScale;
        _viewport.SetSiblingIndex(content.GetSiblingIndex());
    }

    private Ghost CreateGhost()
    {
        GameObject instance = Instantiate(content.gameObject, _viewport, false);

        foreach (LockSlot slot in instance.GetComponentsInChildren<LockSlot>(true))
        {
            slot.enabled = false;
        }

        foreach (ContentSizeFitter fitter in instance.GetComponents<ContentSizeFitter>())
        {
            fitter.enabled = false;
        }

        if (!instance.TryGetComponent(out CanvasGroup group))
        {
            group = instance.AddComponent<CanvasGroup>();
        }

        group.alpha = _contentAlpha;

        foreach (int[] path in _staticPaths)
        {
            Transform current = instance.transform;
            bool valid = true;

            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] >= current.childCount)
                {
                    valid = false;
                    break;
                }

                current = current.GetChild(path[i]);
            }

            if (valid)
            {
                current.gameObject.SetActive(false);
            }
        }

        RectTransform rect = (RectTransform)instance.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = content.pivot;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchoredPosition = Vector2.zero;

        return new Ghost
        {
            Rect = rect,
            Group = group
        };
    }

    private IEnumerator Slide(int direction)
    {
        float shift = _viewport.rect.width * distance * direction;
        float length = Mathf.Max(duration, 0.01f);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / length;
            float p = Mathf.Clamp01(t);
            float k = 1f - Mathf.Pow(1f - p, 3f);

            _outgoing.Rect.anchoredPosition = new Vector2(-shift * k, 0f);
            _incoming.Rect.anchoredPosition = new Vector2(shift * (1f - k), 0f);

            _outgoing.Group.alpha = _contentAlpha * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.7f, p)));
            _incoming.Group.alpha = _contentAlpha * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, p));

            yield return null;
        }

        _routine = null;
        Finish();
    }

    private void Finish()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        if (_viewport != null)
        {
            Destroy(_viewport.gameObject);
            _viewport = null;
        }

        _outgoing = null;
        _incoming = null;

        if (_contentGroup != null)
        {
            _contentGroup.alpha = _contentAlpha;
        }
    }
}