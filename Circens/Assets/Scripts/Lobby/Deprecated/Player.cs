using UnityEngine;
using UnityEngine.SceneManagement;
using Mirror;
using FirstGearGames.FlexSceneManager;
using FirstGearGames.FlexSceneManager.LoadUnloadDatas;

public class Player : NetworkBehaviour
{
    public GameObject playerGamePrefab;
    public static Player localPlayer;

    [Header("Match")]
    [SyncVar]
    public string matchID;
    [SyncVar]
    public int playerIndex;
    [SyncVar]
    public int currentMatch;

    private NetworkMatchChecker networkMatchChecker;

    private GameObject playerLobbyUI;

    private void Awake()
    {
        //networkMatchChecker = GetComponent<NetworkMatchChecker>();
        
        DontDestroyOnLoad(this.gameObject);
    }

    public override void OnStartClient()
    {
        if (isLocalPlayer)
            localPlayer = this;
        else
        {
            Debug.Log($"Spawning other player UI");
            //playerLobbyUI = UILobby.instance.SpawnPlayerUIPrefab(this);
        }
    }

    public override void OnStopClient()
    {
        Debug.Log($"Client stopped");
        ClientDisconnect();
    }

    public override void OnStopServer()
    {
        Debug.Log($"Client stopped on server");
        ServerDisconnect();
    }


    // === HOST MATCH ===

    public void HostGame(bool publicMatch)
    {
        string matchID = MatchMaker.GetRandomMatchID();
        CmdHostGame(matchID, publicMatch);
    }

    [Command]
    private void CmdHostGame(string _matchID, bool publicMatch)
    {
        matchID = _matchID;
        if (MatchMaker.instance.HostGame(_matchID, gameObject, publicMatch, out playerIndex))
        {
            Debug.Log($"<color=green>Game hosted successfully</color>");
            //networkMatchChecker.matchId = _matchID.ToGuid();
            MatchMaker.instance.BeginGame(matchID);
            TargetHostGame(true, _matchID, playerIndex);
        }
        else
        {
            Debug.Log($"<color=red>Game hosted failed</color>");
            TargetHostGame(false, _matchID, playerIndex);
        }
    }

    [TargetRpc]
    private void TargetHostGame(bool success, string _matchID, int playerIndex)
    {
        this.playerIndex = playerIndex;
        matchID = _matchID;
        Debug.Log($"MatchID: {matchID} == {_matchID}");
        //UILobby.instance.HostSuccess(success, _matchID);
    }


    // === JOIN MATCH ===

    public void JoinGame(string _inputID)
    {
        CmdJoinGame(_inputID);
    }

    [Command]
    private void CmdJoinGame(string _matchID)
    {
        matchID = _matchID;
        if (MatchMaker.instance.JoinGame(_matchID, gameObject, out playerIndex))
        {
            Debug.Log($"<color=green>Game hosted successfully</color>");
            //networkMatchChecker.matchId = _matchID.ToGuid();
            TargetJoinGame(true, _matchID, playerIndex);
        }
        else
        {
            Debug.Log($"<color=red>Game hosted failed</color>");
            TargetJoinGame(false, _matchID, playerIndex);
        }
    }

    [TargetRpc]
    private void TargetJoinGame(bool success, string _matchID, int playerIndex)
    {
        this.playerIndex = playerIndex;
        matchID = _matchID;
        Debug.Log($"MatchID: {matchID} == {_matchID}");
        //UILobby.instance.JoinSuccess(success, _matchID);
    }


    // === Search MATCH ===

    public void SearchGame()
    {
        CmdSearchGame();
    }

    [Command]
    public void CmdSearchGame()
    {
        if (MatchMaker.instance.SearchGame(gameObject, out playerIndex, out matchID))
        {
            Debug.Log($"<color=green>Game Found</color>");
            //networkMatchChecker.matchId = matchID.ToGuid();
            TargetSearchGame(true, matchID, playerIndex);
        }
        else
        {
            Debug.Log($"<color=red>Game Not Found</color>");
            TargetSearchGame(false, matchID, playerIndex);
        }
    }

    [TargetRpc]
    public void TargetSearchGame(bool success, string _matchID, int playerIndex)
    {
        this.playerIndex = playerIndex;
        matchID = _matchID;
        Debug.Log($"MatchID: {matchID} == {_matchID}");
        if (success)
        {
            //BeginGame();
            SceneManager.LoadScene(2);
            return;
        }
        //UILobby.instance.SearchSuccess(success, _matchID);
    }


    // === Begin MATCH ===

