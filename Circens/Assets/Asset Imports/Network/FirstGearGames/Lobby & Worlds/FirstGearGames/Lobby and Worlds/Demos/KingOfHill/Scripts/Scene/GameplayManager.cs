using FirstGearGames.LobbyAndWorld.Clients;
using FirstGearGames.LobbyAndWorld.Global;
using FirstGearGames.LobbyAndWorld.Global.Canvases;
using FirstGearGames.LobbyAndWorld.Lobbies;
using FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases;
using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FirstGearGames.LobbyAndWorld.Demos.KingOfTheHill
{


    public class GameplayManager : NetworkBehaviour
    {
        #region Serialized
        [Header("Spawning")]
        /// <summary>
        /// Region players may spawn.
        /// </summary>
        [Tooltip("Region players may spawn.")]
        [SerializeField]
        private Vector3 _spawnRegion = Vector3.one;
        /// <summary>
        /// Prefab to spawn.
        /// </summary>
        [Tooltip("Prefab to spawn.")]
        [SerializeField]
        private NetworkIdentity _playerPrefab = null;
        /// <summary>
        /// DeathDummy to spawn.
        /// </summary>
        [Tooltip("DeathDummy to spawn.")]
        [SerializeField]
        private GameObject _deathDummy = null;
        #endregion

        /// <summary>
        /// RoomDetails for this game. Only available on the server.
        /// </summary>
        private RoomDetails _roomDetails = null;
        /// <summary>
        /// LobbyNetwork.
        /// </summary>
        private LobbyNetwork _lobbyNetwork = null;
        /// <summary>
        /// Becomes true once someone has won.
        /// </summary>
        private bool _winner = false;
        /// <summary>
        /// Currently spawned player objects. Only exist on the server.
        /// </summary>
        private List<NetworkIdentity> _spawnedPlayerObjects = new List<NetworkIdentity>();

        #region Initialization and Deinitialization.
        private void OnDestroy()
        {
            if (_lobbyNetwork != null)
            {
                _lobbyNetwork.OnClientJoinedRoom -= LobbyNetwork_OnClientStarted;
                _lobbyNetwork.OnClientLeftRoom -= LobbyNetwork_OnClientLeftRoom;
            }
        }

        /// <summary>
        /// Initializes this script for use.
        /// </summary>
        /// <param name="roomDetails"></param>
        public void FirstInitialize(RoomDetails roomDetails, LobbyNetwork lobbynetwork)
        {
            _roomDetails = roomDetails;
            _lobbyNetwork = lobbynetwork;
            _lobbyNetwork.OnClientStarted += LobbyNetwork_OnClientStarted;
            _lobbyNetwork.OnClientLeftRoom += LobbyNetwork_OnClientLeftRoom;
        }

        /// <summary>
        /// Called when a client leaves the room.
        /// </summary>
        /// <param name="arg1"></param>
        /// <param name="arg2"></param>
        private void LobbyNetwork_OnClientLeftRoom(RoomDetails arg1, NetworkIdentity arg2)
        {
            //Destroy all of clients objects, except their client instance.
            for (int i = 0; i < _spawnedPlayerObjects.Count; i++)
            {
                NetworkIdentity entry = _spawnedPlayerObjects[i];
                //Entry is null. Remove and iterate next.
                if (entry == null)
                {
                    _spawnedPlayerObjects.RemoveAt(i);
                    i--;
                    continue;
                }

                //If same connection to client (owner) as client instance of leaving player.
                if (_spawnedPlayerObjects[i].connectionToClient == arg2.connectionToClient)
                {
                    //Destroy entry then remove from collection.
                    NetworkServer.Destroy(entry.gameObject);
                    _spawnedPlayerObjects.RemoveAt(i);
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
            if (roomDetails != _roomDetails)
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

        #region Death.
        /// <summary>
        /// Called when object exits trigger. Used to respawn players.
        /// </summary>
        /// <param name="other"></param>
        private void OnTriggerExit(Collider other)
        {
            NetworkIdentity netIdent = other.gameObject.GetComponent<NetworkIdentity>();
            //If doesn't have a netIdent or no owning client exit.
            if (netIdent == null || netIdent.connectionToClient == null)
                return;

            //If there is an owning client then destroy the object and respawn.
            StartCoroutine((__DelayRespawn(netIdent)));
        }

        /// <summary>
        /// Destroys netIdent and respawns player after delay.
        /// </summary>
        /// <param name="netIdent"></param>
        /// <returns></returns>
        private IEnumerator __DelayRespawn(NetworkIdentity netIdent)
        {
            //Send Rpc to spawn death dummy then destroy original.
            RpcSpawnDeathDummy(netIdent.transform.position);
            NetworkConnection conn = netIdent.connectionToClient;
            NetworkServer.Destroy(netIdent.gameObject);

            //Wait a little to respawn player.
            yield return new WaitForSeconds(1f);
            //Don't respawn if someone won.
            if (_winner)
                yield break;
            /* Check for rage quit conditions (left room). */
            if (conn == null)
                yield break;
            ClientInstance ci = ClientInstance.ReturnClientInstance(conn);
            if (ci == null || !_roomDetails.StartedMembers.Contains(ci.netIdentity))
                yield break;

            SpawnPlayer(conn);
        }

        /// <summary>
        /// Spawns a dummy player to show death.
        /// </summary>
        /// <param name="player"></param>
        [ClientRpc]
        private void RpcSpawnDeathDummy(Vector3 position)
        {
            GameObject go = Instantiate(_deathDummy, position, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(go, gameObject.scene);
            Destroy(go, 1f);
        }
        #endregion

        #region Winning.
        /// <summary>
        /// Called when a player wins.
        /// </summary>
        private void KingTimer_OnTimerComplete(NetworkIdentity winner)
        {
            //Already a winner. Could happen if both clients somehow managed to win at the exact same frame.
            if (_winner)
                return;
            _winner = true;

            StartCoroutine(__PlayerWon(winner));
        }

        /// <summary>
        /// Ends the game announcing winner and sending clients back to lobby.
        /// </summary>
        /// <returns></returns>
        private IEnumerator __PlayerWon(NetworkIdentity winner)
        {
            //Find all players in room and destroy their objects. Don't destroy client instance!
            foreach (NetworkIdentity item in _roomDetails.StartedMembers)
            {
                //If not winner.
                if (item.connectionToClient != winner.connectionToClient)
                {
                    HashSet<NetworkIdentity> playerObjs = item.connectionToClient.clientOwnedObjects;
                    foreach (NetworkIdentity ni in playerObjs)
                    {
                        //Try to get king timer, if object with timer then stop timer.
                        if (ni.TryGetComponent<KingTimer>(out KingTimer kt))
                            kt.StopTimer();
                    }
                }
            }

            //Send out winner text.
            ClientInstance ci = ClientInstance.ReturnClientInstance(winner.connectionToClient);
            string playerName = ci.PlayerSettings.GetUsername();
            foreach (NetworkIdentity item in _roomDetails.StartedMembers)
            {
                if (item != null && item.connectionToClient != null)
                    TargetShowWinner(item.connectionToClient, playerName, (item.connectionToClient == winner.connectionToClient));
            }

            //Wait a moment then kick the players out. Not required.
            yield return new WaitForSeconds(4f);
            List<NetworkIdentity> collectedIdents = new List<NetworkIdentity>();
            foreach (NetworkIdentity item in _roomDetails.StartedMembers)
            {
                ClientInstance cli = ClientInstance.ReturnClientInstance(item.connectionToClient);
                if (ci != null)
                    collectedIdents.Add(cli.netIdentity);
            }
            foreach (NetworkIdentity item in collectedIdents)
                _lobbyNetwork.TryLeaveRoom(item);
        }

        /// <summary>
        /// Displayers who won.
        /// </summary>
        /// <param name="winner"></param>
        [TargetRpc]
        private void TargetShowWinner(NetworkConnection conn, string winnerName, bool won)
        {
            Color c = (won) ? MessagesCanvas.LIGHT_BLUE : Color.red;
            string text = (won) ? "Congrats, you won!" :
                $"{winnerName} has won, better luck next time!";
            GlobalManager.CanvasesManager.MessagesCanvas.InfoMessages.ShowTimedMessage(text, c, 4f);
        }
        #endregion

        #region Spawning.
        /// <summary>
        /// Spawns a player at a random position for a connection.
        /// </summary>
        /// <param name="conn"></param>
        private void SpawnPlayer(NetworkConnection conn)
        {
            //Move the player randomly within spawn region.
            float x = Random.Range(-_spawnRegion.x / 2f, _spawnRegion.x / 2f);
            float y = Random.Range(-_spawnRegion.y / 2f, _spawnRegion.y / 2f);
            float z = Random.Range(-_spawnRegion.z / 2f, _spawnRegion.z / 2f);
            Vector3 next = transform.position + new Vector3(x, y, z);

            NetworkIdentity netIdent = FlexSceneManager.SceneSpawner.Instantiate<NetworkIdentity>(gameObject.scene.handle, _playerPrefab.gameObject, next, Quaternion.identity);
            _spawnedPlayerObjects.Add(netIdent);
            //Subscriber to kingtimer so we know when a player reaches 0.
            KingTimer kt = netIdent.GetComponent<KingTimer>();
            kt.OnTimerComplete += KingTimer_OnTimerComplete;
            NetworkServer.Spawn(netIdent.gameObject, conn);

            //NetworkIdentity netIdent = conn.identity;            
            netIdent.transform.position = next;
            RpcTeleport(netIdent, next);
        }
        /// <summary>
        /// teleports a Networkidentity to a position.
        /// </summary>
        /// <param name="ident"></param>
        /// <param name="position"></param>
        [ClientRpc]
        private void RpcTeleport(NetworkIdentity ident, Vector3 position)
        {
            ident.transform.position = position;
        }

        /// <summary>
        /// Draw spawn region.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireCube(transform.position, _spawnRegion);
        }
        #endregion
    }


}