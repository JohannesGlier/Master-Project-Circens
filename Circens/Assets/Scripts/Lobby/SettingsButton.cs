using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsButton : MonoBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Menu References")]
    public GameObject matchesUI;
    public GameObject settingsMenu;

    [Header("Objectives Tab Settings")]
    public GameObject controlsImage;
    public GameObject objectivesImage;

    [Header("Mode References")]
    public GameObject onlineMode;
    public GameObject lanMode;

    // PRIVATE VARIABLES
    private bool settingsOpen;
    private bool listenToInput = true;

    private bool controlsActive;
    private bool objectivesActive;



    // ****** UNITY METHODS ******

    private void Start()
    {
        ClientStartup cs = GameObject.Find("ClientStartup").GetComponent<ClientStartup>();

        if (cs.playLocal)
        {
            onlineMode.SetActive(false);
            lanMode.SetActive(true);
        }
        else
        {
            onlineMode.SetActive(true);
            lanMode.SetActive(false);
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void Update()
    {
        if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.menu, true)) && listenToInput)
        {
            OnClick();
            settingsMenu.GetComponent<SettingsMenu>().InitSettings();
        }
    }



    // ****** BUTTON-CLICK METHODS ******

    public void OnClick()
    {
        if (!settingsOpen)
        {
            matchesUI.SetActive(false);
            settingsMenu.SetActive(true);

            controlsImage.SetActive(false);
            controlsActive = false;
            objectivesImage.SetActive(false);
            objectivesActive = false;

            settingsOpen = true;
        }
        else
        {
            matchesUI.SetActive(true);
            settingsMenu.SetActive(false);

            objectivesImage.SetActive(false);
            objectivesActive = false;
            controlsImage.SetActive(false);
            controlsActive = false;

            settingsOpen = false;
        }
    }

    public void OnLeaveGame()
    {
        GameObject clientStartup = GameObject.Find("ClientStartup");

        if(clientStartup != null)
        {
            if (clientStartup.GetComponent<ClientStartup>().myProcess != null)
                clientStartup.GetComponent<ClientStartup>().KillServer();
        }

        Application.Quit();
    }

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



    // ****** EVENT CALLBACK METHODS ******

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string currentName = scene.name;
        if (currentName == "Game")
        {
            listenToInput = false;
        }
    }

    private void OnSceneUnloaded(Scene scene)
    {
        string currentName = scene.name;
        if (currentName == "Game")
        {
            listenToInput = true;
        }
    }
}
