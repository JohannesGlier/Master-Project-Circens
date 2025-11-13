using FirstGearGames.FlexSceneManager;
using FirstGearGames.FlexSceneManager.Events;
using FirstGearGames.FlexSceneManager.LoadUnloadDatas;
using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases;
using FirstGearGames.LobbyAndWorld.Lobbies;
using FirstGearGames.LobbyAndWorld.Clients;

public class GameManager : NetworkBehaviour
{
    // EVENTS
    public static event Action<GameData> OnStartGame;
    public static event Action<GameData> OnStopGame;

    // INSPECTOR VARIABLES
    [Header("Champion Prefabs")]
    [SerializeField]
    private GameObject[] playerGamePrefabs;
    [SerializeField]
    private GameObject spectatorPrefab;

    [Header("Manager References")]    
    [SerializeField]
    private PlayerSpawnManager spawnManager;
    [SerializeField]
    private PlayerBoardManager playerBoardManager;

    [Header("UI References")]
    [SerializeField]
    private Text countdownText;

    // Syncvars
    [Header("Sync Vars")]
    [SyncVar] public float currentTime;
    [SyncVar] public float countdownTime = 3;

    // List of red and blue players
    [SyncVar] public readonly SyncList<uint> redPlayers = new SyncList<uint>();
    [SyncVar] public readonly SyncList<uint> bluePlayers = new SyncList<uint>();

    // CONSTANT VARIABLES
    public const int MAX_TEAM_SIZE = 5;

    public const float RESPAWN_TIME = 5f;
    public const float ASSIST_TIME = 8f;
    public const float ENABLE_FLAG_TIME = 0.8f;
    public const float FLAG_TIME_TEXT_DURATION = 2;
    public const float GAME_OVER_DURATION = 5;
    public const float RETURN_FLAG_TIMER = 7;
    public const float CAPTURED_FLAG_TIMER = 3;

    public const int WINNING_SCORE = 600;
    public const int KILL_POINTS = 3;
    public const int TOUCHING_FLAG_TICKETS = 45;
    public const int ALL_BASES_BONUS = 3;
    public const int ASSIST_POINTS = 0;
    public const int TOUCHING_FLAG_POINTS = 0;
    public const int CAPTURE_FLAG_POINTS = 0;

    // PRIVATE VARIABLES
    private bool countdown = false;
    private bool gameOver = false;

    //RoomDetails for this game. Only available on the server.
    private RoomDetails roomDetails = null;
    private LobbyNetwork lobbyNetwork = null;

    // Currently spawned player objects. Only exist on the server.
    private List<NetworkIdentity> spawnedPlayerObjects = new List<NetworkIdentity>();


    #region Initialization and Deinitialization.
    private void OnDestroy()
    {
        if (lobbyNetwork != null)
        {
            lobbyNetwork.OnClientJoinedRoom -= LobbyNetwork_OnClientStarted;
            lobbyNetwork.OnClientLeftRoom -= LobbyNetwork_OnClientLeftRoom;
        }

        redPlayers.Callback -= RedPlayers_Callback;
        bluePlayers.Callback -= BluePlayers_Callback;
        ScoreManager.OnGameOver -= GlobalScoreTracker_OnGameOver;
    }

    /// <summary>
    /// Initializes this script for use.
    /// </summary>
    /// <param name="roomDetails"></param>
    public void FirstInitialize(RoomDetails roomDetails, LobbyNetwork lobbynetwork)
    {
        this.roomDetails = roomDetails;
        lobbyNetwork = lobbynetwork;

        lobbyNetwork.OnClientStarted += LobbyNetwork_OnClientStarted;
        lobbyNetwork.OnClientLeftRoom += LobbyNetwork_OnClientLeftRoom;
    }

