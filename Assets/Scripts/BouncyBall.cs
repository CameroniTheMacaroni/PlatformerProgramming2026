using System.Collections;
using UnityEngine;

public class BouncyBall : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(destroyBall());//destroy after a few seconds
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    IEnumerator destroyBall()
    {
        yield return new WaitForSeconds(3f);
        Destroy(this.gameObject);
    }
}
