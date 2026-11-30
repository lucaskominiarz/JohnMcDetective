using UnityEngine;

public class AddXp : MonoBehaviour
{
    public void AddXpValue(int value)
    {
        PlayerPrefs.SetInt("XP", PlayerPrefs.GetInt("XP")+ value);
    }
}
