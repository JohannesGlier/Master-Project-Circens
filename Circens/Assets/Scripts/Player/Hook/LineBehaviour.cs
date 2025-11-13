using UnityEngine;

public class LineBehaviour : MonoBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Hook Materials")]
    public Material hookLineMatSummer;
    public Material hookLineMatWinter;



    // ***** PUBLIC METHODS *****

    public void DrawLine(Vector3 startPos, Vector3 endPos, string playerTag)
    {
        if (playerTag == "Player_Blue")
        {
            if(GetComponent<LineRenderer>() != null)
                GetComponent<LineRenderer>().material = hookLineMatWinter;
        }
        else
        {
            if (GetComponent<LineRenderer>() != null)
                GetComponent<LineRenderer>().material = hookLineMatSummer;
        }

        if (GetComponent<LineRenderer>() != null)
        {
            this.GetComponent<LineRenderer>().positionCount = 2;
            this.GetComponent<LineRenderer>().SetPosition(0, startPos);
            this.GetComponent<LineRenderer>().SetPosition(1, endPos);
        }
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        this.GetComponent<LineRenderer>().positionCount = 2;
    }
}
