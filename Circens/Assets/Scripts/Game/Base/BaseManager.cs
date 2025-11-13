using Mirror;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BaseManager : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Base Manager Settings")]
    [SerializeField]
    private float checkingRate = 1;

    [Header("UI References")]
    [SerializeField]
    private TMP_Text blueBaseCounterText;
    [SerializeField]
    private TMP_Text redBaseCounterText;


    // PRIVATE VARIABLES
    private int maxBases;
    private List<GameObject> bases = new List<GameObject>();
    private ScoreManager scoreManager;

    private int blueBaseCounter = 0;
    private int redBaseCounter = 0;

    private float timer = 0;
    


    // ****** UNITY METHODS ******

    private void Start()
    {
        if (isServer)
        {
            // Get All Bases
            foreach (Transform child in transform.GetComponentsInChildren<Transform>())
            {
                if (child.tag == "Base")
                {
                    maxBases++;
                    bases.Add(child.gameObject);
                }
            }

            // Get ScoreManager Reference
            GameObject[] scoreManagers = GameObject.FindGameObjectsWithTag("ScoreManager");
            foreach (GameObject ob in scoreManagers)
            {
                if (ob.gameObject.scene.handle == gameObject.scene.handle)
                    scoreManager = ob.GetComponent<ScoreManager>();
            }
        }
    }

    private void Update()
    {
        if (isServer)
        {
            timer += Time.deltaTime;

            if (timer >= checkingRate)
            {
                timer = 0;

                // Checks if one team is holding all bases and applies a bonus to the ScoreManager
                GetExtraTicketsWhenHoldingAllBases();
            }
        }
    }



    // ****** PRIVATE METHODS ******

    [Server]
    private void GetExtraTicketsWhenHoldingAllBases()
    {
        blueBaseCounter = 0;
        redBaseCounter = 0;

        for (int i = 0; i < maxBases; i++)
        {
            if (bases[i].GetComponent<Base>().GetCurrentBaseState() == Base.BaseState.BLUE)
                blueBaseCounter++;

            if (bases[i].GetComponent<Base>().GetCurrentBaseState() == Base.BaseState.RED)
                redBaseCounter++;
        }

        if (blueBaseCounter == maxBases)
        {
            // Blaues Team hat alle Basen eingenommen
            scoreManager.blueTeamBaseBonus = GameManager.ALL_BASES_BONUS;
        }
        else
        {
            // Blaues Team hat nicht alle Basen eingenommen
            scoreManager.blueTeamBaseBonus = 1;
        }

        if (redBaseCounter == maxBases)
        {
            // Rotes Team hat alle Basen eingenommen
            scoreManager.redTeamBaseBonus = GameManager.ALL_BASES_BONUS;
        }
        else
        {
            // Rotes Team hat nicht alle Basen eingenommen
            scoreManager.redTeamBaseBonus = 1;
        }

        RpcUpdateGlobalBaseCounters(redBaseCounter, blueBaseCounter);
    }

    [ClientRpc]
    private void RpcUpdateGlobalBaseCounters(int redBases, int blueBases)
    {
        redBaseCounterText.text = redBases.ToString();
        blueBaseCounterText.text = blueBases.ToString();
    }
}
