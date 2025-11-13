using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;

public class MyNetworkManager : NetworkManager
{
    public static MyNetworkManager instance;

    [SerializeField]
    private GameObject playerGamePrefab;
    [SerializeField]
    private GameObject playerSpawnManagerPrefab;

    private Dictionary<Guid, GameObject> spawnManagers = new Dictionary<Guid, GameObject>();

    public override void OnValidate()
    {
        base.OnValidate();       
    }

    public override void Awake()
    {
        base.Awake();
        instance = this;
    }

    public override void Start()
    {
        base.Start();
    }

    public override void ServerChangeScene(string newSceneName)
    {
        base.ServerChangeScene(newSceneName);
    }

    public override void OnServerChangeScene(string sceneName)
    {
        if (sceneName.Equals("Game"))
        {
            GameObject playerSpawnManagerInstance = Instantiate(playerSpawnManagerPrefab);
            playerSpawnManagerInstance.GetComponent<NetworkMatchChecker>().matchId = Player.localPlayer.GetComponent<Player>().matchID.ToGuid();
            spawnManagers.Add(Player.localPlayer.GetComponent<Player>().matchID.ToGuid(), playerSpawnManagerInstance);
            Debug.Log("Key: " + Player.localPlayer.GetComponent<Player>().matchID.ToGuid());
            NetworkServer.Spawn(playerSpawnManagerInstance);
        }
    }

    public void SpawnPlayerAtSpawnPoint(Guid matchID, NetworkConnection conn, int playerIndex)
    {
        Debug.Log("Spawn Key: " + matchID);
        PlayerSpawnManager spawnManager = spawnManagers[matchID].GetComponent<PlayerSpawnManager>();
        Transform spawnPoint = spawnManager.GetSpawnPoint(playerIndex);

        GameObject playerGameInstance = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);
        playerGameInstance.GetComponent<NetworkMatchChecker>().matchId = matchID;                                // Player is only visible for players in the same match
        playerGameInstance.transform.Find("Collider").GetComponent<NetworkMatchChecker>().matchId = matchID;     // Players from different matches collide with each other...
        NetworkServer.Spawn(playerGameInstance, conn);
    }
}
