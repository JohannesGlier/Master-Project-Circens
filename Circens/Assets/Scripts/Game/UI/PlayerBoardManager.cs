using FirstGearGames.LobbyAndWorld.Clients;
using Mirror;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerBoardManager : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Script References")]
    [SerializeField]
    private GameManager gameManager;

    [Header("UI References")]
    [SerializeField]
    public GameObject[] bluePlayers;
    [SerializeField]
    public GameObject[] redPlayers;

    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector]
    public bool inverted = false;



    // ***** PUBLIC METHODS *****

    public void AddBluePlayer(GameObject player, int index, string playerName, uint clientInstanceID, uint rootPlayerID, bool resetStats)
    {
        PlayerManager playerManager = player.GetComponent<PlayerManager>();

        // SET PLAYER NAME
        TMP_Text playerName_Text = bluePlayers[index].transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
        playerName_Text.text = playerName;

        // SET CLIENTINSTANCE ID
        TMP_Text clientInstance_Text = bluePlayers[index].transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
        clientInstance_Text.text = clientInstanceID.ToString();

        // SET PLAYER ID
        TMP_Text playerID_Text = bluePlayers[index].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
        playerID_Text.text = player.GetComponent<NetworkIdentity>().netId.ToString();

        // SET CHAMPION PORTRAIT AND CHAMPION ID
        for (int i = 0; i < bluePlayers[index].transform.Find("Champion_Portrait").transform.childCount; i++)
        {
            bluePlayers[index].transform.Find("Champion_Portrait").transform.GetChild(i).gameObject.SetActive(false);
        }
        bluePlayers[index].transform.Find("Champion_Portrait").transform.GetChild(playerManager.GetChampionID()).gameObject.SetActive(true);
        TMP_Text championID_Text = bluePlayers[index].transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>();
        championID_Text.text = playerManager.GetChampionID().ToString();

        // SET PLAYER HEALTH
        Slider playerHealthSlider = bluePlayers[index].transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
        playerHealthSlider.maxValue = playerManager.GetMaxHealth();
        playerHealthSlider.value = playerManager.currentHealth;

        if (resetStats)
        {
            // RESET PLAYER STATS
            Text kills_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
            kills_Text.text = "00";
            Text deaths_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
            deaths_Text.text = "00";
            Text assists_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
            assists_Text.text = "00";
            Text bases_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
            bases_Text.text = "00";
            Text flags_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
            flags_Text.text = "00";

            Text stats_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
            stats_Text.text = "00/00/00";
        }
        else
        {
            // SET PLAYER STATS
            Text kills_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().kills < 10)
                kills_Text.text = "0" + player.GetComponent<PlayerStats>().kills.ToString();
            else
                kills_Text.text = player.GetComponent<PlayerStats>().kills.ToString();

            Text deaths_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().deaths < 10)
                deaths_Text.text = "0" + player.GetComponent<PlayerStats>().deaths.ToString();
            else
                deaths_Text.text = player.GetComponent<PlayerStats>().deaths.ToString();

            Text assists_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().assists < 10)
                assists_Text.text = "0" + player.GetComponent<PlayerStats>().assists.ToString();
            else
                assists_Text.text = player.GetComponent<PlayerStats>().assists.ToString();

            Text bases_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().bases < 10)
                bases_Text.text = "0" + player.GetComponent<PlayerStats>().bases.ToString();
            else
                bases_Text.text = player.GetComponent<PlayerStats>().bases.ToString();

            Text flags_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().capturedFlags < 10)
                flags_Text.text = "0" + player.GetComponent<PlayerStats>().capturedFlags.ToString();
            else
                flags_Text.text = player.GetComponent<PlayerStats>().capturedFlags.ToString();

            Text stats_Text = bluePlayers[index].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
            stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);
        }

        // SET FLAG ICON INACTIVE
        GameObject flag_Icon = bluePlayers[index].transform.Find("Flag_Icon").gameObject;
        flag_Icon.SetActive(false);

        bluePlayers[index].SetActive(true);
    }

    public void AddRedPlayer(GameObject player, int index, string playerName, uint clientInstanceID, uint rootPlayerID, bool resetStats)
    {
        PlayerManager playerManager = player.GetComponent<PlayerManager>();

        if (index < 0)
            index = 0;

        // SET PLAYER NAME
        TMP_Text playerName_Text = redPlayers[index].transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
        playerName_Text.text = playerName;

        // SET CLIENTINSTANCE ID
        TMP_Text clientInstance_Text = redPlayers[index].transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
        clientInstance_Text.text = clientInstanceID.ToString();

        // SET PLAYER ID
        TMP_Text playerID_Text = redPlayers[index].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
        playerID_Text.text = player.GetComponent<NetworkIdentity>().netId.ToString();

        // SET CHAMPION PORTRAIT
        for (int i = 0; i < redPlayers[index].transform.Find("Champion_Portrait").transform.childCount; i++)
        {
            redPlayers[index].transform.Find("Champion_Portrait").transform.GetChild(i).gameObject.SetActive(false);
        }
        redPlayers[index].transform.Find("Champion_Portrait").transform.GetChild(playerManager.GetChampionID()).gameObject.SetActive(true);
        TMP_Text championID_Text = redPlayers[index].transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>();
        championID_Text.text = playerManager.GetChampionID().ToString();

        // SET PLAYER HEALTH
        Slider playerHealthSlider = redPlayers[index].transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
        playerHealthSlider.maxValue = playerManager.GetMaxHealth();
        playerHealthSlider.value = playerManager.currentHealth;

        if (resetStats)
        {
            // RESET PLAYER STATS
            Text kills_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
            kills_Text.text = "00";
            Text deaths_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
            deaths_Text.text = "00";
            Text assists_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
            assists_Text.text = "00";
            Text bases_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
            bases_Text.text = "00";
            Text flags_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
            flags_Text.text = "00";

            Text stats_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
            stats_Text.text = "00/00/00";
        }
        else
        {
            // SET PLAYER STATS
            Text kills_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().kills < 10)
                kills_Text.text = "0" + player.GetComponent<PlayerStats>().kills.ToString();
            else
                kills_Text.text = player.GetComponent<PlayerStats>().kills.ToString();

            Text deaths_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().deaths < 10)
                deaths_Text.text = "0" + player.GetComponent<PlayerStats>().deaths.ToString();
            else
                deaths_Text.text = player.GetComponent<PlayerStats>().deaths.ToString();

            Text assists_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().assists < 10)
                assists_Text.text = "0" + player.GetComponent<PlayerStats>().assists.ToString();
            else
                assists_Text.text = player.GetComponent<PlayerStats>().assists.ToString();

            Text bases_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().bases < 10)
                bases_Text.text = "0" + player.GetComponent<PlayerStats>().bases.ToString();
            else
                bases_Text.text = player.GetComponent<PlayerStats>().bases.ToString();

            Text flags_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
            if (player.GetComponent<PlayerStats>().capturedFlags < 10)
                flags_Text.text = "0" + player.GetComponent<PlayerStats>().capturedFlags.ToString();
            else
                flags_Text.text = player.GetComponent<PlayerStats>().capturedFlags.ToString();

            Text stats_Text = redPlayers[index].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
            stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);
        }

        // SET FLAG ICON INACTIVE
        GameObject flag_Icon = redPlayers[index].transform.Find("Flag_Icon").gameObject;
        flag_Icon.SetActive(false);

        redPlayers[index].SetActive(true);
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        DisableBoard();     // Disable on Server & Clients

        if (isServer)
        {
            PlayerManager.OnPlayerSpawned += PlayerManager_OnPlayerSpawned;
            GameManager.OnStartGame += GameManager_OnStartGame;
        }
    }

    private void OnDisable()
    {
        if (isServer)
        {
            PlayerManager.OnPlayerSpawned -= PlayerManager_OnPlayerSpawned;
            GameManager.OnStartGame -= GameManager_OnStartGame;
        }
    }



    // ***** EVENT CALLBACK METHODS *****

    [Server]
    private void GameManager_OnStartGame(GameData gameData)
    {
        if(gameData.sceneHandle == gameObject.scene.handle)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
            foreach (GameObject player in bluePlayers)
            {
                PlayerStats_UpdateKills(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateDeaths(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateAssists(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateBases(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateFlags(player.GetComponent<NetworkIdentity>().netId, 0);
            }
            foreach (GameObject player in redPlayers)
            {
                PlayerStats_UpdateKills(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateDeaths(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateAssists(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateBases(player.GetComponent<NetworkIdentity>().netId, 0);
                PlayerStats_UpdateFlags(player.GetComponent<NetworkIdentity>().netId, 0);
            }
        }
    }

    [Server]
    private void PlayerManager_OnPlayerSpawned(PlayerSpawnData playerData)
    {
        if (playerData.team == Team.BLUE)
            RpcAddBluePlayer(playerData.playerID, gameManager.bluePlayers.Count - 1, playerData.playerName, playerData.clientIstanceID);
        else
            RpcAddRedPlayer(playerData.playerID, gameManager.redPlayers.Count - 1, playerData.playerName, playerData.clientIstanceID);
    }



    // ***** PUBLIC METHODS - UPDATE UI (SERVER) *****

    [Server]
    public void PlayerStats_UpdateKills(uint playerID, int kills)
    {
        RpcUpdateKillsPlayer(playerID, kills);
    }

    [Server]
    public void PlayerStats_UpdateBases(uint playerID, int bases)
    {
        RpcUpdateBasesPlayer(playerID, bases);
    }

    [Server]
    public void PlayerStats_UpdateFlags(uint playerID, int flags)
    {
        RpcUpdateFlagsPlayer(playerID, flags);
    }

    [Server]
    public void PlayerStats_UpdateDeaths(uint playerID, int deaths)
    {
        RpcUpdateDeathsPlayer(playerID, deaths);
    }

    [Server]
    public void PlayerStats_UpdateAssists(uint playerID, int assists)
    {
        RpcUpdateAssistsPlayer(playerID, assists);
    }

    [Server]
    public void PlayerManager_UpdatePlayerHealth(uint playerID, int currentHealth)
    {
        RpcUpdatePlayerHealth(playerID, currentHealth);
    }

    [Server]
    public void PlayerManager_LeaveGame(uint playerID)
    {
        RpcLeaveGame(playerID);
    }

    [Server]
    public void PlayerManager_SwitchTeam(uint playerID, uint clientIstanceID)
    {
        RpcSwitchTeam(playerID, clientIstanceID);
    }

    [Server]
    public void CarryFlag(uint playerID)
    {
        RpcCarryFlag(playerID);
    }

    [Server]
    public void DroppedOrCapturedFlag(uint playerID)
    {
        RpcDroppedOrCapturedFlag(playerID);
    }



    // ***** PRIVATE METHODS - UPDATE UI (CLIENT RPCs) *****

    [ClientRpc]
    private void RpcAddBluePlayer(uint playerID, int index, string playerName, uint clientInstanceID)
    {
        // Find Player
        GameObject targetPlayer = FindPlayer(playerID);

        // Player Found
        if (targetPlayer != null)
            AddBluePlayer(targetPlayer, index, playerName, clientInstanceID, targetPlayer.GetComponent<NetworkIdentity>().netId, false);
        else
            Debug.Log("Player Not Found: " + playerID);
    }

    [ClientRpc]
    private void RpcAddRedPlayer(uint playerID, int index, string playerName, uint clientInstanceID)
    {
        // Find Player
        GameObject targetPlayer = FindPlayer(playerID);

        // Player Found
        if (targetPlayer != null)
            AddRedPlayer(targetPlayer, index, playerName, clientInstanceID, targetPlayer.GetComponent<NetworkIdentity>().netId, false);
        else
            Debug.Log("Player Not Found: " + playerID);
    }

    [ClientRpc]
    public void RpcUpdateKillsPlayer(uint playerID, int kills)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach(GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text kills_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                    if (kills < 10)
                        kills_Text.text = "0" + kills.ToString();
                    else
                        kills_Text.text = kills.ToString();

                    Text deaths_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
                    Text assists_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();

                    Text stats_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                    stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);

                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text kills_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                    if (kills < 10)
                        kills_Text.text = "0" + kills.ToString();
                    else
                        kills_Text.text = kills.ToString();

                    Text deaths_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
                    Text assists_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();

                    Text stats_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                    stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);

                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    public void RpcUpdateBasesPlayer(uint playerID, int bases)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text bases_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                    if (bases < 10)
                        bases_Text.text = "0" + bases.ToString();
                    else
                        bases_Text.text = bases.ToString();

                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text bases_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                    if (bases < 10)
                        bases_Text.text = "0" + bases.ToString();
                    else
                        bases_Text.text = bases.ToString();

                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    public void RpcUpdateFlagsPlayer(uint playerID, int flags)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text flags_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                    if (flags < 10)
                        flags_Text.text = "0" + flags.ToString();
                    else
                        flags_Text.text = flags.ToString();

                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text flags_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                    if (flags < 10)
                        flags_Text.text = "0" + flags.ToString();
                    else
                        flags_Text.text = flags.ToString();

                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    public void RpcUpdateDeathsPlayer(uint playerID, int deaths)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text deaths_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
                    if (deaths < 10)
                        deaths_Text.text = "0" + deaths.ToString();
                    else
                        deaths_Text.text = deaths.ToString();

                    Text kills_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                    Text assists_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();

                    Text stats_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                    stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);
                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text deaths_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
                    if (deaths < 10)
                        deaths_Text.text = "0" + deaths.ToString();
                    else
                        deaths_Text.text = deaths.ToString();

                    Text kills_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                    Text assists_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();

                    Text stats_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                    stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);
                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    public void RpcUpdateAssistsPlayer(uint playerID, int assists)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text assists_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
                    if (assists < 10)
                        assists_Text.text = "0" + assists.ToString();
                    else
                        assists_Text.text = assists.ToString();

                    Text kills_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                    Text deaths_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();

                    Text stats_Text = bluePlayers[indexBlue].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                    stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);

                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    Text assists_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
                    if (assists < 10)
                        assists_Text.text = "0" + assists.ToString();
                    else
                        assists_Text.text = assists.ToString();

                    Text kills_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                    Text deaths_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();

                    Text stats_Text = redPlayers[indexRed].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                    stats_Text.text = string.Format("{0}/{1}/{2}", kills_Text.text, deaths_Text.text, assists_Text.text);
                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    public void RpcUpdatePlayerHealth(uint playerID, int currentHealth)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    // SET PLAYER HEALTH
                    Slider playerHealthSlider = bluePlayers[indexBlue].transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
                    playerHealthSlider.value = currentHealth;
                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    // SET PLAYER HEALTH
                    Slider playerHealthSlider = redPlayers[indexRed].transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
                    playerHealthSlider.value = currentHealth;
                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    private void RpcLeaveGame(uint playerID)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    bluePlayers[indexBlue].SetActive(false);

                    // RESET PLAYER ID
                    playerID_Text.text = "";

                    UpdateBluePlayers(indexBlue);
                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    redPlayers[indexRed].SetActive(false);

                    // RESET PLAYER ID
                    playerID_Text.text = "";

                    UpdateRedPlayers(indexRed);
                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    private void RpcSwitchTeam(uint playerID, uint clientIstanceID)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    bluePlayers[indexBlue].SetActive(false);

                    // RESET PLAYER ID
                    playerID_Text.text = "";

                    // RESET CLIENT INSTANCE ID
                    TMP_Text clientInstanceID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
                    clientInstanceID_Text.text = "";

                    UpdateBluePlayers(indexBlue);
                    AddRedPlayer(targetPlayer, gameManager.redPlayers.Count - 1, targetPlayer.GetComponent<PlayerManager>().playerName, clientIstanceID, targetPlayer.GetComponent<NetworkIdentity>().netId, true);
                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    redPlayers[indexRed].SetActive(false);

                    // RESET PLAYER ID
                    playerID_Text.text = "";

                    // RESET CLIENT INSTANCE ID
                    TMP_Text clientInstanceID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
                    clientInstanceID_Text.text = "";

                    UpdateRedPlayers(indexRed);
                    AddBluePlayer(targetPlayer, gameManager.bluePlayers.Count - 1, targetPlayer.GetComponent<PlayerManager>().playerName, clientIstanceID, targetPlayer.GetComponent<NetworkIdentity>().netId, true);
                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    private void RpcCarryFlag(uint playerID)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    bluePlayers[indexBlue].transform.Find("Flag_Icon").gameObject.SetActive(true);
                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    redPlayers[indexRed].transform.Find("Flag_Icon").gameObject.SetActive(true);
                    return;
                }
            }
            indexRed++;
        }
    }

    [ClientRpc]
    private void RpcDroppedOrCapturedFlag(uint playerID)
    {
        GameObject targetPlayer = FindPlayer(playerID);

        if (targetPlayer == null)
        {
            Debug.Log("TARGET PLAYER == NULL");
            return;
        }

        int indexBlue = 0;
        foreach (GameObject ob in bluePlayers)
        {
            TMP_Text playerID_Text = bluePlayers[indexBlue].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    bluePlayers[indexBlue].transform.Find("Flag_Icon").gameObject.SetActive(false);
                    return;
                }
            }
            indexBlue++;
        }
        int indexRed = 0;
        foreach (GameObject ob in redPlayers)
        {
            TMP_Text playerID_Text = redPlayers[indexRed].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
            if (!playerID_Text.text.Equals(""))
            {
                if (uint.Parse(playerID_Text.text) == playerID)
                {
                    redPlayers[indexRed].transform.Find("Flag_Icon").gameObject.SetActive(false);
                    return;
                }
            }
            indexRed++;
        }
    }



    // ***** HELPER METHODS *****

    private GameObject FindPlayer(uint playerID)
    {
        GameObject targetPlayer = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == playerID)
                targetPlayer = player;
        }
        if (targetPlayer == null)
        {
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    targetPlayer = player;
            }
        }

        return targetPlayer;
    }

    private void UpdateBluePlayers(int index)
    {
        List<ActivePlayer> activePlayers = new List<ActivePlayer>();

        for (int i = 0; i < bluePlayers.Length; i++)
        {
            if (bluePlayers[i].activeInHierarchy)
                activePlayers.Add(new ActivePlayer(i, bluePlayers[i]));
        }

        for (int i = 0; i < activePlayers.Count; i++)
        {
            if (activePlayers[i].currentIndex > i)
            {
                // GET PLAYER NAME
                string playerName = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>().text;

                // GET PLAYER ID
                uint playerID = uint.Parse(activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>().text);
                uint clientInstanceID = uint.Parse(activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>().text);
                int championID = int.Parse(activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>().text);

                // RESET PLAYER ID
                TMP_Text playerID_Text = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
                playerID_Text.text = "";

                // RESET CLIENT INSTANCE ID
                TMP_Text clientInstanceID_Text = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
                clientInstanceID_Text.text = "";

                // RESET CHAMPION ID AND PORTRAIT
                TMP_Text championID_Text = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>();
                championID_Text.text = "";
                activePlayers[i].player.transform.Find("Champion_Portrait").transform.GetChild(championID).gameObject.SetActive(false);

                // GET PLAYER HEALTH
                Slider playerHealthSlider = activePlayers[i].player.transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
                float maxHealth = playerHealthSlider.maxValue;
                float currentHealth = playerHealthSlider.value;

                // GET PLAYER STATS
                string kills = activePlayers[i].player.transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>().text;
                string deaths = activePlayers[i].player.transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>().text;
                string assists = activePlayers[i].player.transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>().text;
                string flags = activePlayers[i].player.transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>().text;
                string bases = activePlayers[i].player.transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>().text;

                // GET FLAG ICON INACTIVE
                bool flag = activePlayers[i].player.transform.Find("Flag_Icon").gameObject.activeInHierarchy;

                // Set Player inactive
                activePlayers[i].player.SetActive(false);

                // SET PLAYER NAME
                TMP_Text playerName_Text = bluePlayers[i].transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
                playerName_Text.text = playerName;

                // SET PLAYER ID
                TMP_Text playerID_Text_2 = bluePlayers[i].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
                playerID_Text_2.text = playerID.ToString();

                // SET CLIENT INSTANCE ID
                TMP_Text clientInstanceID_Text_2 = bluePlayers[i].transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
                clientInstanceID_Text_2.text = clientInstanceID.ToString();

                // SET CHAMPION ID AND PORTRAIT
                TMP_Text championID_Text_2 = bluePlayers[i].transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>();
                championID_Text_2.text = championID.ToString();
                for (int j = 0; j < bluePlayers[i].transform.Find("Champion_Portrait").transform.childCount; j++)
                {
                    bluePlayers[i].transform.Find("Champion_Portrait").transform.GetChild(j).gameObject.SetActive(false);
                }
                bluePlayers[i].transform.Find("Champion_Portrait").transform.GetChild(championID).gameObject.SetActive(true);

                // SET PLAYER HEALTH
                Slider playerHealthSlider2 = bluePlayers[i].transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
                playerHealthSlider2.maxValue = maxHealth;
                playerHealthSlider2.value = currentHealth;

                // SET PLAYER STATS
                Text kills_Text = bluePlayers[i].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                kills_Text.text = kills;
                Text deaths_Text = bluePlayers[i].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
                deaths_Text.text = deaths;
                Text assists_Text = bluePlayers[i].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
                assists_Text.text = assists;
                Text stats_Text = bluePlayers[i].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                stats_Text.text = string.Format("{0}/{1}/{2}", kills, deaths, assists);

                // Flags and Bases Stats
                Text flags_Text = bluePlayers[i].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                flags_Text.text = flags;
                Text bases_Text = bluePlayers[i].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                bases_Text.text = bases;

                // SET FLAG ICON INACTIVE
                GameObject flag_Icon = bluePlayers[i].transform.Find("Flag_Icon").gameObject;
                flag_Icon.SetActive(flag);

                bluePlayers[i].SetActive(true);
            }            
        }
    }

    private void UpdateRedPlayers(int index)
    {
        List<ActivePlayer> activePlayers = new List<ActivePlayer>();

        for (int i = 0; i < redPlayers.Length; i++)
        {
            if (redPlayers[i].activeInHierarchy)
                activePlayers.Add(new ActivePlayer(i, redPlayers[i]));
        }

        for (int i = 0; i < activePlayers.Count; i++)
        {
            if (activePlayers[i].currentIndex > i)
            {
                // GET PLAYER NAME
                string playerName = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>().text;

                // GET PLAYER ID
                uint playerID = uint.Parse(activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>().text);
                uint clientInstanceID = uint.Parse(activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>().text);
                int championID = int.Parse(activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>().text);

                // RESET PLAYER ID
                TMP_Text playerID_Text = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
                playerID_Text.text = "";

                // RESET CLIENT INSTANCE ID
                TMP_Text clientInstanceID_Text = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
                clientInstanceID_Text.text = "";

                // RESET CHAMPION ID AND PORTRAIT
                TMP_Text championID_Text = activePlayers[i].player.transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>();
                championID_Text.text = "";
                activePlayers[i].player.transform.Find("Champion_Portrait").transform.GetChild(championID).gameObject.SetActive(false);

                // GET PLAYER HEALTH
                Slider playerHealthSlider = activePlayers[i].player.transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
                float maxHealth = playerHealthSlider.maxValue;
                float currentHealth = playerHealthSlider.value;

                // GET PLAYER STATS
                string kills = activePlayers[i].player.transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>().text;
                string deaths = activePlayers[i].player.transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>().text;
                string assists = activePlayers[i].player.transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>().text;
                string flags = activePlayers[i].player.transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>().text;
                string bases = activePlayers[i].player.transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>().text;

                // GET FLAG ICON INACTIVE
                bool flag = activePlayers[i].player.transform.Find("Flag_Icon").gameObject.activeInHierarchy;

                // Set Player inactive
                activePlayers[i].player.SetActive(false);

                // SET PLAYER NAME
                TMP_Text playerName_Text = redPlayers[i].transform.Find("Player_Name_Label").transform.Find("Player_Name").GetComponent<TMP_Text>();
                playerName_Text.text = playerName;

                // SET PLAYER ID
                TMP_Text playerID_Text_2 = redPlayers[i].transform.Find("Player_Name_Label").transform.Find("Player_ID").GetComponent<TMP_Text>();
                playerID_Text_2.text = playerID.ToString();

                // SET CLIENT INSTANCE ID
                TMP_Text clientInstanceID_Text_2 = redPlayers[i].transform.Find("Player_Name_Label").transform.Find("ClientInstance_ID").GetComponent<TMP_Text>();
                clientInstanceID_Text_2.text = clientInstanceID.ToString();

                // SET CHAMPION ID AND PORTRAIT
                TMP_Text championID_Text_2 = redPlayers[i].transform.Find("Player_Name_Label").transform.Find("Champion_ID").GetComponent<TMP_Text>();
                championID_Text_2.text = championID.ToString();
                for (int j = 0; j < redPlayers[i].transform.Find("Champion_Portrait").transform.childCount; j++)
                {
                    redPlayers[i].transform.Find("Champion_Portrait").transform.GetChild(j).gameObject.SetActive(false);
                }
                redPlayers[i].transform.Find("Champion_Portrait").transform.GetChild(championID).gameObject.SetActive(true);

                // SET PLAYER HEALTH
                Slider playerHealthSlider2 = redPlayers[i].transform.Find("Player_Health_Slider").gameObject.GetComponent<Slider>();
                playerHealthSlider2.maxValue = maxHealth;
                playerHealthSlider2.value = currentHealth;

                // SET PLAYER STATS
                Text kills_Text = redPlayers[i].transform.Find("Player_Score").transform.Find("Kills").GetComponent<Text>();
                kills_Text.text = kills;
                Text deaths_Text = redPlayers[i].transform.Find("Player_Score").transform.Find("Deaths").GetComponent<Text>();
                deaths_Text.text = deaths;
                Text assists_Text = redPlayers[i].transform.Find("Player_Score").transform.Find("Assists").GetComponent<Text>();
                assists_Text.text = assists;
                Text stats_Text = redPlayers[i].transform.Find("Player_Score").transform.Find("Stats_String").GetComponent<Text>();
                stats_Text.text = string.Format("{0}/{1}/{2}", kills, deaths, assists);

                // Flags and Bases Stats
                Text flags_Text = redPlayers[i].transform.Find("Player_Score").transform.Find("CapturedFlags").GetComponent<Text>();
                flags_Text.text = flags;
                Text bases_Text = redPlayers[i].transform.Find("Player_Score").transform.Find("CapturedBases").GetComponent<Text>();
                bases_Text.text = bases;

                // SET FLAG ICON INACTIVE
                GameObject flag_Icon = redPlayers[i].transform.Find("Flag_Icon").gameObject;
                flag_Icon.SetActive(flag);

                redPlayers[i].SetActive(true);
            }
        }
    }

    private void DisableBoard()
    {
        foreach (GameObject ob in bluePlayers)
            DisablePlayer(ob);

        foreach (GameObject ob in redPlayers)
            DisablePlayer(ob);
    }

    private void DisablePlayer(GameObject player)
    {
        player.SetActive(false);
    }
}

public class ActivePlayer
{
    public int currentIndex = 0;
    public GameObject player;

    public ActivePlayer(int currentIndex, GameObject player)
    {
        this.currentIndex = currentIndex;
        this.player = player;
    }
}
