using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CameraSettingsData
{
    // Camera
    public float camTreshold;
    public float camSmoothness;
    public float crosshairSize;
    public float ressourceOffset;
    public bool dynCamOn;

    public CameraSettingsData(float camTreshold, float camSmoothness, float crosshairSize, float ressourceOffset, bool dynCamOn)
    {
        this.camTreshold = camTreshold;
        this.camSmoothness = camSmoothness;
        this.crosshairSize = crosshairSize;
        this.ressourceOffset = ressourceOffset;
        this.dynCamOn = dynCamOn;
    }
}
