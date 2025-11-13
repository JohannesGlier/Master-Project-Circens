using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FirstGearGames.LobbyAndWorld.Clients;
using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;

public class PlayerManager : NetworkBehaviour
{
    // EVENTS
    public static event Action<uint> OnCancelHooks;
    public static event Action<PlayerData> OnPlayerDied;
    public static event Action OnPlayerRespawned;
    public static event Action<PlayerSpawnData> OnPlayerSpawned;
    public static event Action<MenuData> OnShowMenu;
    public static event Action<MenuData> OnHideMenu;

    // INSPECTOR VARIABLES
    [Header("Champion Identifier")]
    [SerializeField]
    private int championID;

    [Header("Health Settings")]   
    [SerializeField]
    private int maxHealth = 100;   // Differs from champion to champion
    [SerializeField]
    private Material summerTeamMat;    // Make them Material
    [SerializeField]
    private Material winterTeamMat;    // Make them Material

    [Header("Healthbar References")]
    [SerializeField]
    private Stat healthBar;
    [SerializeField]
    private TMP_Text nameText;
    [SerializeField]
    private Image fill;

    [Header("Sync Vars")]
    [SyncVar(hook = nameof(UpdateHealthbar))]
    public int currentHealth = 0;
    [SyncVar(hook = nameof(SetColorOfHealthbar))]
    public Team team;
    [SyncVar(hook = nameof(SetPlayerNameText))]
    public string playerName;

    [Header("Components To Disable When Dead")]
    [SerializeField]
    private MeshRenderer[] weapon;
    [SerializeField]
    private MeshRenderer[] renderer;
    [SerializeField]
    private MeshRenderer[] hair_renderer;
    [SerializeField]
    private MeshRenderer[] cable_renderer;
    [SerializeField]
    private GameObject healthCanvas;
    [SerializeField]
    private Collider col;

    [Header("Champion Materials")]
    [SerializeField]
    private Material team_red_mat;
    [SerializeField]
    private Material team_blue_mat;
    [SerializeField]
    private Material team_red_hair_mat;
    [SerializeField]
    private Material team_blue_hair_mat;
    [SerializeField]
    private Material cable_mat;

    [Header("Particle Effects")]
    [SerializeField]
    private GameObject dieEffectRed;
    [SerializeField]
    private GameObject dieEffectBlue;
    [SerializeField]
    private GameObject healEffect;
    [SerializeField]
    private GameObject respawnEffect;    

    // PRIVATE VARIABLES
    private MeshRenderer playerBody;
    private PlayerBoardManager boardManager;
    private AudioManager audioManager;
    private ScoreManager scoreManager;
    private Dictionary<uint, float> registeredAssists = new Dictionary<uint, float>(); // stores all players that have damaged you with the current timestamp   
    private bool menuActive = false;    // Determines if the menu is active
    private bool dead = false;
    [HideInInspector] public bool isInBase = false;
    


    // ***** PUBLIC METHODS *****

    public void ChangeMaxHealth(int value)
    {
        maxHealth = value;
        currentHealth = maxHealth;

        healthBar.MaxVal = currentHealth;
        healthBar.CurrentVal = currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public bool IsDead()
    {
        return dead;
    }

    public void SetMenuActive(bool active)
    {
        menuActive = active;
    }

    public int GetChampionID()
    {
        return championID;
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        GameManager.OnStartGame += GameManager_OnStartGame;
        FlagManager.OnFlagCaptured += FlagManager_OnFlagCaptured;

        Debug.Log("Player Scene Handle: " + gameObject.scene.handle);

        // Get PlayerBoardManager Reference
        GameObject[] boardManagers = GameObject.FindGameObjectsWithTag("BoardManager");
        foreach (GameObject ob in boardManagers)
        {
            if (ob.gameObject.scene.handle == gameObject.scene.handle)
                boardManager = ob.GetComponent<PlayerBoardManager>();
        }

        // Get Team Tag from GameManager
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach(GameObject gameManager in gameManagers)
        {
            if (gameManager.gameObject.scene.handle == gameObject.scene.handle)
                team = gameManager.GetComponent<GameManager>().GetTeamForPlayer(GetComponent<NetworkIdentity>().netId);
        }

        // Get ScoreManager Reference
        GameObject[] scoreManagers = GameObject.FindGameObjectsWithTag("ScoreManager");
        foreach (GameObject ob in scoreManagers)
        {
            if (ob.gameObject.scene.handle == gameObject.scene.handle)
                scoreManager = ob.GetComponent<ScoreManager>();
        }

        // Apply Team Tag and corresponding Material
        ApplyTagAndMaterialAndLayer();

        // Invert Camera For Blue Players
        if (team == Team.BLUE)
            InvertCameraBlueTeam();

        // Set CurrentHealth Value and initialize Healhtbar UI
        currentHealth = maxHealth;
        healthBar.MaxVal = currentHealth;
        healthBar.CurrentVal = currentHealth;

        if (hasAuthority)
        {
            SetHealthbarColors();

            if (team == Team.BLUE)
            {
                RotateBases();  // Important! Must be executed before invertHealthCanvases, because boardManager.inverted is set there.
                InvertHealthCanvases();

                // For Sounds
                Vector3 rot = transform.Find("Collider").transform.rotation.eulerAngles;
                rot = new Vector3(rot.x, 180, rot.z);
                transform.Find("Collider").transform.rotation = Quaternion.Euler(rot);
            }
            else
            {
                // For Sounds --> Otherwise sounds get inverted
                Vector3 rot = transform.Find("Collider").transform.rotation.eulerAngles;
                rot = new Vector3(rot.x, 0, rot.z);
                transform.Find("Collider").transform.rotation = Quaternion.Euler(rot);
            }

            CmdSetHealth();
            CmdSetPlayerName();

            CmdAddPlayersToBoard(GetComponent<NetworkIdentity>().netId);    // Every player adds me on his PlayerBoard, I don't add me twice --> I add myself in the method after this
            CmdPlayerSpawned();         // Invoked PlayerSpawned Event, which is caught in PlayerBoard
            CmdUpdatePlayersBoard();    // Updates PlayerHealth on PlayerBoard
        }    
    }

    private void OnDisable()
    {
        GameManager.OnStartGame -= GameManager_OnStartGame;
        FlagManager.OnFlagCaptured -= FlagManager_OnFlagCaptured;
    }

    private void Update()
    {
        if (hasAuthority)
        {
            if (gameObject.tag == "Spectator")
                return;

            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.menu, true)))
            {
                if (!menuActive)
                {
                    OnShowMenu.Invoke(new MenuData(this.gameObject));
                    menuActive = true;
                }
                else
                {
                    OnHideMenu.Invoke(new MenuData(this.gameObject));
                    menuActive = false;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isServer && other.tag == "Spawnpoint")
            other.GetComponent<PlayerSpawnPoint>().SetFree(false);
        else if(isServer && other.tag == "Ground_Trigger")
            RespawnPlayer(GetComponent<NetworkIdentity>().netId, team);
    }

