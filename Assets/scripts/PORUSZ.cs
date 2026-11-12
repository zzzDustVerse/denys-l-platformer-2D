
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PORUSZ : MonoBehaviour
{
    public float speed = 5f;
    public float movementx;
    public float movementy;

    void Update()
    {
        movementx = Input.GetAxisRaw("Horizontal");
        movementy = Input.GetAxisRaw("Vertical");

        Vector3 movement = new Vector3(movementx, movementy, 0f);

        transform.position += movement * speed * Time.deltaTime;
    }
}
