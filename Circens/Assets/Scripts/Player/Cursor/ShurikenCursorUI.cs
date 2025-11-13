using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using Mirror;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShurikenCursorUI : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Cursor Sprites")]
    public Texture2D cursorTexture;
    public Texture2D hitmarkerTexture;

    [Header("Cursor Settings")]
    public Vector2 offset;
    public float cursorSizeFactor;
    public float lerpSpeed = 8;
    public float hitmarkerDuration;
    public float hitmarkerFadeDuration;

    [Header("Team Colors")]
    public Color ammoBarColorWinter;
    public Color ammoBarColorSummer;

    [Header("Script References")]
    public Hook hook;
    public Motor motor;

    // PRIVATE VARIABLES
    private CursorMode cursorMode = CursorMode.Auto;
    private Vector2 cursorPosition;
    private float currentVelocity;
    private float playerHookTimer = 0;
    private float hitmarkerTimer = 0;
    private float hitmarkerFadeTimer = 0;
    private float currentAlpha = 1;

    private GameObject cursorUI;
    private GameObject hookSlider;
    private GameObject shuriken;
    public GameObject shurikenAmmo;

    private bool showHitmarker;
    private bool fadeHitmarker;
    private bool hookStarted;
    private bool wallHook;
    private bool playerHook;
    private bool emptyHook;
    private bool hookPossible;



    // ***** PUBLIC METHODS *****

    public void ShowHitMarker()
    {
        fadeHitmarker = false;
        currentAlpha = 1;
        hitmarkerFadeTimer = 0;
        hitmarkerTimer = 0;
        showHitmarker = true;
    }

    public Vector2 GetCursorPosition()
    {
        return cursorPosition;
    }

    public void ChangeCursorUIColor()
    {
        foreach (Transform t in shurikenAmmo.transform)
        {
            t.gameObject.SetActive(true);
        }

        if (this.gameObject.tag == "Player_Blue")
        {
            foreach (Transform t in shurikenAmmo.transform)
            {
                t.GetChild(0).GetComponent<Image>().color = ammoBarColorWinter;
            }
        }
        else
        {
            foreach (Transform t in shurikenAmmo.transform)
            {
                t.GetChild(0).GetComponent<Image>().color = ammoBarColorSummer;
            }
        }
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        if (hasAuthority)
        {
            Boomerang.OnAmmoChanged += Shuriken_OnAmmoChanged;
            Hook.OnWallHook += Hook_OnWallHook;
            Hook.OnPlayerHook += Hook_OnPlayerHook;
            Hook.OnHookCanceled += Hook_OnHookCanceled;
            Motor.OnHookStarted += Motor_OnHookStarted;
            Motor.OnHookCanceled += Motor_OnHookCanceled;

            cursorSizeFactor = SettingsManager.Instance.cameraSettingsData.crosshairSize;
            float yOffset = 80 - SettingsManager.Instance.cameraSettingsData.ressourceOffset;
            offset = new Vector2(0, yOffset);

            Cursor.visible = false;

            GameObject cursors = GameObject.Find("Cursors").gameObject;

            cursorUI = FindObject(cursors, "ShurikenCursorUI");
            GameObject cursorParent = cursorUI.transform.parent.gameObject;

            foreach(Transform t in cursorParent.transform)
            {
                t.gameObject.SetActive(false);
            }

            hookSlider = FindObject(cursorUI, "HookSlider").gameObject;
            shuriken = FindObject(cursorUI, "Shuriken").gameObject;

            cursorUI.SetActive(true);
            hookSlider.SetActive(true);
            shuriken.SetActive(true);

            shurikenAmmo = shuriken.transform.Find("ShurikenAmmo").gameObject;
            ChangeCursorUIColor();

            hookSlider.GetComponent<Slider>().minValue = 0;
            hookSlider.GetComponent<Slider>().maxValue = motor.maxPlayerHookDuration;
            hookSlider.GetComponent<Slider>().value = motor.maxPlayerHookDuration;
            playerHookTimer = motor.maxPlayerHookDuration;
        }
    }

    private void OnDisable()
    {
        if (hasAuthority)
        {
            Boomerang.OnAmmoChanged -= Shuriken_OnAmmoChanged;
            Hook.OnWallHook -= Hook_OnWallHook;
            Hook.OnPlayerHook -= Hook_OnPlayerHook;
            Hook.OnHookCanceled -= Hook_OnHookCanceled;
            Motor.OnHookStarted -= Motor_OnHookStarted;
            Motor.OnHookCanceled -= Motor_OnHookCanceled;
        }
    }

    private void Update()
    {
        // Cursor Stuff
        if (hasAuthority)
        {
            float mouseSensitivity = 1;

            if (!GameMenu.Instance.gameMenuOpen)
                mouseSensitivity = SettingsManager.Instance.controlsSettingsData.mouseSensitivity;

            Vector2 pos = new Vector2(Input.mousePosition.x * mouseSensitivity, Input.mousePosition.y * mouseSensitivity);
            Vector2 center = new Vector2(Screen.width / 2, Screen.height / 2);

            Vector2 direction = pos - center;

            cursorPosition = direction + center;

            // Update Cursor UI
            if (!GameMenu.Instance.gameMenuOpen)
            {
                cursorUI.SetActive(true);
                Vector2 cursorPos = cursorPosition + offset;
                cursorUI.GetComponent<RectTransform>().position = new Vector3(cursorPos.x, cursorPos.y, 0);
            }
            else
            {
                cursorUI.SetActive(false);
            }
        }

        // Cursor Hook Stuff
        if (hasAuthority)
        {
            if (hookStarted)
            {
                if (emptyHook)
                {
                    ChangeHookSliderColor(new Color32(255, 131, 131, 110));
                }
                if (wallHook)
                {
                    float currentValue = Mathf.SmoothDamp(hookSlider.GetComponent<Slider>().value, 0, ref currentVelocity, lerpSpeed * Time.deltaTime);
                    hookSlider.GetComponent<Slider>().value = currentValue;
                }
                if (playerHook)
                {
                    playerHookTimer -= Time.deltaTime;
                    if (playerHookTimer > 0)
                    {
                        hookSlider.GetComponent<Slider>().value = playerHookTimer;
                    }
                    else
                    {
                        hookSlider.GetComponent<Slider>().value = 0;
                    }
                }
            }
            else
            {
                // Check if something is in range for hook
                CheckHook();

                if (!hookPossible)
                {
                    ChangeHookSliderTransparency(0.15f);
                }
                else
                {
                    ChangeHookSliderTransparency(1.0f);
                }
            }
        }

        // Cursor Hitmarker Stuff
        if (hasAuthority)
        {
            if (showHitmarker)
            {
                hitmarkerTimer += Time.deltaTime;
                if (hitmarkerTimer >= hitmarkerDuration)
                {
                    hitmarkerTimer = 0;
                    fadeHitmarker = true;
                }
            }

            if (fadeHitmarker)
            {
                hitmarkerFadeTimer += Time.deltaTime;
                currentAlpha -= Time.deltaTime;

                if (currentAlpha < 0)
                    currentAlpha = 0;

                if (hitmarkerFadeTimer >= hitmarkerFadeDuration)
                {
                    showHitmarker = false;
                    currentAlpha = 1;
                    hitmarkerFadeTimer = 0;
                    fadeHitmarker = false;
                }
            }
        }
    }

    public void OnGUI()
    {
        if (hasAuthority)
        {
            float size = 32 * cursorSizeFactor;
            GUI.color = new Color(1, 1, 1, 1);
            GUI.DrawTexture(new Rect(cursorPosition.x - (size / 2), Screen.height - cursorPosition.y - (size / 2), size, size), cursorTexture);

            if (showHitmarker)
            {
                GUI.color = new Color(1, 1, 1, currentAlpha);
                GUI.DrawTexture(new Rect(cursorPosition.x - (size / 2), Screen.height - cursorPosition.y - (size / 2), size, size), hitmarkerTexture);
            }
        }
    }



    // ***** EVENT CALLBACK METHODS *****

    public void Motor_OnHookStarted()
    {
        // Find out if Wall or Player Hook hit something or nothing at all
        hookStarted = true;
    }

    public void Hook_OnWallHook()
    {
        // Hook wall
        wallHook = true;
    }

    public void Hook_OnPlayerHook()
    {
        // Hook player
        playerHook = true;
    }

    public void Hook_OnHookCanceled()
    {
        // Hit nothing
        emptyHook = true;
    }

    public void Motor_OnHookCanceled()
    {
        hookStarted = false;
        wallHook = false;
        playerHook = false;
        emptyHook = false;

        ChangeHookSliderColor(new Color32(255, 255, 255, 255));

        // Let Slider go up in 0,1 sec (HookCooldown)    
        playerHookTimer = motor.maxPlayerHookDuration;

        StartCoroutine(LerpSliderOverTime(motor.hookCooldown, hookSlider.GetComponent<Slider>().maxValue));
    }

    public void Shuriken_OnAmmoChanged(ShurikenData shurikenData)
    {
        int ammoCount = shurikenAmmo.transform.childCount;

        if (ammoCount < shurikenData.maxAmmo)
        {
            if (ammoCount <= shurikenData.currentAmmo)
            {
                foreach (Transform child in shurikenAmmo.transform)
                {
                    child.gameObject.SetActive(true);
                }
                return;
            }

            if (ammoCount > shurikenData.currentAmmo)
            {
                int index = 0;
                foreach (Transform child in shurikenAmmo.transform)
                {
                    if (index < shurikenData.currentAmmo)
                    {
                        child.gameObject.SetActive(true);
                    }
                    else
                    {
                        child.gameObject.SetActive(false);
                    }

                    index++;
                }

                return;
            }
        }

        if (ammoCount > shurikenData.maxAmmo)
        {
            int index = 0;
            foreach (Transform child in shurikenAmmo.transform)
            {
                if (index < shurikenData.currentAmmo)
                {
                    child.gameObject.SetActive(true);
                }
                else
                {
                    child.gameObject.SetActive(false);
                }

                index++;
            }

            return;
        }

        if (ammoCount == shurikenData.maxAmmo)
        {
            int index = 0;
            foreach (Transform child in shurikenAmmo.transform)
            {
                if (index < shurikenData.currentAmmo)
                {
                    child.gameObject.SetActive(true);
                }
                else
                {
                    child.gameObject.SetActive(false);
                }

                index++;
            }

            return;
        }
    }



    // ***** HELPER METHODS *****

    private void CheckHook()
    {
        // Get Mouse Position
        Ray screenRay = hook.playerCam.ScreenPointToRay(Input.mousePosition * SettingsManager.Instance.controlsSettingsData.mouseSensitivity);
        Plane p = new Plane(Vector3.up, hook.player.transform.position);
        RaycastHit hit;

        LayerMask grappleLayers;
        if (gameObject.transform.root.tag == "Player_Blue")
        {
            grappleLayers = hook.grappleLayersBlue;
        }
        else
        {
            grappleLayers = hook.grappleLayersRed;
        }

        if (p.Raycast(screenRay, out float hitDist))
        {
            Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, this.transform.position.y, screenRay.GetPoint(hitDist).z);
            Vector3 rayDirection = -(this.transform.position - myPoint).normalized;
            if (Physics.SphereCast(this.transform.position, hook.collisionRadius, rayDirection, out hit, hook.maxDistance, grappleLayers))
            {
                float distanceFromPoint = Vector3.Distance(hook.player.transform.position, hit.point);
                if (distanceFromPoint <= hook.maxDistance)
                {
                    if (hit.collider.tag == "Wall" || hit.collider.tag == "Shield" || hit.collider.tag == "Safezone" || hit.collider.tag == "PlayerCollider")
                    {
                        // Hook possible
                        hookPossible = true;
                    }
                    else if (hit.collider.tag == "Flag_Blue")
                    {
                        if (gameObject.transform.root.tag == "Player_Blue")
                        {
                            if (!hit.collider.GetComponent<Flag>().onPlace)
                            {
                                // Hook possible
                                hookPossible = true;
                            }
                            else
                            {
                                // Hook impossible
                                hookPossible = false;
                            }
                        }
                        else
                        {
                            // Hook possible
                            hookPossible = true;
                        }
                    }
                    else if (hit.collider.tag == "Flag_Red")
                    {
                        if (gameObject.transform.root.tag == "Player_Red")
                        {
                            if (!hit.collider.GetComponent<Flag>().onPlace)
                            {
                                // Hook possible
                                hookPossible = true;
                            }
                            else
                            {
                                // Hook impossible
                                hookPossible = false;
                            }
                        }
                        else
                        {
                            // Hook possible
                            hookPossible = true;
                        }
                    }
                    else
                    {
                        // Hook impossible
                        hookPossible = false;
                    }
                }
                else
                {
                    // Hook impossible
                    hookPossible = false;
                }
            }
            else
            {
                // Hook impossible
                hookPossible = false;
            }
        }
    }

    private void ChangeHookSliderTransparency(float transparency)
    {
        Color color = hookSlider.transform.GetComponent<Image>().color;
        color.a = transparency;
        hookSlider.transform.GetComponent<Image>().color = color;

        GameObject fillArea = hookSlider.transform.GetChild(0).gameObject;

        GameObject fillSky = fillArea.transform.GetChild(0).gameObject;
        color = fillSky.transform.GetComponent<Image>().color;
        color.a = transparency;
        fillSky.transform.GetComponent<Image>().color = color;

        GameObject frame = hookSlider.transform.GetChild(1).gameObject;
        color = frame.transform.GetComponent<Image>().color;
        color.a = transparency;
        frame.transform.GetComponent<Image>().color = color;
    }

    private void ChangeHookSliderColor(Color32 color)
    {
        GameObject fillArea = hookSlider.transform.GetChild(0).gameObject;
        GameObject fillSky = fillArea.transform.GetChild(0).gameObject;
        fillSky.transform.GetComponent<Image>().color = color;
    }

    private IEnumerator LerpSliderOverTime(float seconds, float targetValue)
    {
        float animationTime = 0f;
        while (animationTime < seconds)
        {
            animationTime += Time.deltaTime;
            float lerpValue = animationTime / seconds;
            hookSlider.GetComponent<Slider>().value = Mathf.Lerp(hookSlider.GetComponent<Slider>().value, targetValue, lerpValue);
            yield return null;
        }
    }

    private GameObject FindObject(GameObject parent, string name)
    {
        Transform[] trs = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in trs)
        {
            if (t.name == name)
            {
                return t.gameObject;
            }
        }
        return null;
    }

}
