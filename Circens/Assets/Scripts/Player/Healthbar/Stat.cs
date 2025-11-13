using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;


/**
 * Benutzung der Progressbar: Referenz auf Stat in dem gewünschten Skript, welches eine Progressbar verwalten soll
 * In der Awake-Methode rufe Initialize-Methode der Progressbar auf
 * Setze alle Wert der Bar im Inspektor
 * Um die Bar zu verändern: bar.CurrentVal += 10
 * Oder: bar.CurrentVal -= 10
 **/
[Serializable]
public class Stat
{
    [SerializeField]
    public BarScript bar;

    private float max_val;
    private float current_val;

    public float CurrentVal
    {
        get
        {
            return current_val;
        }
        set
        {
            this.current_val = Mathf.Clamp(value, 0, MaxVal);
            bar.Value = current_val;
        }
    }

    public float MaxVal
    {
        get
        {
            return max_val;
        }
        set
        {
            this.max_val = value;
            bar.MaxValue = max_val;
        }
    }

    public void Initialize()
    {
        this.MaxVal = max_val;
        this.CurrentVal = current_val;
    }
}
