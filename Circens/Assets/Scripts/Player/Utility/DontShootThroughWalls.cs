using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DontShootThroughWalls : NetworkBehaviour
{
    // PUBLIC VARIABLES
    [Header("Inside State")]
    public bool insideWall = false;     // Set on Client
    public bool insideShield = false;   // Set on Server
    public bool insidePlayer = false;   // Set on Server
    public bool insideAlly = false;
    public bool insideSafezone = false;
    public GameObject player;



    // ****** PUBLIC EXIT METHODS ******

    [Command]
    public void CmdExit()
    {
        insidePlayer = false;
        insideShield = false;
        insideAlly = false;
        insideWall = false;
        insideSafezone = false;
        player = null;
    }

    public void Exit()
    {
        insidePlayer = false;
        insideShield = false;
        insideAlly = false;
        insideWall = false;
        insideSafezone = false;
        player = null;
    }

    [Server]
    public void ExitOnServerAndClient()
    {
        insidePlayer = false;
        insideShield = false;
        insideAlly = false;
        insideWall = false;
        insideSafezone = false;
        player = null;

        RpcExit();
    }

    [ClientRpc]
    public void RpcExit()
    {
        if (hasAuthority)
        {
            insidePlayer = false;
            insideShield = false;
            insideAlly = false;
            insideWall = false;
            insideSafezone = false;
            player = null;
        }
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        GameManager.OnStartGame += GameManager_OnStartGame;
    }

    private void OnDisable()
    {
        GameManager.OnStartGame -= GameManager_OnStartGame;
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Shield" && other.gameObject.transform.root.tag != this.gameObject.transform.root.tag)
        {
            insideShield = true;
            player = other.gameObject.transform.root.gameObject;
        }
        else if (other.tag == "PlayerCollider")
        {
            if (other.gameObject.transform.root.tag != this.gameObject.transform.root.tag)
            {
                insidePlayer = true;
                player = other.gameObject.transform.root.gameObject;
            }
            else
            {
                insideAlly = true;
                player = other.gameObject.transform.root.gameObject;
            }
        }
        else if (other.tag == "Wall")
        {
            insideWall = true;
        }
        else if (other.tag == "Safezone")
        {
            //insideWall = true;
            insideSafezone = true;
        }
    }

    public void OnTriggerExit(Collider other)
    {
        if (other.tag == "Shield" && other.gameObject.transform.root.tag != this.gameObject.transform.root.tag)
        {
            insideShield = false;
            player = null;
        }
        else if (other.tag == "PlayerCollider")
        {
            insidePlayer = false;
            insideAlly = false;
            player = null;
        }
        else if (other.tag == "Wall")
        {
            insideWall = false;
        }
        else if (other.tag == "Safezone")
        {
            //insideWall = false;
            insideSafezone = false;
        }
    }

    public void OnTriggerStay(Collider other)
    {
        if (other.tag == "Shield" && other.gameObject.transform.root.tag != this.gameObject.transform.root.tag)
        {
            insideShield = true;
            player = other.gameObject.transform.root.gameObject;
        }
        else if (other.tag == "PlayerCollider")
        {
            if (other.gameObject.transform.root.tag != this.gameObject.transform.root.tag)
            {
                insidePlayer = true;
                player = other.gameObject.transform.root.gameObject;
            }
            else
            {
                insideAlly = true;
                player = other.gameObject.transform.root.gameObject;
            }
        }
        else if (other.tag == "Wall")
        {
            insideWall = true;
        }
        else if (other.tag == "Safezone")
        {
            //insideWall = true;
            insideSafezone = true;
        }
        else
        {
            insidePlayer = false;
            insideShield = false;
            insideAlly = false;
            insideWall = false;
            if (!insideSafezone)
                insideSafezone = false;
            player = null;
        }
    }



    // ***** EVENT CALLBACK METHODS *****

    [Server]
    public void GameManager_OnStartGame(GameData gameData)
    {
        if(gameData.sceneHandle == this.gameObject.scene.handle)
        {
            insidePlayer = false;
            insideShield = false;
            insideAlly = false;
            insideWall = false;
            insideSafezone = false;
            player = null;

            RpcExit();
        }
    }

}
