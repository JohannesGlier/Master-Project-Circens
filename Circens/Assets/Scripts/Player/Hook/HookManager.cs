using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using FirstGearGames.FlexSceneManager;

public class HookManager : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Identifier")]
    public uint hookingPlayerID = 0;

    [Header("References")]
    public GameObject glowSphereSummer;
    public GameObject glowSphereWinter;
    public GameObject tractorCone;
    public Material tractorConeMatSummer;
    public Material tractorConeMatWinter;



    // ***** START HOOK METHODS (DETAILS) *****

    [Client]
    public void HookDetails(Vector3 hitPoint, uint playerID)
    {
        if (hasAuthority)
        {
            if (gameObject.transform.root.tag == "Player_Red")
            {
                tractorCone.GetComponent<MeshRenderer>().material = tractorConeMatSummer;
                SceneSpawner.Instantiate(gameObject.scene.handle, glowSphereSummer, hitPoint, Quaternion.identity);
            }
            else
            {
                tractorCone.GetComponent<MeshRenderer>().material = tractorConeMatWinter;
                SceneSpawner.Instantiate(gameObject.scene.handle, glowSphereWinter, hitPoint, Quaternion.identity);
            }

            tractorCone.GetComponent<MeshRenderer>().enabled = true;      

            CmdHookDetails(hitPoint, playerID);
        }
    }

    [Command]
    public void CmdHookDetails(Vector3 hitPoint, uint playerID)
    {
        RpcHookDetails(hitPoint, playerID);
    }

    [ClientRpc]
    public void RpcHookDetails(Vector3 hitPoint, uint playerID)
    {
        if (!hasAuthority)
        {
            GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

            if (player != null)
            {
                if (player.transform.root.tag == "Player_Red")
                {
                    if (player.GetComponent<HookManager>() != null)
                    {
                        player.GetComponent<HookManager>().tractorCone.GetComponent<MeshRenderer>().material = tractorConeMatSummer;
                        SceneSpawner.Instantiate(gameObject.scene.handle, glowSphereSummer, hitPoint, Quaternion.identity);
                    }
                }
                else
                {
                    if (player.GetComponent<HookManager>() != null)
                    {
                        player.GetComponent<HookManager>().tractorCone.GetComponent<MeshRenderer>().material = tractorConeMatWinter;
                        SceneSpawner.Instantiate(gameObject.scene.handle, glowSphereWinter, hitPoint, Quaternion.identity);
                    }
                }

                player.GetComponent<HookManager>().tractorCone.GetComponent<MeshRenderer>().enabled = true;
            }
        }
    }



    // ***** END HOOK METHODS (DETAILS) *****

    [Client]
    public void EndHookDetails(uint playerID)
    {
        if (hasAuthority)
        {
            tractorCone.GetComponent<MeshRenderer>().enabled = false;

            CmdEndHookDetails(playerID);
        }
    }

    [Command]
    public void CmdEndHookDetails(uint playerID)
    {
        RpcEndHookDetails(playerID);
    }

    [ClientRpc]
    public void RpcEndHookDetails(uint playerID)
    {
        if (!hasAuthority)
        {
            GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

            if(player != null && player.GetComponent<HookManager>() != null)
                player.GetComponent<HookManager>().tractorCone.GetComponent<MeshRenderer>().enabled = false;
        }
    }



    // ***** START HOOK METHODS *****

    [Command]
    public void CmdHookedPlayer(uint hookedPlayerID, uint hookingPlayerID, bool shieldHook)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(hookedPlayerID, gameObject.scene.handle);
        if(targetPlayer != null)
            targetPlayer.GetComponent<CollisionDamage>().StartHook(hookingPlayerID);

        RpcHookedPlayer(hookedPlayerID, hookingPlayerID);
    }

    [ClientRpc]
    public void RpcHookedPlayer(uint hookedPlayerID, uint hookingPlayerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(hookedPlayerID, gameObject.scene.handle);
        if (targetPlayer != null)
            targetPlayer.GetComponent<CollisionDamage>().StartHook(hookingPlayerID);
    }



    // ***** CANCEL HOOK METHODS *****

    [Command]
    public void CmdCanclePlayerHook(uint hookedPlayerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(hookedPlayerID, gameObject.scene.handle);
        if (targetPlayer != null)
            targetPlayer.GetComponent<CollisionDamage>().StopHook();

        RpcCanclePlayerHook(hookedPlayerID);
    }

    [ClientRpc]
    public void RpcCanclePlayerHook(uint hookedPlayerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(hookedPlayerID, gameObject.scene.handle);
        if (targetPlayer != null)
            targetPlayer.GetComponent<HookManager>().hookingPlayerID = 0;
    }
}
