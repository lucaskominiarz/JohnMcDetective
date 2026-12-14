using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LockSlot : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image background;
    [SerializeField] private float duration = 0.3f;

    private class Ghost
    {
        public RectTransform Rect;
        public CanvasGroup Group;
        public Vector2 BasePosition;
    }

    private RectTransform _root;
    private RectMask2D _mask;
    private CanvasGroup _contentGroup;
    private float _contentAlpha = 1f;
    private float _shift;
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

        _root = (RectTransform)transform;

        if (!content.TryGetComponent(out _contentGroup))
        {
            _contentGroup = content.gameObject.AddComponent<CanvasGroup>();
        }

        _contentAlpha = _contentGroup.alpha;

        if (!TryGetComponent(out _mask))
        {
            _mask = gameObject.AddComponent<RectMask2D>();
        }

        _ready = true;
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

        _outgoing = CreateGhost();
        Apply(value, sprite);
        Canvas.ForceUpdateCanvases();
        FitMask();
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

    private void FitMask()
    {
        Rect rect = _root.rect;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_root, content);

        _mask.padding = new Vector4(
            bounds.min.x - rect.xMin,
            bounds.min.y - rect.yMin,
            rect.xMax - bounds.max.x,
            rect.yMax - bounds.max.y);

        _shift = bounds.size.x;
    }

    private Ghost CreateGhost()
    {
        GameObject instance = Instantiate(content.gameObject, content.parent, false);

        if (!instance.TryGetComponent(out LayoutElement element))
        {
            element = instance.AddComponent<LayoutElement>();
        }

        element.ignoreLayout = true;

        if (!instance.TryGetComponent(out CanvasGroup group))
        {
            group = instance.AddComponent<CanvasGroup>();
        }

        group.alpha = _contentAlpha;

        RectTransform rect = (RectTransform)instance.transform;
        rect.anchorMin = content.anchorMin;
        rect.anchorMax = content.anchorMax;
        rect.pivot = content.pivot;
        rect.sizeDelta = content.sizeDelta;
        rect.anchoredPosition = content.anchoredPosition;
        rect.SetSiblingIndex(content.GetSiblingIndex() + 1);

        return new Ghost
        {
            Rect = rect,
            Group = group,
            BasePosition = content.anchoredPosition
        };
    }

    private IEnumerator Slide(int direction)
    {
        float shift = _shift * direction;
        float length = Mathf.Max(duration, 0.01f);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / length;
            float p = Mathf.Clamp01(t);
            float k = 1f - Mathf.Pow(1f - p, 3f);

            _outgoing.Rect.anchoredPosition = _outgoing.BasePosition - Vector2.right * (shift * k);
            _incoming.Rect.anchoredPosition = _incoming.BasePosition + Vector2.right * (shift * (1f - k));

            _outgoing.Group.alpha = _contentAlpha * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.6f, p)));
            _incoming.Group.alpha = _contentAlpha * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.9f, p));

            yield return null;
        }

        _routine = null;
        Finish();
    }

    private void DestroyGhost(ref Ghost ghost)
    {
        if (ghost != null)
        {
            if (ghost.Rect != null)
            {
                Destroy(ghost.Rect.gameObject);
            }

            ghost = null;
        }
    }

    private void Finish()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        DestroyGhost(ref _outgoing);
        DestroyGhost(ref _incoming);

        if (_contentGroup != null)
        {
            _contentGroup.alpha = _contentAlpha;
        }

        if (_mask != null)
        {
            _mask.padding = Vector4.zero;
        }
    }
}