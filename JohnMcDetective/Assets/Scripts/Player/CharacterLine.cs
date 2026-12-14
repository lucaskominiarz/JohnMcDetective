using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CharacterLine : MonoBehaviour
{
    [SerializeField] private Transform rolePanel;
    [SerializeField] private Transform suspicionPanel;

    public Transform RolePanel => rolePanel;
    public Transform SuspicionPanel => suspicionPanel;

    private bool _dirty;
    private GameObject _lastPrefab;

    public bool ContainsRolePanel(Transform candidate)
    {
        if (candidate == null) return false;
        if (rolePanel != null)
            return candidate == rolePanel || candidate.IsChildOf(rolePanel);
        return candidate == transform || candidate.IsChildOf(transform);
    }

    public void MarkDirty()
    {
        _dirty = true;
    }

    private void LateUpdate()
    {
        if (_dirty) Refresh();
    }

    public void Refresh()
    {
        _dirty = false;

        if (suspicionPanel == null)
        {
            Debug.LogWarning($"[CharacterLine] '{name}' : suspicionPanel non assigné.", this);
            return;
        }

        bool needInnocent = false;
        GameObject prefab = null;

        foreach (DraggableBlock block in GetComponentsInChildren<DraggableBlock>(false))
        {
            if (block.isLockedInnocent || !block.CanSpawnInnocent) continue;
            if (block.transform.IsChildOf(suspicionPanel)) continue;

            needInnocent = true;
            if (prefab == null) prefab = block.InnocentPrefab;
        }

        if (prefab == null) prefab = _lastPrefab;
        if (prefab != null) _lastPrefab = prefab;

        Debug.Log($"[CharacterLine] '{name}' besoin innocent = {needInnocent}, prefab = {(prefab != null ? prefab.name : "aucun")}", this);

        if (needInnocent && prefab == null)
        {
            Debug.LogWarning($"[CharacterLine] '{name}' : un rôle demande un innocent mais aucun innocentBlockPrefab valide n'est disponible.", this);
            return;
        }

        List<GameObject> toRemove = new List<GameObject>();
        for (int i = 0; i < suspicionPanel.childCount; i++)
        {
            Transform child = suspicionPanel.GetChild(i);
            if (!child.gameObject.activeSelf) continue;

            DraggableBlock block = child.GetComponent<DraggableBlock>();
            if (block == null) continue;

            if (needInnocent || block.isLockedInnocent)
                toRemove.Add(child.gameObject);
        }

        foreach (GameObject obj in toRemove)
            DraggableBlock.DestroyBlockImmediate(obj);

        if (needInnocent)
        {
            GameObject spawned = DraggableBlock.SpawnLockedInnocent(prefab, suspicionPanel);
            if (spawned == null)
                Debug.LogWarning($"[CharacterLine] '{name}' : l'innocent n'a pas pu être créé.", this);
        }

        RectTransform root = transform as RectTransform;
        if (root != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }
}