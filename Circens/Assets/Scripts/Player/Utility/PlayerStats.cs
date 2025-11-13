using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;
using System;
using FirstGearGames.LobbyAndWorld.Clients;

public class PlayerStats : NetworkBehaviour
{
    // EVENTS
    public static event Action OnShowStats;
    public static event Action OnHideStats;
    public static event Action<SettingsData> OnShowMovementSettings;
    public static event Action<SettingsData> OnProSettings;

    // SYNC VARS - INSPECTOR VARIABLES
    [Header("Player Stats")]
    [SyncVar]
    public int score;   // Kills + Assists + Touching flags + Captured the flag
    [SyncVar]
    public int kills;
    [SyncVar]
    public int assists;
    [SyncVar]
    public int deaths;
    [SyncVar]
    public int capturedFlags;
    [SyncVar]
    public int bases;
    [SyncVar]
    public int touchedFlags;
    [SyncVar]
    public int killingSpree;
    [SyncVar]
    public bool onKillingSpree = false;

    // PRIVATE VARIABLES
    private PlayerBoardManager boardManager;
    private bool statsActive = true;



    // ***** PUBLIC METHODS *****

    [Server]
    public void CopyStats(int score, int kills, int assists, int deaths, int capturedFlags, int bases, int touchedFlags)
    {
        this.score = score;
        this.kills = kills;
        this.assists = assists;
        this.deaths = deaths;
        this.capturedFlags = capturedFlags;
        this.bases = bases;
        this.touchedFlags = touchedFlags;
    }

    [Server]
    public void CaptureTheFlag()
    {
        score += GameManager.CAPTURE_FLAG_POINTS;
        capturedFlags++;

        Debug.Log("Captured the flag point");
        uint playerID = GetComponent<NetworkIdentity>().netId;
        boardManager.PlayerStats_UpdateFlags(playerID, capturedFlags);
    }

    [Server]
    public void BasePoint()
    {
        bases++;

        Debug.Log("Captured the base point");
        uint playerID = GetComponent<NetworkIdentity>().netId;
        boardManager.PlayerStats_UpdateBases(playerID, bases);
    }

    [Server]
    public void TouchingTheFlag()
    {
        score += GameManager.TOUCHING_FLAG_POINTS;
        touchedFlags++;
    }

    [Server]
    public void IncreaseKills()
    {
        kills++;
        killingSpree++;
        score += GameManager.KILL_POINTS;

        uint playerID = GetComponent<NetworkIdentity>().netId;
        boardManager.PlayerStats_UpdateKills(playerID, kills);

        if (killingSpree >= 5 && !onKillingSpree)
        {
            onKillingSpree = true;
            GetComponent<SoundManager>().PlaySoundForAll("Goes_Havok", transform.position);
        }
    }

    [Server]
    public void IncreaseAssists()
    {
        assists++;
        score += GameManager.ASSIST_POINTS;

        uint playerID = GetComponent<NetworkIdentity>().netId;
        boardManager.PlayerStats_UpdateAssists(playerID, assists);
    }

    [Server]
    public void IncreaseDeaths()
    {
        deaths++;
        killingSpree = 0;
        onKillingSpree = false;

        uint playerID = GetComponent<NetworkIdentity>().netId;
        boardManager.PlayerStats_UpdateDeaths(playerID, deaths);
    }

    [Server]
    public void ResetStats()
    {
        score = 0;
        kills = 0;
        deaths = 0;
        assists = 0;
        killingSpree = 0;
        bases = 0;
        capturedFlags = 0;
        touchedFlags = 0;
        onKillingSpree = false;
    }



    // ***** UNITY METHODS *****

    private void OnDisable()
    {
        if (isServer)
        {
            GameManager.OnStartGame -= GameManager_OnStartGame;
        }
    }

    private void Start()
    {
        // Get PlayerBoardManager Reference
        GameObject[] boardManagers = GameObject.FindGameObjectsWithTag("BoardManager");
        foreach (GameObject ob in boardManagers)
        {
            if (ob.gameObject.scene.handle == gameObject.scene.handle)
                boardManager = ob.GetComponent<PlayerBoardManager>();
        }

        if (isServer)
        {
            GameManager.OnStartGame += GameManager_OnStartGame;
        }
    }

    private void Update()
    {
        if (hasAuthority)
        {
            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.toggleScores, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                if (!statsActive)
                {
                    statsActive = true;

                    // SHOW STATS FROM ALL PLAYERS
                    if(OnShowStats != null)
                        OnShowStats.Invoke();
                }
                else
                {
                    statsActive = false;

                    // CLOSE STATS FROM ALL PLAYERS
                    if(OnHideStats != null)
                        OnHideStats.Invoke();
                }
            }

            if (Input.GetKeyDown(KeyCode.G))
            {
                // TOGGLE MOVEMENT SETTINGS ON AND OFF
                if(OnShowMovementSettings != null)
                    OnShowMovementSettings.Invoke(new SettingsData(ClientInstance.Instance.selectedChampionID, this.gameObject));
            }

            if (Input.GetKeyDown(KeyCode.P))
            {
                // TOGGLE MOVEMENT SETTINGS ON AND OFF
                if (OnProSettings != null)
                    OnProSettings.Invoke(new SettingsData(ClientInstance.Instance.selectedChampionID, this.gameObject));
            }
        }
    }



    // ***** EVENT CALLBACK METHODS *****

    public void GameManager_OnStartGame()
    {
        ResetStats();
    }

    [Server]
    private void GameManager_OnStartGame(GameData gameData)
    {
        if (gameData.sceneHandle == gameObject.scene.handle)
        {
            ResetStats();
        }
    }
}

public struct SettingsData
{
    public int championID;
    public GameObject player;

    public SettingsData(int championID, GameObject player)
    {
        this.championID = championID;
        this.player = player;
    }
}


