 using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Boomerang : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Boomerang Settings")]
    [SerializeField]
    private GameObject shurikenPrefab;
    [SerializeField]
    private GameObject shurikenAnim;
    [SerializeField]
    private Transform shurikenSpawnpoint;
    [SerializeField]
    private GameObject[] shurikenAmmoObjects;
    [SerializeField]
    public int maxShurikenCount;
    [SerializeField]
    public float throwDelay;
    [SerializeField]
    public float shurikenSpeed;
    [SerializeField]
    public float shurikenPathSpeed;
    [SerializeField]
    public float returnSpeed;
    [SerializeField]
    public float rotationSpeed;
    [SerializeField]
    public int damage;
    [SerializeField]
    public int maxDistance;
    [SerializeField]
    public float boomerangScale;
    [SerializeField]
    public float catchForce;
    [SerializeField]
    public DontShootThroughWalls dontShootThroughWalls;

    // ***** PRIVATES VARIABLES *****
    private int currentShurikenCount;
    private bool canThrow = true;
    private float delayTimer;
    private bool dead = false;
    private bool wallSpawn = false;
    private Vector3 direction;
    private HPRegeneration regenerationScript;
    private SoundManager soundManager;
    private TMP_Text ammoText;
    private ShurikenCursorUI cursorUI;
    public List<GameObject> shurikenListLocally;
    public List<GameObject> shurikenListServer;
    public List<GameObject> shurikenListOthers;

    public static event Action<ShurikenData> OnAmmoChanged;



    // ***** PUBLIC METHODS *****

    public void ReturnBoomerang()
    {
        if (currentShurikenCount < maxShurikenCount)
        {
            soundManager.PlaySoundForMe("Shuriken_Catch", transform.Find("Collider").transform.position);

            if(currentShurikenCount < 3)
                shurikenAmmoObjects[currentShurikenCount].SetActive(true);

            if (currentShurikenCount + 1 > maxShurikenCount - 1)
                currentShurikenCount = maxShurikenCount;
            else
                currentShurikenCount++;

            if (hasAuthority)
                OnAmmoChanged?.Invoke(new ShurikenData(currentShurikenCount, maxShurikenCount));
        }
    }

    public void SetShurikenAmount(int amount)
    {
        maxShurikenCount = amount;
        currentShurikenCount = maxShurikenCount;

        if (hasAuthority)
            OnAmmoChanged?.Invoke(new ShurikenData(currentShurikenCount, maxShurikenCount));
    }

    public void ResetWeapon()
    {
        shurikenAmmoObjects[0].SetActive(true);
        shurikenAmmoObjects[1].SetActive(true);
        shurikenAmmoObjects[2].SetActive(true);

        currentShurikenCount = maxShurikenCount;
        delayTimer = 0;
        canThrow = true;

        if (hasAuthority)
            OnAmmoChanged?.Invoke(new ShurikenData(currentShurikenCount, maxShurikenCount));

        foreach (GameObject ob in shurikenListLocally)
        {
            if (ob != null)
                Destroy(ob.gameObject);
        }

        shurikenListLocally.Clear();

        CmdDeleteShurikens(GetComponent<NetworkIdentity>().netId);
    }

    [Command]
    private void CmdDeleteShurikens(uint playerID)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (targetPlayer != null)
        {
            foreach (GameObject ob in targetPlayer.GetComponent<Boomerang>().shurikenListServer)
            {
                if (ob != null)
                    Destroy(ob.gameObject);
            }

            targetPlayer.GetComponent<Boomerang>().shurikenListServer.Clear();

            RpcDeleteShurikens(playerID);
        }
    }

    [ClientRpc]
    private void RpcDeleteShurikens(uint playerID)
    {
        if (!hasAuthority)
        {
            GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

            if (targetPlayer != null)
            {
                foreach (GameObject ob in targetPlayer.GetComponent<Boomerang>().shurikenListOthers)
                {
                    if (ob != null)
                        Destroy(ob.gameObject);
                }

                targetPlayer.GetComponent<Boomerang>().shurikenListOthers.Clear();

                targetPlayer.GetComponent<Boomerang>().shurikenAmmoObjects[0].SetActive(true);
                targetPlayer.GetComponent<Boomerang>().shurikenAmmoObjects[1].SetActive(true);
                targetPlayer.GetComponent<Boomerang>().shurikenAmmoObjects[2].SetActive(true);

                targetPlayer.GetComponent<Boomerang>().currentShurikenCount = maxShurikenCount;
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

            currentShurikenCount = maxShurikenCount;

            ammoText = GameObject.FindGameObjectWithTag("AmmoUI").GetComponent<TMP_Text>();

            regenerationScript = GetComponent<HPRegeneration>();
            cursorUI = GetComponent<ShurikenCursorUI>();
        }

        soundManager = GetComponent<SoundManager>();
    }

    private void Update()
    {
        if (hasAuthority && !dead)
        {
            // Input Handling
            if (Input.GetKey((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.fire, true)) && canThrow && !dontShootThroughWalls.insideSafezone && !GameMenu.Instance.gameMenuOpen)
            {
                ThrowShuriken();
                canThrow = false;

                regenerationScript.CmdStopRegeneration();
            }

            if (!canThrow)
            {
                delayTimer += Time.deltaTime;
                if (delayTimer >= throwDelay)
                {
                    delayTimer = 0;
                    canThrow = true;
                }
            }
        }

        /**
        if (hasAuthority)
        {
            if (ammoText != null)
                ammoText.text = currentShurikenCount.ToString() + "/" + maxShurikenCount.ToString();
        }
        **/
    }



    // ***** HELPER METHODS *****

    private void ThrowShuriken()
    {
        if (currentShurikenCount > 0)
        {
            //shurikenAnim.SetActive(true); 
            if(dontShootThroughWalls.insideShield && dontShootThroughWalls.player != null)
            {
                currentShurikenCount--;

                if (currentShurikenCount < 0)
                    currentShurikenCount = 0;

                if (currentShurikenCount < 3)
                    shurikenAmmoObjects[currentShurikenCount].SetActive(false);

                if (hasAuthority)
                    OnAmmoChanged?.Invoke(new ShurikenData(currentShurikenCount, maxShurikenCount));

                soundManager.PlaySoundForAll("Shuriken_Shot", transform.Find("Collider").transform.position);
                soundManager.PlaySoundForAll("Shield_Deflect_Single_Hit", transform.Find("Collider").transform.position);

                CmdDamageShield(dontShootThroughWalls.player.GetComponent<NetworkIdentity>().netId, currentShurikenCount);
                dontShootThroughWalls.Exit();
                ReturnBoomerang();
                return;
            }
            else if (dontShootThroughWalls.insideWall)
            {
                //currentShurikenCount--;

                //if (currentShurikenCount < 0)
                //currentShurikenCount = 0;

                //if (currentShurikenCount < 3)
                //shurikenAmmoObjects[currentShurikenCount].SetActive(false);

                //soundManager.PlaySoundForAll("Shuriken_Shot", transform.Find("Collider").transform.position);
                wallSpawn = true;
                dontShootThroughWalls.Exit();
                //ReturnBoomerang();
                //return;
            }

            Ray screenRay = Camera.main.ScreenPointToRay(cursorUI.GetCursorPosition());   // Input.mousePosition
            Vector3 pos = this.gameObject.transform.position;
            //pos.y += 1;
            Plane p = new Plane(Vector3.up, pos);

            if (p.Raycast(screenRay, out float hitDist))
            {
                Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, shurikenSpawnpoint.position.y, screenRay.GetPoint(hitDist).z);
                Vector3 rayDirection = -(shurikenSpawnpoint.position - myPoint).normalized;
                direction = rayDirection;
            }

            currentShurikenCount--;

            if (currentShurikenCount < 0)
                currentShurikenCount = 0;

            if (currentShurikenCount < 3)
                shurikenAmmoObjects[currentShurikenCount].SetActive(false);

            if (hasAuthority)
                OnAmmoChanged?.Invoke(new ShurikenData(currentShurikenCount, maxShurikenCount));

            SpawnBoomerang();
        }
    }

    public void SpawnBoomerang()
    {
        soundManager.PlaySoundForAll("Shuriken_Shot", transform.Find("Collider").transform.position);

        Vector3 spawnPosition = shurikenSpawnpoint.position;

        //GameObject go = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shurikenPrefab, shurikenAnim.transform.GetComponentInChildren<Transform>().position, shurikenAnim.transform.GetComponentInChildren<Transform>().rotation);
        GameObject go = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shurikenPrefab, spawnPosition, shurikenSpawnpoint.rotation);
        go.GetComponent<BoomerangProjectile>().Initialize(0f, direction, this.gameObject, false, shurikenSpeed, shurikenPathSpeed, returnSpeed, rotationSpeed, maxDistance, damage, boomerangScale, catchForce, wallSpawn);
        shurikenListLocally.Add(go);

        CmdSpawnBoomerang(NetworkTime.time, spawnPosition, shurikenSpawnpoint.rotation, direction, GetComponent<NetworkIdentity>().netId, currentShurikenCount, shurikenSpeed, shurikenPathSpeed, returnSpeed, rotationSpeed, maxDistance, damage, boomerangScale, catchForce, wallSpawn);
        wallSpawn = false;
    }

    [Command]
    private void CmdSpawnBoomerang(double networkTime, Vector3 position, Quaternion rotation, Vector3 direction, uint playerID, int currentShurikenCount, float projectileSpeed, float pathSpeed, float returnSpeed, float rotationSpeed, float maxDistance, int damage, float boomerangScale, float catchForce, bool wallSpawn)
    {
        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        /* Determine how much time has passed between when the client
         * called the command and when it was received. */
        double timePassed = NetworkTime.time - networkTime;

        GameObject go = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shurikenPrefab, position, rotation);
        go.GetComponent<BoomerangProjectile>().Initialize((float)timePassed, direction, targetPlayer, true, projectileSpeed, pathSpeed, returnSpeed, rotationSpeed, maxDistance, damage, boomerangScale, catchForce, wallSpawn);
        shurikenListServer.Add(go);

        RpcSpawnBoomerang(NetworkTime.time, position, rotation, direction, playerID, currentShurikenCount, projectileSpeed, pathSpeed, returnSpeed, rotationSpeed, maxDistance, damage, boomerangScale, catchForce, wallSpawn);
    }

    [ClientRpc]
    private void RpcSpawnBoomerang(double networkTime, Vector3 position, Quaternion rotation, Vector3 direction, uint playerID, int currentShurikenCount, float projectileSpeed, float pathSpeed, float returnSpeed, float rotationSpeed, float maxDistance, int damage, float boomerangScale, float catchForce, bool wallSpawn)
    {
        //If has authority ignore this, already fired locally.
        if (base.hasAuthority)
            return;

        GameObject targetPlayer = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        /* Determine how much time has passed between when the client
         * called the command and when it was received. */
        double timePassed = NetworkTime.time - networkTime;

        GameObject go = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shurikenPrefab, position, rotation);
        go.GetComponent<BoomerangProjectile>().Initialize((float)timePassed, direction, targetPlayer, false, projectileSpeed, pathSpeed, returnSpeed, rotationSpeed, maxDistance, damage, boomerangScale, catchForce, wallSpawn);
        shurikenListOthers.Add(go);

        if (currentShurikenCount < 3)
            shurikenAmmoObjects[currentShurikenCount].SetActive(false);

        this.currentShurikenCount = currentShurikenCount;
    }


    [Command]
    private void CmdDamageShield(uint targetID, int currentShurikenCount)
    {
        RpcUpdateShurikenCount(currentShurikenCount);

        GameObject target = GameManager.FindPlayerByID(targetID, gameObject.scene.handle);

        target.GetComponent<ShieldScript>().DamageShield(damage, target.GetComponent<NetworkIdentity>().netId);
    }

    [Command]
    private void CmdDamagePlayer(uint targetID, uint playerID, int currentShurikenCount)
    {
        RpcUpdateShurikenCount(currentShurikenCount);

        GameObject target = GameManager.FindPlayerByID(targetID, gameObject.scene.handle);
        GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (target.GetComponent<PlayerManager>().currentHealth > 0)
            target.GetComponent<PlayerManager>().ServerTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);
    }

    [ClientRpc]
    private void RpcUpdateShurikenCount(int currentShurikenCount)
    {
        if (currentShurikenCount < 3)
            shurikenAmmoObjects[currentShurikenCount].SetActive(false);

        this.currentShurikenCount = currentShurikenCount;

        ReturnBoomerang();
    }



    // ***** EVENT METHODS *****

    private void PlayerManager_OnPlayerDied(PlayerData playerData)
    {
        dead = true;
    }

    private void PlayerManager_OnPlayerRespawned()
    {
        dead = false;
    }
}

public struct ShurikenData
{
    public int currentAmmo;
    public int maxAmmo;

    public ShurikenData(int currentAmmo, int maxAmmo)
    {
        this.currentAmmo = currentAmmo;
        this.maxAmmo = maxAmmo;
    }
}
