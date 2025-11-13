using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using FirstGearGames.Mirrors.Assets.ColliderRollbacks;
using TMPro;
using System;

public class Rifle : NetworkBehaviour
{
    // EVENTS
    public static event Action<RifleData> OnAmmoChanged;

    // INSPECTOR VARIABLES
    [Header("Rifle Settings")]
    public int damage = 40;                     // Normal Damage
    public int reflectDamage = 30;              // Wall Shot Damage
    public int wallShots = 1;                   // Amount of wall shots
    public float range = 10;
    public float fireRate = 0.1f;               // Rate of the raycast shooting while holding the mouse button
    public float fireRateSingle = 0.5f;         // Rate of the raycast while "spamming" the button
    public float collisionRadius = 0.35f;

    [Header("Energy System")]
    public float energy;                        // Current Energy
    public float energyCostPerShot = 15;        // Energy Costs Per Shot
    public float energyPerReload;               // Amount of energy you get from one reload
    public float reloadEnergyTime = 0.001f;     // Reload Energy Time (Every X units of time the energy system reloads Y energy --> energyPerReload)  
    public float maxEnergy = 3000;

    [Header("Lazer Line")]
    public float lazerLineFadeTime = 0.3f;
    public float lazerLineThickness;
    public GameObject lazerLinePrefab;
    public LineRenderer laserLineRenderer;

    [Header("Shootable Layers")]
    public LayerMask shootable_Red;
    public LayerMask shootable_Blue;

