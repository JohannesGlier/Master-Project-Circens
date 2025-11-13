using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System.Linq;

public class PlayerSpawnManager : NetworkBehaviour
{
    // PRIVATE STATIC LISTS
    private static List<PlayerSpawnPoint> spawnPoints_TeamRed = new List<PlayerSpawnPoint>();
    private static List<PlayerSpawnPoint> spawnPoints_TeamBlue = new List<PlayerSpawnPoint>();

    // PRIVATE STATIC VARIABLES
    private static int nextSpawnPointIndex_TeamRed = 0;
    private static int nextSpawnPointIndex_TeamBlue = 0;

    private static int spawnPointCounter_TeamRed = 0;
    private static int spawnPointCounter_TeamBlue = 0;



    // ***** PUBLIC STATIC METHODS *****

    public static void AddSpawnPointForRedTeam(PlayerSpawnPoint spawnPoint)
    {
        spawnPoints_TeamRed.Add(spawnPoint);
        spawnPointCounter_TeamRed++;
    }

    public static void AddSpawnPointForBlueTeam(PlayerSpawnPoint spawnPoint)
    {
        spawnPoints_TeamBlue.Add(spawnPoint);
        spawnPointCounter_TeamBlue++;
    }

    public static void RemoveSpawnPointFromRedTeam(PlayerSpawnPoint spawnPoint)
    {
        spawnPoints_TeamRed.Remove(spawnPoint);
        spawnPointCounter_TeamRed--;
    }

    public static void RemoveSpawnPointFromBlueTeam(PlayerSpawnPoint spawnPoint)
    {
        spawnPoints_TeamBlue.Remove(spawnPoint);
        spawnPointCounter_TeamBlue--;
    }



    // ***** PUBLIC METHODS *****

    public Transform GetRandomSpawnPointRed()
    {
        nextSpawnPointIndex_TeamRed++;
        if (nextSpawnPointIndex_TeamRed >= spawnPointCounter_TeamRed)
            nextSpawnPointIndex_TeamRed = 0;

        return spawnPoints_TeamRed[nextSpawnPointIndex_TeamRed].transform;

        /**
        if (spawnPoints_TeamRed[nextSpawnPointIndex_TeamRed].IsFree())
        {
            nextSpawnPointIndex_TeamRed++;
            if (nextSpawnPointIndex_TeamRed >= spawnPointCounter_TeamRed)
                nextSpawnPointIndex_TeamRed = 0;

            return spawnPoints_TeamRed[nextSpawnPointIndex_TeamRed].transform;
        }
        else
        {
            foreach (PlayerSpawnPoint psp in spawnPoints_TeamRed)
            {
                if (psp.IsFree())
                    return psp.transform;
            }

            return spawnPoints_TeamRed[0].transform;
        }
        **/
    }

    public Transform GetRandomSpawnPointBlue()
    {
        nextSpawnPointIndex_TeamBlue++;
        if (nextSpawnPointIndex_TeamBlue >= spawnPointCounter_TeamBlue)
            nextSpawnPointIndex_TeamBlue = 0;

        return spawnPoints_TeamBlue[nextSpawnPointIndex_TeamBlue].transform;

        /**
        if (spawnPoints_TeamBlue[nextSpawnPointIndex_TeamBlue].IsFree())
        {
            nextSpawnPointIndex_TeamBlue++;
            if (nextSpawnPointIndex_TeamBlue >= spawnPointCounter_TeamBlue)
                nextSpawnPointIndex_TeamBlue = 0;

            return spawnPoints_TeamBlue[nextSpawnPointIndex_TeamBlue].transform;
        }
        else
        {
            foreach (PlayerSpawnPoint psp in spawnPoints_TeamBlue)
            {
                if (psp.IsFree())
                    return psp.transform;
            }

            return spawnPoints_TeamBlue[0].transform;
        }
        **/
    }
}
