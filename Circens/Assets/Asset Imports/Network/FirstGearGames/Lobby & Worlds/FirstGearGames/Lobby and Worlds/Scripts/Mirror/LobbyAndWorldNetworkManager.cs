using UnityEngine;
using Mirror;
using System;
using System.Collections.Generic;
using FirstGearGames.FlexSceneManager;
using PlayFab;
using kcp2k;

/*
	Documentation: https://mirror-networking.com/docs/Components/NetworkManager.html
	API Reference: https://mirror-networking.com/docs/api/Mirror.NetworkManager.html
*/

public class LobbyAndWorldNetworkManager : NetworkManager
{
    public event Action<string> OnPlayerAdded;
    public event Action<string> OnPlayerRemoved;

    public List<UnityNetworkConnection> Connections { get; set; }

    [SerializeField] Configuration _configuration = default;
    public Configuration Config
    {
        get
        {
            return _configuration;
        }
    }


    public override void Awake()
    {
        base.Awake();

        if (Config.buildType == BuildType.REMOTE_SERVER)
        {
            Connections = new List<UnityNetworkConnection>();
            NetworkServer.RegisterHandler<ReceiveAuthenticateMessage>(OnRecieveAuthenticate);
        }
    }

    private void OnRecieveAuthenticate(NetworkConnection _conn, ReceiveAuthenticateMessage msgType)
    {
        var conn = Connections.Find(c => c.ConnectionId == _conn.connectionId);
        if (conn != null)
        {
            conn.PlayFabId = msgType.PlayFabId;
            conn.IsAuthenticated = true;
            OnPlayerAdded?.Invoke(msgType.PlayFabId);
        }
    }

    public override void OnServerConnect(NetworkConnection conn)
    {
        if(_configuration.buildType == BuildType.LOCAL_CLIENT)
        {
            FlexSceneManager.OnServerConnect(conn);
            return;
        }

        if (_configuration.buildType == BuildType.LOCAL_SERVER)
        {
            FlexSceneManager.OnServerConnect(conn);
            return;
        }

        var uconn = Connections.Find(c => c.ConnectionId == conn.connectionId);
        if (uconn == null)
        {
            Connections.Add(new UnityNetworkConnection()
            {
                Connection = conn,
                ConnectionId = conn.connectionId,
                LobbyId = PlayFabMultiplayerAgentAPI.SessionConfig.SessionId
            });
        }

        FlexSceneManager.OnServerConnect(conn);
    }

    public override void OnServerDisconnect(NetworkConnection conn)
    {
        if (_configuration.buildType == BuildType.LOCAL_SERVER)
        {
            FlexSceneManager.OnServerDisconnect(conn);
            RelayOnServerDisconnect?.Invoke(conn);
            LocalPlayers.Remove(conn);
            base.OnServerDisconnect(conn);
            return;
        }

        var uconn = Connections.Find(c => c.ConnectionId == conn.connectionId);
        if (uconn != null)
        {
            if (!string.IsNullOrEmpty(uconn.PlayFabId))
            {
                OnPlayerRemoved?.Invoke(uconn.PlayFabId);
            }
            Connections.Remove(uconn);
        }

        FlexSceneManager.OnServerDisconnect(conn);
        RelayOnServerDisconnect?.Invoke(conn);
        LocalPlayers.Remove(conn);
        base.OnServerDisconnect(conn);
    }

    #region Public.
    /// <summary>
    /// Dispatched after a client has it's player instantiated.
    /// </summary>
    public static event Action<NetworkConnection> RelayOnServerAddPlayer;
    /// <summary>
    /// Dispatched on clients when disconnected from a server.
    /// </summary>
    public static event Action<NetworkConnection> RelayOnClientDisconnect;
    /// <summary>
    /// Dispatched on clients when disconnected from a server.
    /// </summary>
    public static event Action<NetworkConnection> RelayOnClientConnect;
    /// <summary>
    /// Dispatched on the server when a client disconnects.
    /// </summary>
    public static event Action<NetworkConnection> RelayOnServerDisconnect;
    /// <summary>
    /// Dispatched on the server when a network error occurs for a client connection.
    /// </summary>
    public static event Action<NetworkConnection> RelayOnServerError;
    /// <summary>
    /// Dispatched when a server is stopped - including when a host is stopped.
    /// </summary>
    public static event Action RelayOnStopServer;
    /// <summary>
    /// Dispatched when client is stopped.
    /// </summary>
    public static event Action RelayOnStopClient;
    #endregion

