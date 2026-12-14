using System;
using UnityEngine;
using UnityEngine.Events;

public class GameStartEvents : MonoBehaviour
{
    private static GameStartEvents Instance;
    [SerializeField] private UnityEvent startEvents;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        startEvents?.Invoke();
    }
}
