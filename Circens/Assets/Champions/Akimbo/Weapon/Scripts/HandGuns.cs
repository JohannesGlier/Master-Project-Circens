using UnityEngine;
using Mirror;
using System.Collections;
using TMPro;
using System;

public class HandGuns : NetworkBehaviour
{
    [System.Serializable]
    public class Projectile
    {
        public Rigidbody projectilePrefabRed;
        public Rigidbody projectilePrefabBlue;
        public GameObject muzzleflareRed;
        public GameObject muzzleflareBlue;
        public bool rapidFire;
        public float rapidFireCooldown;
        public int damage;
        public float projectileSpeed;
        public int knockbackForce;
    }

    // EVENTS
    public static event Action<HandgunData> OnAmmoChanged;

    // INSPECTOR VARIABLES
    [Header("Spawn Locators")]
    [SerializeField]
    private Transform spawnLocatorLeft;
    [SerializeField]
    private Transform spawnLocatorRight;
    [SerializeField]
    private Transform spawnLocatorMuzzleFlareLeft;
    [SerializeField]
    private Transform spawnLocatorMuzzleFlareRight;

    [Header("Projectile Settings")]
    [SerializeField]
    public Projectile projectile;

    [Header("Gun Settings")]
    [SerializeField]
    public int maxAmmo;
    [SerializeField]
    public float reloadTime;
    [SerializeField]
    public float reloadAmmoTimeNotFiring;
    [SerializeField]
    public float reloadAmmoTimeFiring;
    [SerializeField]
    public float projectileThickness;
    [SerializeField]
    public float projectileSize;

    [Header("References")]
    [SerializeField]
    public DontShootThroughWalls dontShootThroughWallsLeft;
    [SerializeField]
    public DontShootThroughWalls dontShootThroughWallsRight;
    
    // PRIVATES VARIABLES
    private bool firing;
    private bool left = true;
    private int currentAmmo;
    private float firingTimer;
    private float reloadAmmoTimerNotFiring;
    private float reloadAmmoTimerFiring;
    private bool dead = false;
    private bool reloading = false;
    private TMP_Text ammoText;
    private HPRegeneration regenerationScript;
    private SoundManager soundManager;



    // ***** PUBLIC METHODS *****

