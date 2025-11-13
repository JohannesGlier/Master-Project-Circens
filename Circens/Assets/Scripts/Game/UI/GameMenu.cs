using FirstGearGames.LobbyAndWorld.Clients;
using FirstGearGames.LobbyAndWorld.Global.Canvases;
using FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases;
using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameMenu : MonoBehaviour
{
    // SINGLETON
    public static GameMenu Instance;

    // INSPECTOR VARIABLES
    [Header("Menu State")]
    public bool gameMenuOpen = false;

    [Header("Menus")]
    [SerializeField]
    private GameObject menuPanel;
    [SerializeField]
    private GameObject settingsMenu;
    [SerializeField]
    private GameObject containerPanel;
    [SerializeField]
    private GameObject championSelectionPanel;

    [Header("Script References")]
    [SerializeField]
    private SettingsHelper settingHelper;

    [Header("Menu Elements")]
    [SerializeField]
    private Button leaveButton;
    [SerializeField]
    private Button championSelectionButton;
    [SerializeField]
    private Button switchTeamButton;
    [SerializeField]
    private TMP_Text errorMessage;

    [Header("Champion Selection")]
    [SerializeField]
    private GameObject[] championSelectionImage;
    [SerializeField]
    private Button switchChampionButton;

    [Header("Setting Tabs")]
    [SerializeField]
    private GameObject[] settingTabs;

    [Header("Audio References")]
    [SerializeField]
    private TMP_Text sliderValueText;
    [SerializeField]
    private Slider masterVolumeSlider;
    [SerializeField]
    private TMP_Text musicValueText;
    [SerializeField]
    private Slider musicVolumeSlider;
    [SerializeField]
    private TMP_Text soundEffectsValueText;
    [SerializeField]
    private Slider soundEffectsSlider;
    [SerializeField]
    private TMP_Text interfaceSoundsValueText;
    [SerializeField]
    private Slider interfaceSoundsSlider;
    [SerializeField]
    private Toggle soundsOnToggle;

    [Header("Camera References")]
    public TMP_Text camTresholdValue;
    public Slider camTresholdSlider;
    public TMP_Text camSmoothnessValue;
    public Slider camSmoothnessSlider;
    public TMP_Text crosshairSizeValue;
    public Slider crosshairSizeSlider;
    public TMP_Text ressourceValue;
    public Slider ressourceSlider;
    public Toggle dynCamToggle;
    [HideInInspector]
    public bool dynCamOn = false;

    [Header("Controls References")]
    public TMP_Text mouseSensitivityValue;
    public Slider mouseSensitivitySlider;
    public Button[] controlButtons;

    [Header("Graphics References")]
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown qualityIndexDropdown;
    public Toggle fullscreenToggle;

    [Header("Objectives References")]
    public GameObject controlsImage;
    public GameObject objectivesImage;

    // PRIVATE VARIABLES
    private AudioManager audioManager;
    
    private GameObject player;
    private bool addedListener = false;
    private int selectedChampionID = 0;
    private bool championSelectionOpen = false;
    private bool settingsMenuOpen = false;
    private bool switchingChampionWhileDead = false;
    private Resolution[] resolutions;
    private List<Resolution> filteredResolution;

    private float currentRefreshRate;
    private int currentResolutionIndex = 0;
    private int currentButtonIndex = 0;

    private bool controlsActive;
    private bool objectivesActive;



    // ***** UNITY METHODS *****

    private void OnEnable()
    {
        PlayerManager.OnShowMenu += PlayerManager_OnShowMenu;
        PlayerManager.OnHideMenu += PlayerManager_OnHideMenu;
        PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
        PlayerManager.OnPlayerRespawned += PlayerManager_OnPlayerRespawned;
        ChampionSelection.OnHideChampionSelection += ChampionSelection_OnHideChampionSelection;
    }

    private void OnDisable()
    {
        PlayerManager.OnShowMenu -= PlayerManager_OnShowMenu;
        PlayerManager.OnHideMenu -= PlayerManager_OnHideMenu;
        PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
        PlayerManager.OnPlayerRespawned -= PlayerManager_OnPlayerRespawned;
        ChampionSelection.OnHideChampionSelection -= ChampionSelection_OnHideChampionSelection;
    }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        audioManager = AudioManager.Instance;
    }

    private void Update()
    {
        if (gameMenuOpen)
        {
            foreach(Button b in controlButtons)
            {
                if(b.GetComponentInChildren<TMP_Text>().text == "Awaiting Input")
                {
                    foreach(KeyCode keycode in Enum.GetValues(typeof(KeyCode)))
                    {
                        if (Input.GetKey(keycode))
                        {
                            controlButtons[currentButtonIndex].GetComponentInChildren<TMP_Text>().text = keycode.ToString();

                            SaveControlSettings(currentButtonIndex, keycode.ToString());                        
                        }
                    }
                }
            }
        }
    }



    // ***** EVENT CALLBACK METHODS *****

    public void PlayerManager_OnShowMenu(MenuData menuData)
    {
        gameMenuOpen = true;
        menuPanel.SetActive(true);
        this.player = menuData.player;
        containerPanel.SetActive(true);
        championSelectionPanel.SetActive(false);
        settingsMenu.SetActive(false);
        selectedChampionID = ClientInstance.Instance.selectedChampionID;

        controlsImage.SetActive(false);
        controlsActive = false;
        objectivesImage.SetActive(false);
        objectivesActive = false;



        if (this.player.GetComponent<ChampionSelection>().insideSafezone || this.player.GetComponent<PlayerManager>().IsDead()) // NEU
        {
            if (switchingChampionWhileDead)
            {
                championSelectionButton.interactable = false;
                errorMessage.gameObject.SetActive(true);
            }
            else
            {
                championSelectionButton.interactable = true;
                errorMessage.gameObject.SetActive(false);
            }
        }
        else
        {
            championSelectionButton.interactable = false;
            errorMessage.gameObject.SetActive(true);
        }

        if (this.player.GetComponent<PlayerManager>().IsDead() || switchingChampionWhileDead)
        {
            switchTeamButton.interactable = false;
        }
        else
        {
            switchTeamButton.interactable = true;
        }
    }

    public void PlayerManager_OnHideMenu(MenuData menuData)
    {
        gameMenuOpen = false;
        menuPanel.SetActive(false);
        this.player = menuData.player;

        controlsImage.SetActive(false);
        controlsActive = false;
        objectivesImage.SetActive(false);
        objectivesActive = false;
    }

    public void ChampionSelection_OnHideChampionSelection(MenuData menuData)
    {
        this.player = menuData.player;
        if (championSelectionOpen)
        {
            containerPanel.SetActive(true);
            championSelectionPanel.SetActive(false);

            championSelectionButton.interactable = false;
            errorMessage.gameObject.SetActive(true);
        }

        if (menuPanel.activeInHierarchy)
        {
            championSelectionButton.interactable = false;
            errorMessage.gameObject.SetActive(true);
        }
    }

    public void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        this.player = playerData.player;

        if (menuPanel.activeInHierarchy)
        {
            if (this.player.GetComponent<PlayerManager>().IsDead())
            {
                switchTeamButton.interactable = false;

                championSelectionButton.interactable = true;   // NEU
                errorMessage.gameObject.SetActive(false);        // NEU
            }
            else
            {
                switchTeamButton.interactable = true;
            }
        }
    }

    public void PlayerManager_OnPlayerRespawned()
    { 
        if (menuPanel.activeInHierarchy)
        {
            if (player.GetComponent<PlayerManager>().IsDead())
            {
                switchTeamButton.interactable = false;
            }
            else
            {
                switchTeamButton.interactable = true;
            }

            championSelectionButton.interactable = true;
            errorMessage.gameObject.SetActive(false);
        }

        if (switchingChampionWhileDead)
        {
            // PlayerManager calls SwitchChampion-Method in GameManager
            player.GetComponent<PlayerManager>().SwitchChampion(selectedChampionID, player.tag);

            // SettingHelper Reset
            settingHelper.firstOpen = true;

            ClientInstance.Instance.SetSelectedChampionID(selectedChampionID);

            CreateRoomMenu roomMenu_Lobby = GameObject.FindGameObjectWithTag("Matches_UI").GetComponent<CreateRoomMenu>();
            roomMenu_Lobby.OnClick_SelectChampion(selectedChampionID);

            switchingChampionWhileDead = false;
        }
    }



    // ***** BUTTON-CLICK METHODS *****

    public void OpenSettingsMenu()
    {
        InitSettings();
        containerPanel.SetActive(false);
        settingsMenu.SetActive(true);
        settingsMenuOpen = true;

        controlsImage.SetActive(false);
        controlsActive = false;
        objectivesImage.SetActive(false);
        objectivesActive = false;

        audioManager.On_Button_Click();
    }

    public void CloseSettingsMenu()
    {
        containerPanel.SetActive(true);
        settingsMenu.SetActive(false);
        settingsMenuOpen = false;

        controlsImage.SetActive(false);
        controlsActive = false;
        objectivesImage.SetActive(false);
        objectivesActive = false;

        audioManager.On_Button_Back();
    }

    public void OnClick_Tab(int index)
    {
        audioManager.On_Button_Click();

        foreach (GameObject tab in settingTabs)
        {
            GameObject selectedObj = tab.transform.Find("Selected").gameObject;
            selectedObj.SetActive(false);

            GameObject settingsObj = tab.transform.Find("Settings").gameObject;
            settingsObj.SetActive(false);
        }

        settingTabs[index].transform.Find("Selected").gameObject.SetActive(true);
        settingTabs[index].transform.Find("Settings").gameObject.SetActive(true);
    }

    public void StartGame()
    {
        player.GetComponent<PlayerManager>().StartMatch();
        menuPanel.SetActive(false);
        player.GetComponent<PlayerManager>().EnableMenu(false);
    }

    public void LeaveGame()
    {
        menuPanel.SetActive(false);
        player.GetComponent<PlayerManager>().EnableMenu(false);
        player.GetComponent<PlayerManager>().LeaveGame(player.GetComponent<NetworkIdentity>().netId);
        player.GetComponent<FlagManager>().DropFlag();

        audioManager.On_Button_Click();

        StartCoroutine(LeaveRoom());
    }

    public void SwitchTeam()
    {
        if (!player.GetComponent<PlayerManager>().IsDead())
        {
            player.GetComponent<PlayerManager>().SwitchTeam();
            menuPanel.SetActive(false);
            gameMenuOpen = false;
            player.GetComponent<PlayerManager>().EnableMenu(false);
            audioManager.On_Button_Click();
        }
    }



    // ***** INIT METHOD *****

    private void InitSettings()
    {
        // AUDIO

        // Init Sliders and Toggles
        masterVolumeSlider.value = SettingsManager.Instance.audioSettingsData.masterVolume;
        musicVolumeSlider.value = SettingsManager.Instance.audioSettingsData.musicVolume;
        soundEffectsSlider.value = SettingsManager.Instance.audioSettingsData.soundEffectsVolume;
        interfaceSoundsSlider.value = SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume;
        soundsOnToggle.SetIsOnWithoutNotify(SettingsManager.Instance.audioSettingsData.soundsOn);

        // Init Texts
        sliderValueText.text = SettingsManager.Instance.audioSettingsData.masterVolume.ToString("F0") + "%";
        musicValueText.text = SettingsManager.Instance.audioSettingsData.musicVolume.ToString("F2");
        soundEffectsValueText.text = SettingsManager.Instance.audioSettingsData.soundEffectsVolume.ToString("F2");
        interfaceSoundsValueText.text = SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume.ToString("F2");


        // CAMERA

        // Init Sliders and Toggles
        camSmoothnessSlider.value = SettingsManager.Instance.cameraSettingsData.camSmoothness;
        camTresholdSlider.value = SettingsManager.Instance.cameraSettingsData.camTreshold;
        dynCamToggle.isOn = SettingsManager.Instance.cameraSettingsData.dynCamOn;
        crosshairSizeSlider.value = SettingsManager.Instance.cameraSettingsData.crosshairSize;
        ressourceSlider.value = SettingsManager.Instance.cameraSettingsData.ressourceOffset;

        // Init Texts
        camSmoothnessValue.text = SettingsManager.Instance.cameraSettingsData.camSmoothness.ToString("F2");
        camTresholdValue.text = SettingsManager.Instance.cameraSettingsData.camTreshold.ToString("F2");
        crosshairSizeValue.text = SettingsManager.Instance.cameraSettingsData.crosshairSize.ToString("F2");
        ressourceValue.text = SettingsManager.Instance.cameraSettingsData.ressourceOffset.ToString("F0");


        // Controls

        // Init Sliders and Toggles
        mouseSensitivitySlider.value = SettingsManager.Instance.controlsSettingsData.mouseSensitivity;
        controlButtons[0].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.fire;
        controlButtons[1].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.hook;
        controlButtons[2].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.dropFlag;
        controlButtons[3].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.menu;
        controlButtons[4].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.toggleScores;
        controlButtons[5].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveUp;
        controlButtons[6].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveDown;
        controlButtons[7].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveLeft;
        controlButtons[8].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveRight;
        controlButtons[9].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.akimboReload;

        // Init Texts
        mouseSensitivityValue.text = SettingsManager.Instance.controlsSettingsData.mouseSensitivity.ToString("F2");


        // Graphics
        InitResolution();
        qualityIndexDropdown.value = SettingsManager.Instance.graphicsSettingsData.qualityLevel;
        fullscreenToggle.isOn = SettingsManager.Instance.graphicsSettingsData.fullscreen;
    }



    // ***** CONTROL SETTINGS *****

    public void ChangeKey(int buttonIndex)
    {
        currentButtonIndex = buttonIndex;
        controlButtons[buttonIndex].GetComponentInChildren<TMP_Text>().text = "Awaiting Input";
    }

    public void OnClick_MouseSensitivity(float value)
    {
        mouseSensitivityValue.text = value.ToString("F2");

        List<ControlsSettingsData> controlSettingsData = new List<ControlsSettingsData>();
        ControlsSettingsData controlSettingsDataOB = new ControlsSettingsData(value,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
        controlSettingsData.Add(controlSettingsDataOB);
        SaveSystem.SaveControlsSettings(controlSettingsData);
        SettingsManager.Instance.controlsSettingsData = controlSettingsDataOB;
    }

    public void ResetToDefault()
    {
        List<ControlsSettingsData> controlSettingsData = new List<ControlsSettingsData>();
        ControlsSettingsData controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity, "Mouse0", "Mouse1", "F", "Escape", "Tab", "W", "S", "A", "D", "R");
        controlSettingsData.Add(controlSettingsDataOB);
        SaveSystem.SaveControlsSettings(controlSettingsData);
        SettingsManager.Instance.controlsSettingsData = controlSettingsDataOB;

        controlButtons[0].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.fire;
        controlButtons[1].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.hook;
        controlButtons[2].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.dropFlag;
        controlButtons[3].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.menu;
        controlButtons[4].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.toggleScores;
        controlButtons[5].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveUp;
        controlButtons[6].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveDown;
        controlButtons[7].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveLeft;
        controlButtons[8].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.moveRight;
        controlButtons[9].GetComponentInChildren<TMP_Text>().text = SettingsManager.Instance.controlsSettingsData.akimboReload;
    }

    private void SaveControlSettings(int index, string keycode)
    {
        List<ControlsSettingsData> controlSettingsData = new List<ControlsSettingsData>();
        ControlsSettingsData controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity, "Mouse0", "Mouse1", "F", "Escape", "Tab", "W", "S", "A", "D", "R");

        switch (index)
        {
            case 0:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    keycode, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 1:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, keycode, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 2:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, keycode,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 3:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    keycode, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 4:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, keycode,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 5:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    keycode, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 6:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, keycode,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 7:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    keycode, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 8:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, keycode,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
            case 9:
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    keycode);
                break;
            default:
                Debug.Log("Something went wrong while saving control settings");
                controlSettingsDataOB = new ControlsSettingsData(SettingsManager.Instance.controlsSettingsData.mouseSensitivity,
                    SettingsManager.Instance.controlsSettingsData.fire, SettingsManager.Instance.controlsSettingsData.hook, SettingsManager.Instance.controlsSettingsData.dropFlag,
                    SettingsManager.Instance.controlsSettingsData.menu, SettingsManager.Instance.controlsSettingsData.toggleScores,
                    SettingsManager.Instance.controlsSettingsData.moveUp, SettingsManager.Instance.controlsSettingsData.moveDown,
                    SettingsManager.Instance.controlsSettingsData.moveLeft, SettingsManager.Instance.controlsSettingsData.moveRight,
                    SettingsManager.Instance.controlsSettingsData.akimboReload);
                break;
        }

        controlSettingsData.Add(controlSettingsDataOB);
        SaveSystem.SaveControlsSettings(controlSettingsData);
        SettingsManager.Instance.controlsSettingsData = controlSettingsDataOB;
    }



    // ***** GRAPHIC SETTINGS *****

    private void InitResolution()
    {
        resolutions = Screen.resolutions;
        resolutionDropdown.ClearOptions();

        int currentResolutionIndex = 0;
        List<string> options = new List<string>();
        for (int i = 0; i < resolutions.Length; i++)
        {
            string resolutionOption = resolutions[i].width + "x" + resolutions[i].height + " " + resolutions[i].refreshRate + " Hz";
            options.Add(resolutionOption);

            if(resolutions[i].width == Screen.currentResolution.width && resolutions[i].height == Screen.currentResolution.height)
            {
                currentResolutionIndex = i;
            }
        }

        resolutionDropdown.AddOptions(options);
        resolutionDropdown.SetValueWithoutNotify(currentResolutionIndex);
        resolutionDropdown.RefreshShownValue();
    }

    public void SetResolution(int resolutionIndex)
    {
        Resolution resolution = resolutions[resolutionIndex];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen, resolution.refreshRate);

        List<GraphicsSettingsData> graphicSettingsData = new List<GraphicsSettingsData>();
        GraphicsSettingsData graphicSettingsDataOB = new GraphicsSettingsData(resolution.width, resolution.height, resolution.refreshRate, SettingsManager.Instance.graphicsSettingsData.qualityLevel, SettingsManager.Instance.graphicsSettingsData.fullscreen);
        graphicSettingsData.Add(graphicSettingsDataOB);
        SaveSystem.SaveGraphicsSettings(graphicSettingsData);
        SettingsManager.Instance.graphicsSettingsData = graphicSettingsDataOB;
    }

    public void SetQuality(int qualityIndex)
    {
        Debug.Log("QualityIndex: " + qualityIndex);
        QualitySettings.SetQualityLevel(qualityIndex);

        List<GraphicsSettingsData> graphicSettingsData = new List<GraphicsSettingsData>();
        GraphicsSettingsData graphicSettingsDataOB = new GraphicsSettingsData(SettingsManager.Instance.graphicsSettingsData.resolutionWidth, SettingsManager.Instance.graphicsSettingsData.resolutionHeight, SettingsManager.Instance.graphicsSettingsData.refreshRate, qualityIndex, SettingsManager.Instance.graphicsSettingsData.fullscreen);
        graphicSettingsData.Add(graphicSettingsDataOB);
        SaveSystem.SaveGraphicsSettings(graphicSettingsData);
        SettingsManager.Instance.graphicsSettingsData = graphicSettingsDataOB;
    }

    public void SetFullscreen(bool isFullscreen)
    {
        audioManager.On_Button_Click();

        Screen.fullScreen = isFullscreen;

        List<GraphicsSettingsData> graphicSettingsData = new List<GraphicsSettingsData>();
        GraphicsSettingsData graphicSettingsDataOB = new GraphicsSettingsData(SettingsManager.Instance.graphicsSettingsData.resolutionWidth, SettingsManager.Instance.graphicsSettingsData.resolutionHeight, SettingsManager.Instance.graphicsSettingsData.refreshRate, SettingsManager.Instance.graphicsSettingsData.qualityLevel, isFullscreen);
        graphicSettingsData.Add(graphicSettingsDataOB);
        SaveSystem.SaveGraphicsSettings(graphicSettingsData);
        SettingsManager.Instance.graphicsSettingsData = graphicSettingsDataOB;
    }



    // ***** AUDIO SETTINGS *****

    public void OnClick_MasterVolumeChanged(float value)
    {
        sliderValueText.text = value.ToString("F0") + "%";

        // Adjust volume of all sounds in AudioManager
        audioManager.masterVolume = value;
        audioManager.AdjustMusicVolume();

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData(value, audioManager.musicVolume, audioManager.soundEffectVolume, audioManager.interfaceSoundVolume, audioManager.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_MusicVolumeChanged(float value)
    {
        musicValueText.text = value.ToString("F2");
        audioManager.OnChangeMusicVolume(value);

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)audioManager.masterVolume, value, audioManager.soundEffectVolume, audioManager.interfaceSoundVolume, audioManager.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_SoundEffectsVolumeChanged(float value)
    {
        soundEffectsValueText.text = value.ToString("F2");
        audioManager.OnChangeSoundEffectsVolume(value);

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)audioManager.masterVolume, audioManager.musicVolume, value, audioManager.interfaceSoundVolume, audioManager.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_InterfaceSoundsVolumeChanged(float value)
    {
        interfaceSoundsValueText.text = value.ToString("F2");
        audioManager.OnChangeInterfaceVolume(value);

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)audioManager.masterVolume, audioManager.musicVolume, audioManager.soundEffectVolume, value, audioManager.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_ToggleSounds()
    {
        audioManager.On_Button_Click();

        audioManager.soundsOn = !audioManager.soundsOn;
        audioManager.OnToggleSound();

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)audioManager.masterVolume, audioManager.musicVolume, audioManager.soundEffectVolume, audioManager.interfaceSoundVolume, audioManager.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }



    // ***** CAMERA SETTINGS *****

    public void OnClick_CameraThreshold(float value)
    {
        player.GetComponent<CameraTarget>().threshold = value;
        camTresholdValue.text = value.ToString("F2");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(value, SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.crosshairSize, SettingsManager.Instance.cameraSettingsData.ressourceOffset, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_CameraSmoothness(float value)
    {
        player.GetComponent<CameraTarget>().lerpSpeed = value;
        camSmoothnessValue.text = value.ToString("F2");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camTreshold, value, SettingsManager.Instance.cameraSettingsData.crosshairSize, SettingsManager.Instance.cameraSettingsData.ressourceOffset, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_CrosshairSize(float value)
    {
        if (player.TryGetComponent(out HandGuns handgun))
        {
            player.GetComponent<AkimboCursorUI>().cursorSizeFactor = value;
        }
        else if (player.TryGetComponent(out Shotgun shotgun))
        {
            player.GetComponent<ShotgunCursorUI>().cursorSizeFactor = value;
        }
        else if (player.TryGetComponent(out Rifle rifle))
        {
            player.GetComponent<GunnerCursorUI>().cursorSizeFactor = value;
        }
        else if (player.TryGetComponent(out ShieldScript shield))
        {
            player.GetComponent<ShielderCursorUI>().cursorSizeFactor = value;
        }
        else if (player.TryGetComponent(out Boomerang boomerang))
        {
            player.GetComponent<ShurikenCursorUI>().cursorSizeFactor = value;
        }
        
        crosshairSizeValue.text = value.ToString("F2");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camTreshold, SettingsManager.Instance.cameraSettingsData.camSmoothness, value, SettingsManager.Instance.cameraSettingsData.ressourceOffset, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_RessourceOffset(float value)
    {
        if (player.TryGetComponent(out HandGuns handgun))
        {
            player.GetComponent<AkimboCursorUI>().offset = new Vector2(0, 80 - value);
        }
        else if (player.TryGetComponent(out Shotgun shotgun))
        {
            player.GetComponent<ShotgunCursorUI>().offset = new Vector2(0, 80 - value);
        }
        else if (player.TryGetComponent(out Rifle rifle))
        {
            player.GetComponent<GunnerCursorUI>().offset = new Vector2(0, 80 - value);
        }
        else if (player.TryGetComponent(out ShieldScript shield))
        {
            player.GetComponent<ShielderCursorUI>().offset = new Vector2(0, 80 - value);
        }
        else if (player.TryGetComponent(out Boomerang boomerang))
        {
            player.GetComponent<ShurikenCursorUI>().offset = new Vector2(0, 80 - value);
        }

        ressourceValue.text = value.ToString("F0");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camTreshold, SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.crosshairSize, value, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_ToggleDynamicCam()
    {
        audioManager.On_Button_Click();

        player.GetComponent<CameraTarget>().dynamicCam = !player.GetComponent<CameraTarget>().dynamicCam;
        dynCamOn = player.GetComponent<CameraTarget>().dynamicCam;

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.crosshairSize, SettingsManager.Instance.cameraSettingsData.ressourceOffset, dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }



    // ***** CHAMPION SELECTION *****

    public void OpenChampionSelection()
    {
        containerPanel.SetActive(false);
        championSelectionPanel.SetActive(true);        
        OnClick_SelectChampion(selectedChampionID);
        championSelectionOpen = true;

        audioManager.On_Button_Click();
    }

    public void CloseChampionSelection()
    {
        containerPanel.SetActive(true);
        championSelectionPanel.SetActive(false);
        championSelectionOpen = false;

        audioManager.On_Button_Back();
    }

    public void SwitchChampion()
    {
        if (player != null)
        {
            if (!player.GetComponent<PlayerManager>().IsDead())
            {
                audioManager.On_Button_Click();

                // PlayerManager calls SwitchChampion-Method in GameManager
                if(player.GetComponent<PlayerManager>() != null)
                    player.GetComponent<PlayerManager>().SwitchChampion(selectedChampionID, player.tag);

                // SettingHelper Reset
                settingHelper.firstOpen = true;

                ClientInstance.Instance.SetSelectedChampionID(selectedChampionID);
                PlayerManager_OnHideMenu(new MenuData(this.player));
                if (player.GetComponent<PlayerManager>() != null)
                    player.GetComponent<PlayerManager>().SetMenuActive(false);
                championSelectionOpen = false;

                CreateRoomMenu roomMenu_Lobby = GameObject.FindGameObjectWithTag("Matches_UI").GetComponent<CreateRoomMenu>();
                roomMenu_Lobby.OnClick_SelectChampion(selectedChampionID);
            }
            else
            {
                PlayerManager_OnHideMenu(new MenuData(this.player));
                if (player.GetComponent<PlayerManager>() != null)
                    player.GetComponent<PlayerManager>().SetMenuActive(false);
                championSelectionOpen = false;

                switchingChampionWhileDead = true;
            }
        }
    }

    public void OnClick_SelectChampion(int index)
    {
        audioManager.On_Button_Click();

        foreach (GameObject ob in championSelectionImage)
            ob.GetComponent<Image>().color = new Color32(255, 255, 255, 1);

        selectedChampionID = index;

        championSelectionImage[selectedChampionID].GetComponent<Image>().color = new Color32(255, 126, 0, 215);

        if (index == ClientInstance.Instance.selectedChampionID)
            switchChampionButton.interactable = false;
        else
            switchChampionButton.interactable = true; 
    }



    // ***** OBJECTIVE SETTINGS *****

    public void OnClick_ControlsImage()
    {
        if (!controlsActive)
        {
            controlsImage.SetActive(true);
            controlsActive = true;
        }
        else
        {
            controlsImage.SetActive(false);
            controlsActive = false;
        }
    }

    public void OnClick_ObjectivesImage()
    {
        if (!objectivesActive)
        {
            objectivesImage.SetActive(true);
            objectivesActive = true;
        }
        else
        {
            objectivesImage.SetActive(false);
            objectivesActive = false;
        }
    }



    // ***** HELPER METHODS *****

    private IEnumerator LeaveRoom()
    {
        yield return new WaitForSecondsRealtime(0.3f);
      
        RoomActionsCanvas rac = GameObject.FindGameObjectWithTag("RoomActionCanvas").GetComponent<RoomActionsCanvas>();
        if (rac != null)
        {
            Cursor.visible = true;
            rac.OnClick_Leave();
        }
        else
            Debug.Log("Room Action Canvas not found");
    }

}
