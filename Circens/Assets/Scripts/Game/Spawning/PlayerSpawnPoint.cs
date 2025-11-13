using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Team
{
    RED, BLUE, NONE
}

public class PlayerSpawnPoint : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Spawnpoint Infos")]
    [SerializeField]
    private Team team;
    [SerializeField]
    [SyncVar] private bool free = true;



    // ***** PUBLIC METHODS *****

    public bool IsFree()
    {
        return free;
    }

    [Server]
    public void SetFree(bool free)
    {
        this.free = free;
    }



    // ***** UNITY METHODS *****

    private void Awake()
    {
        switch (team)
        {
            case Team.RED: PlayerSpawnManager.AddSpawnPointForRedTeam(this); break;
            case Team.BLUE: PlayerSpawnManager.AddSpawnPointForBlueTeam(this); break;
            default: Debug.Log("Can't add spawnpoint to team, check if team is set in the inspector"); break;
        }     
    }

    private void OnDestroy()
    {
        switch (team)
        {
            case Team.RED: PlayerSpawnManager.RemoveSpawnPointFromRedTeam(this); break;
            case Team.BLUE: PlayerSpawnManager.RemoveSpawnPointFromBlueTeam(this); break;
            default: Debug.Log("Can't remove spawnpoint from team, check if team is set in the inspector"); break;
        }    
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(transform.position, 1f);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 2);
    }
 
}
