using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;
using System;

public class FlagTimer : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("UI References")]
    [SerializeField]
    private Text flagTimeText;

    [Header("Flag Timer")]  
    [SyncVar] public bool countingRedFlag = false;
    [SyncVar] public bool countingBlueFlag = false;

    [SyncVar] public float redFlagTimer = 0;
    [SyncVar] public float blueFlagTimer = 0;

    [Header("Flag Return Timer")]
    public bool countingRedFlagReturn = false;
    public bool countingBlueFlagReturn = false;
    public float redFlagReturnTimer = 0;
    public float blueFlagReturnTimer = 0;

    // PRIVATE VARIABLES
    private uint playerID;



    // ***** UNITY METHODS *****

    private void Start()
    {
        countingRedFlag = false;
        countingBlueFlag = false;
        redFlagTimer = 0;
        blueFlagTimer = 0;

        countingRedFlagReturn = false;
        countingBlueFlagReturn = false;
        redFlagReturnTimer = 0;
        blueFlagReturnTimer = 0;
    }

    private void Update()
    {
        if(isServer)
        {
            if (countingRedFlag)
            {
                redFlagTimer += Time.deltaTime;
            }

            if (countingBlueFlag)
            {
                blueFlagTimer += Time.deltaTime;
            }
        }

        if (isServer)
        {
            if (countingRedFlagReturn)
            {
                redFlagReturnTimer += Time.deltaTime;
                if (redFlagReturnTimer >= GameManager.RETURN_FLAG_TIMER)
                {              
                    redFlagReturnTimer = 0;
                    countingRedFlagReturn = false;

                    // Return Red Flag  
                    ReturnFlag(true);
                }
            }

            if (countingBlueFlagReturn)
            {
                blueFlagReturnTimer += Time.deltaTime;
                if (blueFlagReturnTimer >= GameManager.RETURN_FLAG_TIMER)
                {
                    blueFlagReturnTimer = 0;
                    countingBlueFlagReturn = false;

                    // Return Blue Flag
                    ReturnFlag(false);
                }
            }
        }
    }



    // ***** PUBLIC SERVER METHODS *****

    [Server]
    public void ResetFlagTimer()
    {
        countingBlueFlag = false;
        countingRedFlag = false;
        blueFlagTimer = 0;
        redFlagTimer = 0;

        countingBlueFlagReturn = false;
        countingRedFlagReturn = false;
        blueFlagReturnTimer = 0;
        redFlagReturnTimer = 0;

        playerID = 0;
    }

    [Server]
    public void StartReturnFlagRedTimer(uint playerID)
    {
        countingRedFlagReturn = true;
        this.playerID = playerID;
    }

    [Server]
    public void StartReturnFlagBlueTimer(uint playerID)
    {
        countingBlueFlagReturn = true;
        this.playerID = playerID;
    }

    [Server]
    public void StopReturnFlagRedTimer()
    {
        countingRedFlagReturn = false;
        redFlagReturnTimer = 0;
    }

    [Server]
    public void StopReturnFlagBlueTimer()
    {
        countingBlueFlagReturn = false;
        blueFlagReturnTimer = 0;
    }

    [Server]
    public void StartFlagTimer(bool redFlag)
    {
        if (redFlag)
            countingRedFlag = true;
        else
            countingBlueFlag = true;
    }

    [Server]
    public void StopFlagTimer(bool redFlag, bool captured)
    {
        if (redFlag)
        {
            if(captured)
                RpcCapturedTheFlag(redFlagTimer, redFlag);
            redFlagTimer = 0;
            countingRedFlag = false;
        }
        else
        {
            if(captured)
                RpcCapturedTheFlag(blueFlagTimer, redFlag);
            blueFlagTimer = 0;
            countingBlueFlag = false;
        }
    }



    // ***** PRIVATE METHODS *****

    [ClientRpc]
    private void RpcCapturedTheFlag(float captureTime, bool redFlag)
    {
        if(!redFlag)
            flagTimeText.text = "Summer Team Captured the Flag!\n" + captureTime.ToString("F2");
        else
            flagTimeText.text = "Winter Team Captured the Flag!\n" + captureTime.ToString("F2");
        
        StartCoroutine(HideFlagTimeText());
    }

    private IEnumerator HideFlagTimeText()
    {
        yield return new WaitForSecondsRealtime(GameManager.FLAG_TIME_TEXT_DURATION);
        flagTimeText.text = "";
    }

    [Server]
    private void ReturnFlag(bool redFlag)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == playerID)
                targetPlayer = player;
        }
        if (targetPlayer == null)
        {
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    targetPlayer = player;
            }
        }

        if(targetPlayer != null)
            targetPlayer.GetComponent<FlagManager>().ServerReturnFlagAfterTime(redFlag, playerID);
        else
        {
            foreach (GameObject player in bluePlayers)
            {
                if (player != null && player.GetComponent<FlagManager>() != null)
                {
                    player.GetComponent<FlagManager>().ServerReturnFlagAfterTime(redFlag, playerID);
                    return;
                }                    
            }
            foreach (GameObject player in redPlayers)
            {
                if (player != null && player.GetComponent<FlagManager>() != null)
                {
                    player.GetComponent<FlagManager>().ServerReturnFlagAfterTime(redFlag, playerID);
                    return;
                }
            }
        }
    }
}
