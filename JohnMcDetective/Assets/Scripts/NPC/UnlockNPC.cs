using UnityEngine;

public class UnlockNPC : MonoBehaviour
{
    public void AddNPC(int index)
    {
        Camera.main.GetComponent<ScrollView>().UnlockNPCField(index);
    }
}
