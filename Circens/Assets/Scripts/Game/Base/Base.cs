using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Base : NetworkBehaviour
{
    // EVENTS
    public static event Action<BaseTicketData> OnTicketForBase = delegate { };      // Wird von ScoreManager benutzt
    public static event Action<BaseCapturedData> OnBaseCaptured = delegate { };       // Wird von ScoreManager benutzt

    // ENUMS
    public enum BaseState
    {
        NEUTRAL, BLUE, RED
    }
   
    // INSPECTOR VARIABLES
    [Header("Base Identifier")]
    [SerializeField]
    private uint uniqueBaseID;
    
    [Header("Base Settings")]
    [SerializeField]
    [SyncVar] private int counter = 50;
    [SerializeField]
    private int blueTeamLimit = 25;
    [SerializeField]
    private int redTeamLimit = 75;
    [SerializeField]
    private int pointsPerSecond = 1;
    [SerializeField]
    private int ticketAmount = 1;
    [SerializeField]
    private int ticketRate = 2;

    [Header("Base Materials")]   
    public MeshRenderer groundMat;
    public MeshRenderer groundRingMat;
    public MeshRenderer ringMat;


    // PRIVATE SYNC VARS
    [SyncVar] private BaseState currentBaseState = BaseState.NEUTRAL;
    [SyncVar] private float oldValue = 0.5f;
    [SyncVar] private float newValue = 0.5f;


    // PRIVATE VARIABLES   
    private bool generateTickets = false;
    private bool cappingSoundWinterPlaying = false;
    private bool cappingSoundSummerPlaying = false;
    private bool decapSoundWinterPlaying = false;
    private bool decapSoundSummerPlaying = false;
    private bool baseCompletlyCapped = false;
    private float ticketTimer = 0;
    private float checkPlayersInBaseTimer = 0;
    private float pointTimer;
    private int bluePlayers;
    private int redPlayers;
    private List<uint> bluePlayersInBase = new List<uint>();
    private List<uint> redPlayersInBase = new List<uint>();



    // ****** PUBLIC METHODS ******

    public BaseState GetCurrentBaseState()
    {
        return currentBaseState;
    }

    [Server]
    public void PlayerKilledOnBase(uint playerID)
    {
        foreach (uint id in bluePlayersInBase.ToList())
        {
            if(playerID == id)
            {
                bluePlayers--;
                if (bluePlayers <= 0)
                    bluePlayers = 0;
                bluePlayersInBase.Remove(id);
                return;
            }
        }

        foreach (uint id in redPlayersInBase.ToList())
        {
            if (playerID == id)
            {
                redPlayers--;
                if (redPlayers <= 0)
                    redPlayers = 0;
                redPlayersInBase.Remove(id);
                return;
            }
        }
    }



    // ****** UNITY METHODS ******

    private void OnDisable()
    {
        if (isServer)
        {
            GameManager.OnStopGame -= GameManager_OnStopGame;
            GameManager.OnStartGame -= GameManager_OnStartGame;
        }
    }

    private void Start()
    {
        if (isServer)
        {
            GameManager.OnStopGame += GameManager_OnStopGame;
            GameManager.OnStartGame += GameManager_OnStartGame;
        }

        if (isClient)
        {
            SetRingFillAmount();

            switch (currentBaseState)
            {
                case BaseState.NEUTRAL:
                    SetNeutralBaseColors();
                    break;
                case BaseState.BLUE:
                    SetBlueBaseColors();
                    break;
                case BaseState.RED:
                    SetRedBaseColors();
                    break;
                default:
                    break;
            }
        } 
    }

    private void Update()
    {
        if (isServer)
        {
            // Start timer and add 1 Ticket every 2 seconds (Wenn Basis von einem Team eingenommen wurde)
            if (generateTickets)
                GetTickets();

            // Update Base Counter
            if (redPlayers > 0 || bluePlayers > 0)
                UpdateBaseCounter();
            else
                pointTimer = 0;

            // Prüfe, ob die Basis von einem Team eingenommen wurde
            CheckBaseState();

            // Prüfe, ob Spieler noch in Base steht, wenn nicht lösche in aus Liste
            CheckPlayersInBase();

            CheckPlayingSoundEffects();           
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isServer)
        {
            // Check if player enters the base
            if (other.gameObject.tag == "PlayerCollider")
            {
                // Check from which team the player is
                if (other.gameObject.transform.root.tag == "Player_Blue")
                {
                    bluePlayers++;
                    other.gameObject.transform.root.GetComponent<PlayerManager>().isInBase = true;
                    bluePlayersInBase.Add(other.transform.root.GetComponent<NetworkIdentity>().netId);
                }
                else
                {
                    redPlayers++;
                    other.gameObject.transform.root.GetComponent<PlayerManager>().isInBase = true;
                    redPlayersInBase.Add(other.transform.root.GetComponent<NetworkIdentity>().netId);
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (isServer)
        {
            // Check if player exits the base
            if (other.gameObject.tag == "PlayerCollider")
            {
                // Check from which team the player is
                if (other.gameObject.transform.root.tag == "Player_Blue")
                {
                    bluePlayers--;
                    other.gameObject.transform.root.GetComponent<PlayerManager>().isInBase = false;
                    bluePlayersInBase.Remove(other.transform.root.GetComponent<NetworkIdentity>().netId);

                    if (bluePlayers <= 0)
                        bluePlayers = 0;
                }
                else
                {
                    redPlayers--;
                    other.gameObject.transform.root.GetComponent<PlayerManager>().isInBase = false;
                    redPlayersInBase.Remove(other.transform.root.GetComponent<NetworkIdentity>().netId);

                    if (redPlayers <= 0)
                        redPlayers = 0;
                }
            }
        }
    }



    // ****** EVENT CALLBACK METHODS ******

    [Server]
    private void GameManager_OnStopGame(GameData gameData)
    {
        if (gameData.sceneHandle == gameObject.scene.handle)
            ResetBase();
    }

    [Server]
    private void GameManager_OnStartGame(GameData gameData)
    {
        if (gameData.sceneHandle == gameObject.scene.handle)
            ResetBase();
    }



    // ****** PRIVATE SERVER METHODS ******

    [Server]
    private void CheckPlayingSoundEffects()
    {
        if (baseCompletlyCapped)
        {
            // Disable other Sound
            if (cappingSoundSummerPlaying)
            {
                cappingSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Summer", uniqueBaseID);
            }
            if (cappingSoundWinterPlaying)
            {
                cappingSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Winter", uniqueBaseID);
            }
            if (decapSoundSummerPlaying)
            {
                decapSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Summer", uniqueBaseID);
            }
            if (decapSoundWinterPlaying)
            {
                decapSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Winter", uniqueBaseID);
            }

            return;
        }

        if (redPlayers == bluePlayers)
        {
            // Disable other Sound
            if (cappingSoundSummerPlaying)
            {
                cappingSoundSummerPlaying = false;
                RpcStopLoopSoundForAll("Base_Capping_Summer", uniqueBaseID);
            }
            if (cappingSoundWinterPlaying)
            {
                cappingSoundWinterPlaying = false;
                RpcStopLoopSoundForAll("Base_Capping_Winter", uniqueBaseID);
            }
            if (decapSoundSummerPlaying)
            {
                decapSoundSummerPlaying = false;
                RpcStopLoopSoundForAll("Base_Decap_Summer", uniqueBaseID);
            }
            if (decapSoundWinterPlaying)
            {
                decapSoundWinterPlaying = false;
                RpcStopLoopSoundForAll("Base_Decap_Winter", uniqueBaseID);
            }

            return;
        }
        

        // Summer Team is Capping
        if (redPlayers > 0 && redPlayers > bluePlayers && !cappingSoundSummerPlaying && counter >= 50)
        {
            // Disable other Sound
            if (cappingSoundWinterPlaying)
            {
                cappingSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Winter", uniqueBaseID);
            }
            if (decapSoundSummerPlaying)
            {
                decapSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Summer", uniqueBaseID);
            }
            if (decapSoundWinterPlaying)
            {
                decapSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Winter", uniqueBaseID);
            }

            float percentage = 0;
            if (counter > 50)
            {
                float value = counter - 50;
                percentage = value / 50;
            }
            else if (counter < 50)
            {
                float value = Mathf.Abs(counter - 50);
                percentage = value / 50;
            }

            // Play Sound
            cappingSoundSummerPlaying = true;
            RpcPlayLoopSoundForAll("Base_Capping_Summer", transform.Find("SoundPlacement").transform.position, uniqueBaseID, percentage);

            return;
        }

        // Winter Team is Capping
        if (bluePlayers > 0 && bluePlayers > redPlayers && !cappingSoundWinterPlaying && counter <= 50)
        {
            // Disable other Sound
            if (cappingSoundSummerPlaying)
            {
                cappingSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Summer", uniqueBaseID);
            }
            if (decapSoundSummerPlaying)
            {
                decapSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Summer", uniqueBaseID);
            }
            if (decapSoundWinterPlaying)
            {
                decapSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Winter", uniqueBaseID);
            }

            float percentage = 0;
            if (counter > 50)
            {
                float value = counter - 50;
                percentage = value / 50;
            }
            else if (counter < 50)
            {
                float value = Mathf.Abs(counter - 50);
                percentage = value / 50;
            }

            // Play Sound
            cappingSoundWinterPlaying = true;
            RpcPlayLoopSoundForAll("Base_Capping_Winter", transform.Find("SoundPlacement").transform.position, uniqueBaseID, percentage);

            return;
        }

        // Summer Team is Decapping
        if (redPlayers > 0 && redPlayers > bluePlayers && !decapSoundSummerPlaying && counter <= 50)
        {
            // Disable other Sound
            if (cappingSoundSummerPlaying)
            {
                cappingSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Summer", uniqueBaseID);
            }
            if (cappingSoundWinterPlaying)
            {
                cappingSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Winter", uniqueBaseID);
            }
            if (decapSoundWinterPlaying)
            {
                decapSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Winter", uniqueBaseID);
            }

            float percentage = 1;
            if (counter > 50)
            {
                float value = counter - 50;
                percentage = 1 - (value / 50);
            }
            else if (counter < 50)
            {
                float value = Mathf.Abs(counter - 50);
                percentage = 1 - (value / 50);
            }

            // Play Sound
            decapSoundSummerPlaying = true;
            RpcPlayLoopSoundForAll("Base_Decap_Summer", transform.Find("SoundPlacement").transform.position, uniqueBaseID, percentage);

            return;
        }

        // Winter Team is Decapping
        if (bluePlayers > 0 && bluePlayers > redPlayers && !decapSoundWinterPlaying && counter >= 50)
        {
            // Disable other Sound
            if (cappingSoundSummerPlaying)
            {
                cappingSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Summer", uniqueBaseID);
            }
            if (cappingSoundWinterPlaying)
            {
                cappingSoundWinterPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Capping_Winter", uniqueBaseID);
            }
            if (decapSoundSummerPlaying)
            {
                decapSoundSummerPlaying = false;
                RpcDeleteLoopSoundForAll("Base_Decap_Summer", uniqueBaseID);
            }

            float percentage = 1;
            if (counter > 50)
            {
                float value = counter - 50;
                percentage = 1 - (value / 50);
            }
            else if (counter < 50)
            {
                float value = Mathf.Abs(counter - 50);
                percentage = 1 - (value / 50);
            }

            // Play Sound
            decapSoundWinterPlaying = true;
            RpcPlayLoopSoundForAll("Base_Decap_Winter", transform.Find("SoundPlacement").transform.position, uniqueBaseID, percentage);

            return;
        }
    }

    [Server]
    private void CheckPlayersInBase()
    {
        checkPlayersInBaseTimer += Time.deltaTime;

        if (checkPlayersInBaseTimer >= 1)
        {
            checkPlayersInBaseTimer = 0;

            foreach (uint playerID in bluePlayersInBase.ToList())
            {
                GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);
                if (player != null)
                {
                    // Player switcht team
                    if (player.tag == "Player_Red")
                    {
                        bluePlayers--;
                        if (bluePlayers <= 0)
                            bluePlayers = 0;
                        bluePlayersInBase.Remove(playerID);
                    }
                }
                else
                {
                    // Player left the game
                    bluePlayers--;
                    if (bluePlayers <= 0)
                        bluePlayers = 0;
                    bluePlayersInBase.Remove(playerID);
                }
            }
            foreach (uint playerID in redPlayersInBase.ToList())
            {
                GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);
                if (player != null)
                {
                    // Player switcht team
                    if (player.tag == "Player_Blue")
                    {
                        redPlayers--;
                        if (redPlayers <= 0)
                            redPlayers = 0;
                        redPlayersInBase.Remove(playerID);
                    }
                }
                else
                {
                    // Player left the game
                    redPlayers--;
                    if (redPlayers <= 0)
                        redPlayers = 0;
                    redPlayersInBase.Remove(playerID);
                }
            }
        }
    }

    [Server]
    private void ResetBase()
    {
        counter = 50;
        generateTickets = false;
        ticketTimer = 0;
        pointTimer = 0;
        bluePlayers = 0;
        redPlayers = 0;
        oldValue = 0.5f;
        newValue = 0.5f;

        CheckBaseState();
        RpcUpdateFillAmount(oldValue, newValue);
    }

    [Server]
    private void GetTickets()
    {
        ticketTimer += Time.deltaTime;

        if (ticketTimer >= ticketRate)
        {
            ticketTimer = 0;

            if (currentBaseState == BaseState.BLUE)
                TicketsForBlueTeam();

            if (currentBaseState == BaseState.RED)
                TicketsForRedTeam();
        }
    }

    [Server]
    private void TicketsForBlueTeam()
    {
        if (OnTicketForBase != null)
            OnTicketForBase(new BaseTicketData(false, ticketAmount, gameObject.scene.handle));
    }

    [Server]
    private void TicketsForRedTeam()
    {
        if (OnTicketForBase != null)
            OnTicketForBase(new BaseTicketData(true, ticketAmount, gameObject.scene.handle));
    }

    [Server]
    private void CheckBaseState()
    {
        if(counter <= blueTeamLimit && currentBaseState != BaseState.BLUE)
        {
            currentBaseState = BaseState.BLUE;
            generateTickets = true;

            if (OnBaseCaptured != null)
                OnBaseCaptured(new BaseCapturedData(bluePlayersInBase.ToArray(), false, gameObject.scene.handle));

            RpcChangeBaseColor(currentBaseState);
            RpcPlaySoundForAll("Base_Capture_Winter", Vector3.zero);
        }

        if(counter >= redTeamLimit && currentBaseState != BaseState.RED)
        {
            currentBaseState = BaseState.RED;
            generateTickets = true;

            if (OnBaseCaptured != null)
                OnBaseCaptured(new BaseCapturedData(redPlayersInBase.ToArray(), true, gameObject.scene.handle));

            RpcChangeBaseColor(currentBaseState);
            RpcPlaySoundForAll("Base_Capture_Summer", Vector3.zero);
        }

        if(counter > blueTeamLimit && counter < redTeamLimit && currentBaseState != BaseState.NEUTRAL)
        {
            currentBaseState = BaseState.NEUTRAL;
            ticketTimer = 0;
            generateTickets = false;

            RpcChangeBaseColor(currentBaseState);
        }
    }

    [Server]
    private void UpdateBaseCounter()
    {
        pointTimer += Time.deltaTime;

        // Ziehe nach jeder Sekunde 10 Punkte von Counter ab
        if (pointTimer >= 0.1f)
        {
            pointTimer = 0;

            int redCounter = pointsPerSecond * redPlayers;          // Positive
            int blueCounter = - (pointsPerSecond * bluePlayers);    // Negative

            int addPointsToCounter = blueCounter + redCounter;      // Differenz

            if ((counter + addPointsToCounter) >= 100)
            {
                counter = 100;
                baseCompletlyCapped = true;
            }
            else if ((counter + addPointsToCounter) <= 0)
            {
                counter = 0;
                baseCompletlyCapped = true;
            }
            else
            {
                counter += addPointsToCounter;
                baseCompletlyCapped = false;
            }

            oldValue = newValue;
            newValue = counter / 100.0f;

            RpcUpdateFillAmount(oldValue, newValue);
        }
    }



    // ****** (RPC) BASE SOUND METHODS ******

    [ClientRpc]
    private void RpcPlaySoundForAll(string name, Vector3 position)
    {
        AudioManager.Instance.PlaySound(name, position);
    }

    [ClientRpc]
    private void RpcPlayLoopSoundForAll(string name, Vector3 position, uint baseID, float percentage)
    {
        AudioManager.Instance.PlayLoopBaseSound(name, position, baseID, percentage);
    }

    [ClientRpc]
    private void RpcDeleteLoopSoundForAll(string name, uint baseID)
    {
        AudioManager.Instance.DeleteLoopBaseSound(name, baseID);
    }

    [ClientRpc]
    private void RpcStopLoopSoundForAll(string name, uint baseID)
    {
        AudioManager.Instance.StopLoopBaseSound(name, baseID);
    }



    // ****** BASE FILL AMOUNT METHODS ******

    [ClientRpc]
    private void RpcUpdateFillAmount(float oldValue, float newValue)
    {
        StartCoroutine(LerpRingFillAmount(oldValue, newValue));
    }

    [Client]
    private IEnumerator LerpRingFillAmount(float fromVal, float toVal)
    {
        float counter = 0f;

        while (counter < 0.1f)
        {
            counter += Time.deltaTime;

            float value = Mathf.Lerp(fromVal, toVal, counter / 0.1f);

            groundRingMat.material.SetFloat("_FillAmount", value);
            ringMat.material.SetFloat("_FillAmount", value);

            yield return null;
        }  
    }

    [Client]
    private void SetRingFillAmount()
    {
        float value = counter / 100.0f;

        groundRingMat.material.SetFloat("_FillAmount", value);
        ringMat.material.SetFloat("_FillAmount", value);
    }



    // ****** BASE COLOR METHODS ******

    [ClientRpc]
    private void RpcChangeBaseColor(BaseState baseState)
    {
        switch(baseState)
        {
            case BaseState.NEUTRAL:
                SetNeutralBaseColors();
                break;
            case BaseState.BLUE:
                SetBlueBaseColors();
                break;
            case BaseState.RED:
                SetRedBaseColors();
                break;
            default:
                break;
        }
    }

    [Client]
    private void SetNeutralBaseColors()
    {
        // Get All Childs and change their materials
        foreach (Transform child in transform.GetComponentsInChildren<Transform>())
        {
            if (child.name == "Base_GroundCircle")
            {
                groundMat.material.SetInt("_Summer_Active", 0);
                groundMat.material.SetInt("_Winter_Active", 0);
            }
        }
    }

    [Client]
    private void SetBlueBaseColors()
    {
        // Get All Childs and change their materials
        foreach (Transform child in transform.GetComponentsInChildren<Transform>())
        {
            if (child.name == "Base_GroundCircle")
            {
                groundMat.material.SetInt("_Summer_Active", 0);
                groundMat.material.SetInt("_Winter_Active", 1);
            }
        }
    }

    [Client]
    private void SetRedBaseColors()
    {
        // Get All Childs and change their materials
        foreach (Transform child in transform.GetComponentsInChildren<Transform>())
        {
            if (child.name == "Base_GroundCircle")
            {
                groundMat.material.SetInt("_Summer_Active", 1);
                groundMat.material.SetInt("_Winter_Active", 0);
            }
        }
    }
}

public struct BaseTicketData
{
    public bool redTeam;
    public int ticketAmount;
    public int sceneHandle;

    public BaseTicketData(bool redTeam, int ticketAmount, int sceneHandle)
    {
        this.redTeam = redTeam;
        this.ticketAmount = ticketAmount;
        this.sceneHandle = sceneHandle;
    }
}

public struct BaseCapturedData
{
    public int sceneHandle;
    public bool redBase;
    public uint[] playerIDs;

    public BaseCapturedData(uint[] playerIDs, bool redBase, int sceneHandle)
    {
        this.playerIDs = playerIDs;
        this.redBase = redBase;
        this.sceneHandle = sceneHandle;
    }
}
