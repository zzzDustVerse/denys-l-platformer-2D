
using UnityEngine;

public class tyn : MonoBehaviour
{
    private bool ruch = true;
    public float odleglosc = 0f;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift)) 
        {
            ruch = !ruch;
        }

        if (ruch)
        {
            Vector3 mousePosition = Input.mousePosition;
            mousePosition.z = odleglosc;

            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(mousePosition);

            transform.position = worldPosition;
        }
    }
}
