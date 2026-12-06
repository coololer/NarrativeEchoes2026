using UnityEngine;

public class HideSelf : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void OnEnable()
    {
        Invoke("Hideself", 2);
    }
    void Hideself()
    {
        this.gameObject.SetActive(false);
    }
}
