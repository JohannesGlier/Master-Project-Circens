using FirstGearGames.FlexSceneManager;
using FirstGearGames.FlexSceneManager.Events;
using FirstGearGames.FlexSceneManager.LoadUnloadDatas;
using FirstGearGames.LobbyAndWorld.Clients;
using FirstGearGames.LobbyAndWorld.Global;
using FirstGearGames.LobbyAndWorld.Global.Canvases;
using FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases;
using Mirror;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FirstGearGames.LobbyAndWorld.Lobbies
{
    public class LobbyNetwork : NetworkBehaviour
    {
        #region Types.
        private enum ParamsTypes
        {
            ServerLoad,
            MemberLeft
        }
        #endregion

        #region Public
        /// <summary>
        /// Called after a member has left your room.
        /// </summary>
        public static event Action<NetworkIdentity> OnMemberLeft;
        /// <summary>
        /// Called after a member has loaded the game scene for your room.
        /// </summary>
        public static event Action<NetworkIdentity> OnMemberStarted;
        /// <summary>
        /// Called after a member has joined your room.
        /// </summary>
        public static event Action<NetworkIdentity> OnMemberJoined;
        /// <summary>
        /// 
        /// </summary>
        public RoomDetails _currentRoom { get; private set; } = null;
        /// <summary>
        /// Current room of local client.
        /// </summary>
        public static RoomDetails CurrentRoom
        {
            get { return _instance._currentRoom; }
            private set { _instance._currentRoom = value; }
        }
        /// <summary>
        /// Called when the server loads scenes for a room.
        /// </summary>
        public event Action<RoomDetails, LoadSceneEndEventArgs> OnServerLoadedScenes;
        /// <summary>
        /// Called when a client leaves a room. This is called after the client is removed from RoomDetails.
        /// </summary>
        public event Action<RoomDetails, NetworkIdentity> OnClientLeftRoom;
        /// <summary>
        /// Called when a client joins a room. This is called after the client has been sent a successful join response.
        /// </summary>
        public event Action<RoomDetails, NetworkIdentity> OnClientJoinedRoom;
        /// <summary>
        /// Called when a client starts a game after being in a room.
        /// </summary>
        public event Action<RoomDetails, NetworkIdentity> OnClientStarted;
        /// <summary>
        /// Called when a client logs-in with a username.
        /// </summary>
        public event Action<NetworkIdentity> OnClientLoggedIn;
        /// <summary>
        /// Called when a client creates a room.
        /// </summary>
        public event Action<RoomDetails, NetworkIdentity> OnClientCreatedRoom;
        /// <summary>
        /// Currently logged in usernames.
        /// </summary>
        public Dictionary<NetworkConnection, string> LoggedInUsernames = new Dictionary<NetworkConnection, string>();
        /// <summary>
        /// Currently created rooms.
        /// </summary>
        public List<RoomDetails> CreatedRooms = new List<RoomDetails>();
        /// <summary>
        /// Contains current room of clients.
        /// </summary>
        public Dictionary<NetworkConnection, RoomDetails> ConnectionRooms = new Dictionary<NetworkConnection, RoomDetails>();
        #endregion

        #region Serialized.
        /// <summary>
        /// Reference to LobbyCanvases.
        /// </summary>
        [Tooltip("Reference to LobbyCanvases.")]
        [SerializeField]
        protected LobbyCanvases LobbyCanvases;
        /// <summary>
        /// GameSceneConfigurations to get loading scenes from.
        /// </summary>
        [Tooltip("GameSceneConfigurations to get loading scenes from.")]
        [SerializeField]
        private GameSceneConfigurations _gameSceneConfigurations;
        #endregion

        #region Private.
        /// <summary>
        /// Singleton instance to this script.
        /// </summary>
        private static LobbyNetwork _instance;
        
        #endregion

        #region Const.
        /// <summary>
        /// Minimum number of players which may be in a room.
        /// </summary>
        private const int MINUMUM_PLAYERS = 2;
        /// <summary>
        /// Maximum number of players which may be in a room.
        /// </summary>
        private const int MAXIMUM_PLAYERS = 16;
        #endregion

        #region Initialization.
        protected virtual void Awake()
        {
            FirstInitialize();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            //Unsubscribe first incase Mirror is dumb and never calls OnStopServer. Mirror likes to do stupid things like this.
            ChangeSubscriptions(false);
            ChangeSubscriptions(true);
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            ChangeSubscriptions(false);
        }

        /// <summary>
        /// Initializes this script for use. Should only be completed once.
        /// </summary>
        private void FirstInitialize()
        {
            _instance = this;
            LobbyCanvases.FirstInitialize();
            LobbyAndWorldNetworkManager.RelayOnServerAddPlayer += LobbyAndWorldNetworkManager_RelayOnServerAddPlayer;
            LobbyAndWorldNetworkManager.RelayOnClientDisconnect += LobbyAndWorldNetworkManager_RelayOnClientDisconnect;
            LobbyAndWorldNetworkManager.RelayOnServerDisconnect += LobbyAndWorldNetworkManager_RelayOnServerDisconnect;
            LobbyAndWorldNetworkManager.RelayOnServerError += LobbyAndWorldNetworkManager_RelayOnServerError;
            LobbyAndWorldNetworkManager.RelayOnStopServer += LobbyAndWorldNetworkManager_RelayOnStopServer;
            LobbyAndWorldNetworkManager.RelayOnStopClient += LobbyAndWorldNetworkManager_RelayOnStopClient;
        }

        /// <summary>
        /// Changes subscriptions needed to operate.
        /// </summary>
        /// <param name="subscribe"></param>
        private void ChangeSubscriptions(bool subscribe)
        {
            if (subscribe)
            {
                FirstGearGames.FlexSceneManager.FlexSceneManager.OnLoadSceneEnd += FlexSceneManager_OnLoadSceneEnd;
                FirstGearGames.FlexSceneManager.FlexSceneManager.OnClientPresenceChangeEnd += FlexSceneManager_OnClientPresenceChangeEnd;
            }
            else
            {
                FirstGearGames.FlexSceneManager.FlexSceneManager.OnLoadSceneEnd -= FlexSceneManager_OnLoadSceneEnd;
                FirstGearGames.FlexSceneManager.FlexSceneManager.OnClientPresenceChangeEnd -= FlexSceneManager_OnClientPresenceChangeEnd;
            }
        }
        #endregion

        #region FlexSceneManager callbacks.
        /// <summary>
        /// Received when a scene load ends on the server.
        /// </summary>
        private void FlexSceneManager_OnLoadSceneEnd(LoadSceneEndEventArgs obj)
        {
            if (obj.RawData.AsServer)
                HandleServerLoadedScenes(obj);
        }


        /// <summary>
        /// Received after the server has changed scene visibility for a client.
        /// </summary>
        private void FlexSceneManager_OnClientPresenceChangeEnd(ClientPresenceChangeEventArgs obj)
        {
            if (obj.Added)
                HandleClientLoadedScene(obj);
        }

        #endregion

        #region NetworkManager callbacks.
        /// <summary>
        /// Received when a client is stopped.
        /// </summary>
        private void LobbyAndWorldNetworkManager_RelayOnStopClient()
        {
            ClientReset();
        }

        /// <summary>
        /// Received after a client has it's player instantiated.
        /// </summary>
        /// <param name="obj"></param>
        private void LobbyAndWorldNetworkManager_RelayOnServerAddPlayer(NetworkConnection conn)
        {
            SendRooms(conn);
        }

        /// <summary>
        /// Received on the server when a client disconnects.
        /// </summary>
        /// <param name="obj"></param>
        private void LobbyAndWorldNetworkManager_RelayOnServerDisconnect(NetworkConnection obj)
        {
            ClientDisconnected(obj);
        }

        /// <summary>
        /// Received on the server when a network error occurs for a client connection.
        /// </summary>
        private void LobbyAndWorldNetworkManager_RelayOnServerError(NetworkConnection obj)
        {
            ClientDisconnected(obj);
        }

        private void ClientDisconnected(NetworkConnection obj)
        {
            ClientLeftServer(obj);
            LoggedInUsernames.Remove(obj);
            ConnectionRooms.Remove(obj);
        }
        /// <summary>
        /// Received on client when disconnecting from the server.
        /// </summary>
        /// <param name="obj"></param>
        private void LobbyAndWorldNetworkManager_RelayOnClientDisconnect(NetworkConnection obj)
        {
            ClientReset();
        }

        /// <summary>
        /// Received when the server stops.
        /// </summary>
        private void LobbyAndWorldNetworkManager_RelayOnStopServer()
        {
            ServerReset();
            //Also reset client incase acting as client host.
            ClientReset();
        }

        /// <summary>
        /// Resets client as though just connecting. Can be called from server as ClientHost. Intended to reset client settings when they disconnect from the server. This is not required if quitting the game.
        /// </summary>
        //[Client]
        /* [Client] attribute may be bugged. Even though this method definitely calls from client it's being blocked as Mirror believes the server is making the call.
         * Perhaps it's because LobbyNetwork is server owned?. */
        private void ClientReset()
        {
            LobbyCanvases.Reset();
            CurrentRoom = null;

            //Can be null if stopping server.
            ClientInstance ci = ClientInstance.ReturnClientInstance(null);
            if (ci != null)
                ci.PlayerSettings.SetUsername(string.Empty);
        }

        /// <summary>
        /// Resets server as though just starting.
        /// </summary>
        private void ServerReset()
        {
            CreatedRooms.Clear();
            LoggedInUsernames.Clear();
        }
        #endregion

        #region Sign in.
        /// <summary>
        /// Called on client when trying to sign in.
        /// </summary>
        /// <param name="username"></param>
        [Client]
        public static void SignIn(string username)
        {
            _instance.SignInInternal(username);
        }
        private void SignInInternal(string username)
        {
            CmdSignIn(username);
        }

        /// <summary>
        /// Tries to sign in.
        /// </summary>
        /// <param name="username"></param>
        [Command(requiresAuthority = false)]
        private void CmdSignIn(string username, NetworkConnectionToClient sender = null)
        {
            ClientInstance ci;
            if (!FindClientInstance(sender, out ci))
                return;

            //Add to usernames on server.
            LoggedInUsernames[ci.connectionToClient] = username;

            ci.PlayerSettings.SetUsername(username);

            //OnClientLoggedIn?.Invoke(ci.netIdentity);
            //TargetSignInSuccess(ci.connectionToClient, username);
        }

        /// <summary>
        /// Returns if a user can sign in.
        /// </summary>
        /// <param name="username"></param>
        /// <param name="failedReason"></param>
        /// <returns>True if can sign in.</returns>
        protected virtual bool OnSignIn(ref string username, ref string failedReason)
        {
            //Didn't pass sanitization.
            if (!SanitizeUsername(ref username, ref failedReason))
                return false;

            //Check if in logged in users already.
            foreach (KeyValuePair<NetworkConnection, string> item in LoggedInUsernames)
            {
                //Username is already taken.
                if (item.Value.ToLower() == username.ToLower())
                {
                    failedReason = "Username is already taken.";
                    return false;
                }
            }

            //All checks passed.
            return true;
        }

        /// <summary>
        /// Sanitizes username.
        /// </summary>
        /// <returns>An empty string if username passed sanitization. Returns failed reason otherwise.</returns>
        public static bool SanitizeUsername(ref string value, ref string failedReason)
        {
            return _instance.OnSanitizeUsername(ref value, ref failedReason);
        }
        /// <summary>
        /// Sanitizes username.
        /// </summary>
        /// <returns>True if sanitization passed.</returns>
        protected virtual bool OnSanitizeUsername(ref string value, ref string failedReason)
        {
            value = value.Trim();
            SanitizeTextMeshProString(ref value);
            //Length check.
            if (value.Length < 3)
            {
                failedReason = "Username must be at least 3 letters long.";
                return false;
            }
            if (value.Length > 15)
            {
                failedReason = "Username must be at most 15 letters long.";
                return false;
            }
            bool letters = value.All(c => Char.IsLetter(c));
            if (!letters)
            {
                failedReason = "Username may only contain letters.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Received when successfully signed in.
        /// </summary>
        /// <param name="success"></param>
        /// <param name="username"></param>
        [TargetRpc]
        private void TargetSignInSuccess(NetworkConnection conn, string username)
        {
            LobbyCanvases.SignInCanvas.SignInSuccess(username);
            LobbyCanvases.JoinCreateRoomCanvas.SignInSuccess();
        }

        /// <summary>
        /// Received when failed to sign in.
        /// </summary>
        /// <param name="success"></param>
        /// <param name="username"></param>
        [TargetRpc]
        private void TargetSignInFailed(NetworkConnection conn, string failedReason)
        {
            if (failedReason == string.Empty)
                failedReason = "Sign in failed.";
            LobbyCanvases.SignInCanvas.SignInFailed(failedReason);
            LobbyCanvases.JoinCreateRoomCanvas.SignInFailed();
        }
        #endregion

        #region Create room.
        /// <summary>
        /// Called on client when trying to create a room.
        /// </summary>
        /// <param name="roomName"></param>
        /// <param name="playerCount"></param>
        [Client]
        public static void CreateRoom(string roomName, string password, bool lockOnStart, int playerCount)
        {
            _instance.CreateRoomInternal(roomName, password, lockOnStart, playerCount);
        }
        private void CreateRoomInternal(string roomName, string password, bool lockOnStart, int playerCount)
        {
            CmdCreateRoom(roomName, password, lockOnStart, playerCount);
        }

        /// <summary>
        /// Tries to create a room.
        /// </summary>
        /// <param name="username"></param>
        [Command(requiresAuthority = false)]
        private void CmdCreateRoom(string roomName, string password, bool lockOnStart, int playerCount, NetworkConnectionToClient sender = null)
        {
            ClientInstance ci;
            if (!FindClientInstance(sender, out ci))
                return;

            bool success = false;
            string failedReason = string.Empty;
            //Already in a room.
            if (ReturnRoomDetails(ci.netIdentity) != null)
                failedReason = "You are already in a room.";
            else
                success = OnCreateRoom(ref roomName, password, playerCount, ref failedReason);

            //If nothing failed.
            if (success)
            {
                /* Make a new room details.
                 * Add creator to members and
                 * assign room name. */
                RoomDetails roomDetails = new RoomDetails(roomName, password, lockOnStart, playerCount);
                roomDetails.AddMember(ci.netIdentity);
                CreatedRooms.Add(roomDetails);
                ConnectionRooms[ci.connectionToClient] = roomDetails;

                OnClientCreatedRoom?.Invoke(roomDetails, ci.netIdentity);
                TargetCreateRoomSuccess(ci.connectionToClient, roomDetails);    // NEU: Hier wird auch gleichzeitig das Spiel gestartet
                RpcUpdateRooms(new RoomDetails[] { roomDetails });    
            }
            //Room creation failed.
            else
            {
                TargetCreateRoomFailed(ci.connectionToClient, failedReason);
            }
        }

        /// <summary>
        /// Returns if a room can be created.
        /// </summary>
        /// <param name="roomName"></param>
        /// <param name="playerCount"></param>
        /// <param name="failedReason"></param>
        /// <returns></returns>
        protected virtual bool OnCreateRoom(ref string roomName, string password, int playerCount, ref string failedReason)
        {
            if (!SanitizeRoomName(ref roomName, ref failedReason))
                return false;
            if (!SanitizePlayerCount(playerCount, ref failedReason))
                return false;

            if (NetworkServer.active)
            {
                RoomDetails roomDetails = ReturnRoomDetails(roomName);
                if (roomDetails != null)
                {
                    failedReason = "Room name already exist.";
                    return false;
                }
            }

            //All checks passed.
            return true;
        }

        /// <summary>
        /// Sanitizes player count.
        /// </summary>
        /// <param name="count"></param>
        /// <returns>True if passed sanitization.</returns>
        public static bool SanitizePlayerCount(int count, ref string failedReason)
        {
            return _instance.OnSanitizePlayerCount(count, ref failedReason);
        }
        /// <summary>
        /// Sanitizies player count.
        /// </summary>
        /// <param name="count"></param>
        /// <returns>True if passed sanitization.</returns>
        protected virtual bool OnSanitizePlayerCount(int count, ref string failedReason)
        {
            if (count < OnReturnMinimumPlayers() || count > OnReturnMaximumPlayers())
            {
                failedReason = "Invalid player count.";
                return false;
            }

            //All conditions passed.
            return true;
        }

        /// <summary>
        /// Returns the minimum number of players per room.
        /// </summary>
        /// <returns></returns>
        public static int ReturnMinimumPlayers()
        {
            return _instance.OnReturnMinimumPlayers();
        }
        /// <summary>
        /// Returns the minimum number of players per room.
        /// </summary>
        /// <returns></returns>
        protected virtual int OnReturnMinimumPlayers()
        {
            return MINUMUM_PLAYERS;
        }
        /// <summary>
        /// Returns the maximum number of players per room.
        /// </summary>
        /// <returns></returns>
        public static int ReturnMaximumPlayers()
        {
            return _instance.OnReturnMaximumPlayers();
        }
        /// <summary>
        /// Returns the maximum number of players per room.
        /// </summary>
        /// <returns></returns>
        protected virtual int OnReturnMaximumPlayers()
        {
            return MAXIMUM_PLAYERS;
        }

        /// <summary>
        /// Sanitizes username.
        /// </summary>
        /// <returns>True if passed sanitization.</returns>
        public static bool SanitizeRoomName(ref string value, ref string failedReason)
        {
            return _instance.OnSanitizeRoomName(ref value, ref failedReason);
        }
        /// <summary>
        /// Sanitizes username.
        /// </summary>
        /// <returns>True if passed sanitization.</returns>
        protected virtual bool OnSanitizeRoomName(ref string value, ref string failedReason)
        {
            value = value.Trim();
            /* Textmesh pro seems to add on an unknown char at the end.
             * If last char is an invalid ascii then remove it. */
            if ((int)value[value.Length - 1] > 255)
                value = value.Substring(0, value.Length - 1);
            //Length check.
            if (value.Length > 40)
            {
                failedReason = "Room name must be at most 25 characters long.";
                return false;
            }
            if (value.Length < 3)
            {
                failedReason = "Room name must be at least 3 characters long.";
                return false;
            }
            bool letters = value.All(c => Char.IsLetterOrDigit(c) || Char.IsWhiteSpace(c));
            if (!letters)
            {
                failedReason = "Room name may only contain letters and numbers.";
                return false;
            }

            //All checks passed.
            return true;
        }

        /// <summary>
        /// Received when creating a room.
        /// </summary>
        /// <param name="success"></param>
        [TargetRpc]
        private void TargetCreateRoomSuccess(NetworkConnection conn, RoomDetails roomDetails)
        {
            CurrentRoom = roomDetails;
            LobbyCanvases.JoinCreateRoomCanvas.ShowRoomCreatedSuccess(roomDetails);

            //Also send member joined to self.
            MemberJoined(NetworkClient.localPlayer);

            // NEU --> Starte Spiel automatisch ohne Zwischenschritt
            string failedReason2 = string.Empty;
            bool result = CanStartRoom(roomDetails, NetworkClient.localPlayer, ref failedReason2, false);
            Debug.Log("Result: " + failedReason2);
            if (!result)
                GlobalManager.CanvasesManager.MessagesCanvas.InfoMessages.ShowTimedMessage(failedReason2, MessagesCanvas.BRIGHT_ORANGE);
            else
                StartGame();
        }
        /// <summary>
        /// Received when failed to create a room.
        /// </summary>
        /// <param name="success"></param>
        [TargetRpc]
        private void TargetCreateRoomFailed(NetworkConnection conn, string failedReason)
        {
            CurrentRoom = null;
            LobbyCanvases.JoinCreateRoomCanvas.ShowRoomCreatedFailed(failedReason);
        }
        #endregion

        #region Join room.
        /// <summary>
        /// Called on client when they try to join a room.
        /// </summary>
        /// <param name="roomName"></param>
        /// <param name="playerCount"></param>
        [Client]
        public static void JoinRoom(string roomName, string password)
        {           
            _instance.JoinRoomInternal(roomName, password);
        }
        private void JoinRoomInternal(string roomName, string password)
        {
            CmdJoinRoom(roomName, password);
        }

        /// <summary>
        /// Tries to join a room.
        /// </summary>
        /// <param name="username"></param>
        [Command(requiresAuthority = false)]
        private void CmdJoinRoom(string roomName, string password, NetworkConnectionToClient sender = null)
        {
            ClientInstance ci;
            if (!FindClientInstance(sender, out ci))
                return;

            string failedReason = string.Empty;
            RoomDetails roomDetails = null;
            bool success = OnJoinRoom(roomName, password, ci.netIdentity, ref failedReason, ref roomDetails);

            Debug.Log(roomDetails);

            //If nothing failed.
            if (success)
            {
                roomDetails.AddMember(ci.netIdentity);
                ConnectionRooms[ci.connectionToClient] = roomDetails;
                TargetJoinRoomSuccess(ci.connectionToClient, roomDetails);
                OnClientJoinedRoom?.Invoke(roomDetails, ci.netIdentity);

                Debug.Log("Success");

                RpcUpdateRooms(new RoomDetails[] { roomDetails });

                /* Tell each member of the room that someone joined.
                    * This is also sent to joiner. */
                foreach (NetworkIdentity item in roomDetails.MemberIds)
                    TargetMemberJoined(item.connectionToClient, ci.netIdentity);
            }
            //Room creation failed.
            else
            {
                Debug.Log("Fail");
                TargetJoinRoomFailed(ci.connectionToClient, failedReason);
            }
        }

        /// <summary>
        /// Returns if the roomName may be joined.
        /// </summary>
        /// <param name="roomName"></param>
        /// <param name="joiner"></param>
        /// <returns></returns>
        protected virtual bool OnJoinRoom(string roomName, string password, NetworkIdentity joiner, ref string failedReason, ref RoomDetails roomDetails)
        {
            //Already in a room. 
            if (ReturnRoomDetails(joiner) != null)
            {
                failedReason = "You are already in a room.";
                return false;
            }

            roomDetails = ReturnRoomDetails(roomName);
            //Room doesn't exist.
            if (roomDetails == null)
            {
                failedReason = "Room does not exist.";
                return false;
            }
            //Room exist.
            else
            {
                //Wrong password.
                if (roomDetails.IsPassworded && password != roomDetails.Password)
                {
                    failedReason = "Incorrect room password.";
                    return false;
                }
                //Full.
                if (roomDetails.MemberIds.Count >= roomDetails.MaxPlayers)
                {
                    failedReason = "Room is full.";
                    return false;
                }
                //If started and locked on start.
                if (roomDetails.IsStarted && roomDetails.LockOnStart)
                {
                    failedReason = "Room has already started.";
                    return false;
                }
                //Kicked from room.
                if (roomDetails.IsKickedMember(joiner))
                {
                    failedReason = "You are kicked from that room.";
                    return false;
                }
            }

            //All checks passed.
            return true;
        }

        /// <summary>
        /// Called when a member joins your room.
        /// </summary>
        /// <param name="member"></param>
        [TargetRpc]
        private void TargetMemberJoined(NetworkConnection conn, NetworkIdentity member)
        {
            //Not in a room, shouldn't have got this. Likely left as someone joined.
            if (CurrentRoom == null)
                return;

            MemberJoined(member);
        }

        /// <summary>
        /// Called when a member joins your room. Can also be called after creating a room.
        /// </summary>
        /// <param name="member"></param>
        private void MemberJoined(NetworkIdentity member)
        {
            CurrentRoom.AddMember(member);
            OnMemberJoined?.Invoke(member);
        }

        /// <summary>
        /// Called when successfully joined a room.
        /// </summary>
        /// <param name="roomDetails"></param>
        [TargetRpc]
        private void TargetJoinRoomSuccess(NetworkConnection conn, RoomDetails roomDetails)
        {
            CurrentRoom = roomDetails;
            LobbyCanvases.JoinCreateRoomCanvas.ShowRoomJoinedSuccess(roomDetails);

            // NEU: Starte Spiel automatisch
            string failedReason2 = string.Empty;
            bool result = CanStartRoom(roomDetails, NetworkClient.localPlayer, ref failedReason2, false);

            if (!result)
                GlobalManager.CanvasesManager.MessagesCanvas.InfoMessages.ShowTimedMessage(failedReason2, MessagesCanvas.BRIGHT_ORANGE);
            else
                StartGame();
        }
        /// <summary>
        /// Called when failed to join a room.
        /// </summary>
        /// <param name="success"></param>
        /// <param name="username"></param>
        [TargetRpc]
        private void TargetJoinRoomFailed(NetworkConnection conn, string failedReason)
        {
            CurrentRoom = null;
            LobbyCanvases.JoinCreateRoomCanvas.ShowRoomJoinedFailed(failedReason);
        }
        #endregion

        #region Leave room.
        /// <summary> 
        /// Called when a client quits the server.
        /// </summary>
        [Server]
        private void ClientLeftServer(NetworkConnection conn)
        {
            if (FindPlayerInstance(conn, out PlayerManager playerManager))
                playerManager.ClientDisconnected(playerManager.gameObject.GetComponent<NetworkIdentity>().netId);

            if (FindClientInstance(conn, out ClientInstance ci))
                RemoveFromRoom(ci.netIdentity, true);
        }
        /// <summary>
        /// Called on client when they try to leave a room.
        /// </summary>
        /// <param name="roomName"></param>
        /// <param name="playerCount"></param>
        [Client]
        public static void LeaveRoom()
        {
            _instance.LeaveRoomInternal();
        }
        private void LeaveRoomInternal()
        {
            if (CurrentRoom != null)
                CmdLeaveRoom();
        }

        /// <summary>
        /// Tries to make a client leave a room.
        /// </summary>
        /// <param name="username"></param>
        [Command(requiresAuthority = false)]
        private void CmdLeaveRoom(NetworkConnectionToClient sender = null)
        {
            ClientInstance ci;
            if (!FindClientInstance(sender, out ci))
                return;

            TryLeaveRoom(ci.netIdentity);
        }

        /// <summary>
        /// Tries to remove client from a room on server.
        /// </summary>
        /// <param name="clientId"></param>
        [Server]
        public void TryLeaveRoom(NetworkIdentity clientId)
        {
            RoomDetails roomDetails = RemoveFromRoom(clientId, false);
            bool success = (roomDetails != null);

            if (success)
                TargetLeaveRoomSuccess(clientId.connectionToClient);
            else
                TargetLeaveRoomFailed(clientId.connectionToClient);
        }

        /// <summary>
        /// Called after succesfully leaving a room.
        /// </summary>
        [TargetRpc]
        private void TargetLeaveRoomSuccess(NetworkConnection conn)
        {
            LobbyCanvases.SetLobbyCameraActive(true);
            LobbyCanvases.JoinCreateRoomCanvas.ShowRoomLeftSuccess();
        }
        /// <summary>
        /// Called after failing to leave a room.
        /// </summary>
        [TargetRpc]
        private void TargetLeaveRoomFailed(NetworkConnection conn)
        {
            LobbyCanvases.JoinCreateRoomCanvas.ShowRoomLeftFailed();
        }

        /// <summary>
        /// Called after a member has left your room.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="member"></param>
        [TargetRpc]
        private void TargetMemberLeft(NetworkConnection conn, NetworkIdentity member)
        {
            //Not in a room, shouldn't have got this. Likely left as someone joined.
            if (CurrentRoom == null)
                return;

            CurrentRoom.RemoveMember(member);
            OnMemberLeft?.Invoke(member);
        }
        #endregion

        #region KickMember
        /// <summary>
        /// Tries to kick a member.
        /// </summary>
        [Client]
        public static void KickMember(NetworkIdentity target)
        {
            _instance.KickMemberInternal(target);
        }
        private void KickMemberInternal(NetworkIdentity target)
        {
            string failedReason = string.Empty;
            if (OnCanKickMember(CurrentRoom, NetworkClient.localPlayer, target, ref failedReason))
                CmdKickMember(target);
            else
                GlobalManager.CanvasesManager.MessagesCanvas.InfoMessages.ShowTimedMessage(failedReason, Color.red);
        }

        /// <summary>
        /// Tries to join a room.
        /// </summary>
        /// <param name="username"></param>
        [Command(requiresAuthority = false)]
        private void CmdKickMember(NetworkIdentity target, NetworkConnectionToClient sender = null)
        {
            ClientInstance ci;
            if (!FindClientInstance(sender, out ci))
                return;

            NetworkIdentity kicker = ci.netIdentity;
            RoomDetails targetRoom = ReturnRoomDetails(target);
            RoomDetails kickerRoom = ReturnRoomDetails(kicker);
            if (targetRoom != null && kickerRoom != null)
            {
                //If trying to kick someone in a different room simply debug locally and ignore client.
                if (kickerRoom != targetRoom)
                {
                    Debug.LogWarning("Client is trying to kick members from a different room.");
                    return;
                }
            }
            else
            {
                /* Kicker or target isn't in a room.
                 * This might happen if leaving as a kick occurs. */
                if (kickerRoom != targetRoom)
                {
                    Debug.LogWarning("Kicker or target is not in a room.");
                    return;
                }
            }

            string failedReason = string.Empty;
            if (OnCanKickMember(kickerRoom, kicker, target, ref failedReason))
            {
                kickerRoom.AddKicked(target);
                TryLeaveRoom(target);
                TargetKickMemberSuccess(kicker.connectionToClient);
            }
            else
            {
                TargetKickMemberFailed(kicker.connectionToClient, failedReason);
            }
        }

        /// <summary>
        /// Returns if target may be kicked from the room.
        /// </summary>
        /// <param name="roomDetails"></param>
        /// <param name="kicker"></param>
        /// <param name="target"></param>
        /// <param name="failedReason"></param>
        /// <returns></returns>
        protected virtual bool OnCanKickMember(RoomDetails roomDetails, NetworkIdentity kicker, NetworkIdentity target, ref string failedReason)
        {
            if (!IsRoomHost(roomDetails, kicker))
                failedReason = "Only host may kick.";

            return (failedReason == string.Empty);
        }

        /// <summary>
        /// Received after successfully kicking a member.
        /// </summary>
        /// <param name="conn"></param>
        [TargetRpc]
        private void TargetKickMemberSuccess(NetworkConnection conn)
        {
            LobbyCanvases.JoinCreateRoomCanvas.CurrentRoomMenu.ProcessKickMemberSuccess();
        }
        /// <summary>
        /// Received after failing to kicking a member.
        /// </summary>
        /// <param name="conn"></param>
        /// <paramref name="failedReason"/></param>
        private void TargetKickMemberFailed(NetworkConnection conn, string failedReason)
        {
            if (failedReason == string.Empty)
                failedReason = "Kick failed.";
            LobbyCanvases.JoinCreateRoomCanvas.CurrentRoomMenu.ProcessKickMemberFailed(failedReason);
        }

        #endregion

        #region Start room.
        /// <summary>
        /// Returns if a client can use the start button.
        /// </summary>
        /// <param name="roomDetails"></param>
        /// <param name="clientId"></param>
        /// <returns></returns>
        [ClientCallback]
        public static bool CanUseStartButton(RoomDetails roomDetails, NetworkIdentity clientId)
        {
            return _instance.OnCanUseStartButton(roomDetails, clientId);
        }
        /// <summary>
        /// Returns if a client can use the start button.
        /// </summary>
        /// <param name="roomDetails"></param>
        /// <param name="clientId"></param>
        /// <returns></returns>
        protected virtual bool OnCanUseStartButton(RoomDetails roomDetails, NetworkIdentity clientId)
        {
            //RoomDetails is null; shouldn't happen but may under extremely rare race conditions.
            if (roomDetails == null)
                return false;
            //Joined room after it started and is lock on start. Shouldn't be possible.
            if (roomDetails.IsStarted && roomDetails.LockOnStart)
                return false;
            /* Not host, and room hasn't started yet.
             * Only host can initialize first start. */
            if (!IsRoomHost(roomDetails, clientId) && !roomDetails.IsStarted)
                return false;

            return true;
        }
        /// <summary>
        /// Returns the first failed message when trying to start a game.
        /// </summary>
        /// <param name="roomDetails"></param>
        /// <param name="clientId"></param>
        /// <param name="failedReason"></param>
        /// <param name="asServer">True if running method as server.</param>
        /// <returns>True if can start room.</returns>
        public static bool CanStartRoom(RoomDetails roomDetails, NetworkIdentity clientId, ref string failedReason, bool asServer)
        {
            return _instance.OnCanStartRoom(roomDetails, clientId, ref failedReason, asServer);
        }
        /// <summary>
        /// Returns the first failed message when trying to start a game.
        /// </summary>
        /// <param name="roomDetails"></param>
        /// <param name="clientId"></param>
        /// <param name="failedReason"></param>
        /// <param name="asServer">True if running method as server.</param>
        /// <returns>True if can start room.</returns> //todo fix al lreturn messages which sya return empty string blah blah.
        protected virtual bool OnCanStartRoom(RoomDetails roomDetails, NetworkIdentity clientId, ref string failedReason, bool asServer)
        {
            //RoomDetails is null; shouldn't happen but may under extremely rare race conditions.
            if (roomDetails == null)
            {
                failedReason = "Room information is missing.";
                return false;
            }
            //Joined room after it started and is lock on start. Shouldn't be possible.
            if (roomDetails.IsStarted && roomDetails.LockOnStart)
            {
                failedReason = "Room has already started. Try another room.";
                return false;
            }
            /* Not host, and room hasn't started yet.
             * Only host can initialize first start. */
            if (!IsRoomHost(roomDetails, clientId) && !roomDetails.IsStarted)
            {
                failedReason = "You are not the host of your current room.";
                return false;
            }
            //Not enough players.
            if (roomDetails.MemberIds.Count < 1)
            {
                failedReason = "There must be at least two players to start a game.";
                return false;
            }
            //No configured scenes.
            string[] scenes = _gameSceneConfigurations.GetGameScenes();
            if (scenes == null || scenes.Length == 0)
            {
                failedReason = "No scenes are specified as the game scene.";
                return false;
            }

            //All checks have passed.
            return true;
        }

        /// <summary>
        /// Returns if a client is host of a members list.
        /// </summary>
        /// <param name="members"></param>
        /// <param name="clientId"></param>
        /// <returns></returns>
        public static bool IsRoomHost(RoomDetails roomDetails, NetworkIdentity clientId)
        {
            if (roomDetails == null || roomDetails.MemberIds == null || roomDetails.MemberIds.Count == 0)
                return false;

            return (roomDetails.MemberIds[0] == clientId);
        }


        /// <summary>
        /// Called on client when they try to start a game.
        /// </summary>
        /// <param name="roomName"></param>
        /// <param name="playerCount"></param>
        [Client]
        public static void StartGame()
        {
            _instance.StartGameInternal();
        }
        private void StartGameInternal()
        {
            CmdStartGame();
        }

        /// <summary>
        /// Tries to start a game.
        /// </summary>
        /// <param name="username"></param>
        [Command(requiresAuthority = false)]
        private void CmdStartGame(NetworkConnectionToClient sender = null)
        {
            ClientInstance ci;
            if (!FindClientInstance(sender, out ci))
                return;

            RoomDetails roomDetails = ReturnRoomDetails(ci.netIdentity);
            string failedReason = string.Empty;
            bool success = OnCanStartRoom(roomDetails, ci.netIdentity, ref failedReason, true);

            //If still successful.
            if (success)
            {
                /* If game has not yet started then set it up. */
                if (!roomDetails.IsStarted)
                {
                    //Set started immediately.
                    roomDetails.IsStarted = true;
                    //Configure load options to scene stack.
                    LoadOptions loadOptions = new LoadOptions
                    {
                        LocalPhysics = _gameSceneConfigurations.PhysicsMode,
                        LoadOnlyUnloaded = false
                    };

                    AdditiveScenesData asd = new AdditiveScenesData(_gameSceneConfigurations.GetGameScenes());
                    LoadParams loadParams = new LoadParams
                    {
                        ServerParams = new object[]
                         {
                             ParamsTypes.ServerLoad,
                             roomDetails,
                             asd
                         }
                    };
                    /* Only load scene for the server. This is to ensure that the server
                     * can load the scene fine, and once it does it will load for clients. */
                    FlexSceneManager.FlexSceneManager.LoadConnectionScenes(new NetworkConnection[] { null }, null, asd, loadOptions, loadParams);
                }
                /* If game has started then we must be sure to not re-initialize everything on server.
                 * Only new client needs to be caught up. */
                else
                {
                    List<SceneReferenceData> sceneRefs = new List<SceneReferenceData>();
                    foreach (Scene s in roomDetails.Scenes)
                        sceneRefs.Add(new SceneReferenceData(s));

                    AdditiveScenesData asd = new AdditiveScenesData(sceneRefs.ToArray());
                    //Load for joining client.
                    FlexSceneManager.FlexSceneManager.LoadConnectionScenes(ci.connectionToClient, null, asd);
                }
            }
            //Failed.
            else
            {
                //Inform person trying to start that response is failed.
                TargetStartGameFailed(ci.connectionToClient, roomDetails, failedReason);
            }
        }

        /// <summary>
        /// Called on the server when the client finishes a scene load or unload.
        /// </summary>
        /// <param name="args"></param>
        private void HandleClientLoadedScene(ClientPresenceChangeEventArgs args)
        {
            /* If client is loading into lobby scene then there's no reason
             * to check if they are in a room or not. */
            if (args.Scene == gameObject.scene)
                return;

            //Find roomDetails for the scene client loaded.
            if (ConnectionRooms.TryGetValue(args.Connection, out RoomDetails roomDetails))
            {
                /* Only need to initialize 'started' if not already started.
                 * This method will run even when multiple scenes are being loaded.
                 * So if two scenes were loaded for the game then this would run twice. */
                if (!roomDetails.StartedMembers.Contains(args.Connection.identity))
                {
                    roomDetails.AddStartedMember(args.Connection.identity);
                    AddClientInstanceToSceneVisibility(args.Connection, args.Scene);

                    OnClientStarted?.Invoke(roomDetails, args.Connection.identity);
                    TargetLeaveLobby(args.Connection, roomDetails);
                    foreach (NetworkIdentity item in roomDetails.MemberIds)
                        TargetMemberStarted(item.connectionToClient, item);
                }
            }
            //RoomDetails not found, tell client to unload the scene.
            else
            {
                FlexSceneManager.FlexSceneManager.UnloadConnectionScenes(args.Connection, new AdditiveScenesData(new string[] { args.Scene.name }));
                /* Also tell the client they successfully left the room 
                 * so they clean up everything on their end. */
                TargetLeaveRoomSuccess(args.Connection);
            }
        }

        /// <summary>
        /// Adds a client instance to the scene visibility.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="s"></param>
        private void AddClientInstanceToSceneVisibility(NetworkConnection conn, Scene s)
        {
            FlexSceneManager.FlexSceneManager.AddToScene(s, conn);
        }

        /// <summary>
        /// Removes a client instance from a scenes visibility.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="s"></param>
        private void RemoveClientInstanceFromSceneVisibility(NetworkConnection conn, HashSet<Scene> scenes)
        {
            foreach (Scene s in scenes)
                FlexSceneManager.FlexSceneManager.RemoveFromScene(s, conn);
        }


        /// <summary>
        /// Called when a member has loaded the game scenes for your room.
        /// </summary>
        /// <param name="member"></param>
        [TargetRpc]
        private void TargetMemberStarted(NetworkConnection conn, NetworkIdentity member)
        {
            //Not in a room, shouldn't have got this. Likely left as someone joined.
            if (CurrentRoom == null)
                return;

            CurrentRoom.AddStartedMember(member);
            OnMemberStarted?.Invoke(member);
        }

        /// <summary>
        /// Called on the server when the server finishes a scene load.
        /// </summary>
        /// <param name="args"></param>
        private void HandleServerLoadedScenes(LoadSceneEndEventArgs args)
        {
            object[] parameters = args.RawData.LoadParams.ServerParams;
            //No parameters. This can occur when loading for client after server has loaded the scene.
            if (parameters == null || parameters.Length == 0)
                return;

            ParamsTypes pt = (ParamsTypes)parameters[0];
            //Should never happen but check just in case.
            if (pt == ParamsTypes.ServerLoad)
                ServerLoadedScene(args);
        }

        /// <summary>
        /// Called once server has loaded scenes for a room.
        /// </summary>
        /// <param name="args"></param>
        private void ServerLoadedScene(LoadSceneEndEventArgs args)
        {
            if (args.RawData.LoadParams.ServerParams == null || args.RawData.LoadParams.ServerParams.Length < 2)
                return;

            object[] parameters = args.RawData.LoadParams.ServerParams;
            RoomDetails roomDetails = (RoomDetails)parameters[1];

            //Connection for who is room host.
            NetworkConnection roomHost = null;
            //Find room host.
            if (roomDetails.MemberIds.Count > 0 && roomDetails.MemberIds[0] != null)
                roomHost = roomDetails.MemberIds[0].connectionToClient;

            /* Scenes werent loaded and none were skipped.
             * Shouldn't happen, but add response just incase. */
            if (args.LoadedScenes.Length == 0 && (args.SkippedSceneNames == null || args.SkippedSceneNames.Length == 0))
            {
                //Tell starter than creation failed. first index in members will always be host.
                if (roomHost != null)
                    TargetStartGameFailed(roomHost, roomDetails, "Server failed to load game scene.");

                return;
            }

            /* If here then scenes were loaded. */
            HashSet<Scene> scenes = new HashSet<Scene>();
            foreach (Scene s in args.LoadedScenes)
                scenes.Add(s);
            /* Scenes must be stored in the roomdetails so the server knows
             * which to unload when the room is empty. This data only exist on the
             * server. */
            roomDetails.Scenes = scenes;
            OnServerLoadedScenes?.Invoke(roomDetails, args);

            //Load clients into scenes.
            //Configure load options to scene stack.
            LoadOptions loadOptions = new LoadOptions
            {
                LoadOnlyUnloaded = false
            };

            //Build connections.
            NetworkConnection[] conns = new NetworkConnection[roomDetails.MemberIds.Count];
            for (int i = 0; i < roomDetails.MemberIds.Count; i++)
                conns[i] = roomDetails.MemberIds[i].connectionToClient;
            //Build scenes.
            AdditiveScenesData asd = new AdditiveScenesData(args.LoadedScenes);
            //Load for clients.
            FlexSceneManager.FlexSceneManager.LoadConnectionScenes(conns, null, asd, loadOptions);

            //Update rooms to clients so that their lobby is up to date.
            RpcUpdateRooms(new RoomDetails[] { roomDetails });
        }

        /// <summary>
        /// Called on room creator when start game fails on server.
        /// </summary>
        /// <param name="success"></param>
        /// <param name="username"></param>
        [TargetRpc]
        private void TargetStartGameFailed(NetworkConnection conn, RoomDetails roomDetails, string failedReason)
        {
            LobbyCanvases.JoinCreateRoomCanvas.ShowStartGame(false, roomDetails, failedReason);
        }

        /// <summary>
        /// Tells a client to leave the lobby.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="roomDetails"></param>
        /// <param name="gameInstance"></param>
        [TargetRpc]
        private void TargetLeaveLobby(NetworkConnection conn, RoomDetails roomDetails)
        {
            LobbyCanvases.SetLobbyCameraActive(false);
            LobbyCanvases.JoinCreateRoomCanvas.ShowStartGame(true, roomDetails, string.Empty);
        }
        #endregion

        #region Manage rooms
        /// <summary>
        /// Returns RoomDetails for roomName.
        /// </summary>
        /// <param name="roomName"></param>
        /// <returns></returns>
        private RoomDetails ReturnRoomDetails(string roomName)
        {
            for (int i = 0; i < CreatedRooms.Count; i++)
            {
                //Roomname exist.
                if (CreatedRooms[i].Name.Equals(roomName, System.StringComparison.CurrentCultureIgnoreCase))
                    return CreatedRooms[i];
            }

            //Fall through, doesn't exist.
            return null;
        }

        /// <summary>
        /// Returns RoomDetails of which a client resides in.
        /// </summary>
        /// <param name="clientId"></param>
        /// <returns></returns>
        private RoomDetails ReturnRoomDetails(NetworkIdentity clientId)
        {
            for (int i = 0; i < CreatedRooms.Count; i++)
            {
                for (int z = 0; z < CreatedRooms[i].MemberIds.Count; z++)
                {
                    if (CreatedRooms[i].MemberIds[z] == clientId)
                        return CreatedRooms[i];
                }
            }

            //Fall through, client isnt in a room.
            return null;
        }


        /// <summary>
        /// Tries to remove a clientId from a room.
        /// </summary>
        /// <param name="clientId"></param>
        /// <returns>RoomDetails removed from.</returns>
        [Server]
        private RoomDetails RemoveFromRoom(NetworkIdentity clientId, bool clientDisconnected)
        {
            RoomDetails roomDetails = ReturnRoomDetails(clientId);
            if (roomDetails != null)
            {
                //Let members know someone left.
                foreach (NetworkIdentity item in roomDetails.MemberIds)
                {
                    //Don't send to disconnecting client.
                    if (clientDisconnected && item == clientId)
                        continue;

                    TargetMemberLeft(item.connectionToClient, item);
                }

                //If not disconnecting tell client to unload scenes.
                if (!clientDisconnected)
                {
                    List<SceneReferenceData> sceneRefs = new List<SceneReferenceData>();
                    foreach (Scene s in roomDetails.Scenes)
                        sceneRefs.Add(new SceneReferenceData(s));
                    //If there are scenes to unload then do so.
                    if (sceneRefs.Count > 0)
                        FlexSceneManager.FlexSceneManager.UnloadConnectionScenes(clientId.connectionToClient, new AdditiveScenesData(sceneRefs.ToArray()));
                }

                /* Removing on server is called after because if the room
                 * is empty it will be removed. Server has to tidy
                 * based on room info before it gets wiped out. */
                //Remove on server.
                roomDetails.RemoveMember(clientId);
                ConnectionRooms.Remove(clientId.connectionToClient);
                RemoveClientInstanceFromSceneVisibility(clientId.connectionToClient, roomDetails.Scenes);

                OnClientLeftRoom?.Invoke(roomDetails, clientId);
                //If room is empty remove room.
                if (roomDetails.MemberIds.Count == 0)
                    CreatedRooms.Remove(roomDetails);
                //If not started, or started but not lock on start.
                if (!roomDetails.IsStarted || (roomDetails.IsStarted && !roomDetails.LockOnStart))
                    RpcUpdateRooms(new RoomDetails[] { roomDetails });
            }

            return roomDetails;
        }

        /// <summary>
        /// Updates rooms on clients. This will be sent to all clients regardless of where they are in the world.
        /// </summary>
        /// <param name="roomDetails"></param>
        [ClientRpc]
        public void RpcUpdateRooms(RoomDetails[] roomDetails)
        {
            //See if CurrentRoom needs to be updated.
            if (CurrentRoom != null)
            {
                for (int i = 0; i < roomDetails.Length; i++)
                {
                    //If current room.
                    if (roomDetails[i].Name == CurrentRoom.Name)
                    {
                        CurrentRoom = roomDetails[i];
                        break;
                    }
                }
            }

            /* This runs on clients even if they are in a match. It may
             * be optimal to only send this to clients which are not in a match,
             * or ignore if in a match then request room updates upon
             * leaving the match. */
            LobbyCanvases.JoinCreateRoomCanvas.CurrentRoomMenu.UpdateRoom(roomDetails);
            LobbyCanvases.JoinCreateRoomCanvas.JoinRoomMenu.UpdateRooms(roomDetails);
        }

        /// <summary>
        /// Sends current rooms to a connection.
        /// </summary>
        /// <param name="conn"></param>
        private void SendRooms(NetworkConnection conn)
        {
            /* Send current rooms to new client. */
            List<RoomDetails> rooms = new List<RoomDetails>();
            int added = 0;

            for (int i = 0; i < CreatedRooms.Count; i++)
            {
                rooms.Add(CreatedRooms[i]);
                added++;
                /* Send 20 rooms at a time to not overflow the
                 * transport message size. this number can likely be
                 * considerably higher but to be safe we're going to
                 * run 20. */
                if (added == 10)
                {
                    TargetInitialRooms(conn, rooms.ToArray());
                    rooms.Clear();
                    added = 0;
                }
            }

            //Send remaining rooms.
            if (rooms.Count > 0)
                TargetInitialRooms(conn, rooms.ToArray());
        }

        /// <summary>
        /// Sets rooms on a targeted client.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="roomDetails"></param>
        [TargetRpc]
        public void TargetInitialRooms(NetworkConnection conn, RoomDetails[] roomDetails)
        {
            LobbyCanvases.JoinCreateRoomCanvas.JoinRoomMenu.UpdateRooms(roomDetails);
        }
        #endregion     

        #region Helpers.
        /// <summary>
        /// Sanitizes bad characters from textmeshpro string.
        /// </summary>
        /// <param name="value"></param>
        public static void SanitizeTextMeshProString(ref string value)
        {
            if (value.Length == 0)
                return;
            /* Textmesh pro seems to add on an unknown char at the end.
            * If last char is an invalid ascii then remove it. */
            if ((int)value[value.Length - 1] > 255)
                value = value.Substring(0, value.Length - 1);
        }
        /// <summary>
        /// Finds and and outputs the ClientInstance for a connection.
        /// </summary>
        /// <param name="conn"></param>
        /// <returns>True if ClientInstnace was found.</returns>
        private bool FindClientInstance(NetworkConnection conn, out ClientInstance ci)
        {
            ci = null;
            if (conn == null)
            {
                Debug.Log("Connection is null. Mirror broke something.");
                return false;
            }
            ci = ClientInstance.ReturnClientInstance(conn);
            if (ci == null)
            {
                Debug.LogWarning("ClientInstance not found for connection.");
                return false;
            }

            return true;
        }

        private bool FindPlayerInstance(NetworkConnection conn, out PlayerManager playerManager)
        {
            playerManager = null;
            if (conn == null)
            {
                Debug.Log("Connection is null. Mirror broke something.");
                return false;
            }
            playerManager = ClientInstance.ReturnPlayerInstance(conn);
            if (playerManager == null)
            {
                Debug.LogWarning("ClientInstance not found for connection.");
                return false;
            }

            return true;
        }
        #endregion

    }


}