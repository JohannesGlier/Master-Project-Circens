using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChampionSelection : NetworkBehaviour
{
    // EVENTS
    public static event Action<MenuData> OnHideChampionSelection;

    // INSPECTOR VARIABLES
    [SyncVar]
    public bool insideSafezone = true;

    // PRIVATE VARIABLES
    private bool dead = false;  // To prevent bugs when switching teams wile standing in safezone



    // ****** PUBLIC METHODS ******

    [Server]
    public void SetDead(bool dead)
    {
        this.dead = dead;
    }

    [Server]
    public bool IsInsideSafezone()
    {
        return insideSafezone;
    }

    [Client]
    public void ChangeLayerToInsideSafezone(uint playerID, bool dead)
    {
        transform.Find("Collider").gameObject.layer = 24;
        CmdChangeLayerToInsideSafezone(playerID, dead);
    }

    [TargetRpc]
    public void TargetChangeLayerForLateJoinersBlue(GameObject player)
    {
        if(player != null)
            player.transform.Find("Collider").gameObject.layer = 8;
    }

    [TargetRpc]
    public void TargetChangeLayerForLateJoinersRed(GameObject player)
    {
        if(player != null)
            player.transform.Find("Collider").gameObject.layer = 16;
    }



    // ****** UNITY METHODS ******

    private void OnTriggerStay(Collider other)
    {
        if (isServer && !dead)
        {
            if (other.tag == "Safezone_Trigger")
            {
                insideSafezone = true;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (isServer && !dead)
        {
            if (other.tag == "Safezone_Trigger")
            {
                insideSafezone = false;

                if (OnHideChampionSelection != null)
                    OnHideChampionSelection.Invoke(new MenuData(gameObject));

                ChangeLayer();
            }
        }

        if (hasAuthority)
        {
            if (other.tag == "Safezone_Trigger")
            {
                if (OnHideChampionSelection != null)
                    OnHideChampionSelection.Invoke(new MenuData(gameObject));
            }
        }
    }



    // ****** PRIVATE METHODS ******

    [Command]
    private void CmdChangeLayerToInsideSafezone(uint playerID, bool dead)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            targetPlayer.GetComponent<ChampionSelection>().SetDead(dead);
            targetPlayer.transform.Find("Collider").gameObject.layer = 24;
        }

        RpcChangeLayerToInsideSafezone(playerID);
    }

    [Server]
    private void ChangeLayer()
    {
        if (gameObject.tag == "Player_Blue")
            transform.Find("Collider").gameObject.layer = 8;
        else
            transform.Find("Collider").gameObject.layer = 16;

        RpcChangeLayer(GetComponent<NetworkIdentity>().netId);
    }

    [ClientRpc]
    private void RpcChangeLayer(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            if (targetPlayer.tag == "Player_Blue")
                targetPlayer.transform.Find("Collider").gameObject.layer = 8;
            else
                targetPlayer.transform.Find("Collider").gameObject.layer = 16;
        }
    }

    [ClientRpc]
    private void RpcChangeLayerToInsideSafezone(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if(targetPlayer != null)
            targetPlayer.transform.Find("Collider").gameObject.layer = 24;
    }
}
