using FirstGearGames.Utilities.Maths;
using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms
{

    public class Motor : NetworkBehaviour
    {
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
        #endregion

        #region Serialized.
        /// <summary>
        /// Move rate for the rigidbody.
        /// </summary>
        [Tooltip("Move rate for the rigidbody.")]
        [SerializeField]
        private float _moveRate = 3f;
        /// <summary>
        /// How much force to apply as impulse when jumping.
        /// </summary>
        [Tooltip("How much force to apply as impulse when jumping.")]
        [SerializeField]
        private float _jumpImpulse = 8f;

        [SerializeField]
        private Transform orientation;

        [SerializeField]
        private Hook hookScript;

        [SerializeField]
        public float maxSpeed = 18;

        [SerializeField]
        public float threshold = 0.01f;

        [SerializeField]
        public float counterMovement = 0.5f;

        [SerializeField]
        public float jumpTime = 0.55f;

        [SerializeField]
        private int extraGravity = 1500;
        
        #endregion

        #region Private.
        /// <summary>
        /// Rigidbody on this object.
        /// </summary>
        private Rigidbody _rigidbody = null;
        private SpringJoint _springJoint = null;
        private HookManager _hookManager = null;
        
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
        // If player is currently jumping
        private bool jumping = false;
        private bool alreadyHooking = false;
        private bool dead = false;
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

        public GameObject hookLinePrefab;
        private Dictionary<uint, GameObject> lineDictionary = new Dictionary<uint, GameObject>();
        private bool hookLineInstantiated = false;

        private void LateUpdate()
        {
            if (hasAuthority && !dead)
                hookScript.DrawRope();

            if (base.hasAuthority && _storedHookData.Hook && hookScript.drawLine)
            {
                CmdDrawHook(base.netId, hookLineInstantiated, hookScript.grapplePoint);
                hookLineInstantiated = true;
            }
            else if(base.hasAuthority && !_storedHookData.Hook && hookLineInstantiated)
            {
                hookLineInstantiated = false;
                CmdDeleteHook(base.netId);
            }
        }

        [Command]
        private void CmdDrawHook(uint playerID, bool hookLineInstantiated, Vector3 grapplePoint)
        {
            RpcDrawHook(playerID, hookLineInstantiated, grapplePoint);
        }

        [ClientRpc]
        private void RpcDrawHook(uint playerID, bool hookLineInstantiated, Vector3 grapplePoint)
        {
            if (base.hasAuthority)
                return;

            Vector3 startPos = Vector3.zero;
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            foreach (GameObject p in redPlayers)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                    startPos = p.transform.Find("Hook").position;
            }
            foreach (GameObject p in bluePlayers)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                    startPos = p.transform.Find("Hook").position;
            }

            if (!hookLineInstantiated)
            {
                GameObject hookLine = FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, hookLinePrefab);
                if (grapplePoint == Vector3.zero)
                    hookLine.GetComponent<LineBehaviour>().DrawLine(grapplePoint, grapplePoint);
                else
                    hookLine.GetComponent<LineBehaviour>().DrawLine(startPos, grapplePoint);
                lineDictionary.Add(playerID, hookLine);
            }
            else
            {
                GameObject line = lineDictionary[playerID];
                if (grapplePoint == Vector3.zero)
                    line.GetComponent<LineBehaviour>().DrawLine(grapplePoint, grapplePoint);
                else
                    line.GetComponent<LineBehaviour>().DrawLine(startPos, grapplePoint);
            }
        }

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

            GameObject hook = lineDictionary[playerID];
            lineDictionary.Remove(netId);
            Destroy(hook);
        }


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

            _rigidbody.AddForce(Vector3.down * Time.deltaTime * extraGravity); 
        }


        /// <summary>
        /// Initializes this script for use. Should only be called once.
        /// </summary>
        private void FirstInitialize()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _springJoint = GetComponent<SpringJoint>();
            _hookManager = GetComponent<HookManager>();

            // Cancel Inputs and cancel Hooks
            PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
            PlayerManager.OnPlayerRespawned += PlayerManager_OnPlayerRespawned;
            PlayerManager.OnCancelHooks += PlayerManager_OnCancelHooks;
        }

        private void PlayerManager_OnPlayerDied(PlayerData playerData)
        {
            dead = true;
            alreadyHooking = false;
            _storedHookData.Hook = false;         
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
                if(playerID == hookedPlayerID)
                {
                    alreadyHooking = false;
                    _storedHookData.Hook = false;
                    hookScript.StopGrapple(hasAuthority);
                }
            }
        }


        /// <summary>
        /// Checks if jump is pressed.
        /// </summary>
        [Client]
        private void CheckJump()
        {
            if (Input.GetKeyDown(KeyCode.Space))
                _storedInputs.Jump = true;
        }

  
        /// <summary>
        /// Checks if jump is pressed.
        /// </summary>
        [Client]
        private void CheckHook()
        {
            if (Input.GetMouseButtonDown(1))
            {
                alreadyHooking = true;
                _storedHookData.Hook = true;
            }
            else if (Input.GetMouseButtonUp(1))
            {
                alreadyHooking = false;
                _storedHookData.Hook = false;
            }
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
            motorState.Horizontal = Floats.PreciseSign(motorState.Horizontal);
            motorState.Forward = Floats.PreciseSign(motorState.Forward);

            if (motorState.Hook)
            {
                if (motorState.PlayerID != 0)
                {
                    GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
                    GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");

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
                {
                    hookScript.StartGrapple(base.hasAuthority);
                }              
            }
            else
            {
                hookScript.StopGrapple(base.hasAuthority);
            }

            //Find actual velocity relative to where player is looking
            Vector2 mag = FindVelRelativeToLook();

            // only do CounterMovement while not jumping and not being hooked by a player
            if(!jumping && motorState.HookingPlayerID == 0)
                CounterMovement(motorState.Horizontal, motorState.Forward, mag);


            //If holding jump && ready to jump, then jump
            if ((ActionCodes)motorState.ActionCodes == ActionCodes.Jump && !jumping) 
                Jump();


            float multiplier = 0.5f;
            float multiplierV = 0.7f; // 0.5f

            // Standard Movement
            Vector3 verticalMovementDirection = orientation.transform.forward * motorState.Forward * _moveRate * Time.deltaTime * multiplier * multiplierV;
            Vector3 horizontalMovementDirection = orientation.transform.right * motorState.Horizontal * _moveRate * Time.deltaTime * multiplier;
            _rigidbody.AddForce(verticalMovementDirection);
            _rigidbody.AddForce(horizontalMovementDirection);

            // Allows Air Movement (but only if player is not being hooked by other players)
            if (motorState.HookingPlayerID == 0)
            {
                if (jumping && ((mag.x < -threshold && motorState.Horizontal > 0) || (mag.x > threshold && motorState.Horizontal < 0)))
                    _rigidbody.AddForce(_moveRate * orientation.transform.right * Time.deltaTime * -mag.x * counterMovement);
                if (jumping && ((mag.y < -threshold && motorState.Forward > 0) || (mag.y > threshold && motorState.Forward < 0)))
                    _rigidbody.AddForce(_moveRate * orientation.transform.forward * Time.deltaTime * -mag.y * counterMovement);
            }
        }

        public bool grounded;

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

        public LayerMask whatIsGround;
        public float maxSlopeAngle = 35f;
        private bool cancellingGrounded;

        /// <summary>
        /// Handle ground detection
        /// </summary>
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

        // MOVEMENT STUFF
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

        /// <summary>
        /// Sends inputs for the client.
        /// </summary>
        [Client]
        private void SendInputs()
        {
            float horizontal = 0;
            float forward = 0;

            if (!dead)
            {
                horizontal = Input.GetAxisRaw("Horizontal");
                forward = Input.GetAxisRaw("Vertical");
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
    }
}