    /// <summary>
    /// Called when a client leaves the room.
    /// </summary>
    /// <param name="arg1"></param>
    /// <param name="arg2"></param>
    private void LobbyNetwork_OnClientLeftRoom(RoomDetails arg1, NetworkIdentity arg2)
    {
        //Destroy all of clients objects, except their client instance.
        for (int i = 0; i < spawnedPlayerObjects.Count; i++)
        {
            NetworkIdentity entry = spawnedPlayerObjects[i];
            //Entry is null. Remove and iterate next.
            if (entry == null)
            {
                spawnedPlayerObjects.RemoveAt(i);
                i--;
                continue;
            }

            //If same connection to client (owner) as client instance of leaving player.
            if (spawnedPlayerObjects[i].connectionToClient == arg2.connectionToClient)
            {
                //Destroy entry then remove from collection.

                if (entry.gameObject.tag == "Player_Red")
                    redPlayers.Remove(entry.netId);
                else
                    bluePlayers.Remove(entry.netId);

                NetworkServer.Destroy(entry.gameObject);
                spawnedPlayerObjects.RemoveAt(i);
                i--;
            }

        }
    }

    /// <summary>
    /// Called when a client starts a game.
    /// </summary>
    /// <param name="roomDetails"></param>
    /// <param name="client"></param>
    private void LobbyNetwork_OnClientStarted(RoomDetails roomDetails, NetworkIdentity client)
    {
        //Not for this room.
        if (roomDetails != this.roomDetails)
            return;

        //NetIdent is null or not a player.
        if (client == null || client.connectionToClient == null)
            return;

        /* POSSIBLY USEFUL INFORMATION!!!!!
         * POSSIBLY USEFUL INFORMATION!!!!!
         * If you want to wait until all players are in the scene
         * before spaning then check if roomDetails.StartedMembers.Count
         * is the same as roomDetails.MemberIds.Count. A member is considered
         * started AFTER they have loaded all of the scenes. */
        SpawnPlayer(client.connectionToClient);
    }


    #endregion



    // ***** PUBLIC METHODS *****

    public static List<GameObject> GetPlayerList(int sceneHandle)
    {
        List<GameObject> playerList = new List<GameObject>();

        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            if (player.scene.handle == sceneHandle)
                playerList.Add(player);
        }

        foreach (GameObject player in redPlayers)
        {
            if (player.scene.handle == sceneHandle)
                playerList.Add(player);
        }

