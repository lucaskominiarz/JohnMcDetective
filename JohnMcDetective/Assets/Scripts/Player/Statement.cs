using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Statement : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private TMP_Text text;
    

    public void ChangeStatement(string newText, Sprite sprite)
    {
        if (image != null)
        {
            if (!image.enabled)
                image.enabled = true;

            image.sprite = sprite;
        }

        if (text != null)
        {
            text.text = newText;
        }
    }
}