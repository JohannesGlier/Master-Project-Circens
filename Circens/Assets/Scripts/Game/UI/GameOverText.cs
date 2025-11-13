using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;

public class GameOverText : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [SerializeField]
    private float displayTime = 3;



    // ***** UNITY METHODS *****

    private void OnEnable()
    {
        ScoreManager.OnGameOver += GlobalScoreTracker_OnGameOver;
    }

    private void OnDisable()
    {
        ScoreManager.OnGameOver -= GlobalScoreTracker_OnGameOver;
    }



    // ***** EVENT CALLBACK METHODS *****

    [Server]
    private void GlobalScoreTracker_OnGameOver(GameOverData gameOverData)
    {
        if(gameOverData.sceneHandle == gameObject.scene.handle)
            RpcShowGameOverText(gameOverData);
    }



    // ***** HELPER METHODS *****

    [ClientRpc]
    private void RpcShowGameOverText(GameOverData gameOverData)
    {
        if (gameOverData.winningTeam == Team.RED)
            GetComponent<Text>().text = "Summer Team Wins!";
        else
            GetComponent<Text>().text = "Winter Team Wins!";

        StartCoroutine(HideGameOverText());
    }

    private IEnumerator HideGameOverText()
    {
        yield return new WaitForSecondsRealtime(displayTime);
        GetComponent<Text>().text = "";
    }
}
