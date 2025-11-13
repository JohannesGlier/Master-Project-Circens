using UnityEngine;
using Mirror;
using FirstGearGames.FlexSceneManager;
using System;
using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using FirstGearGames.Mirrors.Assets.ReactivePhyics;
using System.Collections;

public class FlagManager : NetworkBehaviour
{
    // EVENTS
    public static event Action<FlagData> OnFlagCaptured = delegate { };     // Wird von ScoreManager benutzt
    public static event Action<FlagData> OnFlagTouched = delegate { };      // Wird von ScoreManager benutzt
    public static event Action<FlagData> OnFlagReturned = delegate { };     // Wird von ScoreManager benutzt
    public static event Action<FlagData> OnFlagDropped = delegate { };      // Wird von ScoreManager benutzt

    // INSPECTOR VARIABLES
    [Header("Flag Prefabs")]
    [SerializeField]
    private GameObject redFlagPrefab;
    [SerializeField]
    private GameObject blueFlagPrefab;
    [SerializeField]
    private GameObject redFlagDummy;
    [SerializeField]
    private GameObject blueFlagDummy;

    [Header("Flag Parent")]
    [SerializeField]
    private Transform flagParent;

    [Header("Flag Infos")]
    [SyncVar]
    public bool holdingFlag = false;
    [SyncVar]
    public bool redFlag = false;

    // PRIVATE VARIABLES
    private ScoreManager scoreManager;
    private PlayerBoardManager boardManager;
    private FlagTimer flagTimer;



    // ***** PUBLIC METHODS *****

    public void DropFlag()
    {
        if (holdingFlag)
        {
            DropFlagLocally();
            CmdDropFlag(redFlag, gameObject.GetComponent<NetworkIdentity>().netId);
            CmdFlagDroppedEvent(redFlag, gameObject.GetComponent<NetworkIdentity>().netId);
        }
    }

    [Server]
    public void DropFlagWhenClientShuttingDown(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null && targetPlayer.GetComponent<FlagManager>().holdingFlag)
        {
            Debug.Log("Holding Flag");

            // Spawn flag
            NetworkIdentity flag = null;
            if (targetPlayer.GetComponent<FlagManager>().redFlag)
            {
                flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab);
                flag.gameObject.transform.localPosition = new Vector3(targetPlayer.transform.position.x, 0.9f, targetPlayer.transform.position.z);
                flag.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
                flag.gameObject.GetComponent<Flag>().onPlace = false;
                flag.gameObject.layer = 23; // 23 = Flag_Neutral

                flagTimer.StartReturnFlagRedTimer(GetComponent<NetworkIdentity>().netId);
            }
            else
            {
                flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab);
                flag.gameObject.transform.localPosition = new Vector3(targetPlayer.transform.position.x, 0.9f, targetPlayer.transform.position.z);
                flag.gameObject.transform.eulerAngles = new Vector3(0, 0, 0);
                flag.gameObject.GetComponent<Flag>().onPlace = false;
                flag.gameObject.layer = 23; // 23 = Flag_Neutral

