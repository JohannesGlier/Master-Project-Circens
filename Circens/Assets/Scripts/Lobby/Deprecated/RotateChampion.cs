using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotateChampion : MonoBehaviour
{
    // INSPECTOR VARIABLES
    [SerializeField]
    private float rotationSpeed = 1f;



    // ***** UNITY METHODS *****

    public void OnMouseDrag()
    {
        float XaxisRotation = Input.GetAxis("Mouse X") * rotationSpeed;

        transform.Rotate(Vector3.down, XaxisRotation, Space.World);
    }
}
