using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.IO;
using Mirror;

public class SettingsManager : MonoBehaviour
{
    // SINGLETON
    public static SettingsManager Instance;

    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector]
    public AudioSettingsData audioSettingsData;
    [HideInInspector]
    public CameraSettingsData cameraSettingsData;
    [HideInInspector]
    public GraphicsSettingsData graphicsSettingsData;
    [HideInInspector]
    public ControlsSettingsData controlsSettingsData;



    // ****** UNITY METHODS ******

    private void Awake()
    {
        DontDestroyOnLoad(this.gameObject);

        // SINGLETON
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);      

        // DELETE EXISTING FILES
        /**
        if (File.Exists(Application.persistentDataPath + "/audioSettings"))
            File.Delete(Application.persistentDataPath + "/audioSettings");
        if (File.Exists(Application.persistentDataPath + "/graphicsSettings"))
            File.Delete(Application.persistentDataPath + "/graphicsSettings");
        if (File.Exists(Application.persistentDataPath + "/controlsSettings"))
            File.Delete(Application.persistentDataPath + "/controlsSettings");
        if (File.Exists(Application.persistentDataPath + "/cameraSettings"))
            File.Delete(Application.persistentDataPath + "/cameraSettings");
        **/

        // INIT
        InitControlSettings();
        InitCameraSettings();
        InitAudioSettings();
        InitGraphicSettings();
    }



    // ****** INIT METHODS ******

    private void InitCameraSettings()
    {
        if(!File.Exists(Application.persistentDataPath + "/cameraSettings"))
        {
            Debug.Log("Save Default Camera Settings");
            List<CameraSettingsData> cameraSettingsData = new List<CameraSettingsData>();
            CameraSettingsData cameraSettingsDataOB = new CameraSettingsData(5.0f, 5.0f, 2.0f, 5, false);
            this.cameraSettingsData = cameraSettingsDataOB;
            cameraSettingsData.Add(cameraSettingsDataOB);

            SaveSystem.SaveCameraSettings(cameraSettingsData);
        }
        else
        {
            List<CameraSettingsData> cameraSettings = SaveSystem.LoadCameraSettings();
            this.cameraSettingsData = cameraSettings[0];
        }
    }

    private void InitControlSettings()
    {    
        if (File.Exists(Application.persistentDataPath + "/controlsSettings"))
        {
            List<ControlsSettingsData> controlSettings = SaveSystem.LoadControlsSettings();
            this.controlsSettingsData = controlSettings[0];
        }
        else
        {
            Debug.Log("Save Default Control Settings");
            List<ControlsSettingsData> controlsSettingsData = new List<ControlsSettingsData>();
            ControlsSettingsData controlsSettingsDataOB = new ControlsSettingsData(1, "Mouse0", "Mouse1", "F", "Escape", "Tab", "W", "S", "A", "D", "R");
            this.controlsSettingsData = controlsSettingsDataOB;
            controlsSettingsData.Add(controlsSettingsDataOB);

            SaveSystem.SaveControlsSettings(controlsSettingsData);
        }
    }

    private void InitAudioSettings()
    {       
        if (File.Exists(Application.persistentDataPath + "/audioSettings"))
        {
            List<AudioSettingsData> audioSettings = SaveSystem.LoadAudioSettings();
            this.audioSettingsData = audioSettings[0];
        }
        else
        {
            Debug.Log("Save Default Audio Settings");
            List<AudioSettingsData> audioSettingsData = new List<AudioSettingsData>();
            AudioSettingsData audioSettingsDataOB = new AudioSettingsData(100.0f, 0.5f, 0.6f, 0.6f, true);
            this.audioSettingsData = audioSettingsDataOB;
            audioSettingsData.Add(audioSettingsDataOB);

            SaveSystem.SaveAudioSettings(audioSettingsData);        
        }
    }

    private void InitGraphicSettings()
    {       
        if (File.Exists(Application.persistentDataPath + "/graphicsSettings"))
        {
            List<GraphicsSettingsData> graphicsSettings = SaveSystem.LoadGraphicsSettings();
            this.graphicsSettingsData = graphicsSettings[0];

            Screen.fullScreen = graphicsSettingsData.fullscreen;

            Resolution[] resolutions = Screen.resolutions;

            int currentResolutionIndex = 0;
            for (int i = 0; i < resolutions.Length; i++)
            {

                if (resolutions[i].width == Screen.currentResolution.width && resolutions[i].height == Screen.currentResolution.height)
                {
                    currentResolutionIndex = i;
                }
            }

            if(currentResolutionIndex == 0)
            {
                currentResolutionIndex = resolutions.Length - 1;
            }

            Screen.SetResolution(resolutions[currentResolutionIndex].width, resolutions[currentResolutionIndex].height, Screen.fullScreen, resolutions[currentResolutionIndex].refreshRate);
            QualitySettings.SetQualityLevel(graphicsSettingsData.qualityLevel);
        }
        else
        {
            Debug.Log("Save Default Graphics Settings");
            List<GraphicsSettingsData> graphicsSettingsData = new List<GraphicsSettingsData>();

            Resolution[] resolutions = Screen.resolutions;

            int currentResolutionIndex = 0;
            for (int i = 0; i < resolutions.Length; i++)
            {
                if (resolutions[i].width == Screen.currentResolution.width && resolutions[i].height == Screen.currentResolution.height)
                {
                    currentResolutionIndex = i;
                }
            }

            Screen.fullScreen = true;
            Resolution resolution = resolutions[currentResolutionIndex];
            Screen.SetResolution(resolution.width, resolution.height, true, resolution.refreshRate);
            QualitySettings.SetQualityLevel(5);

            GraphicsSettingsData graphicsSettingsDataOB = new GraphicsSettingsData(1, 1, 1, 5, true);
            this.graphicsSettingsData = graphicsSettingsDataOB;
            graphicsSettingsData.Add(graphicsSettingsDataOB);

            SaveSystem.SaveGraphicsSettings(graphicsSettingsData);
        }
    }
}
