using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class tyn : MonoBehaviour
{
    public GameObject gb;

    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.position = (Camera.main.ScreenToWorldPoint(Input.mousePosition));
        
    }
}
