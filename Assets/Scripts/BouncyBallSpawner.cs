using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class BouncyBallSpawner : MonoBehaviour
{
    public GameObject bouncyBall;
    public GameObject spawnedBouncyBall;
    public Vector2 ballStartVelocity;
    public float power;
    public Rigidbody2D rb;
    public NewPlayerController controller;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.fKey.wasPressedThisFrame)//if input detected... 
        {
            spawnedBouncyBall = Instantiate(bouncyBall);//... spawn a bouncy ball

            //spawn the ball and give it initial velocity depending on what direction the player is facing
            if (controller.GetFacingDirection() == NewPlayerController.FacingDirection.left)
            {
                spawnedBouncyBall.transform.position = transform.position + (Vector3.left * 0.01f);
                spawnedBouncyBall.GetComponent<Rigidbody2D>().linearVelocityX = ballStartVelocity.x * -1;
                spawnedBouncyBall.GetComponent<Rigidbody2D>().linearVelocityY = ballStartVelocity.y;
            }
            else
            {
                spawnedBouncyBall.transform.position = transform.position;
                spawnedBouncyBall.GetComponent<Rigidbody2D>().linearVelocity = ballStartVelocity;

            }
        }
    }


}