                flagTimer.StartReturnFlagBlueTimer(GetComponent<NetworkIdentity>().netId);
            }

            NetworkServer.Spawn(flag.gameObject);

            flag.gameObject.GetComponent<Flag>().onPlace = false;
            flag.gameObject.layer = 23; // 23 = Flag_Neutral

            RpcDropFlag(redFlag);

            boardManager.DroppedOrCapturedFlag(playerID);

            if (OnFlagDropped != null)
                OnFlagDropped(new FlagData(targetPlayer.GetComponent<FlagManager>().redFlag, playerID, gameObject.scene.handle));
        }
    }



    // ***** UNITY METHODS *****

    // For late joiners
    public void Start()
    {
        if (holdingFlag)
           StartCoroutine(SpawnFlagLateJoiners(redFlag));

        // Get PlayerBoardManager Reference
        GameObject[] boardManagers = GameObject.FindGameObjectsWithTag("BoardManager");
        foreach (GameObject ob in boardManagers)
        {
            if (ob.gameObject.scene.handle == gameObject.scene.handle)
                boardManager = ob.GetComponent<PlayerBoardManager>();
        }

        GameObject[] flagTimers = GameObject.FindGameObjectsWithTag("FlagTimer");
        foreach (GameObject ft in flagTimers)
        {
            if (ft.gameObject.scene.handle == gameObject.scene.handle)
            {
                flagTimer = ft.GetComponent<FlagTimer>();
            }
        }

        if (hasAuthority)
        {           
            PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
        }

        if (isServer)
        {
            GameManager.OnStopGame += GameManager_OnStopGame;
        }
    }

    private void OnDisable()
    {
        if (hasAuthority)
        {
            PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
        }

        if (isServer)
        {
            GameManager.OnStopGame -= GameManager_OnStopGame;
        }
    }

    public void OnTriggerEnter(Collider other)
    {
        // This is for detecting your own flag in base and capturing the flag 
        if (other.gameObject.tag == "Flag_Base_Red" && this.gameObject.tag == "Player_Red" && hasAuthority)
        {
            // I ran through my base
            // Do I have the opponent's flag?
            if (hasAuthority && holdingFlag && !redFlag)
            {
                // Is my flag in place?
                GameObject[] redFlags = GameObject.FindGameObjectsWithTag("Flag_Red");
                foreach (GameObject go in redFlags)
                {
                    if (go.gameObject.scene.handle == gameObject.scene.handle)
                    {
                        if (go.GetComponent<Flag>().onPlace)
                        {
                            // Captured The Flag
                            CmdFlagCapturedEvent(true, this.GetComponent<NetworkIdentity>().netId);
                            CapturedTheFlagLocally();
                            CmdCapturedTheFlag(false, this.gameObject.GetComponent<NetworkIdentity>().netId);
                            CmdStopFlagTimer(false, true);
                        }
                    }
                }
            }
        }
        else if (other.gameObject.tag == "Flag_Base_Blue" && this.gameObject.tag == "Player_Blue" && hasAuthority)
        {
            // I ran through my base
            // Do I have the opponent's flag?
            if (hasAuthority && holdingFlag && redFlag)
            {
                // Is my flag in place?
                GameObject[] blueFlags = GameObject.FindGameObjectsWithTag("Flag_Blue");
                foreach (GameObject go in blueFlags)
                {
                    if (go.gameObject.scene.handle == gameObject.scene.handle)
                    {
                        if (go.GetComponent<Flag>().onPlace)
                        {
                            // Captured The Flag
                            CmdFlagCapturedEvent(false, this.GetComponent<NetworkIdentity>().netId);
                            CapturedTheFlagLocally();
                            CmdCapturedTheFlag(true, this.gameObject.GetComponent<NetworkIdentity>().netId);
                            CmdStopFlagTimer(true, true);
                        }
                    }
                }
            }
        }
    }

    public void Update()
    {
        if (hasAuthority)
        {
            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.dropFlag, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                DropFlag();
            }
        } 
    }



    // ***** EVENT CALLBACK METHODS *****

    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        if(hasAuthority && holdingFlag && playerData.sceneHandle == gameObject.scene.handle)
        {
            DropFlagLocally();
            CmdDropFlag(redFlag, gameObject.GetComponent<NetworkIdentity>().netId);
        }
    }

    [Server]
    public void GameManager_OnStartGame()
    {
        //RpcResetFlags();
    }

    [ClientRpc]
    public void RpcDeleteFlagFromPlayer(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null && targetPlayer.GetComponent<FlagManager>().flagParent.childCount >= 1)
        {
            GameObject flag = targetPlayer.GetComponent<FlagManager>().flagParent.GetChild(0).gameObject;
            Destroy(flag);
        }
    }

    [Server]
    private void GameManager_OnStopGame(GameData gameData)
    {
        if (gameData.sceneHandle == gameObject.scene.handle)
        {
            // Reset Flags that are carried by players
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
            foreach (GameObject player in bluePlayers)
            {
                if (gameData.sceneHandle == player.scene.handle && player.GetComponent<FlagManager>().holdingFlag)
                {
                    player.GetComponent<FlagManager>().RpcDeleteFlagFromPlayer(player.GetComponent<NetworkIdentity>().netId);                   
                    player.GetComponent<FlagManager>().holdingFlag = false;
                    boardManager.DroppedOrCapturedFlag(player.GetComponent<NetworkIdentity>().netId);
                }
                    
            }
            foreach (GameObject player in redPlayers)
            {
                if (gameData.sceneHandle == player.scene.handle && player.GetComponent<FlagManager>().holdingFlag)
                {
                    player.GetComponent<FlagManager>().RpcDeleteFlagFromPlayer(player.GetComponent<NetworkIdentity>().netId);
                    player.GetComponent<FlagManager>().holdingFlag = false;
                    boardManager.DroppedOrCapturedFlag(player.GetComponent<NetworkIdentity>().netId);
                }
            }

            // Reset Flags that stand on the ground but not at the sockle
            CmdReturnFlag(false);
            CmdReturnFlag(true);
            flagTimer.ResetFlagTimer();
        }
    }



    // *****FLAG EVENT METHODS *****

    [Server]
    public void CmdFlagTouchedEvent(bool redFlag, uint playerID)
    {
        if (OnFlagTouched != null)
            OnFlagTouched(new FlagData(redFlag, playerID, gameObject.scene.handle));
    }

    [Command]
    public void CmdFlagDroppedEvent(bool redFlag, uint playerID)
    {
        if (OnFlagDropped != null)
            OnFlagDropped(new FlagData(redFlag, playerID, gameObject.scene.handle));
    }

    [Server]
    public void CmdFlagReturnedEvent(bool redFlag, uint playerID)
    {
        if (OnFlagReturned != null)
            OnFlagReturned(new FlagData(redFlag, playerID, gameObject.scene.handle));
    }

    [Command]
    private void CmdFlagCapturedEvent(bool redFlag, uint playerID)
    {
        if (OnFlagCaptured != null)
            OnFlagCaptured(new FlagData(redFlag, playerID, gameObject.scene.handle));

        boardManager.DroppedOrCapturedFlag(playerID);
    }



    // *****FLAG TIMER METHODS *****

    [Server]
    public void CmdStartFlagTimer(bool redFlag)
    {
        flagTimer.StartFlagTimer(redFlag);
    }

    [Server]
    public void ServerStopFlagTimer(bool redFlag, bool captured)
    {
        flagTimer.StopFlagTimer(redFlag, captured);   
    }

    [Command]
    public void CmdStopFlagTimer(bool redFlag, bool captured)
    {
        flagTimer.StopFlagTimer(redFlag, captured);
    }



    // *****RETURN FLAG METHODS *****

    [Server]
    public void CmdReturnFlag(bool redFlag)
    {
        // Find flag and destroy it
        GameObject[] flags = null;
        if (redFlag)
            flags = GameObject.FindGameObjectsWithTag("Flag_Red");
        else
            flags = GameObject.FindGameObjectsWithTag("Flag_Blue");

        foreach(GameObject f in flags)
        {
            if(f.gameObject.scene.handle == gameObject.scene.handle)
                NetworkServer.Destroy(f);
        }       

        // Spawn flag
        NetworkIdentity flagIdendity = null;
        if (redFlag)
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Red");
            foreach (GameObject spawnPoint in spawnPoints)
            {
                if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flagIdendity = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab);
                    flagIdendity.gameObject.transform.localPosition = new Vector3(spawnPoint.transform.position.x, 0.9f, spawnPoint.transform.position.z);
                    flagIdendity.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
                }
            }

            flagTimer.StopReturnFlagRedTimer();
        }
        else
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Blue");
            foreach (GameObject spawnPoint in spawnPoints)
            {
                if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flagIdendity = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab);
                    flagIdendity.gameObject.transform.localPosition = new Vector3(spawnPoint.transform.position.x, 0.9f, spawnPoint.transform.position.z);
                    flagIdendity.gameObject.transform.eulerAngles = new Vector3(0, 0, 0);
                }
            }

            flagTimer.StopReturnFlagBlueTimer();
        }

        NetworkServer.Spawn(flagIdendity.gameObject);
    }

    [Server]
    public void ServerReturnFlagAfterTime(bool redFlag, uint playerID)
    {
        // Find flag and destroy it
        GameObject[] flags = null;
        if (redFlag)
            flags = GameObject.FindGameObjectsWithTag("Flag_Red");
        else
            flags = GameObject.FindGameObjectsWithTag("Flag_Blue");

        foreach (GameObject f in flags)
        {
            if (f.gameObject.scene.handle == gameObject.scene.handle)
                NetworkServer.Destroy(f);
        }

        // Spawn flag
        NetworkIdentity flagIdendity = null;
        if (redFlag)
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Red");
            foreach (GameObject spawnPoint in spawnPoints)
            {
                if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flagIdendity = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab);
                    flagIdendity.gameObject.transform.localPosition = new Vector3(spawnPoint.transform.position.x, 0.9f, spawnPoint.transform.position.z);
                    flagIdendity.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
                }
            }

            flagTimer.StopReturnFlagRedTimer();
            CmdFlagReturnedEvent(true, playerID);
        }
        else
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Blue");
            foreach (GameObject spawnPoint in spawnPoints)
            {
                if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flagIdendity = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab);
                    flagIdendity.gameObject.transform.localPosition = new Vector3(spawnPoint.transform.position.x, 0.9f, spawnPoint.transform.position.z);
                    flagIdendity.gameObject.transform.eulerAngles = new Vector3(0, 0, 0);
                }
            }

            flagTimer.StopReturnFlagBlueTimer();
            CmdFlagReturnedEvent(false, playerID);
        }

        NetworkServer.Spawn(flagIdendity.gameObject);   
    }

    private void ReturnFlagLocally(GameObject flag)
    {
        //flag.GetComponent<Flag>().onPlace = true;
        if(flag != null)
            Destroy(flag.gameObject);
    }



    // ***** DROP FLAG METHODS *****

    [Command]
    private void CmdDropFlag(bool redFlag, uint playerID)
    {
        // Destroy Flag on player for every client (Misleading Method Name)
        RpcCapturedTheFlag(redFlag, playerID);

        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            targetPlayer.GetComponent<FlagManager>().redFlag = redFlag;
            targetPlayer.GetComponent<FlagManager>().holdingFlag = false;
        }

        // Spawn flag
        NetworkIdentity flag = null;
        if (redFlag)
        {
            flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab);
            flag.gameObject.transform.localPosition = new Vector3(targetPlayer.transform.position.x, 0.9f, targetPlayer.transform.position.z);
            flag.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
            flag.gameObject.GetComponent<Flag>().onPlace = false;
            flag.gameObject.layer = 23; // 23 = Flag_Neutral

            flagTimer.StartReturnFlagRedTimer(GetComponent<NetworkIdentity>().netId);
        }
        else
        {
            flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab);
            flag.gameObject.transform.localPosition = new Vector3(targetPlayer.transform.position.x, 0.9f, targetPlayer.transform.position.z);
            flag.gameObject.transform.eulerAngles = new Vector3(0, 0, 0);
            flag.gameObject.GetComponent<Flag>().onPlace = false;
            flag.gameObject.layer = 23; // 23 = Flag_Neutral

            flagTimer.StartReturnFlagBlueTimer(GetComponent<NetworkIdentity>().netId);
        }

        NetworkServer.Spawn(flag.gameObject);

        flag.gameObject.GetComponent<Flag>().onPlace = false;
        flag.gameObject.layer = 23; // 23 = Flag_Neutral

        RpcDropFlag(redFlag);

        boardManager.DroppedOrCapturedFlag(playerID);
    }

    [ClientRpc]
    private void RpcDropFlag(bool redFlag)
    {
        // Find all flags from all scenes and set the right flag to the right layer
        GameObject[] flags = null;
        if (redFlag)
            flags = GameObject.FindGameObjectsWithTag("Flag_Red");
        else
            flags = GameObject.FindGameObjectsWithTag("Flag_Blue");

        // Only destroy flags from the right scene
        foreach (GameObject flag in flags)
        {
            if (flag.gameObject.scene.handle == gameObject.scene.handle)
            {
                flag.gameObject.GetComponent<Flag>().onPlace = false;
                flag.gameObject.layer = 23; // 23 = Flag_Neutral
            }
        }
    }

    private void DropFlagLocally()
    {
        if (flagParent.childCount >= 1)
        {
            GameObject flag = flagParent.GetChild(0).gameObject;
            if (flag != null)
                Destroy(flag);
        }

        holdingFlag = false;
    }



    // ***** CAPTURE FLAG METHODS *****

    [Command]
    private void CmdCapturedTheFlag(bool redFlag, uint playerID) 
    {
        if (redFlag)
            flagTimer.StopReturnFlagRedTimer();
        else
            flagTimer.StopReturnFlagBlueTimer();

        // Destroy Flag on player for every client (Misleading Method Name)
        RpcCapturedTheFlag(redFlag, playerID);

        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            targetPlayer.GetComponent<FlagManager>().redFlag = redFlag;
            targetPlayer.GetComponent<FlagManager>().holdingFlag = false;
        }

        StartCoroutine(HideAndShowFlags(redFlag));
    }

    [Server]
    private IEnumerator HideAndShowFlags(bool redFlag)
    {
        // Destroy all flags in the scene for 3 seconds
        GameObject[] redflags = GameObject.FindGameObjectsWithTag("Flag_Red");
        GameObject[] blueflags = GameObject.FindGameObjectsWithTag("Flag_Blue");

        // Only destroy flags from the right scene
        foreach (GameObject f in redflags)
        {
            if(f.gameObject.scene.handle == gameObject.scene.handle)
                NetworkServer.Destroy(f);
        }

        // Only destroy flags from the right scene
        foreach (GameObject f in blueflags)
        {
            if (f.gameObject.scene.handle == gameObject.scene.handle)
                NetworkServer.Destroy(f);
        }

        yield return new WaitForSeconds(GameManager.CAPTURED_FLAG_TIMER);

        // Spawn red and blue flag
        NetworkIdentity redFlagObject = null;
        NetworkIdentity blueFlagObject = null;

        // Spawn red flag
        GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Red");
        foreach (GameObject spawnPoint in spawnPoints)
        {
            if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
            {
                redFlagObject = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab);
                redFlagObject.gameObject.transform.localPosition = new Vector3(spawnPoint.transform.position.x, 0.9f, spawnPoint.transform.position.z);
                redFlagObject.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
            }
        }

        // Spawn blue flag
        spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Blue");
        foreach (GameObject spawnPoint in spawnPoints)
        {
            if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
            {
                blueFlagObject = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab);
                blueFlagObject.gameObject.transform.localPosition = new Vector3(spawnPoint.transform.position.x, 0.9f, spawnPoint.transform.position.z);
                blueFlagObject.gameObject.transform.eulerAngles = new Vector3(0, 0, 0);
            }
        }

        NetworkServer.Spawn(blueFlagObject.gameObject);
        NetworkServer.Spawn(redFlagObject.gameObject);
    }

    [ClientRpc]
    private void RpcCapturedTheFlag(bool redFlag, uint playerID)
    {
        if (base.hasAuthority)
            return;

        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null && targetPlayer.GetComponent<FlagManager>().flagParent.childCount >= 1)
        {
            GameObject flag = targetPlayer.GetComponent<FlagManager>().flagParent.GetChild(0).gameObject;
            Destroy(flag);
        }
    }

    private void CapturedTheFlagLocally()
    {
        if (flagParent.childCount >= 1)
        {
            GameObject flag = flagParent.GetChild(0).gameObject;
            if (flag != null)
                Destroy(flag);
        }

        holdingFlag = false;
    }



    // ***** SET FLAG METHODS *****

    [Server]
    public void CmdSetFlagToPlayer(bool redFlag, uint playerID)
    {
        // Find all flags from all scenes and destroy the right ones
        GameObject[] flags = null;
        if (redFlag)
            flags = GameObject.FindGameObjectsWithTag("Flag_Red");
        else
            flags = GameObject.FindGameObjectsWithTag("Flag_Blue");

        // Only destroy flags from the right scene
        foreach (GameObject go in flags)
        {
            if(go.gameObject.scene.handle == gameObject.scene.handle)
                NetworkServer.Destroy(go);
        }

        RpcSetFlagToPlayer(redFlag, playerID);

        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            targetPlayer.GetComponent<FlagManager>().redFlag = redFlag;
            targetPlayer.GetComponent<FlagManager>().holdingFlag = true;
        }

        if (redFlag)
            flagTimer.StopReturnFlagRedTimer();
        else
            flagTimer.StopReturnFlagBlueTimer();

        boardManager.CarryFlag(playerID);
    }

    [ClientRpc]
    private void RpcSetFlagToPlayer(bool redFlag, uint playerID)
    {
        /**
        if (base.hasAuthority)
            return;
        **/

        GameObject myOwnPlayerObject = null;
        GameObject targetPlayer = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == playerID)
                targetPlayer = player;
            if (player.GetComponent<NetworkIdentity>().hasAuthority)
                myOwnPlayerObject = player;

        }
        foreach (GameObject player in redPlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == playerID)
                targetPlayer = player;
            if (player.GetComponent<NetworkIdentity>().hasAuthority)
                myOwnPlayerObject = player;
        }

        GameObject flag = null;
        if (redFlag)
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, targetPlayer.GetComponent<FlagManager>().redFlagDummy, targetPlayer.GetComponent<FlagManager>().flagParent);
        else
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, targetPlayer.GetComponent<FlagManager>().blueFlagDummy, targetPlayer.GetComponent<FlagManager>().flagParent);

        if(myOwnPlayerObject == null)
        {
            if (redFlag)
            {
                flag.transform.localPosition = new Vector3(-0.38f, -0.9f, -0.45f);
                flag.transform.eulerAngles = new Vector3(0, 90, 0);
            }
            else
            {
                flag.transform.localPosition = new Vector3(0.38f, -0.9f, 0.45f);
                flag.transform.eulerAngles = new Vector3(0, -90, 0);
            }
            return;
        }

        if (redFlag)
        {
            if (myOwnPlayerObject.tag == "Player_Blue")
            {
                flag.transform.localPosition = new Vector3(-0.38f, -0.9f, -0.45f);
                flag.transform.eulerAngles = new Vector3(0, 90, 0);
            }
            else
            {
                flag.transform.localPosition = new Vector3(-0.38f, -0.9f, 0.45f);
                flag.transform.eulerAngles = new Vector3(0, 90, 0);
            }
        }
        else
        {
            if (myOwnPlayerObject.tag == "Player_Blue")
            {
                flag.transform.localPosition = new Vector3(0.38f, -0.9f, -0.45f);
                flag.transform.eulerAngles = new Vector3(0, -90, 0);
            }
            else
            {
                flag.transform.localPosition = new Vector3(0.38f, -0.9f, 0.45f);
                flag.transform.eulerAngles = new Vector3(0, -90, 0);
            }
        }
    }

    private void SetFlagForPlayerLocally(bool redFlag)
    {
        if (holdingFlag)
            return;

        SpawnFlag(redFlag);

        this.redFlag = redFlag;
        holdingFlag = true;    
    }

    

    // *** HELPER METHODS ***

    private bool IsRedFlag(Collider flag)
    {
        if (flag.gameObject.tag == "Flag_Red")
            return true;
        return false;
    }

    private bool IsBluePlayer()
    {
        if (gameObject.transform.tag == "Player_Blue")
            return true;
        return false;
    }

    private void SpawnFlag(bool redFlag)
    {
        GameObject flag = null;
        if (redFlag)
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, redFlagDummy, flagParent);
        else
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, blueFlagDummy, flagParent);

        if (redFlag)
        {
            flag.transform.localPosition = new Vector3(-0.38f, -0.9f, -0.45f);
            flag.transform.eulerAngles = new Vector3(0, 90, 0);
        }
        else
        {
            flag.transform.localPosition = new Vector3(0.38f, -0.9f, 0.45f);
            flag.transform.eulerAngles = new Vector3(0, -90, 0);
        }
    }

    private IEnumerator SpawnFlagLateJoiners(bool redFlag)
    {
        yield return new WaitForSeconds(0.75f);

        // Find my own player
        GameObject myOwnPlayerObject = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().hasAuthority)
                myOwnPlayerObject = player;
        }
        foreach (GameObject player in redPlayers)
        {
            if (player.GetComponent<NetworkIdentity>().hasAuthority)
                myOwnPlayerObject = player;
        }

        // Spawn flag
        GameObject flag = null;
        if (redFlag)
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, redFlagDummy, flagParent);
        else
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, blueFlagDummy, flagParent);

        if (myOwnPlayerObject != null)
        {
            // Set flag according to the team tag of my own player
            if (redFlag)
            {
                if (myOwnPlayerObject.tag == "Player_Blue")
                {
                    flag.transform.localPosition = new Vector3(-0.38f, -0.9f, -0.45f);
                    flag.transform.eulerAngles = new Vector3(0, 90, 0);
                }
                else
                {
                    flag.transform.localPosition = new Vector3(-0.38f, -0.9f, 0.45f);
                    flag.transform.eulerAngles = new Vector3(0, 90, 0);
                }
            }
            else
            {
                if (myOwnPlayerObject.tag == "Player_Blue")
                {
                    flag.transform.localPosition = new Vector3(0.38f, -0.9f, -0.45f);
                    flag.transform.eulerAngles = new Vector3(0, -90, 0);
                }
                else
                {
                    flag.transform.localPosition = new Vector3(0.38f, -0.9f, 0.45f);
                    flag.transform.eulerAngles = new Vector3(0, -90, 0);
                }
            }
        }
        else
        {
            // Notfalllösung
            if (redFlag)
            {
                flag.transform.localPosition = new Vector3(-0.38f, -0.9f, -0.45f);
                flag.transform.eulerAngles = new Vector3(0, 90, 0);
            }
            else
            {
                flag.transform.localPosition = new Vector3(0.38f, -0.9f, 0.45f);
                flag.transform.eulerAngles = new Vector3(0, -90, 0);
            }
        }
    }

    private bool IsFlagOnPlace(Collider flag)
    {
        if (flag.gameObject.GetComponent<Flag>().onPlace)
            return true;
        return false;
    }
}

public struct FlagData
{
    public bool redFlag;
    public uint playerID;
    public int sceneHandle;

    public FlagData(bool redFlag, uint playerID, int sceneHandle)
    {
        this.redFlag = redFlag;
        this.playerID = playerID;
        this.sceneHandle = sceneHandle;
    }
}
