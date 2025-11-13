using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;
using System.Security.Cryptography;
using System.Text;

[System.Serializable]
public class Match
{
    public string matchID;
    public bool publicMatch;
    public bool inMatch;
    public bool matchFull;

    public SyncListGameObject players = new SyncListGameObject();

    public Match(string matchID, GameObject player)
    {
        this.matchID = matchID;
        players.Add(player);
    }

    public Match() { }
}

[System.Serializable]
public class SyncListGameObject : SyncList<GameObject> { }  // So mirror knows how to serialize gameobjects over the network

[System.Serializable]
public class SyncListMatch : SyncList<Match> { }  // So mirror knows how to serialize the class Match over the network

public static class MatchExtensions
{
    public static Guid ToGuid(this string id)
    {
        MD5CryptoServiceProvider provider = new MD5CryptoServiceProvider();
        byte[] inputBytes = Encoding.Default.GetBytes(id);
        byte[] hashBytes = provider.ComputeHash(inputBytes);

        return new Guid(hashBytes);
    }
}



public class MatchMaker : NetworkBehaviour
{
    public static MatchMaker instance;

    public SyncListMatch matches = new SyncListMatch();
    public SyncListString matchIDs = new SyncListString();


    private void Start()
    {
        instance = this;
    }

    public bool HostGame(string matchID, GameObject player, bool publicMatch, out int playerIndex)
    {
        playerIndex = -1;

        if (!matchIDs.Contains(matchID))
        {
            matchIDs.Add(matchID);
            Match match = new Match(matchID, player);
            match.publicMatch = publicMatch;
            matches.Add(match);    // Add a new Match
            Debug.Log($"Match generated");
            playerIndex = 1;
            return true;
        }
        else
        {
            Debug.Log($"Match ID already exists");
            return false;
        }
    }

    public bool JoinGame(string matchID, GameObject player, out int playerIndex)
    {
        playerIndex = -1;

        if (matchIDs.Contains(matchID))
        {
            for(int i = 0; i < matches.Count; i++)
            {
                if(matches[i].matchID == matchID)
                {
                    matches[i].players.Add(player);
                    playerIndex = matches[i].players.Count;
                    break;
                }
            }

            Debug.Log($"Match joined");
            return true;
        }
        else
        {
            Debug.Log($"Match ID does not exist");
            return false;
        }
    }

    public bool SearchGame(GameObject player, out int playerIndex, out string matchID)
    {
        playerIndex = -1;
        matchID = string.Empty;

        for (int i = 0; i < matches.Count; i++)
        {
            if(matches[i].publicMatch && !matches[i].matchFull && !matches[i].inMatch)
            {
                matchID = matches[i].matchID;
                if(JoinGame(matchID, player, out playerIndex)) {
                    return true;
                }
            }
        }

        return false;
    }

    public void BeginGame(string _matchID)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            if(matches[i].matchID == _matchID)
            {
                foreach (var player in matches[i].players)
                {
                    Player _player = player.GetComponent<Player>();
                    _player.StartGame();
                }
                break;
            }
        }
    }

    public void PlayerDisconnected(Player player, string _matchID)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            if (matches[i].matchID == _matchID)
            {
                int playerIndex = matches[i].players.IndexOf(player.gameObject);
                matches[i].players.RemoveAt(playerIndex);
                Debug.Log($"Player disconnected from match {_matchID} | {matches[i].players.Count} players remaining");

                if(matches[i].players.Count == 0)
                {
                    Debug.Log($"No more players in Match. Terminating {_matchID}");
                    matches.RemoveAt(i);
                    matchIDs.Remove(_matchID);
                }
                break;
            }
        }
    }

    public static string GetRandomMatchID()
    {
        string _id = string.Empty;

        for(int i = 0; i < 5; i++)
        {
            int random = UnityEngine.Random.Range(0, 36);

            if(random < 26)     // Buchstaben
                _id += (char)(random + 65);         // nur Großbuchstaben, deswegen + 65
            else                // Zahlen
                _id += (random - 26).ToString();       
        }

        Debug.Log($"Random Match ID: {_id}");
        return _id;
    }
}