    public void BeginGame()
    {
        CmdBeginGame();
    }

    [Command]
    private void CmdBeginGame()
    {
        MatchMaker.instance.BeginGame(matchID);
        Debug.Log($"<color=green>Game Beginning</color>");        
    }

    public void StartGame()
    {
        Debug.Log("Start Game");
        ServerBeginGame();
    }

    public void JoinGame2()
    {
        CmdJoinGame2();
    }

    [Command]
    public void CmdJoinGame2()
    {
        ServerBeginGame2();
    }

    [ServerCallback]
    private void ServerBeginGame()
    {
        Debug.Log($"MatchID: {matchID} | Beginning");
        //GameManager.instance.ServerChangeScene("Game");
        //SceneManager.LoadScene(2);

        /**
        SceneReferenceData srd = new SceneReferenceData();
        srd.Name = "Game";
        srd.Handle = 1;
        **/

        SingleSceneData ssd = new SingleSceneData("Game", new NetworkIdentity[] { gameObject.GetComponent<NetworkIdentity>() });    // Hier setze ich auch das Handle
        LoadOptions lo = new LoadOptions
        {
            AutomaticallyUnload = true,
            LoadOnlyUnloaded = false,
            RemovePlayerObjects = true,
            LocalPhysics = LocalPhysicsMode.Physics3D
        };
        LoadParams lp = new LoadParams
        {
            ServerParams = new object[]
            {
                ssd
            }
        };

        FlexSceneManager.LoadConnectionScenes(connectionToClient, ssd, null, lo, lp);
    }

    [ServerCallback]
    private void ServerBeginGame2()
    {
        Debug.Log($"MatchID: {matchID} | Beginning");

        SceneReferenceData srd = new SceneReferenceData();
        srd.Name = "Game";
        srd.Handle = 1;

        SingleSceneData ssd = new SingleSceneData("Game", new NetworkIdentity[] { gameObject.GetComponent<NetworkIdentity>() });    // Hier setze ich auch das Handle

        FlexSceneManager.LoadConnectionScenes(connectionToClient, ssd, null);
    }


    // === SCENE MANAGEMENT + PLAYER SPAWNING ===

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.Equals("Game"))
        {
            if (!isServer)
            {
                GameObject master = GameObject.FindGameObjectWithTag("Master");
                master?.SetActive(false);
            }
        }
    }

    private void OnSceneUnloaded(Scene scene)
    {
        if (scene.name.Equals("Game"))
        {
            Debug.Log("Unload Scene: Game");
        }
    }


    [Command]
    private void CmdSpawnPlayer(NetworkConnectionToClient conn = null)
    {
        //GameManager.Instance.SpawnPlayer(conn);
    }


    // === MENU METHODS ===

    public void StartMatch()
    {
        CmdStartMatch();
    }

    [Command]
    public void CmdStartMatch(NetworkConnectionToClient conn = null)
    {
        //GameManager.Instance.StartCountdown(conn);
    }

    public void LeaveMatch()
    {
        Debug.Log("ToDo");
        //CmdLeaveMatch();
    }

    [Command]
    public void CmdLeaveMatch(NetworkConnectionToClient conn = null)
    {
        //GameManager.Instance.LeaveGame(conn);

        //SingleSceneData ssd = new SingleSceneData("Lobby", new NetworkIdentity[] { gameObject.GetComponent<NetworkIdentity>() });    // Hier setze ich auch das Handle
        //FlexSceneManager.LoadConnectionScenes(connectionToClient, ssd, null);
        FlexSceneManager.UnloadConnectionScenes(conn, new string[] { "Game" });
    }

    public void SwitchTeam()
    {
        CmdSwitchTeam();
    }

    [Command]
    public void CmdSwitchTeam(NetworkConnectionToClient conn = null)
    {
        //GameManager.Instance.SwitchTeam(conn);
    }


    // === DISCONNECT MATCH ===

    public void DisconnectGame()
    {
        CmdDisconnectGame();
    }

    [Command]
    public void CmdDisconnectGame()
    {
        ServerDisconnect();
    }

    private void ServerDisconnect()
    {
        MatchMaker.instance.PlayerDisconnected(this, matchID);
        //networkMatchChecker.matchId = string.Empty.ToGuid();
        RpcDisconnectGame();
    }

    [ClientRpc]
    public void RpcDisconnectGame()
    {
        ClientDisconnect();
    }

    private void ClientDisconnect()
    {
        if (playerLobbyUI != null)
            Destroy(playerLobbyUI);
    }
}