    private void OnTriggerStay(Collider other)
    {
        if (isServer && other.tag == "Spawnpoint")
            other.GetComponent<PlayerSpawnPoint>().SetFree(false);
    }

    private void OnTriggerExit(Collider other)
    {
        if (isServer && other.tag == "Spawnpoint")
            other.GetComponent<PlayerSpawnPoint>().SetFree(true);
    }



    // ***** INITIALIZE METHODS *****

    private void RotateBases()
    {
        GameObject[] bases = GameObject.FindGameObjectsWithTag("Base");

        if (!boardManager.inverted)
        {
            foreach (GameObject b in bases)
            {
                if (b.scene.handle == gameObject.scene.handle)
                {
                    Vector3 rot = b.transform.rotation.eulerAngles;
                    rot = new Vector3(rot.x, rot.y + 180, rot.z);
                    b.transform.rotation = Quaternion.Euler(rot);
                }
            }
        }
    }

    private void ApplyTagAndMaterialAndLayer()
    {
        switch (team)
        {
            case Team.RED: 
                this.gameObject.tag = "Player_Red"; 

                foreach(MeshRenderer r in renderer)
                    r.material = team_red_mat;

                foreach (MeshRenderer r in hair_renderer)
                    r.material = team_red_hair_mat;

                foreach (MeshRenderer r in cable_renderer)
                    r.material = cable_mat;

                //gameObject.transform.Find("Collider").gameObject.layer = 16; 
                break;
            case Team.BLUE: 
                this.gameObject.tag = "Player_Blue";

                foreach (MeshRenderer r in renderer)
                    r.material = team_blue_mat;

                foreach (MeshRenderer r in hair_renderer)
                    r.material = team_blue_hair_mat;

                foreach (MeshRenderer r in cable_renderer)
                    r.material = cable_mat;

                //gameObject.transform.Find("Collider").gameObject.layer = 8; 
                break;
            case Team.NONE: 
                this.gameObject.tag = "Spectator"; 
                Debug.Log("Player has no team and no tag"); 
                break;
            default: 
                Debug.Log("Error when trying to assign a tag"); 
                break;
        }
    }

    public void InvertCameraBlueTeam()
    {
        GameObject cameraHolder = gameObject.transform.Find("CameraHolder").gameObject;
        Transform camTransform = cameraHolder.transform.Find("Main Camera");

        camTransform.localPosition = new Vector3(camTransform.localPosition.x, camTransform.localPosition.y, 16.4f);
        Vector3 rot = camTransform.rotation.eulerAngles;
        rot = new Vector3(rot.x, rot.y - 180, rot.z);
        camTransform.rotation = Quaternion.Euler(rot);

        if (hasAuthority && !boardManager.inverted)
        {
            GameObject playerBoard = boardManager.gameObject.transform.parent.gameObject;
            Vector3 rot2 = playerBoard.GetComponent<RectTransform>().rotation.eulerAngles;
            rot2 = new Vector3(rot2.x, rot2.y - 180, rot2.z);
            playerBoard.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot2);

            Vector3 rot4 = scoreManager.redScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
            rot4 = new Vector3(rot4.x, rot4.y + 180, rot4.z);
            scoreManager.redScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot4);

