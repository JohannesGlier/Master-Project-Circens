using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GraphicsSettingsData
{
    // Graphics
    public int resolutionWidth;
    public int resolutionHeight;
    public int refreshRate;
    public int qualityLevel;
    public bool fullscreen;

    public GraphicsSettingsData(int width, int height, int refreshRate, int qualityLevel, bool fullscreen)
    {
        this.resolutionWidth = width;
        this.resolutionHeight = height;
        this.refreshRate = refreshRate;
        this.qualityLevel = qualityLevel;
        this.fullscreen = fullscreen;
    }
}
