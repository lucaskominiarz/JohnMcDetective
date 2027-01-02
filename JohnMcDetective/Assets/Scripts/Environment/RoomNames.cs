using System;
using TMPro;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;

public class RoomNames : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private ScrollView scrollViewReference;
    [SerializeField] private Animator animator;

    private void OnEnable()
    {
        scrollViewReference.OnRoomChanged += ChangeRoom;
    }

    private void OnDisable()
    {
        scrollViewReference.OnRoomChanged -= ChangeRoom;
    }

    private void ChangeRoom()
    {
        text.text = scrollViewReference.GetActualRoom().roomName;
        PlayAnim();
    }

    void PlayAnim() // remplir ici
    {
        
    }
}
