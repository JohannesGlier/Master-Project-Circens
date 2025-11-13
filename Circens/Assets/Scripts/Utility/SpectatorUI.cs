using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class SpectatorUI : MonoBehaviour
{
    public GameObject[] stuffToHide;
    public Text[] textToHide;

    public GameObject[] bluePlayers;
    public GameObject[] redPlayers;

    public void OnClick_ButtonBlue(int index)
    {
        uint playerID = uint.Parse(bluePlayers[index].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>().text);

        GameObject spectator = GameObject.FindGameObjectWithTag("Spectator");
        if(spectator.scene.handle == this.gameObject.scene.handle)
        {
            spectator.GetComponent<Spectator>().ChangeTarget(playerID);
        }
    }
    public void OnClick_ButtonRed(int index)
    {
        uint playerID = uint.Parse(redPlayers[index].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>().text);

        GameObject spectator = GameObject.FindGameObjectWithTag("Spectator");
        if (spectator.scene.handle == this.gameObject.scene.handle)
        {
            spectator.GetComponent<Spectator>().ChangeTarget(playerID);
        }
    }


    public void ShowUI(bool show)
    {
        foreach(GameObject ob in stuffToHide)
        {
            ob.SetActive(show);
        }

        foreach (GameObject playerBoard in bluePlayers)
        {
            playerBoard.SetActive(show);
        }

        foreach (GameObject playerBoard in redPlayers)
        {
            playerBoard.SetActive(show);
        }
    }

    public void ShowMessages(bool show)
    {
        foreach (Text t in textToHide)
        {
            t.enabled = show;
        }
    }


    public void ActivateSpectatorButtons()
    {
        foreach(GameObject playerBoard in bluePlayers)
        {
            playerBoard.GetComponent<Button>().enabled = true;
        }

        foreach (GameObject playerBoard in redPlayers)
        {
            playerBoard.GetComponent<Button>().enabled = true;
        }
    }
}
