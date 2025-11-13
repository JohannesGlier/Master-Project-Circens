using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BarScript : MonoBehaviour
{
    // INSPECTOR VARIABLES
    [SerializeField]
    public float lerp_speed;
    [SerializeField]
    private Image content;
    [SerializeField]
    private TMP_Text value_text;
    [SerializeField]
    private Color full_color;
    [SerializeField]
    private Color low_color;
    [SerializeField]
    private bool lerp_colors;

    // PRIVATE VARIABLES
    private float fill_amount;



    // ****** GETTER/SETTER METHODS ******

    public float MaxValue { get; set; }

    public float Value
    {
        set
        {
            //string[] tmp = value_text.text.Split(':');
            if(value_text != null)
                value_text.text = value.ToString("F0") + "/" + MaxValue.ToString("F0");
            fill_amount = Map(value, 0, MaxValue, 0, 1);
        }
    }



    // ****** UNITY METHODS ******

    private void Start()
    {
        if (lerp_colors)
        {
            content.color = full_color;
        }
    }

    private void Update()
    {
        HandleBar();
    }



    // ****** HELPER METHODS ******

    private void HandleBar()
    {
        if (fill_amount != content.fillAmount)
        {
            content.fillAmount = Mathf.Lerp(content.fillAmount, fill_amount, Time.unscaledDeltaTime * lerp_speed);
        }
        if (lerp_colors)
        {
            content.color = Color.Lerp(low_color, full_color, fill_amount);
        }
    }

    private float Map(float value, float in_min, float in_max, float out_min, float out_max)
    {
        return (value - in_min) * (out_max - out_min) / (in_max - in_min) + out_min;
        // (80 - 0) * (1 - 0) / (100 - 0) + 0
        // 80 * 1 / 100 = 0,8
    }
}