    [Header("References")]
    public Transform gunTip;
    public Camera playerCam;
    public GameObject player;
    [SerializeField]
    public DontShootThroughWalls dontShootThroughWalls;

    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector] public float energyTimer = 0;
    [HideInInspector] public float nextFire = 0f;
    [HideInInspector] public float energyPerReloadWhileShooting = 1;
    [HideInInspector] public float energyPerReloadNotShooting = 50;
    [HideInInspector] public float pressMouseDetectionTime = 0.1f;
    [HideInInspector] public float detectionTimer = 0;
    [HideInInspector] public List<Vector3> linePositions = new List<Vector3>();
    [HideInInspector] public Vector3 pos1;
    [HideInInspector] public Vector3 pos2;
    [HideInInspector] public Vector3 pos3;
    [HideInInspector] public bool dead = false;
    [HideInInspector] public bool pressedMouse = false;
    [HideInInspector] public bool playedHoldEndSound = false;
    [HideInInspector] public bool insideWall = false;

    // PRIVATE VARIABLES
    private bool singleShot = true;
    private GameObject lazerLine;
    private TMP_Text ammoText;
    private HPRegeneration regenerationScript;
    private SoundManager soundManager;
    private GunnerCursorUI cursorUI;



    // ***** PUBLIC METHODS *****

    public void ResetWeapon()
    {
        if(energy != maxEnergy && GetComponent<SoundManager>() != null)
            GetComponent<SoundManager>().PlaySoundForAll("Laser_Loaded", transform.Find("Collider").transform.position);

        CleanUp();
        energy = maxEnergy;
        energyTimer = 0;
        energyPerReload = energyPerReloadNotShooting;
        detectionTimer = 0;

        if(hasAuthority)
            OnAmmoChanged?.Invoke(new RifleData(energy, maxEnergy));
    }

    public void CleanUp()
    {
        CmdDisableLazerLine();

        // Delete Loop Sound        
        if(GetComponent<SoundManager>() != null)
            GetComponent<SoundManager>().DeleteLoopSoundForAll("Laser_Shot_Hold", GetComponent<NetworkIdentity>().netId);
    }



    // ***** UNITY METHODS *****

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
        if (hasAuthority)
        {
            PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
            PlayerManager.OnPlayerRespawned += PlayerManager_OnPlayerRespawned;

            energy = maxEnergy;
            ammoText = GameObject.FindGameObjectWithTag("AmmoUI").GetComponent<TMP_Text>();

            regenerationScript = GetComponent<HPRegeneration>();
            soundManager = GetComponent<SoundManager>();
            cursorUI = GetComponent<GunnerCursorUI>();
        }
    }

    private void Update()
    {
        // Shooting
        if (base.hasAuthority && !dead && !dontShootThroughWalls.insideSafezone)
            CheckFire();

        if (base.hasAuthority && (dontShootThroughWalls.insideWall || dontShootThroughWalls.insidePlayer || dontShootThroughWalls.insideAlly || dontShootThroughWalls.insideShield))
        {
            // Disable Lazerline
            CmdDisableLazerLine();
            //dontShootThroughWalls.Exit();

            // Delete Loop Sound            
            //GetComponent<SoundManager>().DeleteLoopSoundForAll("Laser_Shot_Hold", GetComponent<NetworkIdentity>().netId);

            //pressedMouse = false;
            //singleShot = false;
            //playedHoldEndSound = false;
            //energyPerReload = energyPerReloadNotShooting;
            //detectionTimer = 0;
        }

        if(base.hasAuthority && dontShootThroughWalls.insideSafezone)
        {
            pressedMouse = false;
            singleShot = false;
            playedHoldEndSound = false;
            energyPerReload = energyPerReloadNotShooting;
            detectionTimer = 0;
        }

        // Energy System
        if (!dead)
        {
            energyTimer += Time.deltaTime;
            if (energyTimer >= reloadEnergyTime)
            {
                energyTimer = 0;

                if (energy < maxEnergy)
                {
                    energy += energyPerReload;
                    if(hasAuthority)
                        OnAmmoChanged?.Invoke(new RifleData(energy, maxEnergy));

                    if (energy >= maxEnergy)
                    {
                        energy = maxEnergy;
                        if (hasAuthority)
                            OnAmmoChanged?.Invoke(new RifleData(energy, maxEnergy));
                        GetComponent<SoundManager>().PlaySoundForAll("Laser_Loaded", transform.Find("Collider").transform.position);
                    }
                }
            }
        }

        /**
        // Ammo UI
        if(ammoText != null)
            ammoText.text = energy.ToString() + "/" + maxEnergy.ToString();
        **/
    }



    // ***** EVENT CALLBACK METHODS *****

    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        dead = true;
        //ResetWeapon();
        CleanUp();
    }

    private void PlayerManager_OnPlayerRespawned()
    {
        ResetWeapon();
        dead = false;       
    }


  
    // ***** SHOOTING METHODS *****

    private void CheckFire()
    {
        uint insidePlayerID = 0;
        if(dontShootThroughWalls.player != null)
            insidePlayerID = dontShootThroughWalls.player.GetComponent<NetworkIdentity>().netId;

        // Stop Firing
        if (Input.GetKeyUp((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !GameMenu.Instance.gameMenuOpen)
        {
            // Delete Loop Sound            
            GetComponent<SoundManager>().DeleteLoopSoundForAll("Laser_Shot_Hold", GetComponent<NetworkIdentity>().netId);

            // Play Sound
            if(pressedMouse && !playedHoldEndSound)
                GetComponent<SoundManager>().PlaySoundForAll("Laser_Hold_End", transform.Find("Collider").transform.position);

            // Disable Lazerline
            CmdDisableLazerLine();

            energyPerReload = energyPerReloadNotShooting;
            detectionTimer = 0;
            pressedMouse = false;
            singleShot = false;
            playedHoldEndSound = false;

            return;
        }
        // Start Firing
        if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !GameMenu.Instance.gameMenuOpen)
        {
            regenerationScript.CmdStopRegeneration();

            if (Time.time >= nextFire)
            {
                if (energy >= energyCostPerShot)
                {
                    // Start Reloading Energy
                    energyTimer = 0;

                    // Calculate Energy
                    energy -= energyCostPerShot;
                    OnAmmoChanged?.Invoke(new RifleData(energy, maxEnergy));

                    uint frame = FixedTimeSync.FixedFrame;

                    // Get Mouse Position
                    Ray screenRay = playerCam.ScreenPointToRay(cursorUI.GetCursorPosition());
                    Vector3 pos = player.transform.position;
                    Plane p = new Plane(Vector3.up, pos);

                    // Shoot Raycast
                    if (p.Raycast(screenRay, out float hitDist))
                    {
                        Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);
                        Vector3 rayDirection = -(gunTip.position - myPoint).normalized;
                        CmdFire(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius, false, wallShots, lazerLineThickness, dontShootThroughWalls.insidePlayer, dontShootThroughWalls.insideShield, dontShootThroughWalls.insideAlly, dontShootThroughWalls.insideWall, insidePlayerID);                      
                    }

                    // Play Sound
                    GetComponent<SoundManager>().PlaySoundForAll("Laser_Shot_Single", transform.Find("Collider").transform.position);

                    nextFire = Time.time + fireRateSingle;
                }
                else
                {
                    // Disable Lazerline
                    CmdDisableLazerLine();
                }
            }
            else
                return;

            energyPerReload = energyPerReloadWhileShooting;
        }
        else if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !GameMenu.Instance.gameMenuOpen)
        {
            detectionTimer += Time.deltaTime;
            if (detectionTimer >= pressMouseDetectionTime)
            {         
                regenerationScript.CmdStopRegeneration();

                // Recalculate nextFire !once! --> it was set to fireRateSingle + pressedMouseDetectionTime passed
                if (!pressedMouse)
                {
                    // Play Sound
                    GetComponent<SoundManager>().PlayLoopSoundForAll("Laser_Shot_Hold", transform.Find("Collider").transform.position, GetComponent<NetworkIdentity>().netId);

                    nextFire = nextFire + (fireRate - fireRateSingle) + (fireRate - pressMouseDetectionTime);
                    pressedMouse = true;
                }

                uint frame = FixedTimeSync.FixedFrame;

                if (Time.time >= nextFire)
                {
                    if (energy >= energyCostPerShot)
                    {
                        // Calculate Energy
                        energy -= energyCostPerShot;
                        OnAmmoChanged?.Invoke(new RifleData(energy, maxEnergy));

                        // Get Mouse Position
                        Ray screenRay = playerCam.ScreenPointToRay(cursorUI.GetCursorPosition());
                        Vector3 pos = player.transform.position;
                        Plane p = new Plane(Vector3.up, pos);

                        // Shoot Raycast
                        if (p.Raycast(screenRay, out float hitDist))
                        {
                            Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);
                            Vector3 rayDirection = -(gunTip.position - myPoint).normalized;
                            if (singleShot)
                            {
                                // Play Sound
                                GetComponent<SoundManager>().PlaySoundForAll("Laser_Shot_Single", transform.Find("Collider").transform.position);

                                CmdFire(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius, false, wallShots, lazerLineThickness, dontShootThroughWalls.insidePlayer, dontShootThroughWalls.insideShield, dontShootThroughWalls.insideAlly, dontShootThroughWalls.insideWall, insidePlayerID);
                            }
                            else
                                CmdFire(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius, true, wallShots, lazerLineThickness, dontShootThroughWalls.insidePlayer, dontShootThroughWalls.insideShield, dontShootThroughWalls.insideAlly, dontShootThroughWalls.insideWall, insidePlayerID);
                        }

                        nextFire = Time.time + fireRate;
                    }
                    else
                    {
                        if (!singleShot)
                        {
                            // Delete Loop Sound
                            GetComponent<SoundManager>().DeleteLoopSoundForAll("Laser_Shot_Hold", GetComponent<NetworkIdentity>().netId);

                            // Play Sound
                            GetComponent<SoundManager>().PlaySoundForAll("Laser_Hold_End", transform.Find("Collider").transform.position);

                            playedHoldEndSound = true;
                        }

                        singleShot = true;
                        // Disable Lazerline
                        CmdDisableLazerLine();
                    }
                }
                else
                {
                    // Get Mouse Position
                    Ray screenRay = playerCam.ScreenPointToRay(cursorUI.GetCursorPosition());
                    Vector3 pos = player.transform.position;
                    Plane p = new Plane(Vector3.up, pos);

                    // Update Lazerline
                    if (p.Raycast(screenRay, out float hitDist))
                    {
                        Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);
                        Vector3 rayDirection = -(gunTip.position - myPoint).normalized;

                        CmdUpdateLazerLine(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius, wallShots, lazerLineThickness, dontShootThroughWalls.insidePlayer, dontShootThroughWalls.insideShield, dontShootThroughWalls.insideAlly, dontShootThroughWalls.insideWall);
                    }

                    return;
                }

                energyPerReload = energyPerReloadWhileShooting;
            }
        }
        /**
        if (Input.GetKeyDown(KeyCode.Mouse0))
        {
            if (energy >= energyCostPerShot)
            {
                energy -= energyCostPerShot;

                uint frame = FixedTimeSync.FixedFrame;

                if (Time.time < nextFire)
                {
                    return;
                }
                else
                {
                    // Get Mouse Position
                    Ray screenRay = playerCam.ScreenPointToRay(cursorPosition);
                    Vector3 pos = player.transform.position;
                    //pos.y += 1;
                    Plane p = new Plane(Vector3.up, pos);

                    if (p.Raycast(screenRay, out float hitDist))
                    {
                        Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);
                        Vector3 rayDirection = -(gunTip.position - myPoint).normalized;
                        CmdFire(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius);
                    }

                    nextFire = Time.time + fireRateSingle;
                }               
            }
            else
            {
                // Disable Lazerline
                CmdDisableLazerLine();
            }

            energyPerReload = energyPerReloadWhileShooting;
        }
        else if (Input.GetKey(KeyCode.Mouse0))
        {
            detectionTimer += Time.deltaTime;
            if (detectionTimer >= pressMouseDetectionTime)
            {             
                if (energy >= energyCostPerShot)
                {
                    if (!pressedMouse)
                    {
                        nextFire = Time.time + fireRate - pressMouseDetectionTime;
                        pressedMouse = true;
                    }

                    energy -= energyCostPerShot;

                    uint frame = FixedTimeSync.FixedFrame;

                    if (Time.time < nextFire)
                    {
                        // Only Update Lazerline;

                        Ray screenRay = playerCam.ScreenPointToRay(cursorPosition);
                        Vector3 pos = player.transform.position;
                        Plane p = new Plane(Vector3.up, pos);

                        if (p.Raycast(screenRay, out float hitDist))
                        {
                            Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);
                            Vector3 rayDirection = -(gunTip.position - myPoint).normalized;
                            CmdUpdateLazerLine(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius);
                        }

                        return;
                    }
                    else
                    {
                        // Get Mouse Position
                        Ray screenRay = playerCam.ScreenPointToRay(cursorPosition);
                        Vector3 pos = player.transform.position;
                        //pos.y += 1;
                        Plane p = new Plane(Vector3.up, pos);

                        if (p.Raycast(screenRay, out float hitDist))
                        {
                            Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);
                            Vector3 rayDirection = -(gunTip.position - myPoint).normalized;
                            CmdFire(frame, gunTip.position, rayDirection, range, damage, reflectDamage, collisionRadius);
                        }

                        nextFire = Time.time + fireRate;
                    }     
                }
                else
                {
                    // Disable Lazerline
                    CmdDisableLazerLine();
                }

                energyPerReload = energyPerReloadWhileShooting;
            }
        }
        **/
    }

    [Command]
    private void CmdFire(uint fixedFrame, Vector3 start, Vector3 direction, float range, int damage, int reflectDamage, float collisionRadius, bool lerp, int wallShots, float lazerLineThickness, bool insidePlayer, bool insideShield, bool insideAlly, bool insideWall, uint insidePlayerID)
    {
        //Notes
        /* Rollback using the frame sent in while
         * also including the interpolated reduction value. */
        //RollbackManager.RollbackSteps((float)fixedFrame - FixedTimeSync.InterpolationReduction, RollbackManager.PhysicsTypes.ThreeDimensional);
        //RollbackManager.RollbackSteps((float)fixedFrame, RollbackManager.PhysicsTypes.ThreeDimensional);

        /* Perform your raycast here using typical values.
         * EG: Trace from start, to direction, on whatever hit
         * layers you would normally use. Process hit results normally. */
        if (insidePlayer && insidePlayerID != 0)
        {
            // Play Sound
            GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", transform.Find("Collider").transform.position, 0.15f);
            GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", transform.Find("Collider").transform.position);

            GameObject targetPlayer = GameManager.FindPlayerByID(insidePlayerID, gameObject.scene.handle);

            targetPlayer.GetComponent<PlayerManager>().ServerTakeDamage(damage, targetPlayer.GetComponent<PlayerManager>().team, targetPlayer.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, lerp);
            DisableLazerLine();
            dontShootThroughWalls.ExitOnServerAndClient();

            GetComponent<GunnerCursorUI>().RpcShowHitMarker();
            return;
        }
        else if (insideShield && insidePlayerID != 0)
        {
            // Play Sound
            GetComponent<SoundManager>().RpcPlaySoundForAll("Shield_Deflect_Continuous_Hit", transform.Find("Collider").transform.position);

            GameObject targetPlayer = GameManager.FindPlayerByID(insidePlayerID, gameObject.scene.handle);

            // Damage Shield
            targetPlayer.GetComponent<ShieldScript>().DamageShield(damage, targetPlayer.GetComponent<NetworkIdentity>().netId);
            DisableLazerLine();
            dontShootThroughWalls.ExitOnServerAndClient();
            return;
        }
        else if (insideAlly && insidePlayerID != 0)
        {
            // Play Sound
            GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", transform.Find("Collider").transform.position, 0.15f);
            DisableLazerLine();
            dontShootThroughWalls.ExitOnServerAndClient();
            return;
        }
        else if (insideWall)
        {
            DisableLazerLine();
            dontShootThroughWalls.ExitOnServerAndClient();
            return;
        }

        if (dontShootThroughWalls.insidePlayer && dontShootThroughWalls.player != null)
        {
            // Play Sound
            GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", transform.Find("Collider").transform.position, 0.15f);
            GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", transform.Find("Collider").transform.position);

            dontShootThroughWalls.player.GetComponent<PlayerManager>().ServerTakeDamage(damage, dontShootThroughWalls.player.GetComponent<PlayerManager>().team, dontShootThroughWalls.player.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, lerp);
            DisableLazerLine();
            dontShootThroughWalls.Exit();

            GetComponent<GunnerCursorUI>().RpcShowHitMarker();
            return;
        }
        else if (dontShootThroughWalls.insideShield && dontShootThroughWalls.player != null)
        {
            // Play Sound
            GetComponent<SoundManager>().RpcPlaySoundForAll("Shield_Deflect_Continuous_Hit", transform.Find("Collider").transform.position);

            // Damage Shield
            dontShootThroughWalls.player.GetComponent<ShieldScript>().DamageShield(damage, dontShootThroughWalls.player.GetComponent<NetworkIdentity>().netId);
            DisableLazerLine();
            dontShootThroughWalls.Exit();
            return;
        }
        else if (dontShootThroughWalls.insideAlly && dontShootThroughWalls.player != null)
        {
            // Play Sound
            GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", transform.Find("Collider").transform.position, 0.15f);           
            DisableLazerLine();
            dontShootThroughWalls.Exit();
            return;
        }
        else if (dontShootThroughWalls.insideWall)
        {
            DisableLazerLine();
            dontShootThroughWalls.Exit();
            return;
        }
        else
        {
            PerformRaycastShoot(start, direction, range, damage, reflectDamage, collisionRadius, lerp, wallShots, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }

        /* After performing your trace it's important to call RollbackManager.ReturnForward(). */
        //RollbackManager.ReturnForward();
    }

    [Server]
    private void PerformRaycastShoot(Vector3 start, Vector3 direction, float range, int damage, int reflectDamage, float collisionRadius, bool lerp, int wallShots, float lazerLineThickness, bool insidePlayer, bool insideShield, bool insideAlly, bool insideWall)
    {
        if (dontShootThroughWalls.insideWall || dontShootThroughWalls.insidePlayer || dontShootThroughWalls.insideAlly || dontShootThroughWalls.insideShield)
        {
            dontShootThroughWalls.Exit();
            DisableLazerLine();
            return;
        }

        linePositions.Clear();
        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        RaycastHit hit;

        LayerMask shootable;
        if (this.gameObject.tag == "Player_Blue")
            shootable = shootable_Blue;
        else
            shootable = shootable_Red;

        if (ps.SphereCast(start, collisionRadius, direction, out hit, range, shootable))
        {
            // Did I hit a player?
            if (hit.collider.tag == "PlayerCollider" && hit.collider.transform.parent.gameObject != player)
            {
                GameObject target = hit.collider.transform.parent.gameObject;

                // Is the player from the other team?
                if (target.tag != this.gameObject.tag)
                {
                    // Play Sound
                    GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", hit.collider.transform.position, 0.15f);
                    GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", transform.Find("Collider").transform.position);
                    GetComponent<GunnerCursorUI>().RpcShowHitMarker();

                    // Damage, Dying, Respawning
                    Debug.Log("Spieler aus gegnerischen Team getroffen");
                    target.GetComponent<PlayerManager>().ServerTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, lerp);
                }
                else
                {
                    Debug.Log("Spieler aus eigenem Team getroffen");
                }

                linePositions.Add(gunTip.position + gunTip.forward.normalized * 1.125f);
                linePositions.Add(hit.point);

                SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                return;
            }
            else if (hit.collider.tag == "Shield")
            {
                GameObject target = hit.collider.transform.root.gameObject;

                // Is shield from the other team?
                if (target.tag != player.gameObject.tag)
                {
                    // Play Sound
                    GetComponent<SoundManager>().RpcPlaySoundForAll("Shield_Deflect_Continuous_Hit", hit.collider.transform.position);

                    // Damage Shield
                    target.GetComponent<ShieldScript>().DamageShield(damage, target.GetComponent<NetworkIdentity>().netId);
                }
            }

            // Wall shot case (You hit a collider, but still have range left)
            DoWallShot(0, direction, hit, (gunTip.position + gunTip.forward.normalized * 1.125f), range, shootable, ps, lerp, wallShots, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);

            SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }
        else
        {
            // Shot that hits nothing
            linePositions.Add(start);
            linePositions.Add((start + (range * direction)));

            SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }
    }

    [Server]
    private void DoWallShot(int wallShotCounter, Vector3 rayDirection, RaycastHit hit, Vector3 oldPos, float newRange, LayerMask shootable, PhysicsScene ps, bool lerp, int wallShots, float lazerLineThickness, bool insidePlayer, bool insideShield, bool insideAlly, bool insideWall)
    {
        if (wallShotCounter < wallShots)
        {
            wallShotCounter++;
            RaycastHit newHit;

            if (hit.distance <= newRange)
            {
                // Play Sound
                GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Wall", hit.collider.transform.position, 0.15f);

                linePositions.Add(oldPos);
                linePositions.Add(hit.point);

                // Calculate remaining range
                newRange = newRange - Vector3.Distance(hit.point, oldPos);
                // Angle of incidence = Angle of reflection
                Vector2 newDir2D = Vector2.Reflect(new Vector2(rayDirection.x, rayDirection.z), new Vector2(hit.normal.x, hit.normal.z));
                //Vector3 newDir = Vector3.Reflect(rayDirection, hit.normal);
                Vector3 newDir = new Vector3(newDir2D.x, 0, newDir2D.y);

                //Debug.Log("Ray Direction: " + rayDirection+ " | New Direction: " + newDir + " | Hit Normal: " + hit.normal + " | Hit Point: " + hit.point);

                // Shoot again
                if (ps.SphereCast(hit.point, collisionRadius, newDir, out newHit, newRange, shootable))
                {
                    // Did I hit a player?
                    if (newHit.collider.tag == "PlayerCollider" && newHit.collider.transform.parent.gameObject != player)
                    {
                        GameObject target = newHit.collider.transform.parent.gameObject;

                        // Is the player from the other team?
                        if (target.tag != this.gameObject.tag)
                        {
                            // Play Sound
                            GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", newHit.collider.transform.position, 0.15f);
                            GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", transform.Find("Collider").transform.position);
                            GetComponent<GunnerCursorUI>().RpcShowHitMarker();

                            // Damage, Dying, Respawning
                            Debug.Log("Spieler aus gegnerischen Team getroffen");
                            target.GetComponent<PlayerManager>().ServerTakeDamage(reflectDamage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, lerp);
                        }
                        else
                        {
                            Debug.Log("Spieler aus eigenem Team getroffen");
                        }

                        linePositions.Add(newHit.point);

                        SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                        return;
                    }
                    else if (newHit.collider.tag == "Shield")
                    {
                        GameObject target = newHit.collider.transform.root.gameObject;

                        // Is shield from the other team?
                        if (target.tag != player.gameObject.tag)
                        {
                            // Play Sound
                            GetComponent<SoundManager>().RpcPlaySoundForAll("Shield_Deflect_Continuous_Hit", newHit.collider.transform.position);

                            // Damage Shield
                            target.GetComponent<ShieldScript>().DamageShield(reflectDamage, target.GetComponent<NetworkIdentity>().netId);
                        }
                    }

                    // Wallshot allowed only once, it can not bounce 2 times
                    if (newHit.distance <= newRange)
                        DoWallShot(wallShotCounter, newDir, newHit, hit.point, newRange, shootable, ps, lerp, wallShots, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                    else
                        linePositions.Add((hit.point + (newRange * newDir)));

                    SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                }
                else
                {
                    linePositions.Add((hit.point + (newRange * newDir)));
                    SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                }
            }
            else
            {
                // Shot that hits nothing
                linePositions.Add(oldPos);
                linePositions.Add((oldPos + (newRange * rayDirection)));
            }
        }
        else
        {
            if (wallShots == 0)
                linePositions.Add(oldPos);

            linePositions.Add(hit.point);
            SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }
    }

    /**
    [Command]
    private void CmdUpdateLazerLine(uint fixedFrame, Vector3 start, Vector3 direction, float range, int damage, int reflectDamage, float collisionRadius)
    {
        if (dontShootThroughWalls.insideWall || dontShootThroughWalls.insidePlayer || dontShootThroughWalls.insideShield)
        {
            DisableLazerLine();
            return;
        }

        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        RaycastHit hit;
        RaycastHit newHit;

        LayerMask shootable;
        if (this.gameObject.tag == "Player_Blue")
            shootable = shootable_Blue;
        else
            shootable = shootable_Red;

        if (ps.SphereCast(start, collisionRadius, direction, out hit, range, shootable))
        {
            if (hit.collider.tag == "PlayerCollider" && hit.collider.transform.parent.gameObject != player)
            {
                pos1 = gunTip.position + gunTip.forward.normalized * 1.125f;
                pos2 = hit.point;
                pos3 = hit.point;

                SpawnLazerLine(this.gameObject.tag);
                return;
            }

            if (hit.distance <= range)
            {
                pos1 = gunTip.position + gunTip.forward.normalized * 1.125f;
                pos2 = hit.point;

                float newRange = range - Vector3.Distance(hit.point, start);
                Vector3 newDir = Vector3.Reflect(direction, hit.normal);

                if (ps.SphereCast(hit.point, collisionRadius, newDir, out newHit, newRange, shootable))
                {
                    if (newHit.collider.tag == "PlayerCollider" && newHit.collider.transform.parent.gameObject != player)
                    {
                        pos3 = newHit.point;

                        SpawnLazerLine(this.gameObject.tag);
                        return;
                    }

                    if (newHit.distance <= newRange)
                        pos3 = newHit.point;
                    else
                        pos3 = hit.point + (newRange * newDir);

                    SpawnLazerLine(this.gameObject.tag);
                }
                else
                {
                    pos3 = hit.point + (newRange * newDir);
                    SpawnLazerLine(this.gameObject.tag);
                }
            }
            else
            {
                pos1 = start;
                pos2 = start + (range * direction);
                pos3 = start + (range * direction);
            }

            SpawnLazerLine(this.gameObject.tag);
        }
        else
        {
            pos1 = start;
            pos2 = start + (range * direction);
            pos3 = start + (range * direction);

            SpawnLazerLine(this.gameObject.tag);
        }
    }

    [Server]
    private void PerformRaycastShoot(Vector3 start, Vector3 direction, float range, int damage, int reflectDamage, float collisionRadius, bool lerp)
    {
        if (dontShootThroughWalls.insideWall || dontShootThroughWalls.insidePlayer || dontShootThroughWalls.insideShield)
            return;

        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        RaycastHit hit;
        RaycastHit newHit;

        LayerMask shootable;
        if (this.gameObject.tag == "Player_Blue")
            shootable = shootable_Blue;
        else
            shootable = shootable_Red;

        if (ps.SphereCast(start, collisionRadius, direction, out hit, range, shootable))
        {
            if (hit.collider.tag == "PlayerCollider" && hit.collider.transform.parent.gameObject != player)
            {
                GameObject target = hit.collider.transform.parent.gameObject;

                if(target.tag != this.gameObject.tag)
                {
                    // Play Sound
                    GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", hit.collider.transform.position, 0.15f);
                    GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", transform.Find("Collider").transform.position);

                    // Damage, Dying, Respawning
                    Debug.Log("Spieler aus gegnerischen Team getroffen");
                    target.GetComponent<PlayerManager>().ServerTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, lerp);
                }
                else
                {
                    Debug.Log("Spieler aus eigenem Team getroffen");
                }

                pos1 = gunTip.position + gunTip.forward.normalized * 1.125f;
                pos2 = hit.point;
                pos3 = hit.point;

                SpawnLazerLine(this.gameObject.tag);
                return;
            }          
            else if(hit.collider.tag == "Shield")
            {
                GameObject target = hit.collider.transform.root.gameObject;

                if (target.tag != player.gameObject.tag)
                {
                    // Play Sound
                    GetComponent<SoundManager>().RpcPlaySoundForAll("Shield_Deflect_Continuous_Hit", hit.collider.transform.position);

                    // Damage Shield
                    target.GetComponent<ShieldScript>().DamageShield(damage, target.GetComponent<NetworkIdentity>().netId);
                }
            }
            if (hit.distance <= range)
            {
                // Play Sound
                GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Wall", hit.collider.transform.position, 0.15f);

                pos1 = gunTip.position + gunTip.forward.normalized * 1.125f;
                pos2 = hit.point;

                float newRange = range - Vector3.Distance(hit.point, start);
                Vector3 newDir = Vector3.Reflect(direction, hit.normal);

                if (ps.SphereCast(hit.point, collisionRadius, newDir, out newHit, newRange, shootable))
                {
                    if (newHit.collider.tag == "PlayerCollider" && newHit.collider.transform.parent.gameObject != player)
                    {
                        GameObject target = newHit.collider.transform.parent.gameObject;

                        if (target.tag != this.gameObject.tag)
                        {
                            // Play Sound
                            GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Laser_Hit_Champion", newHit.collider.transform.position, 0.15f);
                            GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", transform.Find("Collider").transform.position);

                            // Damage, Dying, Respawning
                            Debug.Log("Spieler aus gegnerischen Team getroffen");
                            target.GetComponent<PlayerManager>().ServerTakeDamage(reflectDamage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, lerp);
                        }
                        else
                        {
                            Debug.Log("Spieler aus eigenem Team getroffen");
                        }

                        pos3 = newHit.point;

                        SpawnLazerLine(this.gameObject.tag);
                        return;
                    }
                    else if (newHit.collider.tag == "Shield")
                    {
                        GameObject target = newHit.collider.transform.root.gameObject;

                        if (target.tag != player.gameObject.tag)
                        {
                            // Play Sound
                            GetComponent<SoundManager>().RpcPlaySoundForAll("Shield_Deflect_Continuous_Hit", newHit.collider.transform.position);

                            // Damage Shield
                            target.GetComponent<ShieldScript>().DamageShield(reflectDamage, target.GetComponent<NetworkIdentity>().netId);
                        }
                    }

                    if (newHit.distance <= newRange)
                        pos3 = newHit.point;
                    else
                        pos3 = hit.point + (newRange * newDir);

                    SpawnLazerLine(this.gameObject.tag);
                }
                else
                {
                    pos3 = hit.point + (newRange * newDir);
                    SpawnLazerLine(this.gameObject.tag);
                }
            }
            else
            {
                pos1 = start;
                pos2 = start + (range * direction);
                pos3 = start + (range * direction);
            }

            SpawnLazerLine(this.gameObject.tag);
        }
        else
        {
            // Schuss der nichts trifft
            pos1 = start;
            pos2 = start + (range * direction);
            pos3 = start + (range * direction);

            SpawnLazerLine(this.gameObject.tag);
        }
    }
    **/



    // ***** LAZER LINE METHODS *****

    [Command]
    private void CmdUpdateLazerLine(uint fixedFrame, Vector3 start, Vector3 direction, float range, int damage, int reflectDamage, float collisionRadius, int wallShots, float lazerLineThickness, bool insidePlayer, bool insideShield, bool insideAlly, bool insideWall)
    {
        if (dontShootThroughWalls.insideWall || dontShootThroughWalls.insidePlayer || dontShootThroughWalls.insideAlly || dontShootThroughWalls.insideShield || insidePlayer || insideShield || insideAlly || insideWall)
        {
            DisableLazerLine();
            dontShootThroughWalls.Exit();
            return;
        }

        linePositions.Clear();
        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        RaycastHit hit;

        LayerMask shootable;
        if (this.gameObject.tag == "Player_Blue")
            shootable = shootable_Blue;
        else
            shootable = shootable_Red;

        if (ps.SphereCast(start, collisionRadius, direction, out hit, range, shootable))
        {
            // Did I hit a player?
            if (hit.collider.tag == "PlayerCollider" && hit.collider.transform.parent.gameObject != player)
            {
                linePositions.Add(gunTip.position + gunTip.forward.normalized * 1.125f);
                linePositions.Add(hit.point);

                SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                return;
            }

            UpdateLazerLineWallshot(0, direction, hit, (gunTip.position + gunTip.forward.normalized * 1.125f), range, shootable, ps, wallShots, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);  

            SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }
        else
        {
            // Shot that hits nothing
            linePositions.Add(start);
            linePositions.Add((start + (range * direction)));

            SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }
    }

    [Server]
    private void UpdateLazerLineWallshot(int wallShotCounter, Vector3 rayDirection, RaycastHit hit, Vector3 oldPos, float newRange, LayerMask shootable, PhysicsScene ps, int wallShots, float lazerLineThickness, bool insidePlayer, bool insideShield, bool insideAlly, bool insideWall)
    {
        if (wallShotCounter < wallShots)
        {
            wallShotCounter++;
            RaycastHit newHit;

            // Wall shot case (You hit a collider, but still have range left)
            if (hit.distance <= newRange)
            {
                linePositions.Add(oldPos);
                linePositions.Add(hit.point);

                // Calculate remaining range
                newRange = newRange - Vector3.Distance(hit.point, oldPos);
                // Angle of incidence = Angle of reflection
                Vector2 newDir2D = Vector2.Reflect(new Vector2(rayDirection.x, rayDirection.z), new Vector2(hit.normal.x, hit.normal.z));
                //Vector3 newDir = Vector3.Reflect(rayDirection, hit.normal);
                Vector3 newDir = new Vector3(newDir2D.x, 0, newDir2D.y);


                // Shoot again
                if (ps.SphereCast(hit.point, collisionRadius, newDir, out newHit, newRange, shootable))
                {
                    // Did I hit a player?
                    if (newHit.collider.tag == "PlayerCollider" && newHit.collider.transform.parent.gameObject != player)
                    {
                        linePositions.Add(newHit.point);

                        SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                        return;
                    }

                    // Wallshot allowed only once, it can not bounce 2 times
                    if (newHit.distance <= newRange)
                        UpdateLazerLineWallshot(wallShotCounter, newDir, newHit, hit.point, newRange, shootable, ps, wallShots, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                    else
                        linePositions.Add((hit.point + (newRange * newDir)));

                    SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                }
                else
                {
                    linePositions.Add((hit.point + (newRange * newDir)));
                    SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
                }
            }
            else
            {
                // Shot that hits nothing
                linePositions.Add(oldPos);
                linePositions.Add((oldPos + (newRange * rayDirection)));
            }
        }
        else
        {
            if (wallShots == 0)
                linePositions.Add(oldPos);

            linePositions.Add(hit.point);
            SpawnLazerLine(this.gameObject.tag, lazerLineThickness, insidePlayer, insideShield, insideAlly, insideWall);
        }
    }

    [Server]
    private void SpawnLazerLine(string tag, float thickness, bool insidePlayer, bool insideShield, bool insideAlly, bool insideWall)
    {
        if (!dontShootThroughWalls.insideWall && !dontShootThroughWalls.insidePlayer && !dontShootThroughWalls.insideAlly && !dontShootThroughWalls.insideShield && !insidePlayer && !insideShield && !insideAlly && !insideWall)
        {
            if (lazerLine == null)
            {
                lazerLine = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, lazerLinePrefab);

                //lazerLine.GetComponent<LazerLineBehaviour>().pos1 = pos1;
                //lazerLine.GetComponent<LazerLineBehaviour>().pos2 = pos2;
                //lazerLine.GetComponent<LazerLineBehaviour>().pos3 = pos3;
                //lazerLine.GetComponent<LazerLineBehaviour>().DeleteLazerLine(0.115f);

                NetworkServer.Spawn(lazerLine);

                lazerLine.GetComponent<LazerLineBehaviour>().SetPositionCount(linePositions.Count);

                int index = 0;
                foreach (Vector3 vector in linePositions)
                    lazerLine.GetComponent<LazerLineBehaviour>().SetPositions(index++, vector);

                lazerLine.GetComponent<LazerLineBehaviour>().SetLazerColor(tag);
                lazerLine.GetComponent<LazerLineBehaviour>().SetSize(thickness);
            }
            else
            {
                lazerLine.GetComponent<LazerLineBehaviour>().SetPositionCount(linePositions.Count);

                int index = 0;
                foreach (Vector3 vector in linePositions)
                    lazerLine.GetComponent<LazerLineBehaviour>().SetPositions(index++, vector);

                //lazerLine.GetComponent<LazerLineBehaviour>().pos1 = pos1;
                //lazerLine.GetComponent<LazerLineBehaviour>().pos2 = pos2;
                //lazerLine.GetComponent<LazerLineBehaviour>().pos3 = pos3;
            }
        }
        else
        {
            DisableLazerLine();
            dontShootThroughWalls.Exit();
        }
    }

    [Command]
    private void CmdDisableLazerLine()
    {
        if (lazerLine != null)
        {
            lazerLine.GetComponent<LazerLineBehaviour>().DeleteLazerLine(lazerLineFadeTime);
            lazerLine = null;
            linePositions.Clear();
        }
    }

    [Server]
    private void DisableLazerLine()
    {
        if (lazerLine != null)
        {
            lazerLine.GetComponent<LazerLineBehaviour>().DeleteLazerLine(lazerLineFadeTime);
            lazerLine = null;
            linePositions.Clear();
        }
    }

}

public struct RifleData
{
    public float currentAmmo;
    public float maxAmmo;

    public RifleData(float currentAmmo, float maxAmmo)
    {
        this.currentAmmo = currentAmmo;
        this.maxAmmo = maxAmmo;
    }
}
