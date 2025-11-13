using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    // INSPECTOR VARIABLES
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

    [Header("Visor HUD References")]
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

    [Header("Control References")]
    public TMP_Text mouseSensitivityValue;
    public Slider mouseSensitivitySlider;
    public Button[] controlButtons;

    [Header("Graphic References")]
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown qualityIndexDropdown;
    public Toggle fullscreenToggle;


    // PRIVATE VARIABLES
    private bool addedListener = false;
    private Resolution[] resolutions;
    private List<Resolution> filteredResolution;

    private float currentRefreshRate;
    private int currentResolutionIndex = 0;
    private int currentButtonIndex = 0;



    // ***** UNITY METHODS *****

    private void Update()
    {
        foreach (Button b in controlButtons)
        {
            if (b.GetComponentInChildren<TMP_Text>().text == "Awaiting Input")
            {
                foreach (KeyCode keycode in Enum.GetValues(typeof(KeyCode)))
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

   

    // ****** BUTTON-CLICK METHODS ******

    public void OnClick_Tab(int index)
    {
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

    public void InitSettings()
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

            if (resolutions[i].width == Screen.currentResolution.width && resolutions[i].height == Screen.currentResolution.height)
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
        AudioManager.Instance.masterVolume = value;
        AudioManager.Instance.AdjustMusicVolume();

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData(value, SettingsManager.Instance.audioSettingsData.musicVolume, SettingsManager.Instance.audioSettingsData.soundEffectsVolume, SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume, SettingsManager.Instance.audioSettingsData.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_MusicVolumeChanged(float value)
    {
        musicValueText.text = value.ToString("F2");
        AudioManager.Instance.OnChangeMusicVolume(value);

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)SettingsManager.Instance.audioSettingsData.masterVolume, value, SettingsManager.Instance.audioSettingsData.soundEffectsVolume, SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume, SettingsManager.Instance.audioSettingsData.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_SoundEffectsVolumeChanged(float value)
    {
        soundEffectsValueText.text = value.ToString("F2");
        AudioManager.Instance.OnChangeSoundEffectsVolume(value);

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)SettingsManager.Instance.audioSettingsData.masterVolume, SettingsManager.Instance.audioSettingsData.musicVolume, value, SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume, SettingsManager.Instance.audioSettingsData.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_InterfaceSoundsVolumeChanged(float value)
    {
        interfaceSoundsValueText.text = value.ToString("F2");
        AudioManager.Instance.OnChangeInterfaceVolume(value);

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)SettingsManager.Instance.audioSettingsData.masterVolume, SettingsManager.Instance.audioSettingsData.musicVolume, SettingsManager.Instance.audioSettingsData.soundEffectsVolume, value, SettingsManager.Instance.audioSettingsData.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }

    public void OnClick_ToggleSounds()
    {
        AudioManager.Instance.soundsOn = !AudioManager.Instance.soundsOn;
        AudioManager.Instance.OnToggleSound();

        List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
        AudioSettingsData audioSettingsDataOB = new AudioSettingsData((int)SettingsManager.Instance.audioSettingsData.masterVolume, SettingsManager.Instance.audioSettingsData.musicVolume, SettingsManager.Instance.audioSettingsData.soundEffectsVolume, SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume, AudioManager.Instance.soundsOn);
        audioSettingsData.Add(audioSettingsDataOB);
        SaveSystem.SaveAudioSettings(audioSettingsData);
        SettingsManager.Instance.audioSettingsData = audioSettingsDataOB;
    }



    // ***** CAMERA SETTINGS *****

    public void OnClick_CameraThreshold(float value)
    {
        camTresholdValue.text = value.ToString("F2");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(value, SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.crosshairSize, SettingsManager.Instance.cameraSettingsData.ressourceOffset, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_CameraSmoothness(float value)
    {
        camSmoothnessValue.text = value.ToString("F2");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camTreshold, value, SettingsManager.Instance.cameraSettingsData.crosshairSize, SettingsManager.Instance.cameraSettingsData.ressourceOffset, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_CrosshairSize(float value)
    {
        crosshairSizeValue.text = value.ToString("F2");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camTreshold, SettingsManager.Instance.cameraSettingsData.camSmoothness, value, SettingsManager.Instance.cameraSettingsData.ressourceOffset, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_RessourceOffset(float value)
    {
        ressourceValue.text = value.ToString("F0");

        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camTreshold, SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.crosshairSize, value, SettingsManager.Instance.cameraSettingsData.dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

    public void OnClick_ToggleDynamicCam()
    {
        List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
        CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.camSmoothness, SettingsManager.Instance.cameraSettingsData.crosshairSize, SettingsManager.Instance.cameraSettingsData.ressourceOffset, dynCamOn);
        cameraSettingsData.Add(cameraSettingsDataOB);
        SaveSystem.SaveCameraSettings(cameraSettingsData);
        SettingsManager.Instance.cameraSettingsData = cameraSettingsDataOB;
    }

}