        return playerList;
    }

    public static GameObject FindPlayerByID(uint playerID, int sceneHandle)
    {
        GameObject targetPlayer = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == playerID && player.scene.handle == sceneHandle)
                targetPlayer = player;
        }
        if (targetPlayer == null)
        {
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID && player.scene.handle == sceneHandle)
                    targetPlayer = player;
            }
        }

        return targetPlayer;
    }

    public void RemovePlayerFromList(uint playerID, Team team)
    {
        switch (team)
        {
            case Team.RED: redPlayers.Remove(playerID); break;
            case Team.BLUE: bluePlayers.Remove(playerID); break;
            case Team.NONE: Debug.Log("Can't Remove Player From List! No Valid Team"); break;
            default: Debug.Log("Can't Remove Player From List! No Valid Team"); break;
        }
    }

    public Team GetTeamForPlayer(uint playerNetID)
    {
        foreach (uint id in redPlayers)
        {
            if (id == playerNetID)
                return Team.RED;
        }
        foreach (uint id in bluePlayers)
        {
            if (id == playerNetID)
                return Team.BLUE;
        }
        return Team.NONE;
    }



    // ***** UNITY METHODS *****

    private void Awake()
    {
        redPlayers.Callback += RedPlayers_Callback;
        bluePlayers.Callback += BluePlayers_Callback;
        ScoreManager.OnGameOver += GlobalScoreTracker_OnGameOver;
    }

    private void Update()
    {
        if (isServer)
        {
            currentTime += Time.deltaTime;

            if (countdown)
            {
                RpcUpdateCountdownText();
                countdownTime -= Time.deltaTime;

                if(countdownTime <= 0)
                {
                    RpcHideCountdownText();

                    countdown = false;
                    countdownTime = 3;

                    StartGame();
                }
            }
        }
    }



    // ***** RPC METHODS *****

    [ClientRpc]
    private void RpcUpdateCountdownText()
    {
        countdownText.text = countdownTime.ToString("F0");
    }

    [ClientRpc]
    private void RpcHideCountdownText()
    {
        countdownText.text = "";
    }



    // ***** EVENT CALLBACK METHODS *****

    [Server]
    public void GlobalScoreTracker_OnGameOver(GameOverData gameOverData)
    {
        if (gameOverData.sceneHandle == gameObject.scene.handle && !gameOver)
        {
            gameOver = true;

            // Play Victory and Defeat Sounds
            if(gameOverData.winningTeam == Team.BLUE)
            {
                foreach (NetworkIdentity netID in spawnedPlayerObjects)
                {
                    if(netID.gameObject.tag == "Player_Blue")
                        netID.gameObject.GetComponent<SoundManager>().RpcPlaySoundForMe("Victory", netID.gameObject.transform.position);
                    else
                        netID.gameObject.GetComponent<SoundManager>().RpcPlaySoundForMe("Defeat", netID.gameObject.transform.position);
                }
            }
            else
            {
                foreach (NetworkIdentity netID in spawnedPlayerObjects)
                {
                    if (netID.gameObject.tag == "Player_Blue")
                        netID.gameObject.GetComponent<SoundManager>().RpcPlaySoundForMe("Defeat", netID.gameObject.transform.position);
                    else
                        netID.gameObject.GetComponent<SoundManager>().RpcPlaySoundForMe("Victory", netID.gameObject.transform.position);
                }
            }
            
            StartCoroutine(ContinueGame());
        }
    }

    

    // ***** SPAWN PLAYER *****

    [Server]
    private void SpawnPlayer(NetworkConnectionToClient conn)
    {
        Debug.Log("Spawn Player");

        int selectedChampionID = GetSelectedChampionID(conn);

        // JOIN AS SPECTATOR
        if (selectedChampionID == -1)
        {
            Debug.Log("Joined as Spectator");
            SpawnSpectator(conn);
        }
        else
        {
            // Wenn nicht beide Teams voll sind, dann spawn player
            if (!(redPlayers.Count >= MAX_TEAM_SIZE && bluePlayers.Count >= MAX_TEAM_SIZE))
            {
                // Spawn Red or Blue
                if (SpawnRed()) 
                    SpawnRedPlayer(conn);
                else 
                    SpawnBluePlayer(conn);
            }
            else
            {
                // Beide Teams sind voll: Spectator
                Debug.Log("Both Teams are full. Spectator");
                SpawnSpectator(conn);
            }
        }
    } 

    [Server]
    private void SpawnSpectator(NetworkConnectionToClient conn)
    {
        NetworkIdentity spectator = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, spectatorPrefab);
        Physics.SyncTransforms();
        NetworkServer.Spawn(spectator.gameObject, conn);
    }

    [Server]
    private void SpawnRedPlayer(NetworkConnectionToClient conn)
    {
        int selectedChampionID = GetSelectedChampionID(conn);
        if (selectedChampionID < 0 || selectedChampionID >= playerGamePrefabs.Length)
            selectedChampionID = 0;

        Transform spawnPoint = spawnManager.GetRandomSpawnPointRed();
        NetworkIdentity player = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, playerGamePrefabs[selectedChampionID], spawnPoint.position, spawnPoint.rotation);
        Physics.SyncTransforms();
        NetworkServer.Spawn(player.gameObject, conn);

        SetHealthbarColor(player.gameObject, true);
        SetInvertedHealthUI(player.gameObject, true);
        SetShield(player.gameObject);
        SetDropFlagLayerForLateJoiners(player.gameObject);
        SetPlayerLayerForLateJoiners(player.gameObject);

        redPlayers.Add(player.netId);
        spawnedPlayerObjects.Add(player);
    }

    [Server]
    private void SpawnBluePlayer(NetworkConnectionToClient conn)
    {
        int selectedChampionID = GetSelectedChampionID(conn);
        if (selectedChampionID < 0 || selectedChampionID >= playerGamePrefabs.Length)
            selectedChampionID = 0;

        Transform spawnPoint = spawnManager.GetRandomSpawnPointBlue();
        NetworkIdentity player = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, playerGamePrefabs[selectedChampionID], spawnPoint.position, spawnPoint.rotation);
        Physics.SyncTransforms();
        NetworkServer.Spawn(player.gameObject, conn);

        SetHealthbarColor(player.gameObject, false);
        SetInvertedHealthUI(player.gameObject, false);
        SetShield(player.gameObject);
        SetDropFlagLayerForLateJoiners(player.gameObject);
        SetPlayerLayerForLateJoiners(player.gameObject);

        bluePlayers.Add(player.netId);
        spawnedPlayerObjects.Add(player);   
    }



    // ***** LATE JOINER METHODS (FOR SPAWNING PLAYER) *****

    [Server]
    private void SetShield(GameObject player)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject p in bluePlayers)
        {
            if (p.scene.handle == gameObject.scene.handle)
            {
                if (p.TryGetComponent(out ShieldScript ss))
                {
                    if (ss.isShieldActive())
                    {
                        ss.SetShieldForLateJoiners(p.gameObject.tag, ss.currentHealth);
                    }
                    ss.SetShieldLayerForLateJoiners(p.gameObject.tag);
                }
            }
        }
        foreach (GameObject p in redPlayers)
        {
            if (p.scene.handle == gameObject.scene.handle)
            {
                if (p.TryGetComponent(out ShieldScript ss))
                {
                    if (ss.isShieldActive())
                    {
                        ss.SetShieldForLateJoiners(p.gameObject.tag, ss.currentHealth);
                    }
                    ss.SetShieldLayerForLateJoiners(p.gameObject.tag);
                }
            }
        }
    }

    [Server]
    private void SetHealthbarColor(GameObject player, bool red)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject p in bluePlayers)
        {
            if (p.scene.handle == gameObject.scene.handle)
            {
                p.GetComponent<PlayerManager>().TargetSetHealthbarColor(player, red);
            }
        }
        foreach (GameObject p in redPlayers)
        {
            if (p.scene.handle == gameObject.scene.handle)
            {
                p.GetComponent<PlayerManager>().TargetSetHealthbarColor(player, red);
            }
        }
    }

    [Server]
    private void SetDropFlagLayerForLateJoiners(GameObject player)
    {
        if(player.scene.handle == gameObject.scene.handle)
            player.GetComponent<PlayerManager>().TargetSetDropFlagLayerForLateJoiners();
    }

    [Server]
    private void SetPlayerLayerForLateJoiners(GameObject player)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject p in bluePlayers)
        {
            if (p.scene.handle == gameObject.scene.handle && !p.GetComponent<ChampionSelection>().IsInsideSafezone())
                player.GetComponent<ChampionSelection>().TargetChangeLayerForLateJoinersBlue(p);
        }
        foreach (GameObject p in redPlayers)
        {
            if (p.scene.handle == gameObject.scene.handle && !p.GetComponent<ChampionSelection>().IsInsideSafezone())
                player.GetComponent<ChampionSelection>().TargetChangeLayerForLateJoinersRed(p);
        }
    }

    [Server]
    private void SetInvertedHealthUI(GameObject player, bool red)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");

        foreach (GameObject p in bluePlayers)
        {
            if (p.scene.handle == gameObject.scene.handle)
            {
                p.GetComponent<PlayerManager>().TargetSetInvertedHealthUI(player, red);
            }
        }
    }

    

    // ***** ESC MENU METHODS *****

    [Server]
    public void SwitchChampionRed(NetworkConnectionToClient conn, int selectedChampionID)
    {
        // Find my PlayerObject
        GameObject myPlayerObject = null;
        PlayerStatsData stats = null;
        foreach (NetworkIdentity netID in conn.clientOwnedObjects)
        {
            if(netID.gameObject.tag == "Player_Red")
            {
                myPlayerObject = netID.gameObject;

                // Save Player Stats
                PlayerStats playerStats = myPlayerObject.GetComponent<PlayerStats>();
                stats = new PlayerStatsData(playerStats.score, playerStats.kills, playerStats.assists, playerStats.deaths, playerStats.capturedFlags, playerStats.bases, playerStats.touchedFlags);
                
                redPlayers.Remove(netID.netId);
                spawnedPlayerObjects.Remove(netID);
            }
        }

        // Destroy old Champion
        NetworkServer.Destroy(myPlayerObject);

        // Spawn new Champion
        Transform spawnPoint = spawnManager.GetRandomSpawnPointRed();
        NetworkIdentity player = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, playerGamePrefabs[selectedChampionID], spawnPoint.position, spawnPoint.rotation);
        Physics.SyncTransforms();
        NetworkServer.Spawn(player.gameObject, conn);

        if(stats != null)
            player.gameObject.GetComponent<PlayerStats>().CopyStats(stats.score, stats.kills, stats.assists, stats.deaths, stats.capturedFlags, stats.bases, stats.touchedFlags);
        SetHealthbarColor(player.gameObject, true);
        SetInvertedHealthUI(player.gameObject, true);
        SetShield(player.gameObject);
        SetDropFlagLayerForLateJoiners(player.gameObject);
        SetPlayerLayerForLateJoiners(player.gameObject);

        redPlayers.Add(player.netId);
        spawnedPlayerObjects.Add(player);
    }

    [Server]
    public void SwitchChampionBlue(NetworkConnectionToClient conn, int selectedChampionID)
    {
        // Find my PlayerObject
        GameObject myPlayerObject = null;
        PlayerStatsData stats = null;
        foreach (NetworkIdentity netID in conn.clientOwnedObjects)
        {
            if (netID.gameObject.tag == "Player_Blue")
            {
                myPlayerObject = netID.gameObject;

                // Save Player Stats
                PlayerStats playerStats = myPlayerObject.GetComponent<PlayerStats>();
                stats = new PlayerStatsData(playerStats.score, playerStats.kills, playerStats.assists, playerStats.deaths, playerStats.capturedFlags, playerStats.bases, playerStats.touchedFlags);

                bluePlayers.Remove(netID.netId);
                spawnedPlayerObjects.Remove(netID);
            }
        }

        // Destroy old Champion
        NetworkServer.Destroy(myPlayerObject);

        // Spawn new Champion
        Transform spawnPoint = spawnManager.GetRandomSpawnPointBlue();
        NetworkIdentity player = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, playerGamePrefabs[selectedChampionID], spawnPoint.position, spawnPoint.rotation);
        Physics.SyncTransforms();
        NetworkServer.Spawn(player.gameObject, conn);

        if (stats != null)
            player.gameObject.GetComponent<PlayerStats>().CopyStats(stats.score, stats.kills, stats.assists, stats.deaths, stats.capturedFlags, stats.bases, stats.touchedFlags);
        SetHealthbarColor(player.gameObject, false);
        SetInvertedHealthUI(player.gameObject, false);
        SetShield(player.gameObject);
        SetDropFlagLayerForLateJoiners(player.gameObject);
        SetPlayerLayerForLateJoiners(player.gameObject);

        bluePlayers.Add(player.netId);
        spawnedPlayerObjects.Add(player); 
    }

    [Server]
    public void SwitchTeam(NetworkConnectionToClient conn)
    {
        Debug.Log("Switch Team");

        // Find player and switch team
        foreach(NetworkIdentity netID in conn.clientOwnedObjects)
        {
            foreach (uint id in redPlayers)
            {
                if (id == netID.netId)
                {
                    redPlayers.Remove(id);
                    bluePlayers.Add(id);
                    netID.gameObject.GetComponent<PlayerManager>().SwitchTeam(id);
                    return;
                }
            }
            foreach (uint id in bluePlayers)
            {
                if (id == netID.netId)
                {
                    bluePlayers.Remove(id);
                    redPlayers.Add(id);
                    netID.gameObject.GetComponent<PlayerManager>().SwitchTeam(id);
                    return;
                }
            }
        }
    }

    [Server]
    public void StartCountdown(NetworkConnectionToClient conn)
    {
        // Start Countdown (Siehe Update Methode)
        countdown = true;
    }

    [Server]
    public void StartGame()
    {
        Debug.Log("Start Game");

        // GlobalScoreTracker setzt score zurück
        GameObject[] scoreManagers = GameObject.FindGameObjectsWithTag("ScoreManager");
        foreach(GameObject scoreManager in scoreManagers)
        {
            if (scoreManager.gameObject.scene.handle == gameObject.scene.handle)
                scoreManager.GetComponent<ScoreManager>().GameManager_OnStartGame(new GameData(gameObject.scene.handle));
        }

        // PlayerManager kümmert sich um Spieler
        // PlayerStats setzt score zurück
        // FlagManager resettet flags
        foreach(NetworkIdentity netID in spawnedPlayerObjects)
        {            
            netID.gameObject.GetComponent<PlayerStats>().GameManager_OnStartGame();         
            netID.gameObject.GetComponent<PlayerManager>().GameManager_OnStartGame(new GameData(gameObject.scene.handle));
            netID.gameObject.GetComponent<FlagManager>().GameManager_OnStartGame();
        }
    }

    [Server]
    public void LeaveGame(NetworkConnectionToClient conn)
    {
        Debug.Log("Leave Game");

        // Find player and remove him from list
        foreach (NetworkIdentity netID in conn.clientOwnedObjects)
        {
            foreach (uint id in redPlayers)
            {
                if (id == netID.netId)
                {
                    redPlayers.Remove(id);
                    return;
                }
            }
            foreach (uint id in bluePlayers)
            {
                if (id == netID.netId)
                {
                    bluePlayers.Remove(id);
                    return;
                }
            }
        }
    }



    // ***** HELPER METHOD *****

    private int GetSelectedChampionID(NetworkConnectionToClient conn)
    {
        int selectedChampionID = 0;
        foreach (NetworkIdentity netID in conn.clientOwnedObjects)
        {
            if (netID.gameObject.tag == "ClientInstance")
                selectedChampionID = netID.gameObject.GetComponent<ClientInstance>().selectedChampionID;
        }

        return selectedChampionID;
    }

    private bool SpawnRed()
    {
        if (redPlayers.Count >= bluePlayers.Count)
            return false;  // Spawn Blue
        else
            return true;   // Spawn Red       
    }

    [Server]
    private IEnumerator ContinueGame()
    {
        if (OnStopGame != null)
            OnStopGame.Invoke(new GameData(gameObject.scene.handle));

        RpcStopGame(true);

        yield return new WaitForSecondsRealtime(GAME_OVER_DURATION);

        RpcStopGame(false);

        if (OnStartGame != null)
            OnStartGame.Invoke(new GameData(gameObject.scene.handle));

        gameOver = false;
    }

    [ClientRpc]
    private void RpcStopGame(bool stop)
    {
        if (stop)
            Time.timeScale = 0;
        else
            Time.timeScale = 1;
    }



    // ***** CALLBACKS *****

    private void RedPlayers_Callback(SyncList<uint>.Operation op, int itemIndex, uint oldItem, uint newItem)
    {
        switch (op)
        {
            /* Value was added at itemIndex.
            * Value is newItem. */
            case SyncList<uint>.Operation.OP_ADD:
                break;
            /* List was cleared, no items exist. */
            case SyncList<uint>.Operation.OP_CLEAR:
                break;
            /* Value was inserted at itemIndex.
             * Value is newItem. */
            case SyncList<uint>.Operation.OP_INSERT:
                break;
            /* Item was removed from itemIndex.
             * Value removed is oldItem. */
            case SyncList<uint>.Operation.OP_REMOVEAT:
                break;
            /* ItemValuewas replaced/set at itemIndex.
            * Replaced value is oldItem, new value is newItem. */
            case SyncList<uint>.Operation.OP_SET:
                break;
        }
    }

    private void BluePlayers_Callback(SyncList<uint>.Operation op, int itemIndex, uint oldItem, uint newItem)
    {
        switch (op)
        {
            /* Value was added at itemIndex.
            * Value is newItem. */
            case SyncList<uint>.Operation.OP_ADD:
                break;
            /* List was cleared, no items exist. */
            case SyncList<uint>.Operation.OP_CLEAR:
                break;
            /* Value was inserted at itemIndex.
             * Value is newItem. */
            case SyncList<uint>.Operation.OP_INSERT:
                break;
            /* Item was removed from itemIndex.
             * Value removed is oldItem. */
            case SyncList<uint>.Operation.OP_REMOVEAT:
                break;
            /* ItemValuewas replaced/set at itemIndex.
            * Replaced value is oldItem, new value is newItem. */
            case SyncList<uint>.Operation.OP_SET:
                break;
        }
    }
}

public struct GameData
{
    public int sceneHandle;

    public GameData(int sceneHandle)
    {
        this.sceneHandle = sceneHandle;
    }
}

public class PlayerStatsData
{
    public int score;
    public int kills;
    public int assists;
    public int deaths;
    public int capturedFlags;
    public int bases;
    public int touchedFlags;

    public PlayerStatsData(int score, int kills, int assists, int deaths, int capturedFlags, int bases, int touchedFlags)
    {
        this.score = score;
        this.kills = kills;
        this.assists = assists;
        this.deaths = deaths;
        this.capturedFlags = capturedFlags;
        this.bases = bases;
        this.touchedFlags = touchedFlags;
    }
}


