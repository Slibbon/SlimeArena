using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    public Camera m_Camera;

    public bool autoInit = true;

    [Header("Fixed Angle")]
    public bool fixedAngle = false;

    public float angle = 60f;

    private Quaternion originalRotation;

    void Awake()
    {
        if (autoInit == true)
        {
            m_Camera = Camera.main;
            originalRotation = transform.rotation;
            if (m_Camera != null)
            {
                if (fixedAngle)
                    transform.eulerAngles = new Vector3(angle, 0, 0);
                else
                    rotateTowardsCamera();
            }
        }
    }

    // Orient the camera after all movement is completed this frame to avoid jittering
    void LateUpdate()
    {
        if (!fixedAngle) rotateTowardsCamera();
    }

    private void rotateTowardsCamera()
    {
        if (
            m_Camera != null && Time.timeScale > 0f // Has camera and is not paused
        )
        {
            transform.rotation = m_Camera.transform.rotation * originalRotation;
        }
    }
}
