using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using System;
using PlayFab.ClientModels;
using PlayFab.MultiplayerModels;
using Mirror;
using kcp2k;
using FirstGearGames.FlexSceneManager.LoadUnloadDatas;
using FirstGearGames.FlexSceneManager;
using System.Diagnostics;
using System.IO;
using Apathy;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class ClientStartup : MonoBehaviour
{
	// INSPECTOR VARIABLES
	[Header("Server Region")]
	public AzureRegion region;

	[Header("Network References")]
	public Configuration configuration;
	public ServerStartup serverStartUp;
	public LobbyAndWorldNetworkManager networkManager;
	public TelepathyTransport telepathyTransport;
	public ApathyTransport apathyTransport;
	public KcpTransport kcpTransport;
	public Process myProcess;

	[Header("UI References")]
	public Button playOnlineButton;
	public Button playLocalButton;
	public TMP_Text errorText;

	[Header("Mode")]
	public bool playLocal = false;
	public string localServerPath = "/Builds/Game/LocalServerBuild";

	// PRIVATE VARIABLES
	private bool startedServer = false;



	// ****** UNITY METHODS ******

    public void Start()
    {
		NetworkClient.OnClientFailedToConnect += NetworkClient_OnFailedToConnect;
		Client.OnClientConnected += Client_OnConnected;

		/**
		if (configuration.buildType == BuildType.REMOTE_CLIENT)
		{
			if (configuration.buildId == "")
			{
				throw new Exception("A remote client build must have a buildId. Add it to the Configuration. Get this from your Multiplayer Game Manager in the PlayFab web console.");
			}
			else
			{
				LoginRemoteUser();
			}
		}
		else if (configuration.buildType == BuildType.LOCAL_CLIENT)
		{
			//StartCoroutine(StartLocalServerApplication());	
		}
		**/
	}

    public void OnDisable()
    {
		NetworkClient.OnClientFailedToConnect -= NetworkClient_OnFailedToConnect;
		Client.OnClientConnected -= Client_OnConnected;
	}



	// ****** BUTTON-CLICK METHODS ******

	public void PlayOnline()
    {
		if (configuration.buildType == BuildType.REMOTE_CLIENT)
		{
			if (configuration.buildId == "")
			{
				playOnlineButton.interactable = true;
				playLocalButton.interactable = true;
				errorText.text = "Something went wrong...";
				errorText.color = new Color32(255, 134, 110, 255);
				errorText.enabled = true;

				throw new Exception("A remote client build must have a buildId. Add it to the Configuration. Get this from your Multiplayer Game Manager in the PlayFab web console.");
			}
			else
			{
				errorText.text = "Try to connect...";
				errorText.color = new Color32(0, 161, 153, 255);
				errorText.enabled = true;

				LoginRemoteUser();
			}
		}
	}

    public void PlayLocal()
    {
		playLocal = true;

		networkManager.networkAddress = IPManager.GetIP(ADDRESSFAM.IPv4);
		networkManager.StartClient();
	}

	public void KillServer()
    {
		myProcess.Kill();
    }



	// ****** EVENT CALLBACK METHODS ******

	private void Client_OnConnected()
    {
		startedServer = true;
	}

	private void NetworkClient_OnFailedToConnect()
    {
		Scene scene = SceneManager.GetActiveScene();
		if(scene.name == "Lobby" || scene.name == "Game")
        {
			Application.Quit();
        }

		if (!startedServer && playLocal)
		{
			startedServer = true;
			StartCoroutine(StartLocalServerApplication());
		}

        if (!playLocal && !startedServer)
        {
			playOnlineButton.interactable = true;
			playLocalButton.interactable = true;
			errorText.text = "No Servers available...";
			errorText.color = new Color32(255, 134, 110, 255);
			errorText.enabled = true;
		}
	}



	// ****** HELPER METHODS ******

	private IEnumerator StartLocalServerApplication()
    {
		var stringPath = System.IO.Directory.GetCurrentDirectory() + "/../LocalServerBuild";

#if (UNITY_EDITOR)
		stringPath = System.IO.Directory.GetCurrentDirectory() + localServerPath;
#endif
		
		string directory = Path.GetFullPath(stringPath);
		myProcess = new System.Diagnostics.Process();
		myProcess.StartInfo.WorkingDirectory = directory;
		myProcess.StartInfo.FileName = "Circens.exe";
		myProcess.Start();
		
		yield return new WaitForSeconds(4);

		networkManager.networkAddress = IPManager.GetIP(ADDRESSFAM.IPv4);
		networkManager.StartClient();
	}

    public void OnLoginUserButtonClick()
	{
		if (configuration.buildType == BuildType.REMOTE_CLIENT)
		{
			if (configuration.buildId == "")
			{
				throw new Exception("A remote client build must have a buildId. Add it to the Configuration. Get this from your Multiplayer Game Manager in the PlayFab web console.");
			}
			else
			{
				LoginRemoteUser();
			}
		}
		else if (configuration.buildType == BuildType.LOCAL_CLIENT)
		{
			networkManager.StartClient();
		}
	}

	public void LoginRemoteUser()
	{
		UnityEngine.Debug.Log("[ClientStartUp].LoginRemoteUser");

		//We need to login a user to get at PlayFab API's. 
		LoginWithCustomIDRequest request = new LoginWithCustomIDRequest()
		{
			TitleId = PlayFabSettings.TitleId,		// "DC234"
			CreateAccount = true,
			CustomId = GUIDUtility.getUniqueID()
		};

		PlayFabClientAPI.LoginWithCustomID(request, OnPlayFabLoginSuccess, OnLoginError);
	}

	private void OnLoginError(PlayFabError response)
	{
		UnityEngine.Debug.Log(response.ToString());
	}

	private void OnPlayFabLoginSuccess(LoginResult response)
	{
		UnityEngine.Debug.Log(response.ToString());
		if (configuration.ipAddress == "")
		{   //We need to grab an IP and Port from a server based on the buildId. Copy this and add it to your Configuration.
			RequestMultiplayerServer();
		}
		else
		{
			ConnectRemoteClient();
		}
	}

	private void RequestMultiplayerServer()
	{
		UnityEngine.Debug.Log("[ClientStartUp].RequestMultiplayerServer");
		RequestMultiplayerServerRequest requestData = new RequestMultiplayerServerRequest();
		requestData.BuildId = configuration.buildId;
		requestData.SessionId = System.Guid.NewGuid().ToString();
		requestData.PreferredRegions = new List<string>() { region.ToString() };
		PlayFabMultiplayerAPI.RequestMultiplayerServer(requestData, OnRequestMultiplayerServer, OnRequestMultiplayerServerError);
	}

	private void OnRequestMultiplayerServer(RequestMultiplayerServerResponse response)
	{
		UnityEngine.Debug.Log(response.ToString());
		ConnectRemoteClient(response);
	}

	private void ConnectRemoteClient(RequestMultiplayerServerResponse response = null)
	{
		if (response == null)
		{
			networkManager.networkAddress = configuration.ipAddress;
			telepathyTransport.port = configuration.port;
			apathyTransport.port = configuration.port;
			kcpTransport.Port = configuration.port;
		}
		else
		{
			UnityEngine.Debug.Log("**** ADD THIS TO YOUR CONFIGURATION **** -- IP: " + response.IPV4Address + " Port: " + (ushort)response.Ports[0].Num);
			UnityEngine.Debug.Log("Region: " + response.Region);

			networkManager.networkAddress = response.IPV4Address;
			telepathyTransport.port = (ushort)response.Ports[0].Num;
			apathyTransport.port = (ushort)response.Ports[0].Num;
			kcpTransport.Port = (ushort)response.Ports[0].Num;
		}

		networkManager.StartClient();
	}

	private void OnRequestMultiplayerServerError(PlayFabError error)
	{
		// Hier, wenn man Build Id hat aber der Server noch nicht initialisiert wurde (Deploying)
		playOnlineButton.interactable = true;
		playLocalButton.interactable = true;
		errorText.text = "No Servers available...";
		errorText.color = new Color32(255, 134, 110, 255);
		errorText.enabled = true;

		UnityEngine.Debug.Log(error.ErrorDetails);
	}
}
