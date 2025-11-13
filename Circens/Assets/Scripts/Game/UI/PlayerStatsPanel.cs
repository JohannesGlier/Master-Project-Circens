using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatsPanel : MonoBehaviour
{
    // INSPECTOR VARAIBLES
    [Header("UI References")]
    [SerializeField]
    private GameObject[] bluePlayersScore;
    [SerializeField]
    private GameObject[] redPlayersScore;



    // ***** UNITY METHODS *****

    private void OnEnable()
    {
        PlayerStats.OnShowStats += StatsManager_OnShowStats;
        PlayerStats.OnHideStats += StatsManager_OnHideStats;
    }

    private void OnDisable()
    {
        PlayerStats.OnShowStats -= StatsManager_OnShowStats;
        PlayerStats.OnHideStats -= StatsManager_OnHideStats;
    }



    // ***** EVENT CALLBACK METHODS *****

    private void StatsManager_OnShowStats()
    {
        TogglePlayerScore(true);
    }

    private void StatsManager_OnHideStats()
    {
        TogglePlayerScore(false);
    }



    // ***** HELPER METHODS *****

    private void TogglePlayerScore(bool show)
    {
        foreach(GameObject ob in bluePlayersScore)
        {
            ob.transform.Find("Player_Score").gameObject.SetActive(show);
        }

        foreach (GameObject ob in redPlayersScore)
        {
            ob.transform.Find("Player_Score").gameObject.SetActive(show);
        }
    }
}
