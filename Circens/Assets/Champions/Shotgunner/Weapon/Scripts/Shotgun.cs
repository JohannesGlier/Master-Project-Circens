using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Shotgun : NetworkBehaviour
{
    [System.Serializable]
    public class Projectile
    {
        public Rigidbody projectilePrefabRed;
        public Rigidbody projectilePrefabBlue;
        public GameObject muzzleflareRed;
        public GameObject muzzleflareBlue;
        public float fireCooldown;
        public int shotgunPellets;
        public int spread;
        public float distributionFactor;
        public int damage;
        public int knockbackForce;
        public float projectileSpeed;
        public float destroyTime;
    }

    // EVENTS
    public static event Action<ShotgunData> OnAmmoChanged;

    // INSPECTOR VARIABLES
    [Header("Spawn Locators")]
    [SerializeField]
    private Transform spawnLocatorMuzzleFlare;
    [SerializeField]
    private Transform[] shotgunLocator;

    [Header("Projectile Settings")]
    [SerializeField]
    public Projectile projectile;

    [Header("Shotgun Settings")]
    [SerializeField]
    public int maxAmmo;
    [SerializeField]
    public float reloadAmmoTime;
    [SerializeField]
    public float projectileThickness;
    [SerializeField]
    public float projectileSize;

    [Header("References")]
    [SerializeField]
    public DontShootThroughWalls dontShootThroughWalls;
    [SerializeField]
    private TMP_Text ammoText;

    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector] public List<uint> hitPlayersList = new List<uint>();
    [HideInInspector] public List<uint> hitPlayersList2 = new List<uint>();
    [HideInInspector] public List<uint> hitPlayersList3 = new List<uint>();

    // PRIVATES VARIABLES
    private bool firing = false;
    private bool canShoot = true;
    private float firingTimer;
    private int currentAmmo;
    private float reloadAmmoTimer;
    private bool dead = false;
    private HPRegeneration regenerationScript;
    private SoundManager soundManager; 



    // ***** PUBLIC METHODS *****

    public void ResetWeapon()
    {
        if(currentAmmo != maxAmmo)
            soundManager.PlaySoundForAll("Shotgun_Fully_Loaded", transform.position);

        currentAmmo = maxAmmo;
        firingTimer = 0;
        firing = false;
        canShoot = true;
        reloadAmmoTimer = 0;

        if(hasAuthority)
            OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));
    }

    public void CalculateSpread()
    {
        float distributionFactor = projectile.distributionFactor;
        float halfSpreadAngle = projectile.spread / 2;
        int halfNumberOfProjectiles = (int) Mathf.Floor(projectile.shotgunPellets / 2);
        Debug.Log("Half number of projectiles: " + halfNumberOfProjectiles);

        for (int currentProjectile = 1; currentProjectile <= projectile.shotgunPellets; currentProjectile++)
        {
            int projectileNumber = currentProjectile - halfNumberOfProjectiles;
            if (projectile.shotgunPellets % 2 == 0)
            {
                if (currentProjectile <= halfNumberOfProjectiles)
                    projectileNumber -= 1;
            }
            else
                projectileNumber -= 1;

            if (projectileNumber == 0)
            {
                shotgunLocator[currentProjectile - 1].localRotation = Quaternion.Euler(0, projectileNumber, 0);
                Debug.Log("Current Projectile: " + currentProjectile + " with PN = " + projectileNumber + " --> 0°");
            }
            else
            {
                int x = 0;

                if (projectileNumber < 0)
                    x = -1;
                else
                    x = 1;

                float projectilePosition = Mathf.Pow(distributionFactor, Mathf.Abs(projectileNumber)) * (halfSpreadAngle / Mathf.Pow(distributionFactor, halfNumberOfProjectiles)) * x;
                shotgunLocator[currentProjectile - 1].localRotation = Quaternion.Euler(0, projectilePosition, 0);
            }
        }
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

            CalculateSpread();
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

        // Reload Stuff
        if (hasAuthority && !dead)
        {
            if (currentAmmo < maxAmmo)
            {
                reloadAmmoTimer += Time.deltaTime;
                if (reloadAmmoTimer >= reloadAmmoTime)
                {
                    currentAmmo++;
                    OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));

                    if (currentAmmo < maxAmmo)
                        soundManager.PlaySoundForMe("Shotgun_Current_Shot_Loaded", transform.position);
                    else
                        soundManager.PlaySoundForAll("Shotgun_Fully_Loaded", transform.position);

                    reloadAmmoTimer = 0;
                }
            }
        }

        if (hasAuthority && !dead)
        {
            // Input Handling
            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !firing && !GameMenu.Instance.gameMenuOpen)
            {
                if (canShoot)
                {
                    StartCoroutine(BlockShooting());

                    firing = true;

                    if (!dontShootThroughWalls.insideSafezone)
                    {
                        Fire();
                        regenerationScript.CmdStopRegeneration();
                    }
                }
                else
                {
                    firing = true;
                }
            }
            if (Input.GetKeyUp((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && !GameMenu.Instance.gameMenuOpen)
            {
                firing = false;
                firingTimer = 0;
            }

            if (dontShootThroughWalls.insideSafezone)
                return;

            // Continuous fire considering the RapidFireCooldown
            if (firing && !GameMenu.Instance.gameMenuOpen)
            {
                firingTimer += Time.deltaTime;
                if (firingTimer > projectile.fireCooldown && currentAmmo > 0)
                {                    
                    Fire();
                    firingTimer = 0;
                    regenerationScript.CmdStopRegeneration();
                }
            }   
        }  
    }



    // ***** EVENT CALLBACK METHODS *****

    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        dead = true;
        firingTimer = 0;
        firing = false;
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
            soundManager.PlaySoundForAll("Shotgun_Shot", transform.Find("Collider").transform.position);

            if (dontShootThroughWalls.insideShield && dontShootThroughWalls.player != null)
            {
                soundManager.PlaySoundForAll("Shield_Deflect_Single_Hit", transform.Find("Collider").transform.position);

                CmdDamageShield(dontShootThroughWalls.player.GetComponent<NetworkIdentity>().netId);
                dontShootThroughWalls.Exit();
                currentAmmo--;
                OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));
                return;
            }
            else if (dontShootThroughWalls.insidePlayer && dontShootThroughWalls.player != null)
            {
                soundManager.PlaySoundForAll("Shotgun_Hit_Champion", transform.Find("Collider").transform.position);
                soundManager.PlaySoundForAuthorityMe("Hitmarker", transform.Find("Collider").transform.position);

                CmdDamagePlayer(dontShootThroughWalls.player.GetComponent<NetworkIdentity>().netId, GetComponent<NetworkIdentity>().netId);
                dontShootThroughWalls.Exit();
                currentAmmo--;
                OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));
                return;
            }
            else if (dontShootThroughWalls.insideAlly && dontShootThroughWalls.player != null)
            {
                soundManager.PlaySoundForAll("Shotgun_Hit_Champion", transform.Find("Collider").transform.position);
                dontShootThroughWalls.Exit();
                currentAmmo--;
                OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));
                return;
            }
            else if (dontShootThroughWalls.insideWall)
            {
                dontShootThroughWalls.Exit();
                currentAmmo--;
                OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));
                return;
            }

            // Muzzle Flash
            if (gameObject.tag == "Player_Red")
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, spawnLocatorMuzzleFlare.position, spawnLocatorMuzzleFlare.rotation);
            else
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, spawnLocatorMuzzleFlare.position, spawnLocatorMuzzleFlare.rotation);

            // Important to clear the list here
            hitPlayersList.Clear();
            hitPlayersList2.Clear();
            hitPlayersList3.Clear();

            // First Projectile/Pellets
            if (gameObject.tag == "Player_Red")
            {
                // Projectiles/Pellets
                for (int i = 0; i < projectile.shotgunPellets; i++)
                {
                    GameObject ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, shotgunLocator[i].position, shotgunLocator[i].rotation);
                    ob.GetComponent<GunProjectile>().Initialize(0f, this.gameObject, false, projectile.damage, projectile.knockbackForce, projectile.projectileSpeed, projectile.destroyTime, projectileThickness, projectileSize);
                }
            }
            else
            {
                // Projectiles/Pellets
                for (int i = 0; i < projectile.shotgunPellets; i++)
                {
                    GameObject ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, shotgunLocator[i].position, shotgunLocator[i].rotation);
                    ob.GetComponent<GunProjectile>().Initialize(0f, this.gameObject, false, projectile.damage, projectile.knockbackForce, projectile.projectileSpeed, projectile.destroyTime, projectileThickness, projectileSize);
                }
            }

            Vector3[] spawnLocatorsPositions = new Vector3[shotgunLocator.Length];
            Quaternion[] spawnLocatorsRotations = new Quaternion[shotgunLocator.Length];
            int x = 0;
            foreach (Transform t in shotgunLocator)
            {
                spawnLocatorsPositions[x] = t.position;
                spawnLocatorsRotations[x] = t.rotation;
                x++;
            }

            CmdFire(NetworkTime.time, currentAmmo, spawnLocatorMuzzleFlare.position, spawnLocatorMuzzleFlare.rotation, spawnLocatorsPositions, spawnLocatorsRotations, projectile.damage, projectile.knockbackForce, projectile.projectileSpeed, projectile.destroyTime, projectileThickness, projectile.shotgunPellets, projectileSize);

            //reloadAmmoTimer = 0;
            currentAmmo--;
            OnAmmoChanged?.Invoke(new ShotgunData(currentAmmo, maxAmmo));
        }
    }

    [Command]
    private void CmdFire(double networkTime, int currentAmmo, Vector3 muzzleFlarePosition, Quaternion muzzleFlareRotation, Vector3[] spawnLocatorsPositions, Quaternion[] spawnLocatorsRotations, int damage, int knockbackForce, float projectileSpeed, float destroyTime, float projectileThickness, int shotgunPellets, float projectileSize)
    {
        /* Determine how much time has passed between when the client
         * called the command and when it was received. */
        double timePassed = NetworkTime.time - networkTime;

        if (currentAmmo > 0)
        {
            // Muzzle Flash
            if (gameObject.tag == "Player_Red")
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, muzzleFlarePosition, muzzleFlareRotation);
            else
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, muzzleFlarePosition, muzzleFlareRotation);

            // First Projectile/Pellets
            if (gameObject.tag == "Player_Red")
            {                
                // Projectiles/Pellets
                for (int i = 0; i < shotgunPellets; i++)
                {
                    GameObject ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, spawnLocatorsPositions[i], spawnLocatorsRotations[i]);
                    ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, true, damage, knockbackForce, projectileSpeed, destroyTime, projectileThickness, projectileSize);
                }
            }
            else
            {
                // Projectiles/Pellets
                for (int i = 0; i < shotgunPellets; i++)
                {
                    GameObject ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, spawnLocatorsPositions[i], spawnLocatorsRotations[i]);
                    ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, true, damage, knockbackForce, projectileSpeed, destroyTime, projectileThickness, projectileSize);
                }
            }

            RpcFire(NetworkTime.time, currentAmmo, muzzleFlarePosition, muzzleFlareRotation, spawnLocatorsPositions, spawnLocatorsRotations, damage, knockbackForce, projectileSpeed, destroyTime, projectileThickness, shotgunPellets, projectileSize);
        }
    }

    [ClientRpc]
    private void RpcFire(double networkTime, int currentAmmo, Vector3 muzzleFlarePosition, Quaternion muzzleFlareRotation, Vector3[] spawnLocatorsPositions, Quaternion[] spawnLocatorsRotations, int damage, int knockbackForce, float projectileSpeed, float destroyTime, float projectileThickness, int shotgunPellets, float projectileSize)
    {
        //If has authority ignore this, already fired locally.
        if (base.hasAuthority)
            return;

        /* Like in the command you will get the time passed and initialize
         * the projectile with that value. */
        double timePassed = NetworkTime.time - networkTime;

        if (currentAmmo > 0)
        {
            // Muzzle Flash
            if (gameObject.tag == "Player_Red")
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareRed, muzzleFlarePosition, muzzleFlareRotation);
            else
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.muzzleflareBlue, muzzleFlarePosition, muzzleFlareRotation);

            // Important to clear the list here
            hitPlayersList.Clear();
            hitPlayersList2.Clear();
            hitPlayersList3.Clear();

            // First Projectile/Pellets
            if (gameObject.tag == "Player_Red")
            {
                // Projectiles/Pellets
                for (int i = 0; i < shotgunPellets; i++)
                {
                    GameObject ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabRed.gameObject, spawnLocatorsPositions[i], spawnLocatorsRotations[i]);
                    ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, false, damage, knockbackForce, projectileSpeed, destroyTime, projectileThickness, projectileSize);
                }
            }
            else
            {
                // Projectiles/Pellets
                for (int i = 0; i < shotgunPellets; i++)
                {
                    GameObject ob = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, projectile.projectilePrefabBlue.gameObject, spawnLocatorsPositions[i], spawnLocatorsRotations[i]);
                    ob.GetComponent<GunProjectile>().Initialize((float)timePassed, this.gameObject, false, damage, knockbackForce, projectileSpeed, destroyTime, projectileThickness, projectileSize);
                }
            }
        }
    }

    private IEnumerator BlockShooting()
    {
        canShoot = false;
        yield return new WaitForSecondsRealtime(projectile.fireCooldown);
        canShoot = true;
    }



    // ***** DAMAGING METHODS ******

    [Command]
    private void CmdDamageShield(uint targetID)
    {
        GameObject target = GameManager.FindPlayerByID(targetID, gameObject.scene.handle);

        target.GetComponent<ShieldScript>().DamageShield(projectile.damage * 12, target.GetComponent<NetworkIdentity>().netId);
    }

    [Command]
    private void CmdDamagePlayer(uint targetID, uint playerID)
    {
        GameObject target = GameManager.FindPlayerByID(targetID, gameObject.scene.handle);
        GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (target.GetComponent<PlayerManager>().currentHealth > 0)
            target.GetComponent<PlayerManager>().ServerTakeDamage(projectile.damage * 12, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);
    }
}

public struct ShotgunData
{
    public int currentAmmo;
    public int maxAmmo;

    public ShotgunData(int currentAmmo, int maxAmmo)
    {
        this.currentAmmo = currentAmmo;
        this.maxAmmo = maxAmmo;
    }
}
