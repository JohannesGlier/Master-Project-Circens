using FirstGearGames.Utilities.Maths;
using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms
{

    public class Motor : NetworkBehaviour
    {
        // EVENTS
        public static event Action OnHookCanceled;
        public static event Action OnHookStarted;

        #region Types.
        /// <summary>
        /// Inputs which can be stored.
        /// </summary>
        private class InputData
        {
            public bool Jump = false;
        }

        private class InputHookData
        {
            public bool Hook = false;
        }

        private class LineData
        {
            public Vector3 grapplePoint;
            public GameObject line;
            public GameObject player;
            public GameObject hookedPlayer;
            public GameObject trackerPoint;
            public bool wallHook;
            public bool shieldHook;

            public LineData(Vector3 grapplePoint, GameObject line, GameObject player, GameObject hookedPlayer, GameObject trackerPoint, bool wallHook, bool shieldHook)
            {
                this.grapplePoint = grapplePoint;
                this.line = line;
                this.player = player;
                this.hookedPlayer = hookedPlayer;
                this.trackerPoint = trackerPoint;
                this.wallHook = wallHook;
                this.shieldHook = shieldHook;
            }
        }
        #endregion

        #region Serialized.

        [Header("Movement Settings")]
        /// <summary>
        /// Move rate for the rigidbody.
        /// </summary>
        [Tooltip("Move rate for the rigidbody.")]
        [SerializeField]
        private float _moveRate = 3f;
        [SerializeField]
        public float maxSpeed = 18;
        [SerializeField]
        public float threshold = 0.01f;
        [SerializeField]
        public float counterMovement = 0.5f;
        public float maxSlopeAngle = 35f;

        [Header("Jump Settings")]
        /// <summary>
        /// How much force to apply as impulse when jumping.
        /// </summary>
        [Tooltip("How much force to apply as impulse when jumping.")]
        [SerializeField]
        private float _jumpImpulse = 8f;
        [SerializeField]
        public float jumpTime = 0.55f;
        [SerializeField]
        private int extraGravity = 1500;

        [Header("Hook Settings")]
        public float hookCooldown = 0.05f;
        public float maxPlayerHookDuration = 2.5f;
        public GameObject hookLinePrefab;
        [SerializeField]
        private GameObject trackerPointPrefab;

        [Header("Ground Settings")]
        public bool grounded;
        public LayerMask whatIsGround; 

        [Header("References")]
        [SerializeField]
        private Transform orientation;
        [SerializeField]
        private Hook hookScript; 

        #endregion

        #region Private.
        
        // PRIVATE REFERENCES
        private Rigidbody _rigidbody = null;
        private SpringJoint _springJoint = null;
        private HookManager _hookManager = null;
        private HPRegeneration _regenerationScript = null;

        // PRIVATE PLAYER VARIABLES
        [HideInInspector] public Vector3 currentDirection;
        [HideInInspector] public bool dead = false;
        private Vector3 previousPosition;
        private bool cancellingGrounded;
        private bool jumping = false;

        // PRIVATE HOOKING VARIABLES
        private Dictionary<uint, LineData> lineDictionary = new Dictionary<uint, LineData>();
        private bool hookLineInstantiated = false;
        private bool alreadyHooking = false;
        private bool onCooldown = false;
        private float cooldownTimer = 0;
        private float hookTimer = 0;
        [HideInInspector] public int grapplePointCounter = 0;
        [HideInInspector] public bool wallHook = false;
        [HideInInspector] public bool shieldHook = false;

        /// <summary>
        /// Stored client motor states.
        /// </summary>
        private List<ClientMotorState> _clientMotorStates = new List<ClientMotorState>();
        /// <summary>
        /// Motor states received from the client.
        /// </summary>
        private Queue<ClientMotorState> _receivedClientMotorStates = new Queue<ClientMotorState>();
        /// <summary>
        /// Last FixedFrame processed from client.
        /// </summary>
        private uint _lastClientStateReceived = 0;
        /// <summary>
        /// Most current motor state received from the server.
        /// </summary>
        private ServerMotorState? _receivedServerMotorState = null;
        /// <summary>
        /// Inputs stored from Update.
        /// </summary>
        private InputData _storedInputs = new InputData();
        private InputHookData _storedHookData = new InputHookData();
          
        #endregion

        #region Const
        /// <summary>
        /// Maximum number of entries that may be held within ReceivedClientMotorStates.
        /// </summary>
        private const int MAXIMUM_RECEIVED_CLIENT_MOTOR_STATES = 10;
        /// <summary>
        /// How many past states to send to the server.
        /// </summary>
        private const int PAST_STATES_TO_SEND = 10;
        #endregion

        #region SettingsHelper Methods

        // *** HOOK COOLDOWN ***

        public void ChangeHookCooldown(float value, uint playerID)
        {
            if (hasAuthority)
            {
                hookCooldown = value;
                CmdChangeHookCooldown(value, playerID);
            }
        }

        [Command]
        private void CmdChangeHookCooldown(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().hookCooldown = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().hookCooldown = value;
                    return;
                }
            }

            RpcChangeHookCooldown(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeHookCooldown(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().hookCooldown = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().hookCooldown = value;
                    return;
                }
            }
        }


        // *** MOVE RATE ***

        public void ChangeMoveRate(float value, uint playerID)
        {
            if (hasAuthority)
            {
                _moveRate = value;
                CmdChangeMoveRate(value, playerID);
            }
        }

        [Command]
        private void CmdChangeMoveRate(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._moveRate = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._moveRate = value;
                    return;
                }
            }

            RpcChangeMoveRate(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeMoveRate(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._moveRate = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._moveRate = value;
                    return;
                }
            }
        }


        // *** MAX MOVE RATE ***

        public void ChangeMaxMoveRate(float value, uint playerID)
        {
            if (hasAuthority)
            {
                maxSpeed = value;
                CmdChangeMaxMoveRate(value, playerID);
            }
        }

        [Command]
        private void CmdChangeMaxMoveRate(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().maxSpeed = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().maxSpeed = value;
                    return;
                }
            }

            RpcChangeMaxMoveRate(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeMaxMoveRate(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().maxSpeed = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().maxSpeed = value;
                    return;
                }
            }
        }


        // *** COUNTER MOVEMENT ***

        public void ChangeCounterMovement(float value, uint playerID)
        {
            if (hasAuthority)
            {
                counterMovement = value;
                CmdCounterMovement(value, playerID);
            }
        }

        [Command]
        private void CmdCounterMovement(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().counterMovement = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().counterMovement = value;
                    return;
                }
            }

            RpcChangeCounterMovement(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeCounterMovement(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().counterMovement = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>().counterMovement = value;
                    return;
                }
            }
        }


        // *** RIGIDBODY MASS ***

        public void ChangeMass(float value, uint playerID)
        {
            if (hasAuthority)
            {
                _rigidbody.mass = value;
                CmdChangeMass(value, playerID);
            }
        }

        [Command]
        private void CmdChangeMass(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.mass = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.mass = value;
                    return;
                }
            }

            RpcChangeMass(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeMass(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.mass = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.mass = value;
                    return;
                }
            }
        }


        // *** RIGIDBODY DRAG ***

        public void ChangeDrag(float value, uint playerID)
        {
            if (hasAuthority)
            {
                _rigidbody.drag = value;
                CmdChangeDrag(value, playerID);
            }
        }

        [Command]
        private void CmdChangeDrag(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.drag = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.drag = value;
                    return;
                }
            }

            RpcChangeDrag(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeDrag(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.drag = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.drag = value;
                    return;
                }
            }
        }


        // *** RIGIDBODY ANGULAR DRAG ***

        public void ChangeAngularDrag(float value, uint playerID)
        {
            if (hasAuthority)
            {
                _rigidbody.angularDrag = value;
                CmdChangeAngularDrag(value, playerID);
            }
        }

        [Command]
        private void CmdChangeAngularDrag(float value, uint playerID)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.angularDrag = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.angularDrag = value;
                    return;
                }
            }

            RpcChangeAngularDrag(value, playerID);
        }

        [ClientRpc]
        private void RpcChangeAngularDrag(float value, uint playerID)
        {
            if (base.hasAuthority)
                return;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.angularDrag = value;
                    return;
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    player.GetComponent<Motor>()._rigidbody.angularDrag = value;
                    return;
                }
            }
        }

        #endregion



        // ***** UNITY METHODS ******

        private void Awake()
        {
            FirstInitialize();
        }

        private void OnEnable()
        {
            FixedUpdateManager.OnFixedUpdate += FixedUpdateManager_OnFixedUpdate;
        }

        private void OnDisable()
        {
            FixedUpdateManager.OnFixedUpdate -= FixedUpdateManager_OnFixedUpdate;

            PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
            PlayerManager.OnPlayerRespawned -= PlayerManager_OnPlayerRespawned;
            PlayerManager.OnCancelHooks -= PlayerManager_OnCancelHooks;
        }

        private void Update()
        {
            if (base.hasAuthority && !dead)
            {
                CheckHook();
                CheckJump();
            }
        }
       
        private void LateUpdate()
        {
            // Draw own hook
            if (hasAuthority && !dead)
                hookScript.DrawRope();

            // If you currently hooking, make call to other clients, so they can draw line
            if (base.hasAuthority && _storedHookData.Hook && hookScript.drawLine && !hookLineInstantiated && hookScript.grapplePoint_Save != Vector3.zero)
            {
                // Executed once
                if(shieldHook)
                    CmdDrawHook(base.netId, hookScript.hookedPlayerID_Save, hookLineInstantiated, hookScript.grapplePoint_Shield, wallHook, shieldHook);   // hookScript.grapplePoint_Save
                else
                    CmdDrawHook(base.netId, hookScript.hookedPlayerID_Save, hookLineInstantiated, hookScript.grapplePoint_Save, wallHook, shieldHook);   // hookScript.grapplePoint_Save

                hookLineInstantiated = true;
            }
            else if(base.hasAuthority && !_storedHookData.Hook && hookLineInstantiated)
            {
                // Executed once
                hookLineInstantiated = false;
                CmdDeleteHook(base.netId);
            }

            // Update Hooklines from other players
            if(lineDictionary.Count > 0)
            {
                foreach (KeyValuePair<uint, LineData> line in lineDictionary)
                {
                    LineData lineData = line.Value;
                    if (lineData != null)
                    {
                        if (lineData.wallHook)
                        {
                            if (lineData.shieldHook && lineData.line != null && lineData.line.GetComponent<LineBehaviour>() != null)
                                lineData.line.GetComponent<LineBehaviour>().DrawLine(lineData.player.transform.Find("Hook").position, lineData.trackerPoint.transform.position, lineData.player.tag);
                            else
                                lineData.line.GetComponent<LineBehaviour>().DrawLine(lineData.player.transform.Find("Hook").position, lineData.grapplePoint, lineData.player.tag);
                        }
                        else
                        {
                            if (lineData.player != null && lineData.hookedPlayer != null && lineData.line != null && lineData.line.GetComponent<LineBehaviour>() != null)
                                lineData.line.GetComponent<LineBehaviour>().DrawLine(lineData.player.transform.Find("Hook").position, lineData.hookedPlayer.transform.Find("Hook").position, lineData.player.tag);
                        }
                    }
                }
            }
        }



        // ***** INIT METHOD ******

        private void FirstInitialize()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _springJoint = GetComponent<SpringJoint>();
            _hookManager = GetComponent<HookManager>();
            _regenerationScript = GetComponent<HPRegeneration>();

            // Cancel Inputs and cancel Hooks
            PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
            PlayerManager.OnPlayerRespawned += PlayerManager_OnPlayerRespawned;
            PlayerManager.OnCancelHooks += PlayerManager_OnCancelHooks;
        }



        // ***** CHECK INPUT METHODS ******

        [Client]
        private void CheckJump()
        {
            if (Input.GetKeyDown(KeyCode.Space))
                _storedInputs.Jump = true;
        }

        [Client]
        private void CheckHook()
        {
            if (gameObject.tag == "Spectator")
                return;

            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.hook, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                if (!alreadyHooking && !onCooldown)
                {
                    alreadyHooking = true;
                    _storedHookData.Hook = true;
                    OnHookStarted?.Invoke();

                    _regenerationScript.CmdStopRegeneration();

                    GetComponent<SoundManager>().PlayLoopSoundForAll("Hook", transform.Find("Collider").transform.position, GetComponent<NetworkIdentity>().netId);
                }
            }
            else if (Input.GetKeyUp((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.hook, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                if (alreadyHooking)
                {
                    GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", GetComponent<NetworkIdentity>().netId);
                    if (grapplePointCounter > 0)
                        GetComponent<SoundManager>().PlaySoundForAll("Hook_Unleashed", transform.Find("Collider").transform.position);
                }

                alreadyHooking = false;
                _storedHookData.Hook = false;
                grapplePointCounter = 0;
                hookTimer = 0;
                hookScript.Reset_Saves();
                onCooldown = true;

                OnHookCanceled?.Invoke();
            }

            // Hook Cooldown
            if (onCooldown)
            {
                cooldownTimer += Time.deltaTime;
                if (cooldownTimer >= hookCooldown)
                {
                    onCooldown = false;
                    cooldownTimer = 0;
                }
            }

            // Wenn du einen Spieler hookst, dann...
            if (!wallHook && alreadyHooking)
            {
                hookTimer += Time.deltaTime;
                if (hookTimer >= maxPlayerHookDuration)
                {
                    // Lass Spieler los
                    hookTimer = 0;
                    alreadyHooking = false;
                    _storedHookData.Hook = false;
                    grapplePointCounter = 0;
                    hookScript.Reset_Saves();
                    GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", GetComponent<NetworkIdentity>().netId);
                    GetComponent<SoundManager>().PlaySoundForAll("Hook_Unleashed", transform.Find("Collider").transform.position);
                }
            }
        }



        // ***** HOOKING (WITH CLIENT-SIDE PREDICTION) ******

        private void Hooking(ClientMotorState motorState)
        {
            if (motorState.Hook)
            {
                if (motorState.PlayerID != 0)
                {
                    GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
                    GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
                    GameObject redFlag = GameObject.FindGameObjectWithTag("Flag_Red");
                    GameObject blueFlag = GameObject.FindGameObjectWithTag("Flag_Blue");

                    foreach (GameObject p in redPlayers)
                    {
                        if (p.GetComponent<NetworkIdentity>().netId == motorState.PlayerID)
                            _springJoint.connectedBody = p.GetComponent<Rigidbody>();
                    }
                    foreach (GameObject p in bluePlayers)
                    {
                        if (p.GetComponent<NetworkIdentity>().netId == motorState.PlayerID)
                            _springJoint.connectedBody = p.GetComponent<Rigidbody>();
                    }

                    if (redFlag != null)
                    {
                        if (redFlag.GetComponent<NetworkIdentity>().netId == motorState.PlayerID)
                            _springJoint.connectedBody = redFlag.GetComponent<Rigidbody>();
                    }

                    if (blueFlag != null)
                    {
                        if (blueFlag.GetComponent<NetworkIdentity>().netId == motorState.PlayerID)
                            _springJoint.connectedBody = blueFlag.GetComponent<Rigidbody>();
                    }
                }
                else
                    _springJoint.connectedBody = null;

                _springJoint.connectedAnchor = motorState.GrapplePoint;
                _springJoint.enableCollision = true;
                _springJoint.spring = motorState.Spring;
                _springJoint.damper = motorState.Damp;
                _springJoint.massScale = motorState.MassScale;
            }
            else
            {
                _springJoint.connectedBody = null;
                _springJoint.connectedAnchor = Vector3.zero;
                _springJoint.enableCollision = true;
                _springJoint.spring = 0;
                _springJoint.damper = 0;
                _springJoint.massScale = 0;
            }

            if (alreadyHooking)
            {
                if (motorState.Hook)
                    hookScript.StartGrapple(base.hasAuthority, grapplePointCounter, wallHook, shieldHook);
                else
                    hookScript.StopGrapple(base.hasAuthority);
            }
            else
                hookScript.StopGrapple(base.hasAuthority);
        }



        // ***** EVENT CALLBACK METHODS ******

        private void PlayerManager_OnPlayerDied(PlayerData playerData)
        {
            if (alreadyHooking)
            {
                GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", GetComponent<NetworkIdentity>().netId);
                GetComponent<SoundManager>().PlaySoundForAll("Hook_Unleashed", transform.Find("Collider").transform.position);
            }

            dead = true;
            alreadyHooking = false;
            _storedHookData.Hook = false;
            grapplePointCounter = 0;
            hookScript.Reset_Saves();
            hookScript.StopGrapple(hasAuthority);
        }

        private void PlayerManager_OnPlayerRespawned()
        {
            dead = false;
        }

        private void PlayerManager_OnCancelHooks(uint hookedPlayerID)
        {
            uint playerID = 0;
            if (_springJoint.connectedBody != null)
            {
                playerID = _springJoint.connectedBody.gameObject.GetComponent<NetworkIdentity>().netId;
                if (playerID == hookedPlayerID)
                {
                    alreadyHooking = false;
                    _storedHookData.Hook = false;
                    grapplePointCounter = 0;
                    hookScript.Reset_Saves();
                    hookScript.StopGrapple(hasAuthority);
                    GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", GetComponent<NetworkIdentity>().netId);
                    GetComponent<SoundManager>().PlaySoundForAll("Hook_Unleashed", transform.Find("Collider").transform.position);
                }
            }
        }

        public void ShieldScript_OnCancelShieldHooks(uint hookedPlayerID)
        {
            if (hookScript.hookedPlayerID_Save == hookedPlayerID && hookScript.hooking && hookScript.shieldHook)
            {
                alreadyHooking = false;
                _storedHookData.Hook = false;
                grapplePointCounter = 0;
                hookScript.Reset_Saves();
                hookScript.StopGrapple(hasAuthority);
                GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", GetComponent<NetworkIdentity>().netId);
                GetComponent<SoundManager>().PlaySoundForAll("Hook_Unleashed", transform.Find("Collider").transform.position);
            }
        }



        // ***** CANCEL HOOK METHODS ******

        [Server]
        public void CancelFlagHook()
        {
            RpcCancelFlagHook();
        }

        [ClientRpc]
        private void RpcCancelFlagHook()
        {
            if (hasAuthority)
            {
                _springJoint.connectedBody = null;
                alreadyHooking = false;
                _storedHookData.Hook = false;
                grapplePointCounter = 0;
                hookScript.Reset_Saves();
                hookScript.StopGrapple(hasAuthority);

                GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", GetComponent<NetworkIdentity>().netId);
                GetComponent<SoundManager>().PlaySoundForAll("Hook_Unleashed", transform.Find("Collider").transform.position);
            }
        }



        // ***** DRAW HOOKS FROM OTHER CLIENTS/PLAYERS METHODS ******

        [Command]
        private void CmdDrawHook(uint playerID, uint hookingPlayerID, bool hookLineInstantiated, Vector3 grapplePoint, bool wallHook, bool shieldHook)
        {
            RpcDrawHook(playerID, hookingPlayerID, hookLineInstantiated, grapplePoint, wallHook, shieldHook);
        }

        [ClientRpc]
        private void RpcDrawHook(uint playerID, uint hookingPlayerID, bool hookLineInstantiated, Vector3 grapplePoint, bool wallHook, bool shieldHook)
        {
            if (base.hasAuthority)
                return;

            Vector3 startPos = Vector3.zero;
            GameObject player = null;
            GameObject hookedPlayer = null;

            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject redFlag = GameObject.FindGameObjectWithTag("Flag_Red");
            GameObject blueFlag = GameObject.FindGameObjectWithTag("Flag_Blue");
            foreach (GameObject p in redPlayers)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    startPos = p.transform.Find("Hook").position;
                    player = p;
                }
                if (p.GetComponent<NetworkIdentity>().netId == hookingPlayerID)
                {
                    hookedPlayer = p;
                }
            }
            foreach (GameObject p in bluePlayers)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                {
                    startPos = p.transform.Find("Hook").position;
                    player = p;
                }
                if (p.GetComponent<NetworkIdentity>().netId == hookingPlayerID)
                {
                    hookedPlayer = p;
                }
            }

            if (redFlag != null)
            {
                if (redFlag.GetComponent<NetworkIdentity>().netId == hookingPlayerID)
                    hookedPlayer = redFlag;
            }

            if (blueFlag != null)
            {
                if (blueFlag.GetComponent<NetworkIdentity>().netId == hookingPlayerID)
                    hookedPlayer = blueFlag;
            }

            // NEU
            if (!hookLineInstantiated)
            {
                GameObject hookLine = FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, hookLinePrefab);

                // NEU
                GameObject shieldTrackerPoint = null;
                if (shieldHook)
                {
                    if (hookedPlayer != null && hookedPlayer.GetComponent<ShieldScript>() != null)
                    {
                        Transform childObject = hookedPlayer.GetComponent<ShieldScript>().shieldVFX.transform.Find("WallShield").transform;
                        shieldTrackerPoint = FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, trackerPointPrefab, grapplePoint, Quaternion.identity, childObject);
                    }
                }

                if (grapplePoint == Vector3.zero)
                    hookLine.GetComponent<LineBehaviour>().DrawLine(grapplePoint, grapplePoint, player.tag);
                else
                    hookLine.GetComponent<LineBehaviour>().DrawLine(startPos, grapplePoint, player.tag);

                lineDictionary.Add(playerID, new LineData(grapplePoint, hookLine, player, hookedPlayer, shieldTrackerPoint, wallHook, shieldHook));
            }
            /**
            else
            {
                GameObject line = lineDictionary[playerID];
                if (grapplePoint == Vector3.zero)
                    line.GetComponent<LineBehaviour>().DrawLine(grapplePoint, grapplePoint);
                else
                    line.GetComponent<LineBehaviour>().DrawLine(startPos, grapplePoint);
            }
            **/
        }



        // ***** DELETE HOOKS FROM OTHER CLIENTS/PLAYERS METHODS ******

        [Command]
        private void CmdDeleteHook(uint playerID)
        {
            RpcDeleteHook(playerID);
        }

        [ClientRpc]
        private void RpcDeleteHook(uint playerID)
        {
            if (base.hasAuthority)
                return;

            if (lineDictionary.ContainsKey(playerID))
            {
                GameObject hook = lineDictionary[playerID].line;

                GameObject trackerPoint = lineDictionary[playerID].trackerPoint;    // NEU

                lineDictionary.Remove(netId);
                Destroy(hook);

                // NEU
                if (trackerPoint != null)
                    Destroy(trackerPoint);
            }
        }



        // ***** MOVEMENT HELPER METHODS ******

        public Vector2 FindVelRelativeToLook()
        {
            float lookAngle = orientation.transform.eulerAngles.y;
            float moveAngle = Mathf.Atan2(_rigidbody.velocity.x, _rigidbody.velocity.z) * Mathf.Rad2Deg;

            float u = Mathf.DeltaAngle(lookAngle, moveAngle);
            float v = 90 - u;

            float magnitue = _rigidbody.velocity.magnitude;
            float yMag = magnitue * Mathf.Cos(u * Mathf.Deg2Rad);
            float xMag = magnitue * Mathf.Cos(v * Mathf.Deg2Rad);

            return new Vector2(xMag, yMag);
        }

        public void CounterMovement(float horizontal, float vertical, Vector2 mag)
        {
            //Counter movement
            if (Math.Abs(mag.x) > threshold && Math.Abs(horizontal) < 0.05f || (mag.x < -threshold && horizontal > 0) || (mag.x > threshold && horizontal < 0))
            {
                _rigidbody.AddForce(_moveRate * orientation.transform.right * Time.deltaTime * -mag.x * counterMovement);
            }
            if (Math.Abs(mag.y) > threshold && Math.Abs(vertical) < 0.05f || (mag.y < -threshold && vertical > 0) || (mag.y > threshold && vertical < 0))
            {
                _rigidbody.AddForce(_moveRate * orientation.transform.forward * Time.deltaTime * -mag.y * counterMovement);
            }

            //Limit diagonal running. This will also cause a full stop if sliding fast and un-crouching, so not optimal.
            if (Mathf.Sqrt((Mathf.Pow(_rigidbody.velocity.x, 2) + Mathf.Pow(_rigidbody.velocity.z, 2))) > maxSpeed)
            {
                float fallspeed = _rigidbody.velocity.y;
                Vector3 n = _rigidbody.velocity.normalized * maxSpeed;
                _rigidbody.velocity = new Vector3(n.x, fallspeed, n.z);
            }
        }



        // ***** CLIENT-SIDE PREDICTION METHODS ******

        /// <summary>
        /// Received when a simulated fixed update occurs.
        /// </summary>
        private void FixedUpdateManager_OnFixedUpdate()
        {
            if (base.hasAuthority)
            {
                ProcessReceivedServerMotorState();
                SendInputs();         
            }
            if (base.isServer)
            {
                ProcessReceivedClientMotorState();
            }

            if(!dead)
                _rigidbody.AddForce(Vector3.down * Time.deltaTime * extraGravity); 
        }

        /// <summary>
        /// Processes the last received server motor state.
        /// </summary>
        [Client]
        public void ProcessReceivedServerMotorState()
        {
            if (_receivedServerMotorState == null)
                return;

            ServerMotorState serverState = _receivedServerMotorState.Value;
            FixedUpdateManager.AddTiming(serverState.TimingStepChange);
            _receivedServerMotorState = null;

            //Remove entries which have been handled by the server.
            int index = _clientMotorStates.FindIndex(x => x.FixedFrame == serverState.FixedFrame);
            if (index != -1)
                _clientMotorStates.RemoveRange(0, index);

            SpectatorRollbackManager.StartRollback();

            //Snap motor to server values.
            transform.position = serverState.Position;
            transform.rotation = serverState.Rotation;
            _rigidbody.velocity = serverState.Velocity;
            _rigidbody.angularVelocity = serverState.AngularVelocity;
            _springJoint.connectedAnchor = serverState.GrapplePoint;

            if(serverState.PlayerID != 0)
            {
                GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
                GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
                GameObject redFlag = GameObject.FindGameObjectWithTag("Flag_Red");
                GameObject blueFlag = GameObject.FindGameObjectWithTag("Flag_Blue");

                foreach (GameObject p in redPlayers)
                {
                    if (p.GetComponent<NetworkIdentity>().netId == serverState.PlayerID)
                        _springJoint.connectedBody = p.GetComponent<Rigidbody>();
                }
                foreach (GameObject p in bluePlayers)
                {
                    if (p.GetComponent<NetworkIdentity>().netId == serverState.PlayerID)
                        _springJoint.connectedBody = p.GetComponent<Rigidbody>();
                }

                if (redFlag != null)
                {
                    if (redFlag.GetComponent<NetworkIdentity>().netId == serverState.PlayerID)
                        _springJoint.connectedBody = redFlag.GetComponent<Rigidbody>();
                }

                if (blueFlag != null)
                {
                    if (blueFlag.GetComponent<NetworkIdentity>().netId == serverState.PlayerID)
                        _springJoint.connectedBody = blueFlag.GetComponent<Rigidbody>();
                }
            }
            else
                _springJoint.connectedBody = null;
      
            _springJoint.enableCollision = true;
            _springJoint.spring = serverState.Spring;
            _springJoint.damper = serverState.Damp;
            _springJoint.massScale = serverState.MassScale; 

            Physics.SyncTransforms();

            foreach (ClientMotorState clientState in _clientMotorStates)
            {
                ProcessInputs(clientState);
                FixedUpdateManager.Simulate(Time.fixedDeltaTime, true);
            }

            SpectatorRollbackManager.EndRollback();
        }

        /// <summary>
        /// Processes the last received client motor state.
        /// </summary>
        [Server]
        private void ProcessReceivedClientMotorState()
        {
            if (base.isClient && base.hasAuthority)
                return;

            sbyte timingStepChange = 0;

            /* If there are no states then set timing change step
            * to a negative value, which will speed up the client
            * simulation. In result this will increase the chances
            * the client will send a packet which will arrive by every
            * fixed on the server. */
            if (_receivedClientMotorStates.Count == 0)
                timingStepChange = -1;
            /* Like subtracting a step, if there is more than one entry
            * then the client is sending too fast. Send a positive step
            * which will slow the clients send rate. */
            else if (_receivedClientMotorStates.Count > 1)
                timingStepChange = 1;

            //If there is input to process.
            if (_receivedClientMotorStates.Count > 0)
            {
                ClientMotorState state = _receivedClientMotorStates.Dequeue();
                //Process input of last received motor state.
                ProcessInputs(state);

                uint playerID = 0;
                if(_springJoint.connectedBody != null)
                    playerID = _springJoint.connectedBody.gameObject.GetComponent<NetworkIdentity>().netId;

                ServerMotorState responseState = new ServerMotorState
                {
                    FixedFrame = state.FixedFrame,
                    Position = transform.position,
                    Rotation = transform.rotation,
                    Velocity = _rigidbody.velocity,
                    AngularVelocity = _rigidbody.angularVelocity,
                    GrapplePoint = _springJoint.connectedAnchor,
                    PlayerID = playerID,
                    Spring = _springJoint.spring,
                    Damp = _springJoint.damper,
                    MassScale = _springJoint.massScale,
                    TimingStepChange = timingStepChange
                };

                //Send results back to the owner.
                TargetServerStateUpdate(base.connectionToClient, responseState);
            }
            //If there is no input to process.
            else if (timingStepChange != 0)
            {
                //Send timing step change to owner.
                TargetChangeTimingStep(base.connectionToClient, timingStepChange);
            }
        }

        /// <summary>
        /// Processes input from a state.
        /// </summary>
        /// <param name="motorState"></param>
        private void ProcessInputs(ClientMotorState motorState)
        {
            currentDirection = (transform.position - previousPosition).normalized;
            previousPosition = transform.position;

            // Removes the little jumps while moving
            if (!jumping && grounded)
                _rigidbody.velocity = new Vector3(_rigidbody.velocity.x, 0, _rigidbody.velocity.z);

            Hooking(motorState);

            // Get movement inputs
            if (gameObject.tag == "Player_Red")
            {
                motorState.Horizontal = Floats.PreciseSign(motorState.Horizontal);
                motorState.Forward = Floats.PreciseSign(motorState.Forward);
            }
            else
            {
                motorState.Horizontal = - Floats.PreciseSign(motorState.Horizontal);
                motorState.Forward = - Floats.PreciseSign(motorState.Forward);
            }

            // Find actual velocity relative to where player is looking
            Vector2 mag = FindVelRelativeToLook();

            /** Jump
            // Only do CounterMovement while not jumping and not being hooked by a player            
            if (!jumping && motorState.HookingPlayerID == 0)
            {
                // Don't do CounterMovement when user isn't moving, else:
                if (!(_rigidbody.velocity.x < 0.2f && _rigidbody.velocity.z < 0.2f && _rigidbody.velocity.x > -0.2f && _rigidbody.velocity.z > -0.2f && motorState.Horizontal == 0 && motorState.Forward == 0)) 
                {
                    CounterMovement(motorState.Horizontal, motorState.Forward, mag);
                }
            }
            **/

            if (motorState.HookingPlayerID == 0)
                CounterMovement(motorState.Horizontal, motorState.Forward, mag);

            /** Jump
            // If holding jump && ready to jump, then jump
            if ((ActionCodes)motorState.ActionCodes == ActionCodes.Jump && !jumping) 
                Jump();
            **/

            float multiplier = 0.5f;
            float multiplierV = 0.7f; // 0.5f

            // Standard Movement
            Vector3 verticalMovementDirection = orientation.transform.forward * motorState.Forward * _moveRate * Time.deltaTime * multiplier * multiplierV;
            Vector3 horizontalMovementDirection = orientation.transform.right * motorState.Horizontal * _moveRate * Time.deltaTime * multiplier;
            _rigidbody.AddForce(verticalMovementDirection);
            _rigidbody.AddForce(horizontalMovementDirection);

            /** Jump
            // Allows Air Movement (but only if player is not being hooked by other players)
            if (motorState.HookingPlayerID == 0)
            {
                if (jumping && ((mag.x < -threshold && motorState.Horizontal > 0) || (mag.x > threshold && motorState.Horizontal < 0)))
                {
                    _rigidbody.AddForce(_moveRate * orientation.transform.right * Time.deltaTime * -mag.x * counterMovement);
                }
                if (jumping && ((mag.y < -threshold && motorState.Forward > 0) || (mag.y > threshold && motorState.Forward < 0)))
                {
                    _rigidbody.AddForce(_moveRate * orientation.transform.forward * Time.deltaTime * -mag.y * counterMovement);
                }
            }
            **/
        }

        /// <summary>
        /// Sends inputs for the client.
        /// </summary>
        [Client]
        private void SendInputs()
        {
            float horizontal = 0;
            float forward = 0;

            if (!dead && !GameMenu.Instance.gameMenuOpen)
            {
                //horizontal = Input.GetAxisRaw("Horizontal");
                //forward = Input.GetAxisRaw("Vertical");
                int a = 0;
                int d = 0;
                int w = 0;
                int s = 0;

                if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.moveLeft, true)))
                    a = -1;
                else
                    a = 0;
                if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.moveRight, true)))
                    d = 1;
                else
                    d = 0;
                if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.moveUp, true)))
                    w = 1;
                else
                    w = 0;
                if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.moveDown, true)))
                    s = -1;
                else
                    s = 0;

                horizontal = a + d;
                forward = w + s;
            }

            /* Action Codes. */
            ActionCodes ac = ActionCodes.None;
            if (_storedInputs.Jump)
            {
                _storedInputs.Jump = false;
                ac |= ActionCodes.Jump;
            }

            uint playerID = 0;
            if (_springJoint.connectedBody != null)
                playerID = _springJoint.connectedBody.gameObject.GetComponent<NetworkIdentity>().netId;

            ClientMotorState state = new ClientMotorState
            {
                FixedFrame = FixedUpdateManager.FixedFrame,
                Horizontal = horizontal,
                Forward = forward,
                Hook = _storedHookData.Hook,
                GrapplePoint = _springJoint.connectedAnchor,
                PlayerID = playerID,
                HookingPlayerID = _hookManager.hookingPlayerID,
                Spring = _springJoint.spring,
                Damp = _springJoint.damper,
                MassScale = _springJoint.massScale,
                ActionCodes = (byte)ac
            };

            _clientMotorStates.Add(state);

            //Only send at most up to client motor states count.
            int targetArraySize = Mathf.Min(_clientMotorStates.Count, 1 + PAST_STATES_TO_SEND);
            //Resize array to accomodate 
            ClientMotorState[] statesToSend = new ClientMotorState[targetArraySize];
            /* Start at the end of cached inputs, and add to the end of inputs to send.
             * This will add the older inputs first. */
            for (int i = 0; i < targetArraySize; i++)
            {
                //Add from the end of states first.
                statesToSend[targetArraySize - 1 - i] = _clientMotorStates[_clientMotorStates.Count - 1 - i];
            }

            ProcessInputs(state);
            CmdSendInputs(statesToSend);
        }    

        /// <summary>
        /// Send inputs from client to server.
        /// </summary>
        /// <param name="states"></param>
        [Command(channel = 1)]
        private void CmdSendInputs(ClientMotorState[] states)
        {
            //No states to process.
            if (states == null || states.Length == 0)
                return;
            //Only for client host.
            if (base.isClient && base.hasAuthority)
                return;

            /* Go through every new state and if the fixed frame
             * for that state is newer than the last received
             * fixed frame then add it to motor states. */
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i].FixedFrame > _lastClientStateReceived)
                { 
                    _receivedClientMotorStates.Enqueue(states[i]);
                    _lastClientStateReceived = states[i].FixedFrame;
                }
            }

            while (_receivedClientMotorStates.Count > MAXIMUM_RECEIVED_CLIENT_MOTOR_STATES)
                _receivedClientMotorStates.Dequeue();
        }

        /// <summary>
        /// Received on the owning client after the server processes ClientMotorState.
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="state"></param>
        [TargetRpc(channel = 1)]
        private void TargetServerStateUpdate(NetworkConnection conn, ServerMotorState state)
        {
            //Exit if received state is older than most current.
            if (_receivedServerMotorState != null && state.FixedFrame < _receivedServerMotorState.Value.FixedFrame)
                return;

            _receivedServerMotorState = state;
        }

        /// <summary>
        /// Received on the owning client after server fails to process any inputs.
        /// </summary>
        /// <param name="state"></param>
        [TargetRpc(channel = 1)]
        private void TargetChangeTimingStep(NetworkConnection conn, sbyte steps)
        {
            FixedUpdateManager.AddTiming(steps);
        }



        // ***** JUMPING METHODS (NOT IN USE!) ******

        private void Jump()
        {
            if (grounded && !jumping)
            {
                jumping = true;

                //Add jump forces
                _rigidbody.AddForce(Vector2.up * _jumpImpulse * 1.5f);
                _rigidbody.AddForce(Vector3.up * _jumpImpulse * 0.5f);

                //If jumping while falling, reset y velocity.
                Vector3 vel = _rigidbody.velocity;
                if (_rigidbody.velocity.y < 0.5f)
                    _rigidbody.velocity = new Vector3(vel.x, 0, vel.z);
                else if (_rigidbody.velocity.y > 0)
                    _rigidbody.velocity = new Vector3(vel.x, vel.y / 2, vel.z);

                Invoke(nameof(ResetJump), jumpTime);
            }
        }

        private void ResetJump()
        {
            jumping = false;
        }

        private void OnCollisionStay(Collision other)
        {
            //Make sure we are only checking for walkable layers
            int layer = other.gameObject.layer;
            if (whatIsGround != (whatIsGround | (1 << layer))) return;

            //Iterate through every collision in a physics update
            for (int i = 0; i < other.contactCount; i++)
            {
                Vector3 normal = other.contacts[i].normal;
                //FLOOR
                if (IsFloor(normal))
                {
                    grounded = true;
                    cancellingGrounded = false;
                    CancelInvoke(nameof(StopGrounded));
                }
            }

            //Invoke ground/wall cancel, since we can't check normals with CollisionExit
            float delay = 3f;
            if (!cancellingGrounded)
            {
                cancellingGrounded = true;
                Invoke(nameof(StopGrounded), Time.deltaTime * delay);
            }
        }

        private void StopGrounded()
        {
            grounded = false;
        }

        private bool IsFloor(Vector3 v)
        {
            float angle = Vector3.Angle(Vector3.up, v);
            return angle < maxSlopeAngle;
        }

        private IEnumerator StopJumping()
        {
            yield return new WaitForSeconds(jumpTime);
            jumping = false;
        }
    }
}