            Vector3 rot5 = scoreManager.blueScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
            rot5 = new Vector3(rot5.x, rot5.y - 180, rot5.z);
            scoreManager.blueScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot5);

            Vector3 rot9 = scoreManager.redBaseScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
            rot9 = new Vector3(rot9.x, rot9.y + 180, rot9.z);
            scoreManager.redBaseScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot9);

            Vector3 rot10 = scoreManager.blueBaseScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
            rot10 = new Vector3(rot10.x, rot10.y - 180, rot10.z);
            scoreManager.blueBaseScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot10);

            foreach (GameObject ob in boardManager.bluePlayers)
            {
                TMP_Text playerName_Text = ob.transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
                Vector3 rot3 = playerName_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot3 = new Vector3(rot3.x, rot3.y - 180, rot3.z);
                playerName_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot3);

                Text stats_Text = ob.transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                Vector3 rot6 = stats_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot6 = new Vector3(rot6.x, rot6.y + 180, rot6.z);
                stats_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot6);

                Text flags_Text = ob.transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                Vector3 rot7 = flags_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot7 = new Vector3(rot7.x, rot7.y + 180, rot7.z);
                flags_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot7);

                Text bases_Text = ob.transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                Vector3 rot8 = bases_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot8 = new Vector3(rot8.x, rot8.y + 180, rot8.z);
                bases_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot8);
            }

            foreach (GameObject ob in boardManager.redPlayers)
            {
                TMP_Text playerName_Text = ob.transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
                Vector3 rot3 = playerName_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot3 = new Vector3(rot3.x, rot3.y + 180, rot3.z);
                playerName_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot3);

                Text stats_Text = ob.transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                Vector3 rot6 = stats_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot6 = new Vector3(rot6.x, rot6.y - 180, rot6.z);
                stats_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot6);

                Text flags_Text = ob.transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                Vector3 rot7 = flags_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot7 = new Vector3(rot7.x, rot7.y - 180, rot7.z);
                flags_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot7);

                Text bases_Text = ob.transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                Vector3 rot8 = bases_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                rot8 = new Vector3(rot8.x, rot8.y - 180, rot8.z);
                bases_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot8);
            } 
        }    
    }

    public void InvertCameraRedTeam()
    {
        GameObject cameraHolder = gameObject.transform.Find("CameraHolder").gameObject;
        Transform camTransform = cameraHolder.transform.Find("Main Camera");

        camTransform.localPosition = new Vector3(camTransform.localPosition.x, camTransform.localPosition.y, -16.4f);
        Vector3 rot = camTransform.rotation.eulerAngles;
        rot = new Vector3(rot.x, rot.y + 180, rot.z);
        camTransform.rotation = Quaternion.Euler(rot);
    }

    private void SetHealthbarColors()
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
            {
                if (gameObject.tag == "Player_Blue")
                {
                    player.GetComponent<PlayerManager>().fill.material = winterTeamMat;
                }
                else
                {
                    player.GetComponent<PlayerManager>().fill.material = winterTeamMat;
                }
            }
        }
        foreach (GameObject player in redPlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
            {
                if (gameObject.tag == "Player_Blue")
                {
                    player.GetComponent<PlayerManager>().fill.material = summerTeamMat;
                }
                else
                {
                    player.GetComponent<PlayerManager>().fill.material = summerTeamMat;
                }
            }
        }
    }

    private void SetHealthbarColors2()
    {
        GameObject myPlayerObject = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        { 
            if (player.scene.handle == gameObject.scene.handle)
            {
                if (player.GetComponent<NetworkIdentity>().hasAuthority)
                {
                    myPlayerObject = player;
                }
            }
        }
        if (myPlayerObject == null)
        {
            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    if (player.GetComponent<NetworkIdentity>().hasAuthority)
                    {
                        myPlayerObject = player;
                    }
                }
            }
        }

        if(myPlayerObject == null)
            return;

        if(myPlayerObject.tag == "Player_Blue")
        {
            if (gameObject.tag == "Player_Blue")
            {
                gameObject.GetComponent<PlayerManager>().fill.material = winterTeamMat;
                myPlayerObject.GetComponent<PlayerManager>().fill.material = winterTeamMat;
            }
            else
            {
                gameObject.GetComponent<PlayerManager>().fill.material = summerTeamMat;
                myPlayerObject.GetComponent<PlayerManager>().fill.material = winterTeamMat;
            }
        }
        else
        {
            if(gameObject.tag == "Player_Red")
            {
                gameObject.GetComponent<PlayerManager>().fill.material = summerTeamMat;
                myPlayerObject.GetComponent<PlayerManager>().fill.material = summerTeamMat;
            }
            else
            {
                gameObject.GetComponent<PlayerManager>().fill.material = winterTeamMat;
                myPlayerObject.GetComponent<PlayerManager>().fill.material = summerTeamMat;
            }
        }

        foreach (GameObject player in bluePlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
            {
                if (!player.GetComponent<NetworkIdentity>().hasAuthority && myPlayerObject.tag == "Player_Blue" && player != gameObject)
                {
                    player.GetComponent<PlayerManager>().fill.material = winterTeamMat;
                }
                else if(!player.GetComponent<NetworkIdentity>().hasAuthority && myPlayerObject.tag == "Player_Red" && player != gameObject)
                {
                    player.GetComponent<PlayerManager>().fill.material = winterTeamMat;
                }
            }
        }
        foreach (GameObject player in redPlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
            {
                if (!player.GetComponent<NetworkIdentity>().hasAuthority && myPlayerObject.tag == "Player_Red" && player != gameObject)
                {
                    player.GetComponent<PlayerManager>().fill.material = summerTeamMat;
                }
                else if (!player.GetComponent<NetworkIdentity>().hasAuthority && myPlayerObject.tag == "Player_Blue" && player != gameObject)
                {
                    player.GetComponent<PlayerManager>().fill.material = summerTeamMat;
                }
            }
        }
    }

    private void InvertHealthCanvases()
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        if (!boardManager.inverted)
        {
            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    Transform healthUI = player.transform.Find("HealthUI");

                    Vector3 rot = healthUI.rotation.eulerAngles;
                    rot = new Vector3(rot.x, rot.y - 180, rot.z);
                    healthUI.rotation = Quaternion.Euler(rot);
                }
            }
       
            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    Transform healthUI = player.transform.Find("HealthUI");

                    Vector3 rot = healthUI.rotation.eulerAngles;
                    rot = new Vector3(rot.x, rot.y - 180, rot.z);
                    healthUI.rotation = Quaternion.Euler(rot);
                }
            }

            boardManager.inverted = true;
        }
        else
        {
            Transform healthUI = gameObject.transform.Find("HealthUI");

            Vector3 rot = healthUI.rotation.eulerAngles;
            rot = new Vector3(rot.x, rot.y - 180, rot.z);
            healthUI.rotation = Quaternion.Euler(rot);
        }
    }

    [Command]
    private void CmdPlayerSpawned(NetworkConnectionToClient sender = null)
    {
        GameObject ci = null;
        GameObject playerObject = null;
        foreach (NetworkIdentity netID in sender.clientOwnedObjects)
        {
            if (netID.gameObject.tag == "ClientInstance")
                ci = netID.gameObject;
            else if (netID.gameObject.tag == "Player" || netID.gameObject.tag == "Player_Blue" || netID.gameObject.tag == "Player_Red")
                playerObject = netID.gameObject;
        }

        if (ci != null && playerObject != null)
        {
            if (String.IsNullOrEmpty(ci.GetComponent<PlayerSettings>().GetUsername()))
            {
                if (OnPlayerSpawned != null)
                    OnPlayerSpawned.Invoke(new PlayerSpawnData(gameObject.scene.handle, GetComponent<NetworkIdentity>().netId, team, "Nameless", ci.GetComponent<NetworkIdentity>().netId));
            }
            else
            {
                if (OnPlayerSpawned != null)
                    OnPlayerSpawned.Invoke(new PlayerSpawnData(gameObject.scene.handle, GetComponent<NetworkIdentity>().netId, team, ci.GetComponent<PlayerSettings>().GetUsername(), ci.GetComponent<NetworkIdentity>().netId));
            }
        }
    }



    // ***** SETTER FOR LATE JOINERS METHODS *****

    [Command]
    private void CmdSetHealth()
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
            {
                player.GetComponent<PlayerManager>().currentHealth += 1;
                player.GetComponent<PlayerManager>().currentHealth -= 1;              
            }
        }
        foreach (GameObject player in redPlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
            {
                player.GetComponent<PlayerManager>().currentHealth += 1;
                player.GetComponent<PlayerManager>().currentHealth -= 1;
            }
        }
    }

    [Command]
    private void CmdSetPlayerName(NetworkConnectionToClient sender = null)
    {
        GameObject ci = null;
        GameObject playerObject = null;
        foreach(NetworkIdentity netID in sender.clientOwnedObjects)
        {
            if (netID.gameObject.tag == "ClientInstance")
                ci = netID.gameObject;
            else if (netID.gameObject.tag == "Player" || netID.gameObject.tag == "Player_Blue" || netID.gameObject.tag == "Player_Red")
                playerObject = netID.gameObject;
        }

        if(ci != null && playerObject != null)
        {
            if (String.IsNullOrEmpty(ci.GetComponent<PlayerSettings>().GetUsername()))
                playerObject.GetComponent<PlayerManager>().playerName = "Nameless";
            else
                playerObject.GetComponent<PlayerManager>().playerName = ci.GetComponent<PlayerSettings>().GetUsername();
        }
    }

    [TargetRpc]
    public void TargetSetHealthbarColor(GameObject player, bool red)
    {
        if (gameObject.tag == "Player_Blue")
        {
            if (!red)
            {
                player.GetComponent<PlayerManager>().fill.material = winterTeamMat;
            }
            else
            {
                player.GetComponent<PlayerManager>().fill.material = summerTeamMat;
            }
        }
        else
        {
            if (!red)
            {
                player.GetComponent<PlayerManager>().fill.material = winterTeamMat;
            }
            else
            {
                player.GetComponent<PlayerManager>().fill.material = summerTeamMat;
            }
        }
    }

    [TargetRpc]
    public void TargetSetDropFlagLayerForLateJoiners()
    {
        GameObject[] redFlags = GameObject.FindGameObjectsWithTag("Flag_Red");
        GameObject[] blueFlags = GameObject.FindGameObjectsWithTag("Flag_Blue");

        foreach (GameObject flag in redFlags)
        {
            if (flag.gameObject.scene.handle == gameObject.scene.handle)
            {
                if (!flag.GetComponent<Flag>().onPlace)
                    flag.gameObject.layer = 23;
            }
        }

        foreach (GameObject flag in blueFlags)
        {
            if (flag.gameObject.scene.handle == gameObject.scene.handle)
            {
                if (!flag.GetComponent<Flag>().onPlace)
                    flag.gameObject.layer = 23;
            }
        }
    }

    [TargetRpc]
    public void TargetSetInvertedHealthUI(GameObject player, bool red)
    {
        if (gameObject.tag == "Player_Blue")
        {
            Transform healthUI = player.transform.Find("HealthUI");

            Vector3 rot = healthUI.rotation.eulerAngles;
            rot = new Vector3(rot.x, rot.y - 180, rot.z);
            healthUI.rotation = Quaternion.Euler(rot);
        }
        else
        {
            Transform healthUI = player.transform.Find("HealthUI");

            Vector3 rot = healthUI.rotation.eulerAngles;
            rot = new Vector3(rot.x, rot.y - 180, rot.z);
            healthUI.rotation = Quaternion.Euler(rot);
        }
    }



    // ***** SWITCH TEAM METHODS *****

    [Server]
    public void SwitchTeam(uint playerID)
    {
        // Find Player
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        // Get Team Tag from GameManager
        GameManager gameManager = null;
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach (GameObject gm in gameManagers)
        {
            if (gm.gameObject.scene.handle == gameObject.scene.handle)
                gameManager = gm.GetComponent<GameManager>();
        }

        if (targetPlayer.tag == "Player_Blue" && gameManager != null && gameManager.redPlayers.Count == 5)
        {
            Debug.Log("Blue Player can't switch team because red team is full");
            return;
        }

        if (targetPlayer.tag == "Player_Red" && gameManager != null && gameManager.bluePlayers.Count == 5)
        {
            Debug.Log("Red Player can't switch team because blue team is full");
            return;
        }

        // Switch Tags and Color
        if (targetPlayer != null)
        {
            if (targetPlayer.GetComponent<PlayerManager>().team == Team.RED)
                targetPlayer.GetComponent<PlayerManager>().team = Team.BLUE;
            else
                targetPlayer.GetComponent<PlayerManager>().team = Team.RED;

            targetPlayer.GetComponent<PlayerManager>().ApplyTagAndMaterialAndLayer();
            targetPlayer.GetComponent<PlayerStats>().ResetStats();
        }

        RpcSwitchTeam(playerID);
    }

    [ClientRpc]
    public void RpcSwitchTeam(uint playerID)
    {
        // Find Player
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        // Switch Tags and Color
        if (targetPlayer != null)
        {
            if (targetPlayer.GetComponent<PlayerManager>().team == Team.RED)
                targetPlayer.GetComponent<PlayerManager>().team = Team.BLUE;
            else
                targetPlayer.GetComponent<PlayerManager>().team = Team.RED;

            if (hasAuthority)
                boardManager.inverted = false;

            targetPlayer.GetComponent<PlayerManager>().ApplyTagAndMaterialAndLayer();
            targetPlayer.GetComponent<PlayerManager>().Die(targetPlayer.GetComponent<PlayerManager>().team, playerID);
            targetPlayer.GetComponent<PlayerManager>().SetHealthbarColors();

            // Invert Camera
            if (targetPlayer.GetComponent<PlayerManager>().team == Team.BLUE)
                targetPlayer.GetComponent<PlayerManager>().InvertCameraBlueTeam();
            else
                targetPlayer.GetComponent<PlayerManager>().InvertCameraRedTeam();

            if (hasAuthority)
            {
                RotateBases();
                InvertHealthCanvases();
                ReloadAmmoAfterSwitchingTeams(targetPlayer);
                ChangeCursorUIColor(targetPlayer);

                if (targetPlayer.GetComponent<PlayerManager>().team == Team.RED)
                {
                    // For Sounds --> Otherwise sounds get inverted
                    Vector3 rot = targetPlayer.transform.Find("Collider").transform.rotation.eulerAngles;
                    rot = new Vector3(rot.x, 0, rot.z);
                    targetPlayer.transform.Find("Collider").transform.rotation = Quaternion.Euler(rot);

                    GameObject playerBoard = boardManager.gameObject.transform.parent.gameObject;
                    Vector3 rot2 = playerBoard.GetComponent<RectTransform>().rotation.eulerAngles;
                    rot2 = new Vector3(rot2.x, rot2.y - 180, rot2.z);
                    playerBoard.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot2);

                    Vector3 rot4 = scoreManager.redScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
                    rot4 = new Vector3(rot4.x, rot4.y + 180, rot4.z);
                    scoreManager.redScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot4);

                    Vector3 rot5 = scoreManager.blueScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
                    rot5 = new Vector3(rot5.x, rot5.y - 180, rot5.z);
                    scoreManager.blueScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot5);

                    Vector3 rot9 = scoreManager.redBaseScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
                    rot9 = new Vector3(rot9.x, rot9.y + 180, rot9.z);
                    scoreManager.redBaseScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot9);

                    Vector3 rot10 = scoreManager.blueBaseScoreText.GetComponent<RectTransform>().rotation.eulerAngles;
                    rot10 = new Vector3(rot10.x, rot10.y - 180, rot10.z);
                    scoreManager.blueBaseScoreText.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot10);

                    foreach (GameObject ob in boardManager.bluePlayers)
                    {
                        TMP_Text playerName_Text = ob.transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
                        Vector3 rot3 = playerName_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot3 = new Vector3(rot3.x, rot3.y + 180, rot3.z);
                        playerName_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot3);

                        Text stats_Text = ob.transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                        Vector3 rot6 = stats_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot6 = new Vector3(rot6.x, rot6.y - 180, rot6.z);
                        stats_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot6);

                        Text flags_Text = ob.transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                        Vector3 rot7 = flags_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot7 = new Vector3(rot7.x, rot7.y - 180, rot7.z);
                        flags_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot7);

                        Text bases_Text = ob.transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                        Vector3 rot8 = bases_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot8 = new Vector3(rot8.x, rot8.y - 180, rot8.z);
                        bases_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot8);
                    }

                    foreach (GameObject ob in boardManager.redPlayers)
                    {
                        TMP_Text playerName_Text = ob.transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
                        Vector3 rot3 = playerName_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot3 = new Vector3(rot3.x, rot3.y - 180, rot3.z);
                        playerName_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot3);

                        Text stats_Text = ob.transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                        Vector3 rot6 = stats_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot6 = new Vector3(rot6.x, rot6.y + 180, rot6.z);
                        stats_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot6);

                        Text flags_Text = ob.transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                        Vector3 rot7 = flags_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot7 = new Vector3(rot7.x, rot7.y + 180, rot7.z);
                        flags_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot7);

                        Text bases_Text = ob.transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                        Vector3 rot8 = bases_Text.GetComponent<RectTransform>().rotation.eulerAngles;
                        rot8 = new Vector3(rot8.x, rot8.y + 180, rot8.z);
                        bases_Text.GetComponent<RectTransform>().rotation = Quaternion.Euler(rot8);
                    }
                }
                else
                {
                    // For Sounds
                    Vector3 rot = targetPlayer.transform.Find("Collider").transform.rotation.eulerAngles;
                    rot = new Vector3(rot.x, 180, rot.z);
                    targetPlayer.transform.Find("Collider").transform.rotation = Quaternion.Euler(rot);
                }
            }
        }

        if (!hasAuthority)
            SetHealthbarColors2();

        CmdSwitchTeam_PlayerBoard(playerID);
    }

    public void SwitchChampion(int selectedChampionID, string teamTag)
    {
        CmdSwitchChampion(selectedChampionID, teamTag);
    }

    [Command]
    public void CmdSwitchChampion(int selectedChampionID, string teamTag, NetworkConnectionToClient conn = null)
    {
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach (GameObject gameManager in gameManagers)
        {
            if (gameManager.gameObject.scene.handle == gameObject.scene.handle)
            {
                if (teamTag == "Player_Red")
                    gameManager.GetComponent<GameManager>().SwitchChampionRed(conn, selectedChampionID);
                if (teamTag == "Player_Blue")
                    gameManager.GetComponent<GameManager>().SwitchChampionBlue(conn, selectedChampionID);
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

    private void ReloadAmmoAfterSwitchingTeams(GameObject player)
    {
        if (player.TryGetComponent(out HandGuns handgun))
        {
            handgun.ResetWeapon();
        }
        else if(player.TryGetComponent(out Shotgun shotgun))
        {
            shotgun.ResetWeapon();
        }
        else if (player.TryGetComponent(out Rifle rifle))
        {
            rifle.ResetWeapon();
        }
        else if (player.TryGetComponent(out ShieldScript shield))
        {
            shield.ResetWeapon();
        }
        else if (player.TryGetComponent(out Boomerang boomerang))
        {
            boomerang.ResetWeapon();
        }
    }

    private void ChangeCursorUIColor(GameObject player)
    {
        if (player.TryGetComponent(out HandGuns handgun))
        {
            player.GetComponent<AkimboCursorUI>().ChangeCursorUIColor();
        }
        else if (player.TryGetComponent(out Shotgun shotgun))
        {
            player.GetComponent<ShotgunCursorUI>().ChangeCursorUIColor();
        }
        else if (player.TryGetComponent(out Rifle rifle))
        {
            player.GetComponent<GunnerCursorUI>().ChangeCursorUIColor();
        }
        else if (player.TryGetComponent(out Boomerang boomerang))
        {
            player.GetComponent<ShurikenCursorUI>().ChangeCursorUIColor();
        }
    }



    // ***** MENU METHODS *****

    public void EnableMenu(bool enable)
    {
        menuActive = enable;
    }

    [Command]
    private void CmdUpdatePlayersBoard()
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            PlayerBoardManager boardManager = GameObject.Find("Blue_Players_Board").GetComponent<PlayerBoardManager>();
            if (boardManager != null)
            {
                boardManager.PlayerManager_UpdatePlayerHealth(player.GetComponent<NetworkIdentity>().netId, player.GetComponent<PlayerManager>().currentHealth);
            }
        }
        foreach (GameObject player in redPlayers)
        {
            PlayerBoardManager boardManager = GameObject.Find("Blue_Players_Board").GetComponent<PlayerBoardManager>();
            if (boardManager != null)
            {
                boardManager.PlayerManager_UpdatePlayerHealth(player.GetComponent<NetworkIdentity>().netId, player.GetComponent<PlayerManager>().currentHealth);
            }
        }
    }

    [Command]
    private void CmdAddPlayersToBoard(uint playerID, NetworkConnectionToClient sender = null)
    {
        GameObject ci = null;
        foreach (NetworkIdentity netID in sender.clientOwnedObjects)
        {
            if (netID.gameObject.tag == "ClientInstance")
                ci = netID.gameObject;
        }

        RpcAddPlayersToBoard(playerID, ci.GetComponent<NetworkIdentity>().netId);
    }

    [ClientRpc]
    private void RpcAddPlayersToBoard(uint playerID, uint clientInstanceID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        int bluePlayersIndex = 0;
        int redPlayersIndex = 0;
        foreach (GameObject player in bluePlayers)
        {
            if (playerID != player.GetComponent<NetworkIdentity>().netId)
            {
                PlayerBoardManager boardManager = GameObject.Find("Blue_Players_Board").GetComponent<PlayerBoardManager>();
                if (boardManager != null)
                {
                    boardManager.AddBluePlayer(player, bluePlayersIndex++, player.GetComponent<PlayerManager>().playerName, clientInstanceID, playerID, false);
                }
            }
        }
        foreach (GameObject player in redPlayers)
        {
            if (playerID != player.GetComponent<NetworkIdentity>().netId)
            {
                PlayerBoardManager boardManager = GameObject.Find("Blue_Players_Board").GetComponent<PlayerBoardManager>();
                if (boardManager != null)
                {
                    boardManager.AddRedPlayer(player, redPlayersIndex++, player.GetComponent<PlayerManager>().playerName, clientInstanceID, playerID, false);
                }
            }
        }
    }

    [Command]
    private void CmdSwitchTeam_PlayerBoard(uint playerID, NetworkConnectionToClient sender = null)
    {
        GameObject ci = null;
        foreach (NetworkIdentity netID in sender.clientOwnedObjects)
        {
            if (netID.gameObject.tag == "ClientInstance")
                ci = netID.gameObject;
        }

        // Update PlayerBoardManager
        boardManager.PlayerManager_SwitchTeam(playerID, ci.GetComponent<NetworkIdentity>().netId);
    }



    // ***** START MATCH METHODS *****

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



    // ***** LEAVE GAME METHODS *****

    [Server]
    public void ClientDisconnected(uint playerID)
    {
        FlagManager flagManager = GetComponent<FlagManager>();
        if (flagManager != null)
            flagManager.DropFlagWhenClientShuttingDown(playerID);
        else
            Debug.Log("FlagManager not found");

        boardManager.PlayerManager_LeaveGame(playerID);
    }

    public void LeaveGame(uint playerID)
    {
        CmdLeaveGame(playerID);

        // Delete the lazer line
        if (TryGetComponent(out Rifle rifle))
            rifle.CleanUp();
    }

    [Command]
    private void CmdLeaveGame(uint playerID)
    {
        boardManager.PlayerManager_LeaveGame(playerID);
    }



    // ***** FLAG CAPTURED EVENT CALLBACK METHODS ******

    [Server]
    private void FlagManager_OnFlagCaptured(FlagData flagData)
    {
        // event is caught by each player --> but execute only once (comparison of playerID)
        if (flagData.sceneHandle == gameObject.scene.handle && flagData.playerID == GetComponent<NetworkIdentity>().netId)
        {
            if (!flagData.redFlag)
            {
                // Team Blue has captured Flag
                // Give every blue player 50% of max health
                GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
                foreach (GameObject player in bluePlayers)
                {
                    if (player.gameObject.scene.handle == flagData.sceneHandle)
                    {
                        int currentPlayerHealth = player.GetComponent<PlayerManager>().currentHealth;
                        int maxPlayerHealth = player.GetComponent<PlayerManager>().maxHealth;
                        int halfMaxPlayerHealth = (int)player.GetComponent<PlayerManager>().maxHealth / 2;

                        if (currentPlayerHealth + halfMaxPlayerHealth > maxPlayerHealth)
                            player.GetComponent<PlayerManager>().currentHealth = maxPlayerHealth;
                        else
                            player.GetComponent<PlayerManager>().currentHealth += halfMaxPlayerHealth;

                        // Update PlayerBoard Health
                        boardManager.PlayerManager_UpdatePlayerHealth(player.GetComponent<NetworkIdentity>().netId, player.GetComponent<PlayerManager>().currentHealth);

                        RpcSpawnHealEffect(player.GetComponent<NetworkIdentity>().netId, flagData.sceneHandle);
                    }
                }
            }
            else
            {
                // Team Red has captured flag
                // Give every blue player 50% of max health
                GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
                foreach (GameObject player in redPlayers)
                {
                    if (player.gameObject.scene.handle == flagData.sceneHandle)
                    {
                        int currentPlayerHealth = player.GetComponent<PlayerManager>().currentHealth;
                        int maxPlayerHealth = player.GetComponent<PlayerManager>().maxHealth;
                        int halfMaxPlayerHealth = (int)player.GetComponent<PlayerManager>().maxHealth / 2;

                        if (currentPlayerHealth + halfMaxPlayerHealth > maxPlayerHealth)
                            player.GetComponent<PlayerManager>().currentHealth = maxPlayerHealth;
                        else
                            player.GetComponent<PlayerManager>().currentHealth += halfMaxPlayerHealth;

                        // Update PlayerBoard Health
                        boardManager.PlayerManager_UpdatePlayerHealth(player.GetComponent<NetworkIdentity>().netId, player.GetComponent<PlayerManager>().currentHealth);

                        RpcSpawnHealEffect(player.GetComponent<NetworkIdentity>().netId, flagData.sceneHandle);
                    }
                }
            }
        }
    }

    [ClientRpc]
    private void RpcSpawnHealEffect(uint playerID, int sceneHandle)
    {
        // Find Target Player
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
            FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, healEffect, targetPlayer.transform.position, targetPlayer.transform.rotation * Quaternion.Euler(-90f, 0f, 0f));
    }



    // ***** START GAME METHODS *****

    [Server]
    public void GameManager_OnStartGame(GameData gameData)
    {
        if(gameData.sceneHandle == gameObject.scene.handle)
            RpcStartGame();
    }

    [ClientRpc]
    private void RpcStartGame()
    {
        //if(hasAuthority)
            Die(team, this.gameObject.GetComponent<NetworkIdentity>().netId);
    }



    // ***** TAKE DAMAGE METHODS *****

    /**
     * targetPlayerID = id von getroffenen Spieler
     * damagingPlayerID = id von Spieler, der den Schaden ausgeteilt hat
     */
    [Server]
    public void ServerTakeDamage(int damage, Team team, uint targetPlayerID, uint damagingPlayerID, bool lerp)
    {
        // Find Target Player
        GameObject targetPlayer = GameManager.FindPlayerByID(targetPlayerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            if(lerp)
                targetPlayer.GetComponent<PlayerManager>().healthBar.bar.GetComponent<BarScript>().lerp_speed = 5;
            else
                targetPlayer.GetComponent<PlayerManager>().healthBar.bar.GetComponent<BarScript>().lerp_speed = 100;

            targetPlayer.GetComponent<PlayerManager>().currentHealth -= damage;

            // Deactivate Collider on Server when player is dead
            if (targetPlayer.GetComponent<PlayerManager>().currentHealth <= 0)
            {
                // Remove player from base if player died inside base
                PlayerOnBase playerOnBaseScript = targetPlayer.GetComponent<PlayerOnBase>();
                if (playerOnBaseScript.isPlayerOnBase && playerOnBaseScript.baseScript != null)
                    playerOnBaseScript.baseScript.PlayerKilledOnBase(targetPlayerID);

                // Turn off gravity and set dead on server for motor script to true --> Otherwise Sleep() doesn't work
                targetPlayer.GetComponent<Motor>().dead = true;
                targetPlayer.GetComponent<Rigidbody>().useGravity = false;
                targetPlayer.GetComponent<Rigidbody>().velocity = Vector3.zero;
                targetPlayer.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
                targetPlayer.GetComponent<Rigidbody>().Sleep();
                targetPlayer.GetComponent<PlayerManager>().col.enabled = false;                
                Physics.SyncTransforms();
            }

            targetPlayer.GetComponent<HPRegeneration>().ServerStopRegeneration();
        }

        //currentHealth -= damage;
       
        RpcTakeDamage(targetPlayer.GetComponent<PlayerManager>().currentHealth, team, targetPlayerID, damagingPlayerID, lerp);

        // Update PlayerBoard
        boardManager.PlayerManager_UpdatePlayerHealth(targetPlayerID, targetPlayer.GetComponent<PlayerManager>().currentHealth);
    }

    [ClientRpc]
    public void RpcTakeDamage(int currentHealth, Team team, uint targetPlayerID, uint damagingPlayerID, bool lerp)
    {
        // Find Target Player
        GameObject targetPlayer = GameManager.FindPlayerByID(targetPlayerID, gameObject.scene.handle);
        GameObject damagingPlayer = GameManager.FindPlayerByID(damagingPlayerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            if (lerp)
                targetPlayer.GetComponent<PlayerManager>().healthBar.bar.GetComponent<BarScript>().lerp_speed = 5;
            else
                targetPlayer.GetComponent<PlayerManager>().healthBar.bar.GetComponent<BarScript>().lerp_speed = 100;
        }

        if (currentHealth <= 0)
        {
            if (!dead)
                UpdatePlayerStats(team, targetPlayerID, damagingPlayerID);

            // Dying & Respawning
            GetComponent<SoundManager>().PlaySoundForMe("Champion_Defeat", transform.Find("Collider").transform.position);
            targetPlayer.GetComponent<PlayerManager>().currentHealth = 0;
            Die(team, targetPlayerID);

            if (damagingPlayer != null)
            {
                if (damagingPlayer.TryGetComponent(out HandGuns handgun))
                {
                    handgun.dontShootThroughWallsLeft.Exit();
                    handgun.dontShootThroughWallsRight.Exit();
                }
                else if (damagingPlayer.TryGetComponent(out Shotgun shotgun))
                {
                    shotgun.dontShootThroughWalls.Exit();
                }
                else if (damagingPlayer.TryGetComponent(out Rifle rifle))
                {
                    rifle.dontShootThroughWalls.Exit();
                    rifle.dontShootThroughWalls.CmdExit();
                }
                else if (damagingPlayer.TryGetComponent(out Boomerang boomerang))
                {
                    boomerang.dontShootThroughWalls.Exit();
                }
            }
        }
        else
            RegisterAssist(damagingPlayerID);   
    }



    // ***** DIE METHODS *****

    [Client]
    private void Die(Team team, uint netID)
    {
        if (hasAuthority)
        {
            dead = true;           
            GetComponent<ChampionSelection>().ChangeLayerToInsideSafezone(netID, true);
        }

        // Only call event on the client who has authority
        if (hasAuthority && OnPlayerDied != null)
            OnPlayerDied.Invoke(new PlayerData(this.gameObject, gameObject.scene.handle));

        // Raise event on all clients and cancel hooks that are on the dead player
        if(OnCancelHooks != null)
            OnCancelHooks.Invoke(netID);

        // If rifle champ --> Delete LazerLine
        if (TryGetComponent(out Rifle rifle))
            rifle.CleanUp();

        // Disable Components on all clients
        EnableComponents(false);

        // Spawn Particle Effect on all clients
        SpawnDieParticleEffect(team); 

        // Stop Movement
        GetComponent<Rigidbody>().useGravity = false;
        GetComponent<Rigidbody>().velocity = Vector3.zero;
        GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        GetComponent<Rigidbody>().Sleep();
        Physics.SyncTransforms();

        // Let player respawn by server
        CmdRespawnPlayer(netID, team);
    }

    [Server]
    private IEnumerator DeathTime(uint playerID, int maxHealth, GameObject player, Transform spawnPoint)
    {
        yield return new WaitForSeconds(GameManager.RESPAWN_TIME);

        // Activate Collider on Server
        player.GetComponent<PlayerManager>().col.enabled = true;

        // Set Player Position to SpawnPoint       
        player.GetComponent<Rigidbody>().velocity = Vector3.zero;
        player.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        player.transform.position = spawnPoint.position;
        player.transform.position = new Vector3(player.transform.position.x, 1.6f, player.transform.position.z);
        player.transform.rotation = spawnPoint.rotation;
        player.GetComponent<Rigidbody>().WakeUp();
        player.GetComponent<Rigidbody>().useGravity = true;
        player.GetComponent<Motor>().dead = false;
        Physics.SyncTransforms();

        // Reset Current Health
        player.GetComponent<PlayerManager>().currentHealth = maxHealth;
        player.GetComponent<PlayerManager>().healthBar.MaxVal = maxHealth;
        player.GetComponent<PlayerManager>().healthBar.CurrentVal = maxHealth;

        yield return new WaitForSeconds(1.25f);

        // ENABLE ALL COMPONENTS AFTER RESPAWN
        RpcEnableComponents(playerID);

        // Update PlayerBoard
        boardManager.RpcUpdatePlayerHealth(playerID, maxHealth);
    }

    private void SpawnDieParticleEffect(Team team)
    {
        if (team == Team.RED)
            FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, dieEffectRed, transform.position, transform.rotation);
        else
            FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, dieEffectBlue, transform.position, transform.rotation);
    }



    // ***** RESPAWN METHODS *****

    [Command]
    public void CmdRespawnPlayer(uint netID, Team team)
    {
        RespawnPlayer(netID, team);
    }

    [Server]
    private void RespawnPlayer(uint netID, Team team)
    {
        Debug.Log("Respawn Player");

        // FIND THE RIGHT PLAYER SPAWN MANAGER
        PlayerSpawnManager manager = null;
        GameObject[] spawnManagers = GameObject.FindGameObjectsWithTag("SpawnManager");
        foreach (GameObject spawnManager in spawnManagers)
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
        GameObject targetPlayer = GameManager.FindPlayerByID(netID, gameObject.scene.handle);

        // SET NEW POSITION
        if (targetPlayer != null)
        {
            // Reset Collision Damage
            targetPlayer.GetComponent<CollisionDamage>().Reset();
            targetPlayer.GetComponent<HPRegeneration>().ResetRegeneration();

            // Wait a short delay and then enable components
            StartCoroutine(DeathTime(netID, maxHealth, targetPlayer, spawnPoint));
        }
        else
        {
            Debug.Log("Player not found");
        }
    }



    // ***** ENABLE COMPONENTS METHODS *****

    [ClientRpc]
    public void RpcEnableComponents(uint playerID)
    {
        GetComponent<Rigidbody>().useGravity = true;
        GetComponent<Rigidbody>().WakeUp();

        if (hasAuthority)
        {          
            dead = false;            
            GetComponent<ChampionSelection>().ChangeLayerToInsideSafezone(playerID, false);
        }

        // Only call event on the client who has authority
        if (hasAuthority)
            OnPlayerRespawned.Invoke();

        // Spawn Respawn Effect
        FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, respawnEffect, transform.position, transform.rotation);

        // Enable components on all clients
        EnableComponents(true);
    }

    private void EnableComponents(bool enable)
    {
        //playerBody.enabled = enable;
        foreach (MeshRenderer mr in renderer)
            mr.enabled = enable;
        foreach (MeshRenderer mr in hair_renderer)
            mr.enabled = enable;
        foreach (MeshRenderer mr in cable_renderer)
            mr.enabled = enable;
        foreach (MeshRenderer mr in weapon)
            mr.enabled = enable;

        if (TryGetComponent(out Boomerang boomerang))
        {
            weapon[0].enabled = false;
        }

        col.enabled = enable;
        healthCanvas.SetActive(enable);
    }



    // ***** UPDATE PLAYER STATS METHODS *****

    private void UpdatePlayerStats(Team team, uint killedPlayerID, uint killerPlayerID)
    {
        // Note all valid asissts in this list
        List<uint> assistIDs = new List<uint>();

        GameManager gm = null;
        GameObject[] gameManagers = GameObject.FindGameObjectsWithTag("GameManager");
        foreach (GameObject gameManager in gameManagers)
        {
            if (gameManager.gameObject.scene.handle == gameObject.scene.handle)
                gm = gameManager.GetComponent<GameManager>();
        }

        // Iterate over all registered assists
        foreach (KeyValuePair<uint, float> k in registeredAssists)
        {
            // Is the assist within the time window and not from the player who made the kill?
            if (gm.currentTime - k.Value <= GameManager.ASSIST_TIME && k.Key != killerPlayerID)
            {
                // Gültiger assist
                assistIDs.Add(k.Key);
            }
        }

        // Copy list to array, then send it over the network
        uint[] assistIDsArray = new uint[assistIDs.Count];
        for(int i = 0; i < assistIDs.Count; i++)
        {
            assistIDsArray[i] = assistIDs[i];
        }

        // Trigger event | GlobalScoreTracker responds to event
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
                    scoreManager.GetComponent<ScoreManager>().PlayerManager_OnPlayerKilled(true, assistIDs, killerPlayerID, killedPlayerID);
                else
                    scoreManager.GetComponent<ScoreManager>().PlayerManager_OnPlayerKilled(false, assistIDs, killerPlayerID, killedPlayerID);
            }
        }
    }

    private void RegisterAssist(uint assistingPlayerID)
    {
        GameManager gameManager = GameObject.FindGameObjectWithTag("GameManager").GetComponent<GameManager>();

        if (!registeredAssists.ContainsKey(assistingPlayerID))
            registeredAssists.Add(assistingPlayerID, gameManager.currentTime); // Add current time
        else
            registeredAssists[assistingPlayerID] = gameManager.currentTime;    // Add current time
    }

    

    // ***** SYNC VAR 'HOOK' METHODS *****

    private void SetPlayerNameText(string oldName, string newName)
    {
        nameText.text = newName;
    }

    private void UpdateHealthbar(int oldHealth, int newHealth)
    {
        healthBar.CurrentVal = newHealth;
    }

    private void SetColorOfHealthbar(Team oldTeam, Team newTeam)
    {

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

public struct PlayerSpawnData
{
    public int sceneHandle;
    public uint playerID;    
    public Team team;
    public string playerName;
    public uint clientIstanceID;

    public PlayerSpawnData(int sceneHandle, uint playerID, Team team, string playerName, uint clientIstanceID)
    {
        this.sceneHandle = sceneHandle;
        this.playerID = playerID;
        this.team = team;
        this.playerName = playerName;
        this.clientIstanceID = clientIstanceID;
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
