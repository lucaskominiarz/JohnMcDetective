using System;
using System.Collections;
using UnityEngine;

public class ChangeWorldAnimLauncher : MonoBehaviour
{
    [SerializeField] private Animation changeWorldAnim;
    [SerializeField] private ScrollView scrollView;
    private float _changeWorldAnimDuration = 0f;
    private bool _animIsPlaying = false;

    private void Awake()
    {
        if (changeWorldAnim)
        {
            _changeWorldAnimDuration = changeWorldAnim[changeWorldAnim.clip.name].length;
        }
    }

    public void ChangeWorld()
    {
        StartCoroutine(ChangeWorldCoroutine());
    }
    private IEnumerator ChangeWorldCoroutine()
    {
        if (_animIsPlaying)
            yield break;
        _animIsPlaying = true;
        changeWorldAnim.gameObject.SetActive(true);
        AnimationState state = changeWorldAnim[changeWorldAnim.clip.name];
        state.speed = -1f;
        state.time = state.length;
        changeWorldAnim.Play();
        yield return new WaitForSeconds(_changeWorldAnimDuration);
        state.speed = 1f;
        state.time = 0f;
        changeWorldAnim.Play();
        scrollView.ChangeWorld();
        scrollView.ChangeCanDragState(1);
        yield return new WaitForSeconds(_changeWorldAnimDuration);
        changeWorldAnim.gameObject.SetActive(true);
        _animIsPlaying = false;
    }
}
