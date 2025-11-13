using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ResetButton : MonoBehaviour
{
    // INSPECTOR VARIABLES
    public Slider slider;

    // PRIVATE VARIABLES
    private float standardValue;



    // ****** UNITY METHODS ******

    public void Start()
    {
        standardValue = slider.value;
    }



    // ****** BUTTON-CLICK METHODS ******

    public void OnClick()
    {
        slider.value = standardValue;
    }
}
