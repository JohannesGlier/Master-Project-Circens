using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using FirstGearGames.Mirrors.FixingNetworkIdentityReferences;
using FirstGearGames.FlexSceneManager;
using System;
using FirstGearGames.LobbyAndWorld.Clients;

public class FlagManager : NetworkBehaviour
{
    [SerializeField]
    private GameObject redFlagPrefab;
    [SerializeField]
    private GameObject blueFlagPrefab;
    [SerializeField]
    private Transform flagParent;

    [SyncVar]
    public bool holdingFlag = false;
    [SyncVar]
    public bool redFlag = false;

    public static event Action<FlagData> OnFlagCaptured = delegate { };     // Wird von GlobalScoreTracker benutzt
    public static event Action<FlagData> OnFlagTouched = delegate { };      // Wird von GlobalScoreTracker benutzt
    


    // *** UNITY METHODS ***

    // For late joiners
    public void Start()
    {
        if (holdingFlag)
            SpawnFlag(redFlag);
    }

    private void OnEnable()
    {
        PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
    }

    private void OnDisable()
    {
        PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.tag.StartsWith("Flag"))
        {
            Flag flag = other.gameObject.GetComponent<Flag>();

            if (IsRedFlag(other))
            {
                if (IsBluePlayer())
                {
                    if (hasAuthority && !holdingFlag)
                    {
                        if (IsFlagOnPlace(other))
                            CmdFlagTouchedEvent(true, this.GetComponent<NetworkIdentity>().netId);
                        SetFlagForPlayerLocally(true);
                        CmdSetFlagToPlayer(true, this.gameObject.GetComponent<NetworkIdentity>().netId);
                        CmdStartFlagTimer(true);
                    }
                }
                else
                {
                    if (hasAuthority && holdingFlag && IsFlagOnPlace(other))
                    {
                        CmdFlagCapturedEvent(true, this.GetComponent<NetworkIdentity>().netId);
                        CapturedTheFlagLocally();
                        CmdCapturedTheFlag(false, this.gameObject.GetComponent<NetworkIdentity>().netId);
                        CmdStopFlagTimer(false, true);
                    }
                    if (hasAuthority && !IsFlagOnPlace(other))
                    {
                        ReturnFlagLocally(other);
                        CmdReturnFlag(true);
                        CmdStopFlagTimer(false, false);
                    }
                }
            }
            else
            {
                if (!IsBluePlayer())
                {
                    if (hasAuthority && !holdingFlag)
                    {
                        if (IsFlagOnPlace(other))
                            CmdFlagTouchedEvent(false, this.GetComponent<NetworkIdentity>().netId);
                        SetFlagForPlayerLocally(false);
                        CmdSetFlagToPlayer(false, this.gameObject.GetComponent<NetworkIdentity>().netId);
                        CmdStartFlagTimer(false);
                    }
                }
                else
                {
                    if (hasAuthority && holdingFlag && IsFlagOnPlace(other))
                    {
                        CmdFlagCapturedEvent(false, this.GetComponent<NetworkIdentity>().netId);
                        CapturedTheFlagLocally();
                        CmdCapturedTheFlag(true, this.gameObject.GetComponent<NetworkIdentity>().netId);
                        CmdStopFlagTimer(true, true);
                    }
                    if (hasAuthority && !IsFlagOnPlace(other))
                    {
                        ReturnFlagLocally(other);
                        CmdReturnFlag(false);
                        CmdStopFlagTimer(false, false);
                    }
                }
            }
        }
    }

    public void Update()
    {
        if (hasAuthority)
        {
            if (Input.GetKeyDown(KeyCode.R) && holdingFlag)
            {
                DropFlagLocally();
                CmdDropFlag(redFlag, gameObject.GetComponent<NetworkIdentity>().netId);
            }
        }
    }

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
        RpcResetFlags();
    }

    [ClientRpc]
    private void RpcResetFlags()
    {
        if (hasAuthority)
        {
            GameObject flag = null;
            if (redFlag)
                flag = GameObject.FindGameObjectWithTag("Flag_Red");
            else
                flag = GameObject.FindGameObjectWithTag("Flag_Blue");

            ReturnFlagLocally(flag.GetComponent<Collider>());
            CmdReturnFlag(redFlag);
            CmdStopFlagTimer(redFlag, false);
        }
    }



    // *** NETWORK METHODS ***

    [Command]
    private void CmdFlagTouchedEvent(bool redFlag, uint playerID)
    {
        if(OnFlagTouched != null)
            OnFlagTouched(new FlagData(redFlag, playerID, gameObject.scene.handle));
    }

    [Command]
    private void CmdFlagCapturedEvent(bool redFlag, uint playerID)
    {
        if (OnFlagCaptured != null)
            OnFlagCaptured(new FlagData(redFlag, playerID, gameObject.scene.handle));
    }

    [Command]
    private void CmdStartFlagTimer(bool redFlag)
    {
        GameObject[] flagTimer = GameObject.FindGameObjectsWithTag("FlagTimer");
        foreach(GameObject ft in flagTimer)
        {
            if(ft.gameObject.scene.handle == gameObject.scene.handle)
            {
                ft.GetComponent<FlagTimer>().StartFlagTimer(redFlag);
                return;
            }
        }
    }

    [Command]
    private void CmdStopFlagTimer(bool redFlag, bool captured)
    {
        GameObject[] flagTimer = GameObject.FindGameObjectsWithTag("FlagTimer");
        foreach (GameObject ft in flagTimer)
        {
            if (ft.gameObject.scene.handle == gameObject.scene.handle)
            {
                ft.GetComponent<FlagTimer>().StopFlagTimer(redFlag, captured);
                return;
            }
        }      
    }

    [Command]
    private void CmdReturnFlag(bool redFlag)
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
                    flagIdendity = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab, spawnPoint.transform);
                    flagIdendity.gameObject.transform.localPosition = GameObject.FindGameObjectWithTag("Flag_Spawn_Red").transform.position;
                    flagIdendity.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
                }
            }
        }
        else
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Blue");
            foreach (GameObject spawnPoint in spawnPoints)
            {
                if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flagIdendity = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab, spawnPoint.transform);
                    flagIdendity.gameObject.transform.localPosition = GameObject.FindGameObjectWithTag("Flag_Spawn_Blue").transform.position;
                    flagIdendity.gameObject.transform.eulerAngles = new Vector3(0, -90, 0);
                }
            }
        }

        NetworkServer.Spawn(flagIdendity.gameObject);
    }

    private void ReturnFlagLocally(Collider flag)
    {
        flag.gameObject.GetComponent<Flag>().onPlace = true;
        Destroy(flag);
    }

    [Command]
    private void CmdDropFlag(bool redFlag, uint playerID)
    {
        RpcCapturedTheFlag(redFlag, playerID);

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

        targetPlayer.GetComponent<FlagManager>().redFlag = redFlag;
        targetPlayer.GetComponent<FlagManager>().holdingFlag = false;

        // Spawn flag
        NetworkIdentity flag = null;
        if (redFlag)
        {
            flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab);
            flag.gameObject.transform.localPosition = new Vector3(targetPlayer.transform.position.x, 1.5f, targetPlayer.transform.position.z);
            flag.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
            flag.gameObject.GetComponent<Flag>().onPlace = false;
        }
        else
        {
            flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab);
            flag.gameObject.transform.localPosition = new Vector3(targetPlayer.transform.position.x, 1.5f, targetPlayer.transform.position.z);
            flag.gameObject.transform.eulerAngles = new Vector3(0, -90, 0);
            flag.gameObject.GetComponent<Flag>().onPlace = false;
        }

        NetworkServer.Spawn(flag.gameObject);
    }

    [ClientRpc]
    private void RpcDropFlag(bool redFlag, uint playerID)
    {
        if (base.hasAuthority)
            return;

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

        if (targetPlayer.GetComponent<FlagManager>().flagParent.childCount >= 1)
        {
            GameObject flag = targetPlayer.GetComponent<FlagManager>().flagParent.GetChild(0).gameObject;
            Destroy(flag);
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

    [Command]
    private void CmdCapturedTheFlag(bool redFlag, uint playerID) 
    {
        // Spawn flag
        NetworkIdentity flag = null;
        if (redFlag)
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Red");
            foreach(GameObject spawnPoint in spawnPoints)
            {
                if(spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, redFlagPrefab, spawnPoint.transform);
                    flag.gameObject.transform.localPosition = GameObject.FindGameObjectWithTag("Flag_Spawn_Red").transform.position;
                    flag.gameObject.transform.eulerAngles = new Vector3(0, 90, 0);
                }
            }   
        }
        else
        {
            GameObject[] spawnPoints = GameObject.FindGameObjectsWithTag("Flag_Spawn_Blue");
            foreach (GameObject spawnPoint in spawnPoints)
            {
                if (spawnPoint.gameObject.scene.handle == gameObject.scene.handle)
                {
                    flag = SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, blueFlagPrefab, spawnPoint.transform);
                    flag.gameObject.transform.localPosition = GameObject.FindGameObjectWithTag("Flag_Spawn_Blue").transform.position;
                    flag.gameObject.transform.eulerAngles = new Vector3(0, -90, 0);
                }
            }
        }

        NetworkServer.Spawn(flag.gameObject);

        RpcCapturedTheFlag(redFlag, playerID);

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

        targetPlayer.GetComponent<FlagManager>().redFlag = redFlag;
        targetPlayer.GetComponent<FlagManager>().holdingFlag = false;
    }

    [ClientRpc]
    private void RpcCapturedTheFlag(bool redFlag, uint playerID)
    {
        if (base.hasAuthority)
            return;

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

        if (targetPlayer.GetComponent<FlagManager>().flagParent.childCount >= 1)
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

    [Command]
    private void CmdSetFlagToPlayer(bool redFlag, uint playerID)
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

        targetPlayer.GetComponent<FlagManager>().redFlag = redFlag;
        targetPlayer.GetComponent<FlagManager>().holdingFlag = true;
    }

    [ClientRpc]
    private void RpcSetFlagToPlayer(bool redFlag, uint playerID)
    {
        if (base.hasAuthority)
            return;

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

        GameObject flag = null;
        if (redFlag)
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, targetPlayer.GetComponent<FlagManager>().redFlagPrefab, targetPlayer.GetComponent<FlagManager>().flagParent);
        else
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, targetPlayer.GetComponent<FlagManager>().blueFlagPrefab, targetPlayer.GetComponent<FlagManager>().flagParent);
        flag.gameObject.GetComponent<Flag>().onPlace = false;
        flag.GetComponent<Flag>().carried = true;
        flag.GetComponent<BoxCollider>().enabled = false;
        flag.transform.localPosition = new Vector3(0.15f, 1.07f, 0.54f);
        if(redFlag)
            flag.transform.eulerAngles = new Vector3(0, 90, 0);
        else
            flag.transform.eulerAngles = new Vector3(0, -90, 0);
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
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, redFlagPrefab, flagParent);
        else
            flag = SceneSpawner.Instantiate<GameObject>(gameObject.scene.handle, blueFlagPrefab, flagParent);
        flag.gameObject.GetComponent<Flag>().onPlace = false;
        flag.GetComponent<Flag>().carried = true;
        flag.GetComponent<BoxCollider>().enabled = false;
        flag.transform.localPosition = new Vector3(0.15f, 1.07f, 0.54f);
        if (redFlag)
            flag.transform.eulerAngles = new Vector3(0, 90, 0);
        else
            flag.transform.eulerAngles = new Vector3(0, -90, 0);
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
