using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ArrowAnimations : MonoBehaviour
{
    [SerializeField] private float tweenDuration = 0.3f;
    [SerializeField] private Image image;

    public void PlayAnim()
    {
        image.DOFade(0f,tweenDuration).OnComplete(() => { image.DOFade(1f, tweenDuration);});
    }

    
}
