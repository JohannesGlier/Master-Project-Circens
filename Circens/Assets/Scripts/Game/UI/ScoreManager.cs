using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using UnityEngine.UI;
using System;
using TMPro;

public class ScoreManager : NetworkBehaviour
{
    // EVENTS
    public static event Action<GameOverData> OnGameOver;

    // INSPECTOR VARIABLES
    [Header("UI References")]
    [SerializeField]
    public TMP_Text redScoreText;
    [SerializeField]
    public TMP_Text blueScoreText;
    [SerializeField]
    private Slider redScoreSlider;
    [SerializeField]
    private Slider blueScoreSlider;
    [SerializeField]
    public TMP_Text redBaseScoreText;
    [SerializeField]
    public TMP_Text blueBaseScoreText;
    [SerializeField]
    public Text announcerText;
    [SerializeField]
    public Text respawnText;

    [Header("Global Score")]

    // SYNC VARS
    [SyncVar] public int redScore = 0;
    [SyncVar] public int blueScore = 0;

    // PUBLIC VARIABLES
    public int redTeamBaseBonus = 1;
    public int blueTeamBaseBonus = 1;

    // PRIVATE VARIABLES
    private int touchedRedFlagTickets = 0;
    private int touchedBlueFlagTickets = 0;



    // ***** UNITY METHODS *****

    private void Start()
    {
        redScoreSlider.maxValue = GameManager.WINNING_SCORE;
        blueScoreSlider.maxValue = GameManager.WINNING_SCORE;

        redScoreSlider.value = redScore;
        blueScoreSlider.value = blueScore;

        redScoreText.text = redScore.ToString();
        blueScoreText.text = blueScore.ToString();

        if (isServer)
        {
            FlagManager.OnFlagTouched += FlagManager_OnFlagTouched;
            FlagManager.OnFlagCaptured += FlagManager_OnFlagCaptured;
            FlagManager.OnFlagReturned += FlagManager_OnFlagReturned;
            FlagManager.OnFlagDropped += FlagManager_OnFlagDropped;
            Base.OnTicketForBase += Base_OnTicketForBase;
            Base.OnBaseCaptured += Base_OnBaseCaptured;
            GameManager.OnStartGame += GameManager_OnStartGame;
        }

        PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
    }

    private void OnDisable()
    {
        if (isServer)
        {
            FlagManager.OnFlagTouched -= FlagManager_OnFlagTouched;
            FlagManager.OnFlagCaptured -= FlagManager_OnFlagCaptured;
            FlagManager.OnFlagReturned -= FlagManager_OnFlagReturned;
            FlagManager.OnFlagDropped -= FlagManager_OnFlagDropped;
            Base.OnTicketForBase -= Base_OnTicketForBase;
            Base.OnBaseCaptured -= Base_OnBaseCaptured;
            GameManager.OnStartGame -= GameManager_OnStartGame;
        }

        PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
    }



    // ***** EVENT CALLBACK METHODS *****

