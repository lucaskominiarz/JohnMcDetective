using System;
using TMPro;
using UnityEngine;

public class XpText : MonoBehaviour
{
    [SerializeField] private string textBeforeXp = "XP : ";
    [SerializeField] private TMP_Text text;
    private void Awake()
    {
        text.text = textBeforeXp + PlayerPrefs.GetInt("XP");
    }
}
