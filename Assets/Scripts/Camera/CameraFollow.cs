using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    public float smoothSpeed = 0.125f;
    private float zoomSpeed = 1.5f;

    public Vector3 offset;

    private Vector3 baseOffset;
    private int zoomOutCap = 7;

    private void Awake()
    {
        baseOffset = offset;
    }

    private void FixedUpdate()
    {
        GameObject[] npcs = GameObject.FindGameObjectsWithTag("NPC");
        Vector3 centrePosition = new Vector3(0, 0, 0);
        if (npcs.Length > 1)
        {
            foreach (GameObject npc in npcs)
            {
                centrePosition += npc.transform.position;
            }
            centrePosition /= npcs.Length;
        }
        else if (npcs.Length == 1)
        {
            centrePosition = npcs[0].transform.position;
        }

        if (transform != null)
        {
            adjustOffset(npcs);
            Vector3 desiredPosition = centrePosition + offset;
            Vector3 smootherPosition =
                Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
            transform.position = smootherPosition;
        }
    }

    private void adjustOffset(GameObject[] npcs)
    {
        int notVisible = 0;
        foreach (GameObject npc in npcs)
        {
            SkinnedMeshRenderer rend = npc.GetComponentInChildren<SkinnedMeshRenderer>();
            bool visible = isFullyVisible(GetComponent<Camera>(), rend);
            if (!visible)
            {
                // Total how many are not visible
                notVisible++;
                
            }
        }
        // Zoom out faster if multiple are not visible, up to a cap
        for (int i = 0; i < (notVisible > zoomOutCap ? zoomOutCap : notVisible); i++)
        {
            offset.y += Time.deltaTime * zoomSpeed;
            offset.z += (Time.deltaTime * zoomSpeed) * 0.5f;
        }
        // If all are visible
        if (notVisible == 0)
        {
            if (offset.y > baseOffset.y && offset.z > baseOffset.z)
            {
                // Zoom in
                offset.y -= Time.deltaTime * (zoomSpeed + 0.5f);
                offset.z -= (Time.deltaTime * (zoomSpeed + 0.5f)) * 0.5f;
            }
        }
        
    }

    private bool isFullyVisible(Camera camera, Renderer renderer)
    {
        Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);

        Bounds bounds = renderer.bounds;
        Vector3 size = bounds.size;
        Vector3 min = bounds.min;

        //Calculate the 8 points on the corners of the bounding box
        List<Vector3> boundsCorners = new List<Vector3>(8) {
             min,
             min + new Vector3(0, 0, size.z),
             min + new Vector3(size.x, 0, size.z),
             min + new Vector3(size.x, 0, 0),
         };
        for (int i = 0; i < 4; i++)
            boundsCorners.Add(boundsCorners[i] + size.y * Vector3.up);

        //Check each plane on every one of the 8 bounds' corners
        for (int p = 0; p < planes.Length; p++)
        {
            for (int i = 0; i < boundsCorners.Count; i++)
            {
                if (planes[p].GetSide(boundsCorners[i]) == false)
                    return false;
            }
        }
        return true;
    }
}
