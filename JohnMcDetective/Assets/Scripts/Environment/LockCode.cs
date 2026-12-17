using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LockCode : MonoBehaviour
{
    public static event Action OnOpened;
    
    //Niko pour anim de sortie
    public Animator anim;
    [SerializeField] private ChangeWorldAnimLauncher changeWorldObject;
    [SerializeField] private TMP_Text[] texts;
    [SerializeField] private List<Sprite> backgrounds;
    [SerializeField] private List<NPCType> npcTypes;
    [SerializeField] private List<int> correctCounts;
    [SerializeField] private ScrollView scrollView;
    [SerializeField] private GameObject tutoPanel;
    [SerializeField] private GameObject lockGameObject;
    [SerializeField] private string spiritPrefix = "Esprit";
    [SerializeField] private Image[] fadeItem;
    
    private int[] _selectedIndices;
    private LockSlot[] _slots;
    private Dictionary<NPCType, int> _targetCombination = new Dictionary<NPCType, int>();
    private bool _isOpen;
    private bool _isAnimOpened;
    private Vector3 _lastOpenedPosition;
    

    private void Start()
    {
        _selectedIndices = new int[texts.Length];
        _slots = new LockSlot[texts.Length];

        for (int i = 0; i < texts.Length; i++)
        {
            _slots[i] = texts[i].GetComponentInParent<LockSlot>(true);
        }

        for (int i = 0; i < Mathf.Min(npcTypes.Count, correctCounts.Count); i++)
        {
            _targetCombination.TryAdd(npcTypes[i], correctCounts[i]);
        }
        
        UpdateDisplay();
        _isOpen = CheckCombination(false);
        if (gameObject.activeSelf)
        {
            _isAnimOpened = true;
        }
        
    }

    private bool CheckCombination(bool playAnim = true)
    {
        Dictionary<NPCType, int> currentCounts = new Dictionary<NPCType, int>();

        foreach (NPCType type in npcTypes)
        {
            currentCounts.TryAdd(type, 0);
        }

        for (int i = 0; i < _selectedIndices.Length; i++)
        {
            NPCType selectedType = npcTypes[_selectedIndices[i]];
            currentCounts[selectedType]++;
        }

        foreach (var kvp in _targetCombination)
        {
            if (currentCounts[kvp.Key] != kvp.Value)
            {
                if (playAnim)
                    anim.SetTrigger("BadCombination");
                return false;
            }
                
        }

        return true;
    }

    public void NextNpcType(int slotIndex)
    {
        ChangeSlot(slotIndex, 1);
    }

    public void PreviousNpcType(int slotIndex)
    {
        ChangeSlot(slotIndex, -1);
    }

    private void ChangeSlot(int slotIndex, int direction)
    {
        if (npcTypes == null || npcTypes.Count == 0 || slotIndex < 0 || slotIndex >= texts.Length) return;

        int count = npcTypes.Count;
        _selectedIndices[slotIndex] = (_selectedIndices[slotIndex] + direction % count + count) % count;

        UpdateSlot(slotIndex, direction);
    }

    private void UpdateDisplay()
    {
        for (int i = 0; i < texts.Length; i++)
        {
            UpdateSlot(i, 0);
        }
    }

    private void UpdateSlot(int slotIndex, int direction)
    {
        string value;
        int typeIndex = _selectedIndices[slotIndex];
        if (npcTypes[typeIndex] == NPCType.Humain)
            value = npcTypes[typeIndex].ToString();
        else
            value = spiritPrefix + " " + npcTypes[typeIndex].ToString();
        
        Sprite sprite = backgrounds != null && typeIndex < backgrounds.Count ? backgrounds[typeIndex] : null;

        if (_slots[slotIndex] != null)
        {
            _slots[slotIndex].Show(value, sprite, direction);
        }
        else
        {
            texts[slotIndex].text = value;
        }
    }

    private void OpenLock()
    {
        _isOpen = true;
        OnOpened?.Invoke();
        if (tutoPanel != null)
        {
            tutoPanel.SetActive(true);
        }
        anim.SetTrigger("ExitMenu");
        _isAnimOpened = false;
        scrollView.ChangeCanDragState(1);
        StartCoroutine(UnactiveUi());
    }

    IEnumerator UnactiveUi()
    {
        foreach (Image img in fadeItem)
        {
            img.DOFade(0f, anim.GetCurrentAnimatorClipInfo(0).Length);
        }
        yield return new WaitForSeconds(anim.GetCurrentAnimatorClipInfo(0).Length);
        lockGameObject.SetActive(false);
    }
    
    private bool TryOpen()
    {
        if (_isOpen)
        {
            changeWorldObject.ChangeWorld();
            return true;
        }
        return false;
    }

    public void CallTryOpen()
    {
        if (CheckCombination())
        {
            OpenLock();
        }
        TryOpen();
    }

    public void OpenUi()
    {
        if (TryOpen())
            return;
        //modif pour avoir l'anim de sortie
        if(!_isAnimOpened)
        {
            lockGameObject.SetActive(true);
            anim.SetTrigger("OpenMenu");
            _isAnimOpened = true;
            scrollView.ChangeCanDragState(0);
            foreach (Image img in fadeItem)
            {
                img.DOFade(1f, anim.GetCurrentAnimatorClipInfo(0).Length);
            }
        }
        else
        {
            anim.SetTrigger("ExitMenu");
            _isAnimOpened = false;
            scrollView.ChangeCanDragState(1);
            StartCoroutine(UnactiveUi());
        }
        
    }
    
}