using UnityEngine;
using Mirror;
using System.Collections;
using FirstGearGames.FlexSceneManager;
using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;

public class Flag : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Sync Vars")]
    [SyncVar] public bool onPlace = true;
    [SyncVar] public bool carried = false;

    [Header("Flag Settings")]
    public float flagSpeed = 65;

    [Header("Prefab References")]
    [SerializeField]
    private GameObject redFlagPrefab;
    [SerializeField]
    private GameObject blueFlagPrefab;
    [SerializeField]
    private GameObject redFlagDummy;
    [SerializeField]
    private GameObject blueFlagDummy;

    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector]
    public bool isHooked = false;
    [HideInInspector]
    public GameObject player;



    // ***** PUBLIC METHODS *****

    public void StartMoving(uint playerID)
    {
        CmdStartMoving(playerID, GetComponent<NetworkIdentity>().netId);
    }



    // ***** COMMAND METHODS *****

    [Command(requiresAuthority = false)]
    private void CmdStartMoving(uint playerID, uint flagID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        GameObject[] redFlags = GameObject.FindGameObjectsWithTag("Flag_Red");
        GameObject[] blueFlags = GameObject.FindGameObjectsWithTag("Flag_Blue");
        foreach (GameObject flag in redFlags)
        {
            if (flag.gameObject.scene.handle == gameObject.scene.handle && flag.GetComponent<NetworkIdentity>().netId == flagID)
            {
                flag.GetComponent<Flag>().player = targetPlayer;
                flag.GetComponent<Flag>().isHooked = true;
                flag.GetComponent<Flag>().flagSpeed = 65;
            }
        }
        foreach (GameObject flag in blueFlags)
        {
            if (flag.gameObject.scene.handle == gameObject.scene.handle && flag.GetComponent<NetworkIdentity>().netId == flagID)
            {
                flag.GetComponent<Flag>().player = targetPlayer;
                flag.GetComponent<Flag>().isHooked = true;
                flag.GetComponent<Flag>().flagSpeed = 65;
            }
        }
    }



    // ***** UNITY METHODS *****

    public void OnCollisionEnter(Collision other)
    {
        if (isServer)
        {
            string playerTag = other.gameObject.tag;

            // Collidiert man mit einem Spieler?
            if (IsPlayer(playerTag))
            {
                GameObject collisionPlayer = other.gameObject;
                uint collisionPlayerID = collisionPlayer.GetComponent<NetworkIdentity>().netId;
                FlagManager flagManager = collisionPlayer.GetComponent<FlagManager>();

                if (BluePlayerTouchesRedFlag(playerTag))
                {
                    // Wenn die Flagge gehookt wird, dann bekommt sie immer der hookende Spieler
                    if (isHooked)
                    {
                        if (this.player == collisionPlayer)
                        {
                            // Set Red Flag to Blue Player
                            collisionPlayer.GetComponent<Motor>().CancelFlagHook();
                            flagManager.CmdSetFlagToPlayer(true, collisionPlayerID);
                            flagManager.CmdStartFlagTimer(true);
                            if(onPlace)
                                flagManager.CmdFlagTouchedEvent(true, collisionPlayerID);
                        }
                    }
                    else
                    {
                        // Set Red Flag to Blue Player
                        flagManager.CmdSetFlagToPlayer(true, collisionPlayerID);
                        flagManager.CmdStartFlagTimer(true);
                        if (onPlace)
                            flagManager.CmdFlagTouchedEvent(true, collisionPlayerID);
                    }
                }
                else if (RedPlayerTouchesBlueFlag(playerTag))
                {
                    // Wenn die Flagge gehookt wird, dann bekommt sie immer der hookende Spieler
                    if (isHooked)
                    {
                        if (this.player == collisionPlayer)
                        {
                            // Set Blue Flag to Red Player
                            collisionPlayer.GetComponent<Motor>().CancelFlagHook();
                            flagManager.CmdSetFlagToPlayer(false, collisionPlayerID);
                            flagManager.CmdStartFlagTimer(false);
                            if (onPlace)
                                flagManager.CmdFlagTouchedEvent(false, collisionPlayerID);
                        }
                    }
                    else
                    {
                        // Set Blue Flag to Red Player
                        flagManager.CmdSetFlagToPlayer(false, collisionPlayerID);
                        flagManager.CmdStartFlagTimer(false);
                        if (onPlace)
                            flagManager.CmdFlagTouchedEvent(false, collisionPlayerID);
                    }
                }
                else if (RedPlayerTouchesRedFlag(playerTag))
                {
                    // Wenn die Flagge gehookt wird, dann bekommt sie immer der hookende Spieler
                    if (isHooked)
                    {
                        if (this.player == collisionPlayer)
                        {
                            // Return Red Flag
                            collisionPlayer.GetComponent<Motor>().CancelFlagHook();
                            flagManager.CmdReturnFlag(true);
                            flagManager.ServerStopFlagTimer(true, false);
                            flagManager.CmdFlagReturnedEvent(true, collisionPlayerID);
                        }
                    }
                    else
                    {
                        // Return Red Flag
                        flagManager.CmdReturnFlag(true);
                        flagManager.ServerStopFlagTimer(true, false);
                        flagManager.CmdFlagReturnedEvent(true, collisionPlayerID);
                    }

                }
                else if (BluePlayerTouchesBlueFlag(playerTag))
                {
                    // Wenn die Flagge gehookt wird, dann bekommt sie immer der hookende Spieler
                    if (isHooked)
                    {
                        if (this.player == collisionPlayer)
                        {
                            // Return Blue Flag
                            collisionPlayer.GetComponent<Motor>().CancelFlagHook();
                            flagManager.CmdReturnFlag(false);
                            flagManager.ServerStopFlagTimer(false, false);
                            flagManager.CmdFlagReturnedEvent(false, collisionPlayerID);
                        }
                    }
                    else
                    {
                        // Return Blue Flag
                        flagManager.CmdReturnFlag(false);
                        flagManager.ServerStopFlagTimer(false, false);
                        flagManager.CmdFlagReturnedEvent(false, collisionPlayerID);
                    }
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (isServer)
        {
            if (isHooked)
            {
                float step = flagSpeed * Time.deltaTime; // calculate distance to move
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(player.transform.position.x, player.transform.position.y + 1, player.transform.position.z), step);
            }
        }
    }

    private void Start()
    {
        if(!carried)
            StartCoroutine(FlagCollider());

        if (gameObject.tag == "Flag_Red")
            transform.eulerAngles = new Vector3(0, 90, 0);
        else
            transform.eulerAngles = new Vector3(0, -90, 0);
    }



    // ***** PRIVATE SERVER METHODS *****

    [Server]
    private bool IsPlayer(string tag)
    {
        if (tag == "Player_Blue" || tag == "Player_Red")
            return true;
        return false;
    }

    [Server]
    private bool BluePlayerTouchesRedFlag(string playerTag)
    {
        if (playerTag == "Player_Blue" && gameObject.tag == "Flag_Red")
            return true;
        return false;
    }

    [Server]
    private bool RedPlayerTouchesBlueFlag(string playerTag)
    {
        if (playerTag == "Player_Red" && gameObject.tag == "Flag_Blue")
            return true;
        return false;
    }

    [Server]
    private bool RedPlayerTouchesRedFlag(string playerTag)
    {
        if (playerTag == "Player_Red" && gameObject.tag == "Flag_Red")
            return true;
        return false;
    }

    [Server]
    private bool BluePlayerTouchesBlueFlag(string playerTag)
    {
        if (playerTag == "Player_Blue" && gameObject.tag == "Flag_Blue")
            return true;
        return false;
    }



    // ***** HELPER METHODS *****

    private IEnumerator FlagCollider()
    {
        yield return new WaitForSeconds(GameManager.ENABLE_FLAG_TIME);
        GetComponent<CapsuleCollider>().enabled = true;
    }
}
