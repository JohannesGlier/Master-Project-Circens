using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HPRegeneration : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("HP Regeneration Settings")]
    [SerializeField]
    private float regenerationRate = 12; // one twelfth
    [SerializeField]
    private float regenerationAmount = 24; // one twenty fourth

    // PRIVATE VARIABLES
    private bool insideBase = false;
    private bool regeneration = false;
    private float timer = 0;
    private float regenerationTimer = 0;
    private PlayerManager playerManager;
    private Base baseScript;
    private PlayerBoardManager boardManager;



    // ****** PUBLIC METHODS ******

    [Command]
    public void CmdStopRegeneration()
    {
        regeneration = false;
        timer = 0;

        RpcShowHealEffect(GetComponent<NetworkIdentity>().netId, false);
    }

    [Server]
    public void ServerStopRegeneration()
    {
        regeneration = false;
        timer = 0;

        RpcShowHealEffect(GetComponent<NetworkIdentity>().netId, false);
    }

    [Server]
    public void ResetRegeneration()
    {
        insideBase = false;
        regeneration = false;
        timer = 0;

        // Hide Healing Effect
        RpcShowHealEffect(GetComponent<NetworkIdentity>().netId, false);
    }



    // ****** UNITY METHODS ******

    private void Start()
    {
        if (isServer)
        {
            playerManager = GetComponent<PlayerManager>();

            // Get PlayerBoardManager Reference
            GameObject[] boardManagers = GameObject.FindGameObjectsWithTag("BoardManager");
            foreach (GameObject ob in boardManagers)
            {
                if (ob.gameObject.scene.handle == gameObject.scene.handle)
                    boardManager = ob.GetComponent<PlayerBoardManager>();
            }
        }
    }

    private void Update()
    {
        if (isServer)
        {
            // Bin ich innerhalb der Basis?
            if (insideBase)
            {
                // Ist die Basis neutral oder von meinem Team eingenommen?
                if(baseScript.GetCurrentBaseState() == Base.BaseState.NEUTRAL || (gameObject.tag == "Player_Blue" && baseScript.GetCurrentBaseState() == Base.BaseState.BLUE))
                {                 
                    // Case: Player Blue
                    if(!regeneration)
                        Wait2SecondsBeforeStartingToRegenerate();   // sets "regeneration = true" after 2 seconds

                    if (regeneration)
                        RegenerateHP();                        
                }  
                else if(baseScript.GetCurrentBaseState() == Base.BaseState.NEUTRAL || (gameObject.tag == "Player_Red" && baseScript.GetCurrentBaseState() == Base.BaseState.RED))
                {
                    // Case: Player Red
                    if (!regeneration)
                        Wait2SecondsBeforeStartingToRegenerate();   // sets "regeneration = true" after 2 seconds

                    if (regeneration)
                        RegenerateHP();
                }
                else
                {
                    // Wenn Basis vom gegnerischen Team erobert wurde, breche Regeneration ab
                    ServerStopRegeneration();
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isServer)
        {
            // Bin ich in der Basis?
            if (other.gameObject.tag == "Base")
            {
                baseScript = other.gameObject.GetComponent<Base>();
                insideBase = true;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (isServer)
        {
            // Habe ich die Basis verlassen?
            if (other.gameObject.tag == "Base")
            {
                insideBase = false;
                regeneration = false;
                timer = 0;

                // Hide Healing Effect
                RpcShowHealEffect(GetComponent<NetworkIdentity>().netId, false);
            }
        }
    }



    // ****** PRIVATE METHODS ******

    [Server]
    private void Wait2SecondsBeforeStartingToRegenerate()
    {
        timer += Time.deltaTime;

        if (timer >= 2)
        {
            timer = 0;
            regeneration = true;
        }
    }

    [Server]
    private void RegenerateHP()
    {
        regenerationTimer += Time.deltaTime;

        if (regenerationTimer >= 1 / regenerationRate)
        {
            regenerationTimer = 0;
            int currentHealth = playerManager.currentHealth;
            int maxHealth = playerManager.GetMaxHealth();
            int healingAmount = (int)(maxHealth * (1 / regenerationAmount));

            if (currentHealth + healingAmount > maxHealth)
            {
                playerManager.currentHealth = maxHealth;

                // Hide Healing Effect
                RpcShowHealEffect(GetComponent<NetworkIdentity>().netId, false);
            }
            else
            {
                playerManager.currentHealth += healingAmount;

                // Show Healing Effect
                RpcShowHealEffect(GetComponent<NetworkIdentity>().netId, true);
            }

            // Update PlayerBoard Health
            boardManager.PlayerManager_UpdatePlayerHealth(GetComponent<NetworkIdentity>().netId, playerManager.GetComponent<PlayerManager>().currentHealth);
        }
    }

    [ClientRpc]
    private void RpcShowHealEffect(uint playerID, bool on)
    {
        GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);
        player.transform.Find("BaseHealing_Effect").gameObject.SetActive(on);
    }
}