    [Client]
    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        StartCoroutine(ShowRespawnMessage());
    }

    [Server]
    private void Base_OnTicketForBase(BaseTicketData ticketData)
    {
        if (ticketData.sceneHandle == gameObject.scene.handle)
            UpdateGlobalStats_Ticket(ticketData.redTeam, ticketData.ticketAmount);
    }

    [Server]
    private void Base_OnBaseCaptured(BaseCapturedData baseCapturedData)
    {
        if (baseCapturedData.sceneHandle == gameObject.scene.handle)
        {
            UpdatePlayerStatsBases(baseCapturedData.playerIDs);

            // Show Announcer Message ("Winter Team Takes the Flag")
            if (baseCapturedData.redBase)
                RpcShowAnnouncerMessage("Summer Team Captures Base!");
            else
                RpcShowAnnouncerMessage("Winter Team Captures Base!");
        }
    }

    [Server]
    private void FlagManager_OnFlagDropped(FlagData flagData)
    {
        if (flagData.sceneHandle == gameObject.scene.handle)
        {
            // Show Announcer Message ("Winter Team Dropped the Flag")
            if (flagData.redFlag)
                RpcShowAnnouncerMessage("Winter Team Dropped the Flag!");
            else
                RpcShowAnnouncerMessage("Summer Team Dropped the Flag!");
        }
    }

    [Server]
    private void FlagManager_OnFlagTouched(FlagData flagData)
    {
        if (flagData.sceneHandle == gameObject.scene.handle)
        {
            // Update Global Stats 
            UpdateGlobalStats_FlagTouched(flagData.redFlag);

            // Update Player Stats
            UpdatePlayerScoreStats(false, flagData);

            // Show Announcer Message ("Winter Team Takes the Flag")
            if(flagData.redFlag)
                RpcShowAnnouncerMessage("Winter Team Takes the Flag!");
            else
                RpcShowAnnouncerMessage("Summer Team Takes the Flag!");
        }
    }

    [Server]
    private void FlagManager_OnFlagCaptured(FlagData flagData)
    {
        if (flagData.sceneHandle == gameObject.scene.handle)
        {
            // Update Global Stats 
            UpdateGlobalStats_FlagCaptured(flagData.redFlag);

            // Update Player Stats
            UpdatePlayerScoreStats(true, flagData);

            // Play Sound Effect
            StartCoroutine(PlayCapturedTheFlagSound());
        }
    }

    [Server]
    private void FlagManager_OnFlagReturned(FlagData flagData)
    {
        if (flagData.sceneHandle == gameObject.scene.handle)
        {
            // Update Global Stats 
            UpdateGlobalStats_FlagReturned(flagData.redFlag);

            // Update Player Stats
            UpdatePlayerScoreStats(true, flagData);

            // Play Sound Effect
            StartCoroutine(PlayDeniedTheFlagSound());

            // Show Announcer Message ("Denied Flag")
            RpcShowAnnouncerMessage("Denied Flag!");
        }
    }

    [Server]
    public void PlayerManager_OnPlayerKilled(bool redFlag, uint[] assistIDs, uint killerPlayerID, uint killedPlayerID)
    {
        // Update Global Stats
        UpdateGlobalStats_Score(redFlag, assistIDs.Length);

        // Update Player Stats
        UpdatePlayerKillStats(killerPlayerID);
        UpdatePlayerDeathStats(killedPlayerID);
        UpdatePlayerAssistStats(assistIDs);
    }

    [Server]
    public void GameManager_OnStartGame(GameData gameData)
    {
        if(gameData.sceneHandle == gameObject.scene.handle)
            ResetGlobalScore();
    }



    // ***** UPDATE GLOBAL STATS *****

    [Server]
    private void UpdateGlobalStats_Ticket(bool redTeam, int ticketAmount)
    {
        if (redTeam)
            redScore += ticketAmount * redTeamBaseBonus;
        else
            blueScore += ticketAmount * blueTeamBaseBonus;

        RpcUpdateScoreText(redScore, blueScore);
        CheckGameOverCondition();
    }

    [Server]
    private void UpdateGlobalStats_FlagTouched(bool redFlag)
    {
        if (redFlag)
        {
            if (redScore < GameManager.TOUCHING_FLAG_TICKETS)           
                touchedRedFlagTickets = redScore;
            else
                touchedRedFlagTickets = GameManager.TOUCHING_FLAG_TICKETS;

            redScore -= touchedRedFlagTickets;
        }
        else
        {
            if (blueScore < GameManager.TOUCHING_FLAG_TICKETS)
                touchedBlueFlagTickets = blueScore;
            else
                touchedBlueFlagTickets = GameManager.TOUCHING_FLAG_TICKETS;

            blueScore -= touchedBlueFlagTickets;
        } 
     
        RpcUpdateScoreText(redScore, blueScore);
        CheckGameOverCondition();
    }

    [Server]
    private void UpdateGlobalStats_FlagCaptured(bool redFlag)
    {
        if (redFlag)
        {
            redScore += touchedBlueFlagTickets;
            touchedBlueFlagTickets = 0;
        }
        else
        {
            blueScore += touchedRedFlagTickets;
            touchedRedFlagTickets = 0;
        }
        
        RpcUpdateScoreText(redScore, blueScore);
        CheckGameOverCondition();
    }

    [Server]
    private void UpdateGlobalStats_FlagReturned(bool redFlag)
    {
        if (redFlag)
        {
            redScore += touchedRedFlagTickets;
            touchedRedFlagTickets = 0;
        }
        else
        {
            blueScore += touchedBlueFlagTickets;
            touchedBlueFlagTickets = 0;
        }

        RpcUpdateScoreText(redScore, blueScore);
        CheckGameOverCondition();
    }

    [Server]
    private void UpdateGlobalStats_Score(bool redFlag, int assists)
    {
        if (redFlag)
        {
            blueScore += GameManager.KILL_POINTS;
            blueScore += GameManager.ASSIST_POINTS * assists;
        }
        else
        {
            redScore += GameManager.KILL_POINTS;
            redScore += GameManager.ASSIST_POINTS * assists;
        }
      
        RpcUpdateScoreText(redScore, blueScore);
        CheckGameOverCondition();
    }

    [Server]
    private void ResetGlobalScore()
    {
        redScore = 0;
        blueScore = 0;

        RpcUpdateScoreText(redScore, blueScore);
    }

    [Server]
    private void CheckGameOverCondition()
    {
        if (redScore >= GameManager.WINNING_SCORE && OnGameOver != null)
        {
            OnGameOver(new GameOverData(Team.RED, gameObject.scene.handle));
            redScore = GameManager.WINNING_SCORE;
        }
        if (blueScore >= GameManager.WINNING_SCORE && OnGameOver != null)
        {
            OnGameOver(new GameOverData(Team.BLUE, gameObject.scene.handle));
            blueScore = GameManager.WINNING_SCORE;
        }
    }



    // ***** UPDATE PLAYER STATS *****

    [Server]
    private void UpdatePlayerScoreStats(bool captured, FlagData flagData)
    {
        if (captured)
        {
            GameObject targetPlayer = GameManager.FindPlayerByID(flagData.playerID, gameObject.scene.handle);
            if(targetPlayer != null)
                targetPlayer.GetComponent<PlayerStats>().CaptureTheFlag();
        }
        else
        {
            GameObject targetPlayer = GameManager.FindPlayerByID(flagData.playerID, gameObject.scene.handle);
            if (targetPlayer != null)
                targetPlayer.GetComponent<PlayerStats>().TouchingTheFlag();
        }
    }

    [Server]
    private void UpdatePlayerKillStats(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);
        if (targetPlayer != null)
            targetPlayer.GetComponent<PlayerStats>().IncreaseKills();
    }

    [Server]
    private void UpdatePlayerDeathStats(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);
        if (targetPlayer != null)
            targetPlayer.GetComponent<PlayerStats>().IncreaseDeaths();
    }

    [Server]
    private void UpdatePlayerAssistStats(uint[] assistIDs)
    {
        GameObject[] playersBlue = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] playersRed = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject p in playersBlue)
        {
            foreach (uint playerID in assistIDs)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                    p.GetComponent<PlayerStats>().IncreaseAssists();
            }
        }

        foreach (GameObject p in playersRed)
        {
            foreach (uint playerID in assistIDs)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                    p.GetComponent<PlayerStats>().IncreaseAssists();
            }
        }
    }

    [Server]
    private void UpdatePlayerStatsBases(uint[] playerIDs)
    {
        GameObject[] playersBlue = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] playersRed = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject p in playersBlue)
        {
            foreach (uint playerID in playerIDs)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                    p.GetComponent<PlayerStats>().BasePoint();
            }
        }

        foreach (GameObject p in playersRed)
        {
            foreach (uint playerID in playerIDs)
            {
                if (p.GetComponent<NetworkIdentity>().netId == playerID)
                    p.GetComponent<PlayerStats>().BasePoint();
            }
        }
    }



    // ***** SOUND METHODS *****

    [Server]
    private IEnumerator PlayCapturedTheFlagSound()
    {
        yield return new WaitForSecondsRealtime(0.35f);

        GameObject[] playersBlue = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] playersRed = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject p in playersBlue)
        {
            if(p.gameObject.scene.handle == gameObject.scene.handle)
                p.GetComponent<SoundManager>().RpcPlaySoundForMe("Captured_The_Flag", p.transform.position);
        }

        foreach (GameObject p in playersRed)
        {
            if (p.gameObject.scene.handle == gameObject.scene.handle)
                p.GetComponent<SoundManager>().RpcPlaySoundForMe("Captured_The_Flag", p.transform.position);
        }
    }

    [Server]
    private IEnumerator PlayDeniedTheFlagSound()
    {
        yield return new WaitForSecondsRealtime(0.35f);

        GameObject[] playersBlue = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] playersRed = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject p in playersBlue)
        {
            if (p.gameObject.scene.handle == gameObject.scene.handle)
                p.GetComponent<SoundManager>().RpcPlaySoundForMe("Denied_The_Flag", p.transform.position);
        }

        foreach (GameObject p in playersRed)
        {
            if (p.gameObject.scene.handle == gameObject.scene.handle)
                p.GetComponent<SoundManager>().RpcPlaySoundForMe("Denied_The_Flag", p.transform.position);
        }
    }



    // ****** ANNOUNCER MESSAGE METHODS ******

    [ClientRpc]
    private void RpcShowAnnouncerMessage(string message)
    {
        StartCoroutine(ShowAnnouncerMessage(message));
    }

    [Client]
    private IEnumerator ShowAnnouncerMessage(string message)
    {
        announcerText.text = message;

        yield return new WaitForSecondsRealtime(GameManager.FLAG_TIME_TEXT_DURATION);

        announcerText.text = "";
    }



    // ****** RESPAWN MESSAGE METHOD ******

    [Client]
    private IEnumerator ShowRespawnMessage()
    {
        respawnText.text = "Respawn in\n5";
        yield return new WaitForSecondsRealtime(1);
        respawnText.text = "Respawn in\n4";
        yield return new WaitForSecondsRealtime(1);
        respawnText.text = "Respawn in\n3";
        yield return new WaitForSecondsRealtime(1);
        respawnText.text = "Respawn in\n2";
        yield return new WaitForSecondsRealtime(1);
        respawnText.text = "Respawn in\n1";
        yield return new WaitForSecondsRealtime(0.75f);
        respawnText.text = "";
    }



    // ***** UPDATE SCORE TEXT METHOD *****

    [ClientRpc]
    private void RpcUpdateScoreText(int redScore, int blueScore)
    {
        redScoreSlider.value = redScore;
        blueScoreSlider.value = blueScore;

        redScoreText.text = redScore.ToString();
        blueScoreText.text = blueScore.ToString();

        if (redScore >= GameManager.WINNING_SCORE)
        {
            redScoreSlider.value = GameManager.WINNING_SCORE;
            redScoreText.text = GameManager.WINNING_SCORE.ToString();
        }

        if(blueScore >= GameManager.WINNING_SCORE)
        {
            blueScoreSlider.value = GameManager.WINNING_SCORE;
            blueScoreText.text = GameManager.WINNING_SCORE.ToString();
        }
    }
}

public struct GameOverData
{
    public Team winningTeam;
    public int sceneHandle;

    public GameOverData(Team winningTeam, int sceneHandle)
    {
        this.winningTeam = winningTeam;
        this.sceneHandle = sceneHandle;
    }
}
