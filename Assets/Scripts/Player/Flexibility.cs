using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Flexibility : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        float squash = Mathf.Sin(Time.time * 5f) * 0.08f;
        transform.localScale = new Vector3(0.3f + squash, 0.3f - squash, 0.3f);
    }
}
