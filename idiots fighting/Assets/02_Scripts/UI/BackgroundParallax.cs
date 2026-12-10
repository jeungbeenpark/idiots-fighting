using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class BackgroundParallax : MonoBehaviour
{
    Transform currentTransform;

    public Transform objectTransform;

    [Header("PROPERTIES")]
    public float movementMultiplier = 1;
    public float followspeed = 10f;

    public Transform leftBorder;
    public Transform rightBorder;
    public Transform origin;

    [Header("Y AXIS SETTINGS")]
    public bool alsoY = false;
    public float yMovementMultiplier = 1;
    public float groundLevel = -1.7f;
    
    [Header("DEBUG")]
    public Transform Target;
    public bool tempAlsoY = false;

    void Start()
    {
        Target = GameObject.FindGameObjectWithTag("Agent").transform;
        currentTransform = objectTransform.transform;

        tempAlsoY = alsoY;
    }

    void Update()
    {
        if (Target != null)
        {
            if (alsoY == false)
            {
                currentTransform.position = Vector3.Lerp(currentTransform.position, new Vector3(Target.position.x * movementMultiplier, currentTransform.position.y, currentTransform.position.z), Time.deltaTime * followspeed);
            }
            else
            {     
                if (Target.position.y <= groundLevel)
                {
                    currentTransform.position = Vector3.Lerp(currentTransform.position, new Vector3(Target.position.x * movementMultiplier, groundLevel, currentTransform.position.z), Time.deltaTime * followspeed);
                }
                else
                {
                    currentTransform.position = Vector3.Lerp(currentTransform.position, new Vector3(Target.position.x * movementMultiplier, groundLevel + Target.position.y * yMovementMultiplier, currentTransform.position.z), Time.deltaTime * followspeed);
                }
            }
        }

        if(currentTransform.position.x <= leftBorder.position.x)
        {
            transform.position = origin.position;
        }   

        if(currentTransform.position.x >= rightBorder.position.x)
        {
            transform.position = origin.position;
        }     
    }
}

