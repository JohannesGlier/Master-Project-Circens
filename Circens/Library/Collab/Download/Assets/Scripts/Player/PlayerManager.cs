using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using FirstGearGames.LobbyAndWorld.Clients;
using FirstGearGames.LobbyAndWorld.Lobbies;
using FirstGearGames.Mirrors.FixingNetworkIdentityReferences;
using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : NetworkBehaviour
{
    private int maxHealth = 100;
    [SyncVar]
    public int currentHealth = 0;
    [SyncVar]
    public Team team;   

    [SerializeField]
    private MeshRenderer playerBody;
    [SerializeField]
    private MeshRenderer weapon;
    [SerializeField]
    private Collider col;

    [SerializeField]
    private GameObject dieEffectRed;
    [SerializeField]
    private GameObject dieEffectBlue;

    [SerializeField]
    private MeshRenderer renderer;
    [SerializeField]
    private Material team_red_mat;
    [SerializeField]
    private Material team_blue_mat;

    // store all players that have damaged you and the current timestamp as well
    private Dictionary<uint, float> registeredAssists = new Dictionary<uint, float>();
    

    public static event Action<uint> OnCancelHooks;
    public static event Action<PlayerData> OnPlayerDied;
    public static event Action OnPlayerRespawned;
    public static event Action<MenuData> OnShowMenu;
    public static event Action<MenuData> OnHideMenu;
    public bool active = false;



    // ***** UNITY METHODS *****

    private void Start()
    {
        Debug.Log("Player Scene Handle: " + gameObject.scene.handle);
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach(GameObject gameManager in gameManagers)
        {
            if(gameManager.gameObject.scene.handle == gameObject.scene.handle)
                team = gameManager.GetComponent<GameManager>().GetTeamForPlayer(GetComponent<NetworkIdentity>().netId);
        }

        ApplyTagAndMaterial();
        currentHealth = maxHealth;
    }

    private void OnEnable()
    {
        GameManager.OnStartGame += GameManager_OnStartGame;
    }

    private void OnDisable()
    {
        GameManager.OnStartGame -= GameManager_OnStartGame;
    }

    private void ApplyTagAndMaterial()
    {
        switch (team)
        {
            case Team.RED: this.gameObject.tag = "Player_Red"; renderer.material = team_red_mat; break;
            case Team.BLUE: this.gameObject.tag = "Player_Blue"; renderer.material = team_blue_mat; break;
            case Team.NONE: this.gameObject.tag = "Player"; Debug.Log("Player has no team and no tag"); break;
            default: Debug.Log("Error when trying to assign a tag"); break;
        }
    }

    private void Update()
    {
        if (hasAuthority)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!active)
                {
                    OnShowMenu.Invoke(new MenuData(this.gameObject));
                    active = true;
                }
                else
                {
                    OnHideMenu.Invoke(new MenuData(this.gameObject));
                    active = false;
                }
            }
        }
    }



    // === MENU METHODS ===

    public void StartMatch()
    {
        CmdStartMatch();
    }

    [Command]
    public void CmdStartMatch(NetworkConnectionToClient conn = null)
    {
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach (GameObject gameManager in gameManagers)
        {
            if (gameManager.gameObject.scene.handle == gameObject.scene.handle)
            {
                gameManager.GetComponent<GameManager>().StartCountdown(conn);
                return;
            }
        }
    }

    public void SwitchTeam()
    {
        CmdSwitchTeam();
    }

    [Command]
    public void CmdSwitchTeam(NetworkConnectionToClient conn = null)
    {      
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach (GameObject gameManager in gameManagers)
        {
            if (gameManager.gameObject.scene.handle == gameObject.scene.handle)
            {
                gameManager.GetComponent<GameManager>().SwitchTeam(conn);
                return;
            }
        }
    }



    // ***** START GAME *****

    [Server]
    public void GameManager_OnStartGame(GameData gameData)
    {
        if(gameData.sceneHandle == gameObject.scene.handle)
            RpcStartGame();
    }

    [ClientRpc]
    private void RpcStartGame()
    {
        if(hasAuthority)
            Die(team, this.gameObject.GetComponent<NetworkIdentity>().netId);
    }



    // ***** SWITCH TEAM *****

    [Server]
    public void SwitchTeam(uint playerID)
    {
        // Find Player
        GameObject targetPlayer = null;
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

        // Switch Tags and Color
        if(targetPlayer != null)
        {
            if (targetPlayer.GetComponent<PlayerManager>().team == Team.RED)
                targetPlayer.GetComponent<PlayerManager>().team = Team.BLUE;
            else
                targetPlayer.GetComponent<PlayerManager>().team = Team.RED;

            targetPlayer.GetComponent<PlayerManager>().ApplyTagAndMaterial();
            targetPlayer.GetComponent<PlayerStats>().ResetStats();
        }

        RpcSwitchTeam(playerID);
    }

    [ClientRpc]
    public void RpcSwitchTeam(uint playerID)
    {
        // Find Player
        GameObject targetPlayer = null;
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

        // Switch Tags and Color
        if (targetPlayer != null)
        {           
            if (targetPlayer.GetComponent<PlayerManager>().team == Team.RED)
                targetPlayer.GetComponent<PlayerManager>().team = Team.BLUE;
            else
                targetPlayer.GetComponent<PlayerManager>().team = Team.RED;
            
            targetPlayer.GetComponent<PlayerManager>().ApplyTagAndMaterial();
            targetPlayer.GetComponent<PlayerManager>().Die(targetPlayer.GetComponent<PlayerManager>().team, playerID);
        }
    }



    // ***** DAMAGE / DYING / RESPAWNING *****

    /**
     * targetPlayerID = id von getroffenen Spieler
     * damagingPlayerID = id von Spieler, der den Schaden ausgeteilt hat
     */
    [ClientRpc]
    public void RpcTakeDamage(int damage, Team team, uint targetPlayerID, uint damagingPlayerID)
    {
        currentHealth -= damage;

        if(currentHealth <= 0)
        {
            // Dying & Respawning
            Die(team, targetPlayerID);

            UpdatePlayerStats(team, targetPlayerID, damagingPlayerID);
        }
        else
            RegisterAssist(damagingPlayerID);      
    }

    private void Die(Team team, uint netID)
    {
        // Only call event on the client who has authority
        if (hasAuthority && OnPlayerDied != null)
            OnPlayerDied.Invoke(new PlayerData(this.gameObject, gameObject.scene.handle));

        // Raise event on all clients and cancel hooks that are on the dead player
        if(OnCancelHooks != null)
            OnCancelHooks.Invoke(netID);

        // Disable Components on all clients
        EnableComponents(false);

        // Spawn Particle Effect on all clients
        SpawnDieParticleEffect(team);

        currentHealth = maxHealth;

        // Let player respawn by server
        CmdRespawnPlayer(netID, team);
    }

    [Command]
    public void CmdRespawnPlayer(uint netID, Team team)
    {
        Debug.Log("Respawn");

        // FIND THE RIGHT PLAYER SPAWN MANAGER
        PlayerSpawnManager manager = null;
        GameObject[] spawnManagers = GameObject.FindGameObjectsWithTag("SpawnManager");
        foreach(GameObject spawnManager in spawnManagers)
        {
            if (spawnManager.gameObject.scene.handle == gameObject.scene.handle)
                manager = spawnManager.GetComponent<PlayerSpawnManager>();
        }

        Transform spawnPoint = null;
        if (manager != null)
        {
            // GET RANDOM SPAWNPOINT        
            if (team == Team.RED)
                spawnPoint = manager.GetRandomSpawnPointRed();
            else
                spawnPoint = manager.GetRandomSpawnPointBlue();
        }
        else
            Debug.Log("PlayerSpawnManager not found");

        // FIND PLAYER
        GameObject targetPlayer = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach(GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == netID)
                targetPlayer = player;
        }
        if (targetPlayer == null)
        {
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == netID)
                    targetPlayer = player;
            }
        }

        // SET NEW POSITION
        if (targetPlayer != null)
        {
            targetPlayer.transform.position = spawnPoint.position;
            targetPlayer.transform.rotation = spawnPoint.rotation;
            Physics.SyncTransforms();            
            StartCoroutine(DeathTime());
        }
        else
        {
            Debug.Log("Player not found");
        }
    }

    [Server]
    private IEnumerator DeathTime()
    {
        yield return new WaitForSeconds(GameManager.RESPAWN_TIME);
        // ENABLE ALL COMPONENTS AFTER RESPAWN
        RpcEnableComponents();
    }

    [ClientRpc]
    public void RpcEnableComponents()
    {
        // Only call event on the client who has authority
        if (hasAuthority)
            OnPlayerRespawned.Invoke();

        // Enable components on all clients
        EnableComponents(true);
    }

    private void UpdatePlayerStats(Team team, uint killedPlayerID, uint killerPlayerID)
    {
        // Merke dir alle gültigen asissts in dieser Liste
        List<uint> assistIDs = new List<uint>();

        GameManager gm = null;
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach (GameObject gameManager in gameManagers)
        {
            if (gameManager.gameObject.scene.handle == gameObject.scene.handle)
                gm = gameManager.GetComponent<GameManager>();
        }

        // Iteriere über alle registrierten Assists
        foreach (KeyValuePair<uint, float> k in registeredAssists)
        {
            // Ist der Assist innerhalb des Zeitfensters und nicht von dem Spieler, der den kill gemacht hat?
            if (gm.currentTime - k.Value <= GameManager.ASSIST_TIME && k.Key != killerPlayerID)
            {
                // Gültiger assist
                assistIDs.Add(k.Key);
            }
        }

        // Kopiere Liste in Array, um es anschließend über das Netzwerk zu schicken
        uint[] assistIDsArray = new uint[assistIDs.Count];
        for(int i = 0; i < assistIDs.Count; i++)
        {
            assistIDsArray[i] = assistIDs[i];
        }

        // Löse Event aus | GlobalScoreTracker reagiert auf event
        CmdPlayerKilledEvent(team, assistIDsArray, killedPlayerID, killerPlayerID);
    }

    [Command]
    private void CmdPlayerKilledEvent(Team team, uint[] assistIDs, uint killedPlayerID, uint killerPlayerID)
    {
        GameObject[] scoreManagers = GameObject.FindGameObjectsWithTag("ScoreManager");
        foreach (GameObject scoreManager in scoreManagers)
        {
            if (scoreManager.gameObject.scene.handle == gameObject.scene.handle)
            {
                if (team == Team.RED)
                    scoreManager.GetComponent<GlobalScoreTracker>().PlayerManager_OnPlayerKilled(true, assistIDs, killerPlayerID, killedPlayerID);
                else
                    scoreManager.GetComponent<GlobalScoreTracker>().PlayerManager_OnPlayerKilled(false, assistIDs, killerPlayerID, killedPlayerID);
            }
        }
    }

    private void RegisterAssist(uint assistingPlayerID)
    {
        Debug.Log("Register Assist");
        GameManager gameManager = GameObject.FindGameObjectWithTag("GameManager").GetComponent<GameManager>();

        if (!registeredAssists.ContainsKey(assistingPlayerID))
            registeredAssists.Add(assistingPlayerID, gameManager.currentTime); // Add current time
        else
            registeredAssists[assistingPlayerID] = gameManager.currentTime;    // add current time
    }

    private void EnableComponents(bool enable)
    {
        playerBody.enabled = enable;
        weapon.enabled = enable;
        col.enabled = enable;
    }

    private void SpawnDieParticleEffect(Team team)
    {
        if (team == Team.RED)
            Instantiate(dieEffectRed, transform.position, transform.rotation);
        else
            Instantiate(dieEffectBlue, transform.position, transform.rotation);
    }
}

public struct MenuData
{
    public GameObject player;

    public MenuData(GameObject player)
    {
        this.player = player;
    }
}

public struct PlayerData
{
    public GameObject player;
    public int sceneHandle;

    public PlayerData(GameObject player, int sceneHandle)
    {
        this.player = player;
        this.sceneHandle = sceneHandle;
    }
}
