using UnityEngine;

public class settings : MonoBehaviour
{
    public AudioSource aud;
    public GameObject canva;

    void Start()
    {
        if (aud == null)
            aud = GetComponent<AudioSource>();
    }

    public void Click()
    {
        if (aud != null)
            aud.Play();

        if (canva != null)
            canva.SetActive(!canva.activeSelf);
    }
}