    /// <summary>
    /// All spawned local players.
    /// </summary>
    public static Dictionary<NetworkConnection, NetworkIdentity> LocalPlayers = new Dictionary<NetworkConnection, NetworkIdentity>();

    #region Unity Callbacks

    public override void OnValidate()
    {
        base.OnValidate();
    }


    /// <summary>
    /// Runs on both Server and Client
    /// Networking is NOT initialized when this fires
    /// </summary>
    public override void Start()
    {
        base.Start();
    }

    /// <summary>
    /// Runs on both Server and Client
    /// </summary>
    public override void LateUpdate()
    {
        base.LateUpdate();
    }

    /// <summary>
    /// Runs on both Server and Client
    /// </summary>
    public override void OnDestroy()
    {
        base.OnDestroy();
    }

    #endregion

    #region Start & Stop

    /// <summary>
    /// Set the frame rate for a headless server.
    /// <para>Override if you wish to disable the behavior or set your own tick rate.</para>
    /// </summary>
    public override void ConfigureServerFrameRate()
    {
        base.ConfigureServerFrameRate();
    }

    /// <summary>
    /// called when quitting the application by closing the window / pressing stop in the editor
    /// </summary>
    public override void OnApplicationQuit()
    {
        base.OnApplicationQuit();
    }

    #endregion

    #region Scene Management

    /// <summary>
    /// This causes the server to switch scenes and sets the networkSceneName.
    /// <para>Clients that connect to this server will automatically switch to this scene. This is called autmatically if onlineScene or offlineScene are set, but it can be called from user code to switch scenes again while the game is in progress. This automatically sets clients to be not-ready. The clients must call NetworkClient.Ready() again to participate in the new scene.</para>
    /// </summary>
    /// <param name="newSceneName"></param>
    public override void ServerChangeScene(string newSceneName)
    {
        base.ServerChangeScene(newSceneName);
    }

    /// <summary>
    /// Called from ServerChangeScene immediately before SceneManager.LoadSceneAsync is executed
    /// <para>This allows server to do work / cleanup / prep before the scene changes.</para>
    /// </summary>
    /// <param name="newSceneName">Name of the scene that's about to be loaded</param>
    public override void OnServerChangeScene(string newSceneName) { }

    /// <summary>
    /// Called on the server when a scene is completed loaded, when the scene load was initiated by the server with ServerChangeScene().
    /// </summary>
    /// <param name="sceneName">The name of the new scene.</param>
    public override void OnServerSceneChanged(string sceneName) { }

    /// <summary>
    /// Called from ClientChangeScene immediately before SceneManager.LoadSceneAsync is executed
    /// <para>This allows client to do work / cleanup / prep before the scene changes.</para>
    /// </summary>
    /// <param name="newSceneName">Name of the scene that's about to be loaded</param>
    /// <param name="sceneOperation">Scene operation that's about to happen</param>
    /// <param name="customHandling">true to indicate that scene loading will be handled through overrides</param>
    public override void OnClientChangeScene(string newSceneName, SceneOperation sceneOperation, bool customHandling) { }

    /// <summary>
    /// Called on clients when a scene has completed loaded, when the scene load was initiated by the server.
    /// <para>Scene changes can cause player objects to be destroyed. The default implementation of OnClientSceneChanged in the NetworkManager is to add a player object for the connection if no player object exists.</para>
    /// </summary>
    /// <param name="conn">The network connection that the scene change message arrived on.</param>
    public override void OnClientSceneChanged(NetworkConnection conn)
    {
        base.OnClientSceneChanged(conn);
    }

    #endregion

    #region Server System Callbacks


