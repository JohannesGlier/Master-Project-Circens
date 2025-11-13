using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UILobby : MonoBehaviour
{
    public static UILobby instance;

    [Header("Host Join")]
    [SerializeField]
    private InputField joinMatchInput;
    [SerializeField]
    private List<Selectable> lobbySelectables = new List<Selectable>();
    [SerializeField]
    private Canvas lobbyCanvas;
    [SerializeField]
    private Canvas searchCanvas;

    [Header("Lobby")]
    [SerializeField]
    private Transform UIPlayerParent;
    [SerializeField]
    private GameObject UIPlayerPrefab;
    [SerializeField]
    private Text matchIDText;
    [SerializeField]
    private GameObject beginGameButton;

    GameObject playerLobbyUI;

    bool searching = false;

    private void Start()
    {
        instance = this;
    }

    public void Test()
    {
        Player.localPlayer.JoinGame2();
    }

    public void HostPrivate()
    {
        joinMatchInput.interactable = false;

        lobbySelectables.ForEach(x => x.interactable = false);

        Player.localPlayer.HostGame(false);
    }

    /**
     * Wird von StartGame Button ausgeführt
     */
    public void HostPublic()
    {
        joinMatchInput.interactable = false;

        lobbySelectables.ForEach(x => x.interactable = false);

        Player.localPlayer.HostGame(true);
    }

    public void HostSuccess(bool success, string matchID)
    {
        if (success)
        {
            lobbyCanvas.enabled = true;

            if (playerLobbyUI != null)
                Destroy(playerLobbyUI);
            playerLobbyUI = SpawnPlayerUIPrefab(Player.localPlayer);

            matchIDText.text = matchID;
            beginGameButton.SetActive(true);
        }
        else
        {
            joinMatchInput.interactable = true;
            lobbySelectables.ForEach(x => x.interactable = true);
        }
    }

    public void Join()
    {
        joinMatchInput.interactable = false;
        lobbySelectables.ForEach(x => x.interactable = false);

        Player.localPlayer.JoinGame(joinMatchInput.text.ToUpper());
    }

    public void JoinSuccess(bool success, string matchID)
    {
        if (success)
        {
            lobbyCanvas.enabled = true;
            beginGameButton.SetActive(false);

            if (playerLobbyUI != null)
                Destroy(playerLobbyUI);
            playerLobbyUI = SpawnPlayerUIPrefab(Player.localPlayer);
            matchIDText.text = matchID;
        }
        else
        {
            joinMatchInput.interactable = true;
            lobbySelectables.ForEach(x => x.interactable = true);
        }
    }

    public GameObject SpawnPlayerUIPrefab(Player player)
    {
        GameObject newUIPlayer = Instantiate(UIPlayerPrefab, UIPlayerParent);
        newUIPlayer.GetComponent<UIPlayer>().SetPlayer(player);
        newUIPlayer.transform.SetSiblingIndex(player.playerIndex - 1);
        return newUIPlayer;
    }

    public void BeginGame()
    {
        Player.localPlayer.BeginGame();
    }

    public void SearchGame()
    {
        Debug.Log($"Searching for game");
        searchCanvas.enabled = true;
        StartCoroutine(SearchingForGame());
    }

    private IEnumerator SearchingForGame()
    {
        searching = true;
        float currentTime = 1;
        while (searching)
        {
            if (currentTime > 0)
                currentTime -= Time.deltaTime;
            else
            {
                currentTime = 1;
                Player.localPlayer.SearchGame();
            }
            yield return null;
        }
    }

    public void SearchSuccess(bool success, string matchID)
    {      
        if (success) {
            searchCanvas.enabled = false;
            JoinSuccess(success, matchID);
            searching = false;
        }             
    }

    public void SearchCancel()
    {
        searchCanvas.enabled = false;
        searching = false;
        lobbySelectables.ForEach(x => x.interactable = true);
    }

    public void DisconnectLobby()
    {
        if (playerLobbyUI != null)
            Destroy(playerLobbyUI);
        Player.localPlayer.DisconnectGame();

        lobbyCanvas.enabled = false;
        lobbySelectables.ForEach(x => x.interactable = true);
        beginGameButton.SetActive(false);
    }
}