    public void ResetWeapon()
    {
        if(currentAmmo != maxAmmo)
            soundManager.PlaySoundForAll("Akimbo_Reload", transform.Find("Collider").transform.position);

        currentAmmo = maxAmmo;
        reloading = false;
        firing = false;
        firingTimer = 0;

        if (hasAuthority)
            OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));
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

            currentAmmo = maxAmmo;
            ammoText = GameObject.FindGameObjectWithTag("AmmoUI").GetComponent<TMP_Text>();

            regenerationScript = GetComponent<HPRegeneration>();
            soundManager = GetComponent<SoundManager>();
        }
    }

    private void Update()
    {
        /**
        if (hasAuthority)
        {
            if (ammoText != null)
                ammoText.text = currentAmmo.ToString() + "/" + maxAmmo.ToString();
        }
        **/

        if (hasAuthority && !dead)
        {
            // Input Handling
            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                firing = true;

                if (!reloading && !dontShootThroughWallsLeft.insideSafezone && !dontShootThroughWallsRight.insideSafezone)
                {
                    Fire();                   
                    regenerationScript.CmdStopRegeneration();
                }
            }
            if (Input.GetKeyUp((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                firing = false;
                firingTimer = 0;
            }
            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.akimboReload, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                // Reload
                if (!reloading && currentAmmo < maxAmmo)
                    StartCoroutine(AutomaticReload());
            }

            //if (left && dontShootThroughWallsLeft.insideWall)
                //return;
            //if (!left && dontShootThroughWallsRight.insideWall)
                //return;

            if (dontShootThroughWallsLeft.insideSafezone)
               return;
            if (dontShootThroughWallsRight.insideSafezone)
               return;

            // Continuous fire considering the RapidFireCooldown
            if (projectile.rapidFire && firing && !reloading)
            {
                if (firingTimer > projectile.rapidFireCooldown)
                {
                    Fire();
                    firingTimer = 0;
                    regenerationScript.CmdStopRegeneration();
                }
            }

            // Timer
            if (firing)
            {
                firingTimer += Time.deltaTime;
            }

            /**
            //Ammo Reloading
                //* 
                //*  When Firing:        reloading is slower
                //*  When not firing:    reloading is faster

            if (firing)
            {
                reloadAmmoTimerNotFiring = 0;
                if (currentAmmo < maxAmmo)
                {
                    reloadAmmoTimerFiring += Time.deltaTime;
                    if (reloadAmmoTimerFiring >= reloadAmmoTimeFiring)
                    {
                        currentAmmo++;
                        reloadAmmoTimerFiring = 0;
                    }
                }
            }
            else
            {
                reloadAmmoTimerFiring = 0;
                if (currentAmmo < maxAmmo)
                {
                    reloadAmmoTimerNotFiring += Time.deltaTime;
                    if (reloadAmmoTimerNotFiring >= reloadAmmoTimeNotFiring)
                    {
                        currentAmmo++;
                        reloadAmmoTimerNotFiring = 0;
                    }
                }
            }
            **/
        } 
    }



    // ***** EVENT CALLBACK METHODS *****

    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        dead = true;
        firing = false;
        firingTimer = 0;
    }

    private void PlayerManager_OnPlayerRespawned()
    {
        ResetWeapon();
        dead = false;
    }



    // ***** FIRE METHODS *****

    private void Fire()
    {
        if (currentAmmo > 0)
        {
            soundManager.PlaySoundForAll("Akimbo_Shot", transform.Find("Collider").transform.position);         

            if (left)
            {
                if (dontShootThroughWallsLeft.insideShield && dontShootThroughWallsLeft.player != null)
                {
                    soundManager.PlaySoundForAll("Shield_Deflect_Single_Hit", transform.Find("Collider").transform.position);
                    CmdDamageShield(dontShootThroughWallsLeft.player.GetComponent<NetworkIdentity>().netId);
                    dontShootThroughWallsLeft.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }
                else if (dontShootThroughWallsLeft.insidePlayer && dontShootThroughWallsLeft.player != null)
                {
                    soundManager.PlaySoundForAll("Akimbo_Hit_Champion", transform.Find("Collider").transform.position);
                    soundManager.PlaySoundForAuthorityMe("Hitmarker", transform.Find("Collider").transform.position);

                    CmdDamagePlayer(dontShootThroughWallsLeft.player.GetComponent<NetworkIdentity>().netId, GetComponent<NetworkIdentity>().netId);
                    dontShootThroughWallsLeft.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }
                else if(dontShootThroughWallsLeft.insideAlly && dontShootThroughWallsLeft.player != null)
                {
                    soundManager.PlaySoundForAll("Akimbo_Hit_Champion", transform.Find("Collider").transform.position);
                    dontShootThroughWallsLeft.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }
                else if (dontShootThroughWallsLeft.insideWall)
                {
                    dontShootThroughWallsLeft.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }

                // Muzzle Flash
                if (gameObject.tag == "Player_Red")
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, spawnLocatorMuzzleFlareLeft.position, spawnLocatorMuzzleFlareLeft.rotation);
                else
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, spawnLocatorMuzzleFlareLeft.position, spawnLocatorMuzzleFlareLeft.rotation);

                // Projectile
                GameObject ob;

                if (gameObject.tag == "Player_Red")
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, spawnLocatorLeft.position, spawnLocatorLeft.rotation);
                else
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, spawnLocatorLeft.position, spawnLocatorLeft.rotation);

                ob.GetComponent<GunProjectile>().Initialize(0f, this.gameObject, false, projectile.damage, projectile.knockbackForce, projectile.projectileSpeed, 10, projectileThickness, projectileSize);

                left = false;
            }
            else
            {
                if (dontShootThroughWallsRight.insideShield && dontShootThroughWallsRight.player != null)
                {
                    soundManager.PlaySoundForAll("Shield_Deflect_Single_Hit", transform.Find("Collider").transform.position);
                    CmdDamageShield(dontShootThroughWallsRight.player.GetComponent<NetworkIdentity>().netId);
                    dontShootThroughWallsRight.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }
                else if (dontShootThroughWallsRight.insidePlayer && dontShootThroughWallsRight.player != null)
                {
                    soundManager.PlaySoundForAll("Akimbo_Hit_Champion", transform.Find("Collider").transform.position);
                    soundManager.PlaySoundForAuthorityMe("Hitmarker", transform.Find("Collider").transform.position);

                    CmdDamagePlayer(dontShootThroughWallsRight.player.GetComponent<NetworkIdentity>().netId, GetComponent<NetworkIdentity>().netId);
                    dontShootThroughWallsRight.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }
                else if (dontShootThroughWallsRight.insideAlly && dontShootThroughWallsRight.player != null)
                {
                    soundManager.PlaySoundForAll("Akimbo_Hit_Champion", transform.Find("Collider").transform.position);
                    dontShootThroughWallsRight.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }
                else if (dontShootThroughWallsRight.insideWall)
                {
                    dontShootThroughWallsRight.Exit();

                    currentAmmo--;

                    OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

                    if (currentAmmo <= 0 && !reloading)
                        StartCoroutine(AutomaticReload());
                    return;
                }

                // Muzzle Flash
                if (gameObject.tag == "Player_Red")
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, spawnLocatorMuzzleFlareRight.position, spawnLocatorMuzzleFlareRight.rotation);
                else
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, spawnLocatorMuzzleFlareRight.position, spawnLocatorMuzzleFlareRight.rotation);

                // Projectile
                GameObject ob;

                if (gameObject.tag == "Player_Red")
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, spawnLocatorRight.position, spawnLocatorRight.rotation);
                else
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, spawnLocatorRight.position, spawnLocatorRight.rotation);

                ob.GetComponent<GunProjectile>().Initialize(0f, this.gameObject, false, projectile.damage, projectile.knockbackForce, projectile.projectileSpeed, 10, projectileThickness, projectileSize);

                left = true;
            }

            CmdFire(NetworkTime.time, currentAmmo, left, spawnLocatorLeft.position, spawnLocatorRight.position, spawnLocatorMuzzleFlareLeft.position, spawnLocatorMuzzleFlareRight.position, spawnLocatorLeft.rotation, spawnLocatorRight.rotation, spawnLocatorMuzzleFlareLeft.rotation, spawnLocatorMuzzleFlareRight.rotation, projectile.damage, projectile.knockbackForce, projectile.projectileSpeed, projectileThickness, projectileSize);

            currentAmmo--;

            OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));

            if (currentAmmo <= 0 && !reloading)
                StartCoroutine(AutomaticReload());
        }
        else
        {
            if(!reloading)
                StartCoroutine(AutomaticReload());
        }
    }

    [Command]
    private void CmdFire(double networkTime, int currentAmmo, bool left, Vector3 positionLeft, Vector3 positionRight, Vector3 muzzleFlarePositionLeft, Vector3 muzzleFlarePositionRight, Quaternion rotationLeft, Quaternion rotationRight, Quaternion muzzleFlareRotationLeft, Quaternion muzzleFlareRotationRight, int damage, int knockbackForce, float projectileSpeed, float projectileThickness, float projectileSize)
    {
        /* Determine how much time has passed between when the client
         * called the command and when it was received. */
        double timePassed = NetworkTime.time - networkTime;

        if (currentAmmo > 0)
        {
            if (left)
            {
                // Muzzle Flash
                if(gameObject.tag == "Player_Red")
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, muzzleFlarePositionLeft, muzzleFlareRotationLeft);
                else
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, muzzleFlarePositionLeft, muzzleFlareRotationLeft);

                // Projectile
                GameObject ob;

                if (gameObject.tag == "Player_Red")
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, positionLeft, rotationLeft);
                else
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, positionLeft, rotationLeft);

                ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, true, damage, knockbackForce, projectileSpeed, 10, projectileThickness, projectileSize);
            }
            else
            {
                // Muzzle Flash
                if (gameObject.tag == "Player_Red")
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, muzzleFlarePositionRight, muzzleFlareRotationRight);
                else
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, muzzleFlarePositionRight, muzzleFlareRotationRight);

                // Projectile
                GameObject ob;

                if (gameObject.tag == "Player_Red")
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, positionRight, rotationRight);
                else
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, positionRight, rotationRight);

                ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, true, damage, knockbackForce, projectileSpeed, 10, projectileThickness, projectileSize);
            }

            //Fire on other clients using the same data.
            RpcFire(networkTime, currentAmmo, left, positionLeft, positionRight, muzzleFlarePositionLeft, muzzleFlarePositionRight, rotationLeft, rotationRight, muzzleFlareRotationLeft, muzzleFlareRotationRight, damage, knockbackForce, projectileSpeed, projectileThickness, projectileSize);
        }
    }


    [ClientRpc]
    private void RpcFire(double networkTime, int currentAmmo, bool left, Vector3 positionLeft, Vector3 positionRight, Vector3 muzzleFlarePositionLeft, Vector3 muzzleFlarePositionRight, Quaternion rotationLeft, Quaternion rotationRight, Quaternion muzzleFlareRotationLeft, Quaternion muzzleFlareRotationRight, int damage, int knockbackForce, float projectileSpeed, float projectileThickness, float projectileSize)
    {
        //If has authority ignore this, already fired locally.
        if (base.hasAuthority)
            return;

        /* Like in the command you will get the time passed and initialize
         * the projectile with that value. */
        double timePassed = NetworkTime.time - networkTime;

        if (currentAmmo > 0)
        {
            if (left)
            {
                // Muzzle Flash
                if (gameObject.tag == "Player_Red")
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, muzzleFlarePositionLeft, muzzleFlareRotationLeft);
                else
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, muzzleFlarePositionLeft, muzzleFlareRotationLeft);

                // Projectile
                GameObject ob;

                if (gameObject.tag == "Player_Red")
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, positionLeft, rotationLeft);
                else
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, positionLeft, rotationLeft);

                ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, false, damage, knockbackForce, projectileSpeed, 10, projectileThickness, projectileSize);
            }
            else
            {
                // Muzzle Flash
                if (gameObject.tag == "Player_Red")
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, muzzleFlarePositionRight, muzzleFlareRotationRight);
                else
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, muzzleFlarePositionRight, muzzleFlareRotationRight);

                // Projectile
                GameObject ob;

                if (gameObject.tag == "Player_Red")
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, positionRight, rotationRight);
                else
                    ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, positionRight, rotationRight);

                ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, false, damage, knockbackForce, projectileSpeed, 10, projectileThickness, projectileSize);
            }
        }
    }



    // ***** RELOAD METHOD *****

    private IEnumerator AutomaticReload()
    {        
        reloading = true;
        yield return new WaitForSecondsRealtime(reloadTime);
        soundManager.PlaySoundForAll("Akimbo_Reload", transform.Find("Collider").transform.position);
        currentAmmo = maxAmmo;
        OnAmmoChanged?.Invoke(new HandgunData(currentAmmo, maxAmmo));
        reloading = false;
    }



    // ***** DAMAGING METHODS ******

    [Command]
    private void CmdDamageShield(uint targetID)
    {
        GameObject target = GameManager.FindPlayerByID(targetID, gameObject.scene.handle);

        target.GetComponent<ShieldScript>().DamageShield(projectile.damage, target.GetComponent<NetworkIdentity>().netId);
    }

    [Command]
    private void CmdDamagePlayer(uint targetID, uint playerID)
    {
        GameObject target = GameManager.FindPlayerByID(targetID, gameObject.scene.handle);
        GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (target.GetComponent<PlayerManager>().currentHealth > 0)
            target.GetComponent<PlayerManager>().ServerTakeDamage(projectile.damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);
    }
}

public struct HandgunData
{
    public int currentAmmo;
    public int maxAmmo;

    public HandgunData(int currentAmmo, int maxAmmo)
    {
        this.currentAmmo = currentAmmo;
        this.maxAmmo = maxAmmo;
    }
}
