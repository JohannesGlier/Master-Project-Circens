using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using Mirror;

public class Spectator : NetworkBehaviour
{
    [SerializeField]
    private Camera playerCam;
    [SerializeField]
    private bool autoMode;
    [SerializeField]
    private float cameraTime = 60; // 60 Seconds for one camera

    private CinemachineVirtualCamera virtualCam;
    private Camera dollyCam;
    private GameObject[] dollyTracks;
    private GameObject[] staticCams;
    private GameObject target;

    private GameObject canvas;

    private bool canvasHidden = false;
    private bool dolly = false;
    private bool showhealthbars = true;
    private bool autoModeAtivated = false;
    
    private float maxZoom = 1.3f;
    private float minZoom = 0.45f;
    private float defaultZoom = 1f;
    private float currentZoomValue = 1f;
    private float zoomIncrement = 0.01f;

    private int currentPlayerIndex = 0;
    private int currentDollyTrack = 0;
    private int currentStaticCam = 0;
    private float timer;   
    private int currentMode = 0;



    // ****** PUBLIC METHODS ******

    public void ChangeTarget(uint playerID)
    {
        if (hasAuthority)
        {
            List<GameObject> playerList = GameManager.GetPlayerList(gameObject.scene.handle);
            if (playerList.Count > 0)
            {
                foreach (GameObject player in playerList)
                {
                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        if (target != null)
                        {
                            target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(false);
                            target.transform.Find("Collider").GetComponent<AudioListener>().enabled = false;
                        }

                        virtualCam.m_Follow = player.transform;
                        virtualCam.m_LookAt = player.transform;
                        target = player;

                        if (!dolly)
                        {
                            target.GetComponent<CameraTarget>().SetCamPos(currentZoomValue);
                            target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(true);
                        }

                        target.transform.Find("Collider").GetComponent<AudioListener>().enabled = true;

                        InvertHealthbars();
                        return;
                    }
                }
            }
        }
    }



    // ****** UNITY METHODS ******

    private void Start()
    {
        if (hasAuthority)
        {
            StartCoroutine(DelayedStart(2));
        }
    }

    private void Update()
    {
        if (hasAuthority)
        {
            // DYNAMICALLY CHANGE BETWEEN CAMERAS
            if (autoMode && autoModeAtivated)
            {
                timer += Time.deltaTime;

                if(timer >= cameraTime)
                {
                    timer = 0;

                    InvertHealthbars();
                    ShowHealthbars(false);

                    // Change
                    if (currentMode == 0)
                        ChangeTargetAutoMode();
                    else if(currentMode == 1)
                        ChangeDollyCam();
                    else if (currentMode == 2)
                        ChangeStaticCam();
                }
            }

            // TOGGLE CANVAS
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (!canvasHidden)
                {
                    canvas.GetComponent<SpectatorUI>().ShowUI(false);
                    canvasHidden = true;
                }
                else
                {
                    canvas.GetComponent<SpectatorUI>().ShowUI(true);
                    canvasHidden = false;
                }
            }

            // TOGGLE HEALTHBARS
            if (Input.GetKeyDown(KeyCode.LeftShift))
            {
                showhealthbars = !showhealthbars;
                ShowHealthbars(showhealthbars);
            }

            // CHANGE MODE
            if (Input.GetKeyDown(KeyCode.Space) && target != null && !autoMode)
            {
                if (!dolly)
                {
                    dolly = true;

                    // Enable static cam
                    target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(false);

                    // Activate dynamic cam
                    dollyCam.enabled = true;
                    dollyCam.gameObject.GetComponent<CinemachineBrain>().enabled = true;
                }
                else
                {
                    dolly = false;

                    // Disable dynamic cam
                    dollyCam.enabled = false;
                    dollyCam.gameObject.GetComponent<CinemachineBrain>().enabled = false;

                    // Enable static cam
                    target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(true);
                }
            }

            // ZOOMING
            if (!dolly && target != null && !autoMode)
            {
                if (Input.GetAxis("Mouse ScrollWheel") > 0)
                {
                    // zoom out on target
                    if (currentZoomValue > minZoom)
                        currentZoomValue -= zoomIncrement;
                    else
                        currentZoomValue = minZoom;       

                    target.GetComponent<CameraTarget>().SetCamPos(currentZoomValue);
                }
                if (Input.GetAxis("Mouse ScrollWheel") < 0)
                {
                    // zoom in on target
                    if (currentZoomValue < maxZoom)
                        currentZoomValue += zoomIncrement;
                    else
                        currentZoomValue = maxZoom;

                    target.GetComponent<CameraTarget>().SetCamPos(currentZoomValue);
                }
            }
        }
    }



    // ****** AUTO MODE METHODS ******

    private void ChangeTargetAutoMode()
    {
        staticCams[staticCams.Length - 1].GetComponent<Camera>().enabled = false;
        staticCams[staticCams.Length - 1].GetComponent<AudioListener>().enabled = false;

        List<GameObject> playerList = GameManager.GetPlayerList(gameObject.scene.handle);
        if (playerList.Count > 0 && currentPlayerIndex < playerList.Count)
        {
            virtualCam.m_Follow = playerList[currentPlayerIndex].transform;
            virtualCam.m_LookAt = playerList[currentPlayerIndex].transform;
            target = playerList[currentPlayerIndex];

            currentZoomValue = defaultZoom;
            target.GetComponent<CameraTarget>().SetCamPos(defaultZoom);

            target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(true);
            target.transform.Find("Collider").GetComponent<AudioListener>().enabled = true;

            InvertHealthbars();

            int random = Random.Range(0, 5);
            if(random == 0)
                canvas.GetComponent<SpectatorUI>().ShowUI(true);
            else
                canvas.GetComponent<SpectatorUI>().ShowUI(false);

            currentPlayerIndex++;
            if (currentPlayerIndex >= playerList.Count)
            {
                currentPlayerIndex = 0;
                ChangeMode();
            }
        }
        else
        {
            currentPlayerIndex = 0;
            ChangeMode();
            ChangeDollyCam();
        }
    }

    private void ChangeDollyCam()
    {
        List<GameObject> playerList = GameManager.GetPlayerList(gameObject.scene.handle);
        if (playerList.Count > 0)
        {
            if (target != null)
            {
                target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(false);
                target.transform.Find("Collider").GetComponent<AudioListener>().enabled = false;
            }

            // Choose Random Target
            int randomPlayer = Random.Range(0, playerList.Count);

            virtualCam.m_Follow = playerList[randomPlayer].transform;
            virtualCam.m_LookAt = playerList[randomPlayer].transform;

            // Set Dolly Track
            CinemachineTrackedDolly track = virtualCam.GetCinemachineComponent<CinemachineTrackedDolly>();
            track.m_Path = dollyTracks[currentDollyTrack].GetComponent<CinemachineSmoothPath>();

            target = playerList[randomPlayer];

            target.transform.Find("Collider").GetComponent<AudioListener>().enabled = true;

            // Activate dynamic cam
            dollyCam.enabled = true;
            dollyCam.gameObject.GetComponent<CinemachineBrain>().enabled = true;

            InvertHealthbars();
            canvas.GetComponent<SpectatorUI>().ShowUI(false);

            currentDollyTrack++;

            if (currentDollyTrack >= dollyTracks.Length)
            {
                currentDollyTrack = 0;
                ChangeMode();
            }
        }
    }

    private void ChangeStaticCam()
    {
        // Disable dolly cam
        dollyCam.enabled = false;
        dollyCam.gameObject.GetComponent<CinemachineBrain>().enabled = false;

        // Disable Audio Listener
        if (target != null)
            target.transform.Find("Collider").GetComponent<AudioListener>().enabled = false;

        // Disable previous static cam
        if (currentStaticCam > 0)
        {
            staticCams[currentStaticCam - 1].GetComponent<Camera>().enabled = false;
            staticCams[currentStaticCam - 1].GetComponent<AudioListener>().enabled = false;
        }

        // Activate static cam
        staticCams[currentStaticCam].GetComponent<Camera>().enabled = true;
        staticCams[currentStaticCam].GetComponent<AudioListener>().enabled = true;

        InvertHealthbars();
        canvas.GetComponent<SpectatorUI>().ShowUI(false);

        currentStaticCam++;

        if (currentStaticCam >= staticCams.Length)
        {
            currentStaticCam = 0;
            ChangeMode();
        }
    }

    private void ChangeMode()
    {
        currentMode++;

        if (currentMode >= 3)
            currentMode = 0;
    }



    // ****** INIT METHODS ******

    private IEnumerator DelayedStart(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        LateStart();
    }

    private void LateStart()
    {
        virtualCam = GameObject.FindGameObjectWithTag("Dolly_Virtual_Cam").GetComponent<CinemachineVirtualCamera>();
        dollyCam = GameObject.FindGameObjectWithTag("DollyCam").GetComponent<Camera>();
        dollyTracks = GameObject.FindGameObjectsWithTag("DollyTracks");
        staticCams = GameObject.FindGameObjectsWithTag("StaticCams");

        gameObject.transform.Find("Collider").GetComponent<AudioListener>().enabled = false;

        playerCam.gameObject.SetActive(false);
        //dollyCam.gameObject.SetActive(true);

        canvas = GameObject.FindGameObjectWithTag("UI");
        canvas.GetComponent<SpectatorUI>().ShowMessages(false);


        if (autoMode)
        {
            SetFirstTarget();
            autoModeAtivated = true;
        }
        else
        {
            canvas.GetComponent<SpectatorUI>().ActivateSpectatorButtons();
            SetFirstTarget();
        }
    }

    private void SetFirstTarget()
    {
        List<GameObject> playerList = GameManager.GetPlayerList(gameObject.scene.handle);
        if (playerList.Count > 0)
        {
            virtualCam.m_Follow = playerList[currentPlayerIndex].transform;
            virtualCam.m_LookAt = playerList[currentPlayerIndex].transform;
            target = playerList[currentPlayerIndex];

            currentPlayerIndex++;
            if(currentPlayerIndex >= playerList.Count)
            {
                currentPlayerIndex = 0;
                ChangeMode();
            }

            currentZoomValue = defaultZoom;
            target.GetComponent<CameraTarget>().SetCamPos(defaultZoom);

            target.transform.Find("CameraHolder").transform.Find("Main Camera").gameObject.SetActive(true);
            target.transform.Find("Collider").GetComponent<AudioListener>().enabled = true;

            InvertHealthbars();
        }
    }



    // ****** HELPER METHODS ******

    private void InvertHealthbars()
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        if (target.tag == "Player_Blue")
        {
            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                    player.transform.Find("HealthUI").transform.localScale = new Vector3(-1, 1, -1);
            }

            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                    player.transform.Find("HealthUI").transform.localScale = new Vector3(-1, 1, -1);
            }
        }
        else
        {
            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                    player.transform.Find("HealthUI").transform.localScale = new Vector3(1, 1, 1);
            }

            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                    player.transform.Find("HealthUI").transform.localScale = new Vector3(1, 1, 1);
            }
        }
    }

    private void ShowHealthbars(bool show)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
                player.transform.Find("HealthUI").gameObject.SetActive(show);
        }

        foreach (GameObject player in redPlayers)
        {
            if (player.scene.handle == gameObject.scene.handle)
                player.transform.Find("HealthUI").gameObject.SetActive(show);
        }
    }
}
