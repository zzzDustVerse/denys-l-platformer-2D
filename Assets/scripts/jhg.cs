using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class jhg : MonoBehaviour
{
    public Camera camera;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.F)) {
            camera.orthographicSize = 14;
            
        }
        else
        {
            camera.orthographicSize = 8;
            

        }
    }
}
