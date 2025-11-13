using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AllResetButton : MonoBehaviour
{
    // INSPECTOR VARIABLES
    public Slider[] sliders;

    // PRIVATE VARIABLES
    private List<float> standardValues = new List<float>();



    // ****** UNITY METHODS ******

    private void Start()
    {
        foreach(Slider slider in sliders)
        {
            standardValues.Add(slider.value);
        }
    }



    // ****** BUTTON-CLICK METHODS ******

    public void OnClick()
    {
        int i = 0;
        foreach (Slider slider in sliders)
        {
            slider.value = standardValues[i++];
        }
    }
}
