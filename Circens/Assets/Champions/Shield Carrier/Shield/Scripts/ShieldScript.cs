using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShieldScript : NetworkBehaviour
{
    // EVENTS
    public static event Action<ShieldData> OnShieldHealthChanged;
    public static event Action OnShieldDestroyed;
    public static event Action OnShieldRepaired;
    public static event Action OnShieldActive;
    public static event Action OnShieldInactive;

    // INPSECTOR VARIABLES
    [Header("Shield Reference")]
    public GameObject shieldVFX;   
    
    [Header("Shield Settings")]
    public float shieldWidth = 2;
    public float shieldHeight = 1;
    public float maxHealth = 100;
    public float regenerationAmount = 15;
    [SyncVar] public float currentHealth;

    [Header("Shield Colors")]
    [ColorUsage(true, true)]
    public Color shieldColorBlue;
    [ColorUsage(true, true)]
    public Color shieldColorRed;
    [ColorUsage(true, true)]
    public Color intersectionShieldColorBlue;
    [ColorUsage(true, true)]
    public Color intersectionShieldColorRed;
    [ColorUsage(true, false)]
    public Color shieldCenterRed;
    [ColorUsage(true, false)]
    public Color shieldCenterBlue;
    [ColorUsage(true, true)]
    public Color emissionShieldCenterRed;
    [ColorUsage(true, true)]
    public Color emissionShieldCenterBlue;

    [Header("Shockwave Settings")]
    public float shockWaveRadius = 3;
    public float showWaveRate = 1;
    public float shockWaveSpeed = 15;
    public float shockWaveDamage = 10;
    public GameObject shockWavePrefab; 
    public LayerMask targetLayers;
    public DontShootThroughWalls dontShootThroughWalls;

    [Header("Movement Settings")]
    public float drag_ShieldActive = 2;
    public float mass_ShieldActive = 1.6f;
    public float movementSpeed_ShieldActive = 8000;
    public float drag_ShieldNotActive = 1.8f;
    public float mass_ShieldNotActive = 1.2f;
    public float movementSpeed_ShieldNotActive = 10000;

    // PUBLIC VARIABLESD (HIDDEN)
    [HideInInspector]
    [ColorUsage(true, true)]
    public Color currentShieldColorRed;
    [HideInInspector]
    [ColorUsage(true, true)]
    public Color currentShieldColorBlue;

    // PRIVATES VARIABLES
    private float regenerationTimer = 0;
    private float shockWaveTimer = 0;
    
    private bool pufferShield = false;
    private bool shieldActive = false;
    private bool regenerateShield = false;
    private bool destroyed = false;
    private bool dead = false;
    private bool insideSafezone = false;
   
    private TMP_Text ammoText;
    private Motor motorScript;
    private HPRegeneration regenerationScript;
    private SoundManager soundManager;



    // ****** PUBLIC METHODS ******

    public void ResetWeapon()
    {
        currentHealth = maxHealth;

        currentShieldColorBlue.r = shieldColorBlue.r * (currentHealth / maxHealth);
        currentShieldColorBlue.g = shieldColorBlue.g * (currentHealth / maxHealth);
        currentShieldColorBlue.b = shieldColorBlue.b * (currentHealth / maxHealth);

        currentShieldColorRed.r = shieldColorRed.r * (currentHealth / maxHealth);
        currentShieldColorRed.g = shieldColorRed.g * (currentHealth / maxHealth);
        currentShieldColorRed.b = shieldColorRed.b * (currentHealth / maxHealth);

        CmdUpdateHealth(GetComponent<NetworkIdentity>().netId, currentHealth);
        regenerationTimer = 0;

        if (GetComponent<PlayerManager>().team == Team.BLUE)
        {
            shieldVFX.transform.Find("WallShield").gameObject.layer = 13;
            CmdSetShieldLayer(GetComponent<NetworkIdentity>().netId, 13);
        }
        else
        {
            shieldVFX.transform.Find("WallShield").gameObject.layer = 12;
            CmdSetShieldLayer(GetComponent<NetworkIdentity>().netId, 12);
        }

        if (hasAuthority)
            OnShieldHealthChanged?.Invoke(new ShieldData(this.currentHealth, maxHealth));

        StartCoroutine(ResetTime());
    }

    [Server]
    public void DamageShield(float damage, uint targetPlayerID)
    {
        // Find Target Player
        GameObject targetPlayer = GameManager.FindPlayerByID(targetPlayerID, gameObject.scene.handle);

        if (targetPlayer != null)
            targetPlayer.GetComponent<ShieldScript>().currentHealth -= damage;

        RpcTakeDamage(targetPlayer.GetComponent<ShieldScript>().currentHealth, targetPlayer);

        if(targetPlayer.GetComponent<ShieldScript>().currentHealth <= 0)
            targetPlayer.GetComponent<ShieldScript>().StartDestroyShield();
    }

    [ClientRpc]
    public void RpcTakeDamage(float currentHealth, GameObject targetPlayer)
    {
        this.currentHealth = currentHealth;

        if (hasAuthority)
            OnShieldHealthChanged?.Invoke(new ShieldData(this.currentHealth, maxHealth));

        if (currentHealth >= 0)
        {
            currentShieldColorBlue.r = shieldColorBlue.r * (currentHealth / maxHealth);
            currentShieldColorBlue.g = shieldColorBlue.g * (currentHealth / maxHealth);
            currentShieldColorBlue.b = shieldColorBlue.b * (currentHealth / maxHealth);

            currentShieldColorRed.r = shieldColorRed.r * (currentHealth / maxHealth);
            currentShieldColorRed.g = shieldColorRed.g * (currentHealth / maxHealth);
            currentShieldColorRed.b = shieldColorRed.b * (currentHealth / maxHealth);

            if (gameObject.tag == "Player_Blue")
            {
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorBlue);
            }
            else
            {
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorRed);
            }
        }
        else
        {
            currentShieldColorBlue.r = 0;
            currentShieldColorBlue.g = 0;
            currentShieldColorBlue.b = 0;

            currentShieldColorRed.r = 0;
            currentShieldColorRed.g = 0;
            currentShieldColorRed.b = 0;

            if (gameObject.tag == "Player_Blue")
            {
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorBlue);
            }
            else
            {
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorRed);
            }
        }
       
        
        if (currentHealth <= 0)
        {
            // Destroy Shield
            if (hasAuthority)
            {
                this.currentHealth = 0;
                destroyed = true;
                regenerateShield = true;
                dontShootThroughWalls.Exit();

                motorScript.ChangeMoveRate(movementSpeed_ShieldNotActive, GetComponent<NetworkIdentity>().netId);
                motorScript.ChangeMass(mass_ShieldNotActive, GetComponent<NetworkIdentity>().netId);
                motorScript.ChangeDrag(drag_ShieldNotActive, GetComponent<NetworkIdentity>().netId);

                OnShieldDestroyed?.Invoke();
            }
            targetPlayer.GetComponent<ShieldScript>().StartDestroyShield();
        }
    }

    public bool isShieldActive()
    {
        return shieldActive;
    }

    [Server]
    public void SetShieldForLateJoiners(string tag, float health)
    {       
        RpcActivateShieldForLateJoiners(tag, health);
    }

    [Server]
    public void SetShieldLayerForLateJoiners(string tag)
    {
        RpcSetShieldLayerForLateJoiners(tag);
    }   

    [Command]
    public void CmdSetShieldLayer(uint playerID, int layer)
    {
        // Find Target Player
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
            targetPlayer.GetComponent<ShieldScript>().shieldVFX.transform.Find("WallShield").gameObject.layer = layer;

        RpcSetShieldLayer(playerID, layer);
    }



    // ****** UNITY METHODS ******

    private void OnDisable()
    {
        if (hasAuthority)
        {
            PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
            PlayerManager.OnPlayerRespawned -= PlayerManager_OnPlayerRespawned;
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;
        soundManager = GetComponent<SoundManager>();

        currentShieldColorBlue = shieldColorBlue;
        currentShieldColorRed = shieldColorRed;

        if (hasAuthority)
        {
            PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
            PlayerManager.OnPlayerRespawned += PlayerManager_OnPlayerRespawned;

            ammoText = GameObject.FindGameObjectWithTag("AmmoUI").GetComponent<TMP_Text>();
            motorScript = this.GetComponent<Motor>();          
            regenerationScript = GetComponent<HPRegeneration>();           

            if (GetComponent<PlayerManager>().team == Team.BLUE) 
            {
                shieldVFX.transform.Find("WallShield").gameObject.layer = 13;
                CmdSetShieldLayer(GetComponent<NetworkIdentity>().netId, 13);
            }
            else
            {
                shieldVFX.transform.Find("WallShield").gameObject.layer = 12;
                CmdSetShieldLayer(GetComponent<NetworkIdentity>().netId, 12);
            }
        }
    }

    private void Update()
    {
        if (hasAuthority && !dead)
        {
            if (!destroyed && !insideSafezone)
            {
                if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !shieldActive && !pufferShield && !GameMenu.Instance.gameMenuOpen)
                {
                    regenerateShield = false;

                    StartCoroutine(ActivateShield());

                    OnShieldActive?.Invoke();
                }
                else if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && shieldActive && !pufferShield && !GameMenu.Instance.gameMenuOpen)
                {
                    StartCoroutine(DisableShield(0.4f));

                    OnShieldInactive?.Invoke();
                }
            }

            if (shieldActive && !pufferShield && !destroyed && !dontShootThroughWalls.insideWall)
                ShockWaves(); 
        }

        if (hasAuthority)
        {
            if (destroyed)
                ammoText.color = new Color32(183, 0, 0, 255);

            if (regenerateShield)
                Regnerate();  
        }

        /**
        if (hasAuthority)
        {
            if (ammoText != null)
                ammoText.text = currentHealth.ToString("F0") + "/" + maxHealth.ToString("F0");
        }
        **/
    }

    private void OnTriggerStay(Collider other)
    {
        if (hasAuthority)
        {
            if (other.tag == "Base")
            {
                if (shieldActive)
                    GetComponent<HPRegeneration>().CmdStopRegeneration();
            }

            if(other.tag == "Safezone_Trigger")
            {
                insideSafezone = true;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (hasAuthority)
        {
            if (other.tag == "Safezone_Trigger")
            {
                insideSafezone = false;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (hasAuthority)
        {
            Vector3 center = shieldVFX.transform.Find("CenterCircle").position;

            // Draw a yellow sphere at the transform's position
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(center, shockWaveRadius);
        }
    }



    // ***** EVENT CALLBACK METHODS *****

    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        if (hasAuthority)
        {
            dead = true;
            StartCoroutine(DisableShield(0));
        }
    }

    private void PlayerManager_OnPlayerRespawned()
    {
        if (hasAuthority)
        {
            dead = false;
        }
    }



    // ****** PRIVATE METHODS ******

    // *** SHOWCKWAVE ***

    private void ShockWaves()
    {
        shockWaveTimer += Time.deltaTime;
        if (shockWaveTimer >= showWaveRate)
        {
            shockWaveTimer = 0;
            CmdShockwaves(NetworkTime.time, shockWaveRadius, shockWaveDamage, shockWaveSpeed);
        }
    }

    [Command]
    private void CmdShockwaves(double networkTime, float radius, float damage, float speed)
    {
        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        Vector3 center = shieldVFX.transform.Find("CenterCircle").position;
        Collider[] hitColliders = new Collider[10];

        int hits = ps.OverlapSphere(center, radius, hitColliders, targetLayers, QueryTriggerInteraction.Collide);

        for (int i = 0; i < hits; i++)
        {
            if (hitColliders[i].tag == "PlayerCollider" && hitColliders[i].transform.parent.gameObject != this.gameObject)
            {
                GameObject target = hitColliders[i].transform.parent.gameObject;

                // Is the player from the other team?
                if (target.tag != this.gameObject.tag)
                {
                    double timePassed = NetworkTime.time - networkTime;

                    GameObject shockwave = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shockWavePrefab, center, Quaternion.identity) as GameObject;
                    shockwave.GetComponent<Shockwave>().Init((float)timePassed, true, speed, damage, hitColliders[i].gameObject.transform.parent.gameObject, this.gameObject);

                    RpcSpawnShockWave(networkTime, radius, damage, speed, hitColliders[i].gameObject.transform.parent.gameObject, center, this.gameObject);
                }
            }
        }
    }

    [ClientRpc]
    private void RpcSpawnShockWave(double networkTime, float radius, float damage, float speed, GameObject target, Vector3 center, GameObject player)
    {
        double timePassed = NetworkTime.time - networkTime;

        GameObject shockwave = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shockWavePrefab, center, Quaternion.identity) as GameObject;
        shockwave.GetComponent<Shockwave>().Init((float)timePassed, false, speed, damage, target, player);
    }

    [Client]
    public void DestroyShieldChilds()
    {
        foreach(Transform child in shieldVFX.transform.Find("WallShield").transform)
        {
            Destroy(child.gameObject);
        }
    }


    // *** REGENERATION ***

    private void Regnerate()
    {
        regenerationTimer += Time.deltaTime;

        if (regenerationTimer >= 0.1)
        {
            regenerationTimer = 0;
            currentHealth += regenerationAmount;

            OnShieldHealthChanged?.Invoke(new ShieldData(this.currentHealth, maxHealth));

            if (currentHealth > maxHealth)
            {
                currentShieldColorBlue.r = shieldColorBlue.r;
                currentShieldColorBlue.g = shieldColorBlue.g;
                currentShieldColorBlue.b = shieldColorBlue.b;

                currentShieldColorRed.r = shieldColorRed.r;
                currentShieldColorRed.g = shieldColorRed.g;
                currentShieldColorRed.b = shieldColorRed.b;
            }
            else
            {
                currentShieldColorBlue.r = shieldColorBlue.r * (currentHealth / maxHealth);
                currentShieldColorBlue.g = shieldColorBlue.g * (currentHealth / maxHealth);
                currentShieldColorBlue.b = shieldColorBlue.b * (currentHealth / maxHealth);

                currentShieldColorRed.r = shieldColorRed.r * (currentHealth / maxHealth);
                currentShieldColorRed.g = shieldColorRed.g * (currentHealth / maxHealth);
                currentShieldColorRed.b = shieldColorRed.b * (currentHealth / maxHealth);
            }

            CmdUpdateHealth(GetComponent<NetworkIdentity>().netId, currentHealth);

            if (currentHealth >= maxHealth)
            {
                currentHealth = maxHealth;
                CmdUpdateHealth(GetComponent<NetworkIdentity>().netId, currentHealth);
                regenerateShield = false;
                destroyed = false;
                ammoText.color = new Color32(255, 255, 255, 255);

                OnShieldRepaired?.Invoke();
            }
        }
    }

    [Command]
    private void CmdUpdateHealth(uint playerID, float currentHealth)
    {
        this.currentHealth = currentHealth;
        RpcUpdateHealth(playerID, currentHealth);
    }

    [ClientRpc]
    private void RpcUpdateHealth(uint playerID, float currentHealth)
    {
        if (!hasAuthority)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        player.GetComponent<ShieldScript>().currentHealth = currentHealth;

                        player.GetComponent<ShieldScript>().currentShieldColorBlue.r = player.GetComponent<ShieldScript>().shieldColorBlue.r * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorBlue.g = player.GetComponent<ShieldScript>().shieldColorBlue.g * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorBlue.b = player.GetComponent<ShieldScript>().shieldColorBlue.b * (currentHealth / maxHealth);

                        player.GetComponent<ShieldScript>().currentShieldColorRed.r = player.GetComponent<ShieldScript>().shieldColorRed.r * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorRed.g = player.GetComponent<ShieldScript>().shieldColorRed.g * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorRed.b = player.GetComponent<ShieldScript>().shieldColorRed.b * (currentHealth / maxHealth);
                    }
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        player.GetComponent<ShieldScript>().currentHealth = currentHealth;

                        player.GetComponent<ShieldScript>().currentShieldColorBlue.r = player.GetComponent<ShieldScript>().shieldColorBlue.r * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorBlue.g = player.GetComponent<ShieldScript>().shieldColorBlue.g * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorBlue.b = player.GetComponent<ShieldScript>().shieldColorBlue.b * (currentHealth / maxHealth);

                        player.GetComponent<ShieldScript>().currentShieldColorRed.r = player.GetComponent<ShieldScript>().shieldColorRed.r * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorRed.g = player.GetComponent<ShieldScript>().shieldColorRed.g * (currentHealth / maxHealth);
                        player.GetComponent<ShieldScript>().currentShieldColorRed.b = player.GetComponent<ShieldScript>().shieldColorRed.b * (currentHealth / maxHealth);
                    }
                }
            }
        }
    }


    // *** ACTIVATE SHIELD ***

    private IEnumerator ActivateShield()
    {
        pufferShield = true;

        shieldVFX.transform.Find("WallShield").transform.localScale = new Vector3(shieldHeight, shieldWidth, 1);
        DestroyShieldChilds();
        shieldVFX.SetActive(true);                                       // Activate Shield locally
        soundManager.PlaySoundForMeWithoutPaning("Shield_Activate", shieldVFX.transform.position);

        if (gameObject.tag == "Player_Blue")
        {
            //iTween.ColorTo(shieldVFX.transform.GetChild(3).gameObject, shieldColorBlue, 0);
            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorBlue);
            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorBlue);
            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
        }
        else
        {
            //iTween.ColorTo(shieldVFX.transform.GetChild(3).gameObject, shieldColorRed, 0);
            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorRed);
            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorRed);
            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
        }

        CmdActivateShield(GetComponent<NetworkIdentity>().netId, shieldHeight, shieldWidth);        // Activate Shield server

        motorScript.ChangeMoveRate(movementSpeed_ShieldActive, GetComponent<NetworkIdentity>().netId);
        motorScript.ChangeMass(mass_ShieldActive, GetComponent<NetworkIdentity>().netId);
        motorScript.ChangeDrag(drag_ShieldActive, GetComponent<NetworkIdentity>().netId);
        dontShootThroughWalls.Exit();

        yield return new WaitForSecondsRealtime(0.4f);

        pufferShield = false;
        shieldActive = true;
    }

    [Command]
    private void CmdActivateShield(uint playerID, float shieldHeight, float shieldWidth)
    {
        shieldVFX.transform.Find("WallShield").transform.localScale = new Vector3(shieldHeight, shieldWidth, 1);
        shieldVFX.SetActive(true);

        shieldActive = true;

        RpcActivateShield(playerID, shieldHeight, shieldWidth);
    }

    [ClientRpc]
    private void RpcActivateShield(uint playerID, float shieldHeight, float shieldWidth)
    {
        if (!hasAuthority)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        shieldVFX.transform.Find("WallShield").transform.localScale = new Vector3(shieldHeight, shieldWidth, 1);
                        player.GetComponent<ShieldScript>().DestroyShieldChilds();
                        player.GetComponent<ShieldScript>().shieldVFX.SetActive(true);
                        player.GetComponent<ShieldScript>().soundManager.PlaySoundForMe("Shield_Activate", shieldVFX.transform.position);

                        if (player.gameObject.tag == "Player_Blue")
                        {
                            //iTween.ColorTo(shieldVFX.transform.GetChild(3).gameObject, shieldColorBlue, 0);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorBlue);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorBlue);
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                        }
                        else
                        {
                            //iTween.ColorTo(shieldVFX.transform.GetChild(3).gameObject, shieldColorRed, 0);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorRed);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorRed);
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                        }
                    }
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        shieldVFX.transform.Find("WallShield").transform.localScale = new Vector3(shieldHeight, shieldWidth, 1);
                        player.GetComponent<ShieldScript>().DestroyShieldChilds();
                        player.GetComponent<ShieldScript>().shieldVFX.SetActive(true);
                        player.GetComponent<ShieldScript>().soundManager.PlaySoundForMe("Shield_Activate", shieldVFX.transform.position);

                        if (player.gameObject.tag == "Player_Blue")
                        {
                            //iTween.ColorTo(shieldVFX.transform.GetChild(3).gameObject, shieldColorBlue, 0);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorBlue);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorBlue);
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                        }
                        else
                        {
                            //iTween.ColorTo(shieldVFX.transform.GetChild(3).gameObject, shieldColorRed, 0);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorRed);
                            shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorRed);
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                            shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                            shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                            shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                        }
                    }
                }
            }
        }
    }


    // *** DEACTIVATE SHIELD ***

    private IEnumerator DisableShield(float pufferTime)
    {
        pufferShield = true;

        DestroyShieldChilds();
        shieldVFX.SetActive(false);
        soundManager.PlaySoundForMeWithoutPaning("Shield_Deactivate", shieldVFX.transform.position);
        CmdDeactivateShield(GetComponent<NetworkIdentity>().netId);

        motorScript.ChangeMoveRate(movementSpeed_ShieldNotActive, GetComponent<NetworkIdentity>().netId);
        motorScript.ChangeMass(mass_ShieldNotActive, GetComponent<NetworkIdentity>().netId);
        motorScript.ChangeDrag(drag_ShieldNotActive, GetComponent<NetworkIdentity>().netId);
        dontShootThroughWalls.Exit();

        yield return new WaitForSecondsRealtime(pufferTime);

        pufferShield = false;
        shieldActive = false;
        regenerateShield = true;
    }

    [Command]
    private void CmdDeactivateShield(uint playerID)
    {
        shieldVFX.SetActive(false);
        RpcDeactivateShield(playerID);

        shieldActive = false;
    }

    [ClientRpc]
    private void RpcDeactivateShield(uint playerID)
    {
        if (!hasAuthority)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    player.GetComponent<Motor>().ShieldScript_OnCancelShieldHooks(playerID);

                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        player.GetComponent<ShieldScript>().DestroyShieldChilds();
                        player.GetComponent<ShieldScript>().shieldVFX.SetActive(false);
                        player.GetComponent<ShieldScript>().soundManager.PlaySoundForMe("Shield_Deactivate", shieldVFX.transform.position);
                    }
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    player.GetComponent<Motor>().ShieldScript_OnCancelShieldHooks(playerID);

                    if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    {
                        player.GetComponent<ShieldScript>().DestroyShieldChilds();
                        player.GetComponent<ShieldScript>().shieldVFX.SetActive(false);
                        player.GetComponent<ShieldScript>().soundManager.PlaySoundForMe("Shield_Deactivate", shieldVFX.transform.position);
                    }
                }
            }
        }
    }


    // *** DESTROY SHIELD ***

    private void StartDestroyShield()
    {
        if(isClient)
            DestroyShieldChilds();

        if (shieldVFX.activeInHierarchy)
            shieldVFX.GetComponent<Shield>().StartDestroyShield();

        shieldActive = false;

        //CmdDestroyShield(GetComponent<NetworkIdentity>().netId);
    }

    [Command]
    private void CmdDestroyShield(uint playerID)
    {
        if(shieldVFX.activeInHierarchy)
            shieldVFX.GetComponent<Shield>().StartDestroyShield();

        RpcDestroyShield(playerID);
    }

    [ClientRpc]
    private void RpcDestroyShield(uint playerID)
    {
        if (!hasAuthority)
        {
            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    player.GetComponent<Motor>().ShieldScript_OnCancelShieldHooks(playerID);

                    if (player.GetComponent<NetworkIdentity>().netId == playerID && player.GetComponent<ShieldScript>().shieldVFX.activeInHierarchy)
                        player.GetComponent<ShieldScript>().shieldVFX.GetComponent<Shield>().StartDestroyShield();
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player.scene.handle == gameObject.scene.handle)
                {
                    player.GetComponent<Motor>().ShieldScript_OnCancelShieldHooks(playerID);

                    if (player.GetComponent<NetworkIdentity>().netId == playerID && player.GetComponent<ShieldScript>().shieldVFX.activeInHierarchy)
                        player.GetComponent<ShieldScript>().shieldVFX.GetComponent<Shield>().StartDestroyShield();
                }
            }
        }
    }



    // ***** HELPER METHODS *****

    private IEnumerator ResetTime()
    {
        yield return new WaitForSecondsRealtime(1f);
        shieldActive = false;
        regenerateShield = false;
        pufferShield = false;
        destroyed = false;

        if (hasAuthority)
            OnShieldInactive?.Invoke();
    }

    [ClientRpc]
    private void RpcActivateShieldForLateJoiners(string tag, float health)
    {
        if (!hasAuthority)
        {
            currentShieldColorBlue.r = shieldColorBlue.r * (health / maxHealth);
            currentShieldColorBlue.g = shieldColorBlue.g * (health / maxHealth);
            currentShieldColorBlue.b = shieldColorBlue.b * (health / maxHealth);

            currentShieldColorRed.r = shieldColorRed.r * (health / maxHealth);
            currentShieldColorRed.g = shieldColorRed.g * (health / maxHealth);
            currentShieldColorRed.b = shieldColorRed.b * (health / maxHealth);

            shieldVFX.transform.Find("WallShield").transform.localScale = new Vector3(shieldHeight, shieldWidth, 1);
            shieldVFX.SetActive(true);

            if (tag == "Player_Blue")
            {
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorBlue);
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorBlue);
                shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterBlue;
                shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
                shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterBlue);
            }
            else
            {
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("_Color", currentShieldColorRed);
                shieldVFX.transform.GetChild(3).GetComponent<MeshRenderer>().material.SetColor("IntersectionColor", intersectionShieldColorRed);
                shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.color = shieldCenterRed;
                shieldVFX.transform.GetChild(0).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                shieldVFX.transform.GetChild(1).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
                shieldVFX.transform.GetChild(2).GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", emissionShieldCenterRed);
            }
        }
    }

    [ClientRpc]
    private void RpcSetShieldLayerForLateJoiners(string tag)
    {
        if (!hasAuthority)
        {
            if (tag == "Player_Blue")
                shieldVFX.transform.Find("WallShield").gameObject.layer = 13;
            else
                shieldVFX.transform.Find("WallShield").gameObject.layer = 12;
        }
    }

    [ClientRpc]
    private void RpcSetShieldLayer(uint playerID, int layer)
    {
        // Find Target Player
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
            targetPlayer.GetComponent<ShieldScript>().shieldVFX.transform.Find("WallShield").gameObject.layer = layer;
    }
}

public struct ShieldData
{
    public float currentHealth;
    public float maxHealth;

    public ShieldData(float currentHealth, float maxHealth)
    {
        this.currentHealth = currentHealth;
        this.maxHealth = maxHealth;
    }
}
