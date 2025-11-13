using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class Ping : MonoBehaviour
{
    // PRIVATE VARIABLES
    private Text text;



    // ****** UNITY METHODS ******

    private void Start()
    {
        text = GetComponent<Text>();
    }

    private void FixedUpdate()
    {
        if (NetworkClient.active)
        {
            float ping = Mathf.CeilToInt((float)NetworkTime.rtt * 1000f);
            text.text = "Ping: " + ping.ToString();
        }
    }
}
