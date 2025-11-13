using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ControlsSettingsData
{
    // Controls
    public float mouseSensitivity;
    public string fire;
    public string hook;
    public string dropFlag;
    public string menu;
    public string toggleScores;
    public string moveUp;
    public string moveDown;
    public string moveLeft;
    public string moveRight;
    public string akimboReload;

    public ControlsSettingsData(float mouseSensitivity, string fire, string hook, string dropFlag, string menu, string toggleScores, string moveUp, string moveDown, string moveLeft, string moveRight, string akimboReload)
    {
        this.mouseSensitivity = mouseSensitivity;
        this.fire = fire;
        this.hook = hook;
        this.dropFlag = dropFlag;
        this.menu = menu;
        this.toggleScores = toggleScores;
        this.moveUp = moveUp;
        this.moveDown = moveDown;
        this.moveLeft = moveLeft;
        this.moveRight = moveRight;
        this.akimboReload = akimboReload;
    }
}
