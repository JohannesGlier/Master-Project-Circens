
using FirstGearGames.LobbyAndWorld.Global;
using Mirror;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FirstGearGames.LobbyAndWorld.Clients
{

    /* ClientInstance and other networked actions on this object
     * (such as PlayerSettings) will always update networked values to all
     * players regardless if the players are in the same room or not. The alternative
     * is to only send RPCs to players in the same room rather than using syncVars
     * and sorting out the results. RPCs are be more efficient but
     * would require a lot of additional time to code. */
    public class ClientInstance : NetworkBehaviour
    {
        #region Public.
        /// <summary>
        /// Singleton reference to the client instance.
        /// </summary>
        public static ClientInstance Instance;
        /// <summary>
        /// True if initialized.
        /// </summary>
        public bool Initialized { get; private set; } = false;
        /// <summary>
        /// Determines which champion is currently selected.
        /// </summary>
        [SyncVar]
        public int selectedChampionID;
        /// <summary>
        /// Determines if champion is a bot or not.
        /// </summary>
        [SyncVar]
        public bool bot;
        #endregion

        #region Private.
        /// <summary>
        /// PlayerSettings reference.
        /// </summary>
        public PlayerSettings PlayerSettings { get; private set; }
        private GameObject master;
     
        #endregion

        #region Constants.
        /// <summary>
        /// Version of this build.
        /// </summary>
        private const int VERSION_CODE = 0;
        #endregion

        private void Awake()
        {
            FirstInitialize();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        public override void OnStartAuthority()
        {
            base.OnStartAuthority();
            Instance = this;
        }

        public void SetSelectedChampionID(int selectedChampionID)
        {
            CmdSetSelectedChampionID(selectedChampionID);
        }

        [Command]
        public void CmdSetSelectedChampionID(int selectedChampionID)
        {
            this.selectedChampionID = selectedChampionID;
        }

        public void ToggleBot(bool on)
        {
            CmdToggleBot(on);
        }

        [Command]
        public void CmdToggleBot(bool on)
        {
            this.bot = on;
        }


        /// <summary>
        /// /// Called when the local player object has been set up.
        /// </summary>
        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();

            CmdVerifyVersion(VERSION_CODE);
        }

        /// <summary>
        /// Initializes this script for use. Should only be completed once.
        /// </summary>
        private void FirstInitialize()
        {
            PlayerSettings = GetComponent<PlayerSettings>();
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name.Equals("Game"))
            {
                if (!isServer)
                {
                    master = GameObject.FindGameObjectWithTag("Master");
                    master?.SetActive(false);
                }
            }
        }

        private void OnSceneUnloaded(Scene scene)
        {
            if (scene.name.Equals("Game"))
            {
                if (!isServer)
                {
                    master?.SetActive(true);
                    Cursor.visible = true;
                }
            }
        }

        /// <summary>
        /// Returns the current client instance for the connection.
        /// </summary>
        /// <returns></returns>
        public static ClientInstance ReturnClientInstance(NetworkConnection conn)
        {
            /* If server and connection isnt null.
             * When trying to access as server connection
             * will always contain a value. But if client it will be
             * null. */
            if (NetworkServer.active && conn != null)
            {
                NetworkIdentity localPlayer;
                if (LobbyAndWorldNetworkManager.LocalPlayers.TryGetValue(conn, out localPlayer))
                    return localPlayer.GetComponent<ClientInstance>();
                else
                    return null;
            }
            //If not server or connection is null, then is client.
            else
            {
                return Instance;
            }
        }

        public static PlayerManager ReturnPlayerInstance(NetworkConnection conn)
        {
            /* If server and connection isnt null.
             * When trying to access as server connection
             * will always contain a value. But if client it will be
             * null. */
            if (NetworkServer.active && conn != null)
            {
                foreach(NetworkIdentity netID in conn.clientOwnedObjects)
                {
                    if(netID.gameObject.tag == "Player_Red" || netID.gameObject.tag == "Player_Blue")
                    {
                        return netID.gameObject.GetComponent<PlayerManager>();
                    }
                }
                return null;
            }
            //If not server or connection is null, then is client.
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Verifies with the server the client version.
        /// </summary>
        /// <param name="versionCode"></param>
        [Command]
        private void CmdVerifyVersion(int versionCode)
        {
            bool pass = (versionCode == VERSION_CODE);
            TargetVerifyVersion(pass);

            //If not pass then find offending client and give them the boot.
            if (!pass)
                StartCoroutine(__DisconnectNextFrame());
        }

        /// <summary>
        /// Disconnects the client after one frame.
        /// </summary>
        /// <returns></returns>
        private IEnumerator __DisconnectNextFrame()
        {
            yield return null;
            base.connectionToClient.Disconnect();
        }

        /// <summary>
        /// Response from server if version matches.
        /// </summary>
        /// <param name="pass"></param>
        [TargetRpc]
        private void TargetVerifyVersion(bool pass)
        {
            Initialized = pass;
            if (!pass)
            {
                NetworkClient.Disconnect();
                GlobalManager.CanvasesManager.MessagesCanvas.FullMessages.StartPersistentText("Your executable is out of date. Please update.", Color.red);
            }
        }
    }

}
