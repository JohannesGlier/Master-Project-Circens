using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraTarget : NetworkBehaviour
{
    // INSPECTOR SETTINGS
    [Header("Camera Settings")]
    [SerializeField]
    private Camera cam;
    [SerializeField]
    public float threshold = 5.0f;
    [SerializeField]
    public float lerpSpeed = 5.0f;
    [SerializeField]
    public bool dynamicCam = false;

    [Header("Camera Offsets")]
    [SerializeField]
    private float fixCamX;
    [SerializeField]
    private float fixCamY;
    [SerializeField]
    private float fixCamZ;

    private float camY;
    private float camZ;



    // ****** PUBLIC METHODS ******

    public void SetCamPos(float zoomFactor)
    {
        camY = fixCamY * zoomFactor;
        camZ = fixCamZ * zoomFactor;

        if (gameObject.tag == "Player_Blue")
            cam.transform.localPosition = new Vector3(0, camY, -camZ);
        else
            cam.transform.localPosition = new Vector3(0, camY, camZ);
    }



    // ****** UNITY METHODS ******

    private void Start()
    {
        if (hasAuthority)
        {
            camY = fixCamY;
            camZ = fixCamZ;

            if(SettingsManager.Instance.cameraSettingsData != null)
            {
                dynamicCam = SettingsManager.Instance.cameraSettingsData.dynCamOn;
                lerpSpeed = SettingsManager.Instance.cameraSettingsData.camSmoothness;
                threshold = SettingsManager.Instance.cameraSettingsData.camTreshold;
            }
            else
            {
                dynamicCam = false;
                lerpSpeed = 5.0f;
                threshold = 5.0f;
            }
        }
    }

    private void Update()
    {
        if (hasAuthority)
        {
            if (dynamicCam)
            {
                Ray mouseRay = cam.ScreenPointToRay(Input.mousePosition);

                Vector3 pos = transform.position;
                Plane p = new Plane(Vector3.up, pos);
                //DrawPlane(Vector3.up, pos);

                if (p.Raycast(mouseRay, out float hitDist))
                {
                    // Get the position of the mouse in worldspace (See red Sphere)
                    Vector3 mouseHitPoint = mouseRay.GetPoint(hitDist);
                    DrawSphere(mouseHitPoint, 1, Color.red);

                    /**
                    float distance = Vector3.Distance(mouseHitPoint, transform.position);

                    if (distance > threshold)
                    {
                        distance = maxCamDistance;

                        Vector3 newCamPosition = distance * Vector3.Normalize(mouseHitPoint - transform.position) + transform.position;
                        DrawSphere(newCamPosition, 1, Color.green);

                        if (gameObject.tag == "Player_Blue")
                            newCamPosition = new Vector3(newCamPosition.x - camX, camY, newCamPosition.z - camZ);
                        else
                            newCamPosition = new Vector3(newCamPosition.x - camX, camY, newCamPosition.z + camZ);
                        
                        // Lerp between camera position and new position
                        cam.transform.position = Vector3.Lerp(cam.transform.position, newCamPosition, lerpSpeed * Time.deltaTime);
                    }
                    else
                    {
                        Vector3 newCamPosition = Vector3.zero;

                        if (gameObject.tag == "Player_Blue")
                            newCamPosition = new Vector3(transform.position.x, camY, transform.position.z - camZ);
                        else
                            newCamPosition = new Vector3(transform.position.x, camY, transform.position.z + camZ);

                        // Lerp between camera position and new position
                        cam.transform.position = Vector3.Lerp(cam.transform.position, newCamPosition, lerpSpeed * Time.deltaTime);
                    }
                    **/

                    // Get the direction from the player to the mouse
                    Vector3 direction = mouseHitPoint - transform.position;

                    // Clamp
                    Vector3 clampedPosition = Vector3.ClampMagnitude(direction, threshold);

                    // Get the right position for clampedPosition (See green Sphere)
                    clampedPosition = transform.position + clampedPosition;
                    DrawSphere(clampedPosition, 1, Color.green);

                    if (gameObject.tag == "Player_Blue")
                        clampedPosition = new Vector3(clampedPosition.x - fixCamX, camY + transform.position.y, clampedPosition.z - camZ);
                    else
                        clampedPosition = new Vector3(clampedPosition.x - fixCamX, camY + transform.position.y, clampedPosition.z + camZ);

                    // Lerp between camera position and new position
                    cam.transform.position = Vector3.Lerp(cam.transform.position, clampedPosition, lerpSpeed * Time.deltaTime);
                }
            }
            else
            {
                if (gameObject.tag == "Player_Blue")
                    cam.transform.localPosition = new Vector3(0, camY, -camZ);
                else
                    cam.transform.localPosition = new Vector3(0, camY, camZ);
            }
        }
    }



    // ****** PRIVATE HELPER METHODS ******

    private static readonly Vector4[] s_UnitSphere = MakeUnitSphere(16);

    private static Vector4[] MakeUnitSphere(int len)
    {
        Debug.Assert(len > 2);
        var v = new Vector4[len * 3];
        for (int i = 0; i < len; i++)
        {
            var f = i / (float)len;
            float c = Mathf.Cos(f * (float)(Math.PI * 2.0));
            float s = Mathf.Sin(f * (float)(Math.PI * 2.0));
            v[0 * len + i] = new Vector4(c, s, 0, 1);
            v[1 * len + i] = new Vector4(0, c, s, 1);
            v[2 * len + i] = new Vector4(s, 0, c, 1);
        }
        return v;
    }

    private static void DrawSphere(Vector4 pos, float radius, Color color)
    {
        Vector4[] v = s_UnitSphere;
        int len = s_UnitSphere.Length / 3;
        for (int i = 0; i < len; i++)
        {
            var sX = pos + radius * v[0 * len + i];
            var eX = pos + radius * v[0 * len + (i + 1) % len];
            var sY = pos + radius * v[1 * len + i];
            var eY = pos + radius * v[1 * len + (i + 1) % len];
            var sZ = pos + radius * v[2 * len + i];
            var eZ = pos + radius * v[2 * len + (i + 1) % len];
            Debug.DrawLine(sX, eX, color);
            Debug.DrawLine(sY, eY, color);
            Debug.DrawLine(sZ, eZ, color);
        }
    }

    private void DrawPlane(Vector3 position, Vector3 normal)
    {
        Vector3 v3;
        if (normal.normalized != Vector3.forward)
            v3 = Vector3.Cross(normal, Vector3.forward).normalized * normal.magnitude;
        else
            v3 = Vector3.Cross(normal, Vector3.up).normalized * normal.magnitude; ;
        var corner0 = position + v3;
        var corner2 = position - v3;
        var q = Quaternion.AngleAxis(90.0f, normal);
        v3 = q * v3;
        var corner1 = position + v3;
        var corner3 = position - v3;
        Debug.DrawLine(corner0, corner2, Color.green);
        Debug.DrawLine(corner1, corner3, Color.green);
        Debug.DrawLine(corner0, corner1, Color.green);
        Debug.DrawLine(corner1, corner2, Color.green);
        Debug.DrawLine(corner2, corner3, Color.green);
        Debug.DrawLine(corner3, corner0, Color.green);
        Debug.DrawRay(position, normal, Color.red);
    }
}