    /// <summary>
    /// Called on the server when a client is ready.
    /// <para>The default implementation of this function calls NetworkServer.SetClientReady() to continue the network setup process.</para>
    /// </summary>
    /// <param name="conn">Connection from client.</param>
    public override void OnServerReady(NetworkConnection conn)
    {
        base.OnServerReady(conn);
    }

    /// <summary>
    /// Called on the server when a client adds a new player with ClientScene.AddPlayer.
    /// <para>The default implementation for this function creates a new player object from the playerPrefab.</para>
    /// </summary>
    /// <param name="conn">Connection from client.</param>
    public override void OnServerAddPlayer(NetworkConnection conn)
    {
        GameObject player = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);

        LocalPlayers[conn] = player.GetComponent<NetworkIdentity>();
        NetworkServer.AddPlayerForConnection(conn, player);
        RelayOnServerAddPlayer?.Invoke(conn);
    }

    /// <summary>
    /// Called on the server when a network error occurs for a client connection.
    /// </summary>
    /// <param name="conn">Connection from client.</param>
    /// <param name="errorCode">Error code.</param>
    public override void OnServerError(NetworkConnection conn, int errorCode) 
    {
        RelayOnServerError?.Invoke(conn);   
    }
    #endregion

    #region Client System Callbacks

    /// <summary>
    /// Called on the client when connected to a server.
    /// <para>The default implementation of this function sets the client as ready and adds a player. Override the function to dictate what happens when the client connects.</para>
    /// </summary>
    /// <param name="conn">Connection to the server.</param>
    public override void OnClientConnect(NetworkConnection conn)
    {
        RelayOnServerDisconnect?.Invoke(conn);
        base.OnClientConnect(conn);
    }

    /// <summary>
    /// Called on clients when disconnected from a server.
    /// <para>This is called on the client when it disconnects from the server. Override this function to decide what happens when the client disconnects.</para>
    /// </summary>
    /// <param name="conn">Connection to the server.</param>
    public override void OnClientDisconnect(NetworkConnection conn)
    {
        RelayOnClientDisconnect?.Invoke(conn);
        base.OnClientDisconnect(conn);        
    }

    /// <summary>
    /// Called on clients when a network error occurs.
    /// </summary>
    /// <param name="conn">Connection to a server.</param>
    /// <param name="errorCode">Error code.</param>
    public override void OnClientError(NetworkConnection conn, int errorCode)     {    }

    /// <summary>
    /// Called on clients when a servers tells the client it is no longer ready.
    /// <para>This is commonly used when switching scenes.</para>
    /// </summary>
    /// <param name="conn">Connection to the server.</param>
    public override void OnClientNotReady(NetworkConnection conn) { }

    #endregion

    #region Start & Stop Callbacks

    // Since there are multiple versions of StartServer, StartClient and StartHost, to reliably customize
    // their functionality, users would need override all the versions. Instead these callbacks are invoked
    // from all versions, so users only need to implement this one case.

    /// <summary>
    /// This is invoked when a host is started.
    /// <para>StartHost has multiple signatures, but they all cause this hook to be called.</para>
    /// </summary>
    public override void OnStartHost() { }

    /// <summary>
    /// This is invoked when a server is started - including when a host is started.
    /// <para>StartServer has multiple signatures, but they all cause this hook to be called.</para>
    /// </summary>
    public override void OnStartServer() { }

    /// <summary>
    /// This is invoked when the client is started.
    /// </summary>
    public override void OnStartClient()
    {
        base.OnStartClient();
        FlexSceneManager.ResetInitialLoad();
    }

    /// <summary>
    /// This is called when a host is stopped.
    /// </summary>
    public override void OnStopHost() { }

    /// <summary>
    /// This is called when a server is stopped - including when a host is stopped.
    /// </summary>
    public override void OnStopServer() 
    {
        RelayOnStopServer?.Invoke();
        LocalPlayers.Clear();        
    }

    /// <summary>
    /// This is called when a client is stopped.
    /// </summary>
    public override void OnStopClient() 
    {
        RelayOnStopClient?.Invoke();
    }
    #endregion
}
