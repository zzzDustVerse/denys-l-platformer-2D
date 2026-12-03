
using UnityEngine;

public class karminartur : MonoBehaviour
{
    public float power = 0f;
    public float maxpower = 50f;
    public float chargeSpeed = 30f;
    public float rotation = 5f;
    public Gradient gradient;
    public GameObject prefab;
    public Transform point;
    public SpriteRenderer spr;
    void Update()
    {
        if (Input.GetKey(KeyCode.I))
        {
            power += chargeSpeed * Time.deltaTime;
            power = Mathf.Clamp(power, 0, maxpower);
        }

        if (Input.GetKeyUp(KeyCode.I))
        {
            GameObject spawned = Instantiate(prefab, point.position, point.rotation);

            Rigidbody2D rb = spawned.GetComponent<Rigidbody2D>();

            rb.AddForce(point.up * power, ForceMode2D.Impulse);
            rb.AddTorque(rotation, ForceMode2D.Impulse);

            power = 0f;
        }
        spr.color = gradient.Evaluate(power / maxpower);
    }
}
