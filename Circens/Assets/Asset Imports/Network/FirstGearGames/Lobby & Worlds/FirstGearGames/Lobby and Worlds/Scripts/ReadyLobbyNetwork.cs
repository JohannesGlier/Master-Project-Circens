using FirstGearGames.FlexSceneManager.LoadUnloadDatas;
using FirstGearGames.LobbyAndWorld.Demos.KingOfTheHill;
using FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases;
using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FirstGearGames.LobbyAndWorld.Lobbies
{

    public class ReadyLobbyNetwork : LobbyNetwork
    {
        #region Public.
        /// <summary>
        /// Called when a member of your current room changes their ready state.
        /// </summary>
        public static event Action<NetworkIdentity, bool> OnMemberSetReady;
        #endregion

        #region Private.
        /// <summary>
        /// Players which have readied for each room.
        /// </summary>
        private Dictionary<RoomDetails, HashSet<NetworkIdentity>> _serverReadyPlayers = new Dictionary<RoomDetails, HashSet<NetworkIdentity>>();
        /// <summary>
        /// Players which have readied for local players current room.
        /// </summary>
        private HashSet<NetworkIdentity> _clientReadyPlayers = new HashSet<NetworkIdentity>();
        /// <summary>
        /// Singleton instance to this script.
        /// </summary>
        private static ReadyLobbyNetwork _instance;
        #endregion

        protected override void Awake()
        {
            base.Awake();
            _instance = this;
            base.OnClientLeftRoom += MyLobbyNetwork_OnClientLeftRoom;
            base.OnClientJoinedRoom += ReadyLobbyNetwork_OnClientJoinedRoom;
            LobbyNetwork.OnMemberLeft += LobbyNetwork_OnMemberLeft;
            FlexSceneManager.FlexSceneManager.OnLoadSceneEnd += FlexSceneManager_OnLoadSceneEnd;
            //Have client listen for when they disconnect.
            LobbyAndWorldNetworkManager.RelayOnStopClient += LobbyAndWorldNetworkManager_RelayOnStopClient1;
        }


        /// <summary>
        /// Called when client stops.
        /// </summary>
        private void LobbyAndWorldNetworkManager_RelayOnStopClient1()
        {
            //Clear local ready playters.
            _clientReadyPlayers.Clear();

            /* Unload all scenes except lobby for client.
             * Since they are disconnected this doesn't ened to be done through
             * FSM. Also, FSM scene changes MUST only be done via server,
             * this is being run on client. */
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);                 
                if (s != gameObject.scene)
                    SceneManager.UnloadSceneAsync(s);
            }

            base.LobbyCanvases.SetLobbyCameraActive(true);
        }

        private void OnDestroy()
        {
            FlexSceneManager.FlexSceneManager.OnLoadSceneEnd -= FlexSceneManager_OnLoadSceneEnd;
            LobbyAndWorldNetworkManager.RelayOnStopClient -= LobbyAndWorldNetworkManager_RelayOnStopClient1;
        }

        #region FlexSceneManager callbacks.
        /// <summary>
        /// Called after FlexSceneManager has loaded a scene.
        /// </summary>
        /// <param name="obj"></param>
        private void FlexSceneManager_OnLoadSceneEnd(FlexSceneManager.Events.LoadSceneEndEventArgs obj)
        {
            if (!obj.RawData.AsServer)
                return;

            /* When the server loads a scene try to find the SceneRoomDetails script in it
             * and pass in the RoomDetails for the scene loaded. This isn't required by any
             * means but it shows how you can have a reference to the RoomDetails which
             * the scene is for on the server. */
            object[] p = obj.RawData.LoadParams.ServerParams;
            if (p != null && p.Length > 1)
            {
                RoomDetails rd = (RoomDetails)p[1];
                //Try to find script in scene.
                foreach (Scene s in obj.LoadedScenes)
                {
                    GameObject[] gos = s.GetRootGameObjects();
                    for (int i = 0; i < gos.Length; i++)
                    {
                        //If found.
                        if (gos[i].TryGetComponent<GameManager>(out GameManager gm))
                        {
                            gm.FirstInitialize(rd, this);
                            break;
                        }

                    }
                }
            }
        }
        #endregion
        
        /// <summary>
        /// Called when a client joins a room. This is called after the client has been sent a successful join response.
        /// </summary>
        private void ReadyLobbyNetwork_OnClientJoinedRoom(RoomDetails roomDetails, NetworkIdentity joiner)
        {
            HashSet<NetworkIdentity> readyPlayers;
            //If any players have readied up send it to joining player.
            if (_serverReadyPlayers.TryGetValue(roomDetails, out readyPlayers))
            {
                foreach (NetworkIdentity item in readyPlayers)
                    TargetSetReady(joiner.connectionToClient, item, true);
            }
        }


        /// <summary>
        /// Tries ready state over the network for local client.
        /// </summary>
        /// <param name="ready"></param>
        [Client]
        public static void SetReady(bool ready)
        {
            _instance.SetReadyInternal(ready);
        }
        private void SetReadyInternal(bool ready)
        {
            CmdSetReady(ready);
        }

        /// <summary>
        /// Sets ready state for player in their room.
        /// </summary>
        /// <param name="sender"></param>
        [Command(requiresAuthority = false)]
        private void CmdSetReady(bool ready, NetworkConnectionToClient sender = null)
        {
            SetReady(ready, sender.identity, true);
        }

        /// <summary>
        /// Sets ready state for a client.
        /// </summary>
        /// <param name="changingPlayer"></param>
        private void SetReady(bool ready, NetworkIdentity changingPlayer, bool asServer)
        {
            //Running on server.
            if (asServer)
            {
                RoomDetails roomDetails;
                //Not in a room.
                if (!base.ConnectionRooms.TryGetValue(changingPlayer.connectionToClient, out roomDetails))
                {
                    Debug.LogWarning($"Cannot ready client as they are not in a room.");
                }
                //In a room, find room in ready list and add player.
                else
                {
                    HashSet<NetworkIdentity> readyPlayers;
                    //If not found make new hashset.
                    if (!_serverReadyPlayers.TryGetValue(roomDetails, out readyPlayers))
                    {
                        readyPlayers = new HashSet<NetworkIdentity>();
                        _serverReadyPlayers[roomDetails] = readyPlayers;
                    }

                    if (ready)
                        readyPlayers.Add(changingPlayer);
                    else
                        readyPlayers.Remove(changingPlayer);

                    foreach (NetworkIdentity item in roomDetails.MemberIds)
                        TargetSetReady(item.connectionToClient, changingPlayer, ready);
                }
            }
            //Running on client.
            else
            {
                if (ready)
                    _clientReadyPlayers.Add(changingPlayer);
                else
                    _clientReadyPlayers.Remove(changingPlayer);

                OnMemberSetReady?.Invoke(changingPlayer, ready);
            }
        }

        /// <summary>
        /// Tells a client to set a player ready or not ready.
        /// Used so that players can visualize who has readied, and who has not.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="identity"></param>
        /// <param name="ready"></param>
        [TargetRpc]
        private void TargetSetReady(NetworkConnection conn, NetworkIdentity identity, bool ready)
        {
            SetReady(ready, identity, false);
        }

        /// <summary>
        /// Called on server when a client leaves a room.
        /// </summary>
        /// <param name="roomDetails"></param>
        /// <param name="leaver"></param>
        private void MyLobbyNetwork_OnClientLeftRoom(RoomDetails roomDetails, NetworkIdentity leaver)
        {
            //If no more members in room then try to remove from readyplayers.
            if (roomDetails.MemberIds.Count == 0)
            {
                _serverReadyPlayers.Remove(roomDetails);
            }
            //If still has members then remove leaving member.
            else
            {
                if (_serverReadyPlayers.TryGetValue(roomDetails, out HashSet<NetworkIdentity> idents))
                    idents.Remove(leaver);
            }
        }

        /// <summary>
        /// Called on client when a member leaves their current room.
        /// </summary>
        /// <param name="obj"></param>
        private void LobbyNetwork_OnMemberLeft(NetworkIdentity obj)
        {
            /* If self that left then clear ready players.
             * Otherwise remove leaving player. */
            if (obj == NetworkClient.localPlayer)
                _clientReadyPlayers.Clear();
            else
                _clientReadyPlayers.Remove(obj);
        }

        /// <summary>
        /// Returns if room can start. Can be used to create your own start room conditions.
        /// </summary>
        /// <param name="roomDetails">RoomDetails for the game trying to be started.</param>
        /// <param name="startingPlayer">Player which is trying to start the game.</param>
        /// <param name="failedReason">Fill this string with the failed reason if not able to start game.</param>
        protected override bool OnCanStartRoom(RoomDetails roomDetails, NetworkIdentity startingPlayer, ref string failedReason, bool asServer)
        {
            //Something in base script prevented starting.
            if (!base.OnCanStartRoom(roomDetails, startingPlayer, ref failedReason, asServer))
                return false;

            //Not enough members to start room.
            if (roomDetails.MemberIds.Count < 1)
            {
                failedReason = "Not enough members to start.";
                return false;
            }

            /* If match has already started and this far then lock on start is false,
             * meaning players can join and leave as they wish. At this point there is
             * no reason to require players ready since the game started. */
            if (roomDetails.IsStarted)
                return true;

            //Try to get current ready for this room. If doesn't exist yet then make.
            HashSet<NetworkIdentity> readyPlayers;
            //If running as server then use server hashset.
            if (asServer)
            {
                if (!_serverReadyPlayers.TryGetValue(roomDetails, out readyPlayers))
                {
                    readyPlayers = new HashSet<NetworkIdentity>();
                    _serverReadyPlayers[roomDetails] = readyPlayers;
                }
            }
            //Otherwise use client hashset.
            else
            {
                readyPlayers = _clientReadyPlayers;
            }

            /* In the base class only host can start the room; though, you
            * very well could override that. For this example we will not,
            * and it would be redundant to make host ready while also clicking
            * start. Instead I will check if startingPlayer is host, and if so,
            * automatically add them to ready players. */
            if (roomDetails.MemberIds[0] == startingPlayer)
                SetReady(true, startingPlayer, asServer);

            //Ready players count is same as member count for room.
            if (readyPlayers.Count == roomDetails.MemberIds.Count)
            {
                return true;
            }
            else
            {
                failedReason = "Not all players are ready.";
                return false;
            }
        }

    }
}

