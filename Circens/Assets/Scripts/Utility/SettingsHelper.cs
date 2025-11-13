using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using FirstGearGames.Mirrors.Assets.ColliderRollbacks;
using FirstGearGames.Mirrors.Assets.FlexNetworkTransforms;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using static FirstGearGames.Mirrors.Assets.FlexNetworkTransforms.FlexNetworkTransformBase;
using System;
using Mirror;

public class SettingsHelper : MonoBehaviour
{
    // PRIVATE PLAYER REFERENCES (SCRIPTS & COMPONTENTS)
    private GameObject player;
    private Rigidbody rigidbody;
    private Motor motorScript;
    private Hook hookScript;
    private PlayerManager playerManager;
    private CameraTarget camTarget;

    private Rifle rifle;
    private HandGuns handgun;
    private Shotgun shotgun;
    private Boomerang boomerang;
    private ShieldScript shield;
    private CollisionDamage collisionDamage;

    // PRIVATE VARIABLES
    private int championID;

    // INSPECTOR VARIABLES
    [Header("Settings Menu State")]
    public bool deactivated = false;
    public bool active = false;
    public bool firstOpen = true;

    [Header("Settings Menu References")]
    public GameObject settingsCanvas;
    public GameObject[] weaponCanvases;

    [Header("Camera")]
    public Text camTresholdText;
    public Text camSmoothnessText;
    [HideInInspector]
    public bool dynCamOn = false;

    [Header("Movement")]
    public Text movementSpeedText;
    public Text maxSpeedText;
    public Text counterMovementText;

    [Header("Collision Damage")]
    public Text collisionDurationText;
    public Text minCollisionThresholdText;
    public Text maxCollisionThresholdText;
    public Text maxCollisionDamageText;
    public Text collisionDamageFactorText;
    public Text knockbackForceText2;

    [Header("Hook")]
    public Text playerHookDurationText;
    public Text maxHookDistanceText;
    public Text springWallHookText;
    public Text springPlayerHookText;
    public Text damperText;
    public Text massScaleText;
    public Text hookCooldownText;

    [Header("Shielder")]
    public Text maxShieldHealthText;
    public Text regenerationAmountText;
    public Text shockwaveRadiusText;
    public Text shockwaveRateText;
    public Text shockwaveSpeedText;
    public Text shockwaveDamageText;
    public Text dragShieldActiveText;
    public Text massShieldActiveText;
    public Text speedShieldActiveText;
    public Text dragShieldNotActiveText;
    public Text massShieldNotActiveText;
    public Text speedShieldNotActiveText;
    public Text shieldWidthText;
    public Text shieldHeightText;

    [Header("Rifle")]
    public Text fireRateText;
    public Text maxDistanceText;
    public Text maxEnergyText;
    public Text energyPerReloadFiring;
    public Text energyPerReloadNotFiring;
    public Text energyCostsPerShot;
    public Text damageText;
    public Text wallShotDamageText;
    public Text reloadEnergyTimeText;
    public Text wallShotsText;
    public Text lazerThicknessText;
    public Text lazerLineThicknessText;

    [Header("Handgun")]
    public Text maxAmmoText;
    public Text reloadTimeNotFiringText;
    public Text reloadTimeFiringText;
    public Text projectileSpeedText;
    public Text knockbackForceText;
    public Text damageText1;
    public Text reloadTimeText;
    public Text fireRateText3;
    public Text projectileThickness;
    public Text projectileSizeText;

    [Header("Shotgun")]
    public Text fireCooldownText;
    public Text maxAmmoText2;
    public Text reloadAmmoTimeText;
    public Text projectileSpeedText1;
    public Text knockbackForceText1;
    public Text damageText2;
    public Text destroyBulletTimeText;
    public Text shotgunPelletsText;
    public Text shotgunSpreadText;
    public Text shotgunDistributionFactorText;
    public Text shotgunProjectileSizeText;

    [Header("Shuriken")]
    public Text shurikenAmountText;
    public Text timeTillNextThrowText;
    public Text shurikenSpeedText;
    public Text shurikenWallSpeedText;
    public Text returnSpeedText;
    public Text rotationSpeedText;
    public Text damageText3;
    public Text maxDistanceText3;
    public Text boomerangScaleText;
    public Text catchForceText;

    [Header("Player")]
    public Text maxHealthText;
    public Text massText;
    public Text dragText;
    public Text angularDragText;



    // ****** PUBLIC METHODS ******

    public void RifleProSettings()
    {
        OnClick_ReloadEnergyTime(0.11f);
        OnClick_FireRate(0.1f);
        OnClick_MaxDistance(200);
        OnClick_MaxEnergy(4100);
        OnClick_WallShots(5);
    }

    public void ShurikenProSettings()
    {
        OnClick_ShurikenAmount(15);
        OnClick_TimeTillNextThrow(0.1338f);
        OnClick_ShurikenSpeed(56);
        OnClick_ShurikenWallSpeed(1.93f);
        OnClick_ReturnSpeed(102);
        OnClick_RotationSpeed(1165);
        OnClick_Damage3(25);
        OnClick_MaxDistance1(105);
        OnClick_BoomerangScale(21);
    }

    public void ShotgunProSettings()
    {
        OnClick_FireCooldown(0.148f);
        OnClick_MaxAmmo1(15);
        OnClick_ReloadAmmoTime(0.32f);
        OnClick_DestroyBulletTime(1.5f);
        OnClick_ShotgunPellets(15);
        OnClick_ShotgunSpread(51);
        OnClick_ShotgunDistributionFactor(1.38f);
        OnClick_ShotgunProjectileSize(1.79f);
    }

    public void AkimboProSettings()
    {
        OnClick_MaxAmmo(200);
        OnClick_ReloadTimeNotFiring(0.01f);
        OnClick_FireRate3(0.024f);
        OnClick_ReloadTimeFiring(0.046f);
        OnClick_Damage1(11);
        OnClick_KnockbackForce(18);
        OnClick_ProjectileThickness(0.4f);
        OnClick_ProjectileSize(3.0f);
    }

    public void ShielderProSettings()
    {
        OnClick_MaxShieldHealth(600);
        OnClick_ShockwaveRadius(8.85f);
        OnClick_ShockwaveRate(0.205f);
        OnClick_ShockwaveSpeed(36.5f);
        OnClick_ShockwaveDamage(10);
        OnClick_ShieldWidth(3.73f);
        OnClick_ShieldHeight(1.2f);
    }



    // ****** UNITY METHODS ******

    private void OnEnable()
    {
        if (!deactivated)
        {
            PlayerStats.OnShowMovementSettings += ToggleMovementSettings;
            PlayerStats.OnProSettings += ActivateProSettings;
        }
    }

    private void OnDisable()
    {
        if (!deactivated)
        {
            PlayerStats.OnShowMovementSettings -= ToggleMovementSettings;
            PlayerStats.OnProSettings -= ActivateProSettings;
        }
    }



    // ****** EVENT CALLBACK METHODS ******

    private void ActivateProSettings(SettingsData settingsData)
    {
        championID = settingsData.championID;

        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            if (player == settingsData.player)
            {
                InitSettings(settingsData.championID, player);
            }
        }
        foreach (GameObject player in redPlayers)
        {
            if (player == settingsData.player)
            {
                InitSettings(settingsData.championID, player);
            }
        }
    }

    private void ToggleMovementSettings(SettingsData settingsData)
    {
        if (firstOpen)
        {
            firstOpen = false;
            championID = settingsData.championID;

            GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
            GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

            foreach (GameObject player in bluePlayers)
            {
                if (player == settingsData.player)
                {
                    InitSettings(settingsData.championID, player);
                }
            }
            foreach (GameObject player in redPlayers)
            {
                if (player == settingsData.player)
                {
                    InitSettings(settingsData.championID, player);
                }
            }
        }

        if (active)
        {
            settingsCanvas.SetActive(false);
            weaponCanvases[settingsData.championID].SetActive(false);
            active = false;
        }
        else
        {
            settingsCanvas.SetActive(true);
            weaponCanvases[settingsData.championID].SetActive(true);
            active = true;
        }
    }



    // ****** INIT METHODS ******

    private void InitSettings(int championID, GameObject player)
    {
        this.player = player;
        rigidbody = player.GetComponent<Rigidbody>();
        motorScript = player.GetComponent<Motor>();
        hookScript = player.transform.Find("Hook").GetComponent<Hook>();
        playerManager = player.GetComponent<PlayerManager>();
        camTarget = player.GetComponent<CameraTarget>();
        collisionDamage = player.GetComponent<CollisionDamage>();

        switch (championID)
        {
            case 0:
                // RIFLE
                rifle = player.GetComponent<Rifle>();
                RifleProSettings();
                break;
            case 1:
                // Handguns
                handgun = player.GetComponent<HandGuns>();
                AkimboProSettings();
                break;
            case 2:
                // Shotgun
                shotgun = player.GetComponent<Shotgun>();
                ShotgunProSettings();
                break;
            case 3:
                // Boomerang
                boomerang = player.GetComponent<Boomerang>();
                ShurikenProSettings();
                break;
            case 4:
                // Shielder
                shield = player.GetComponent<ShieldScript>();
                ShielderProSettings();
                break;
            default:
                Debug.Log("Wrong Champion ID");
                break;
        }
    }



    // ****** Camera ******

    public void OnClick_CameraThreshold(float value)
    {
        camTarget.threshold = value;
        camTresholdText.text = value.ToString();
    }

    public void OnClick_CameraSmoothness(float value)
    {
        camTarget.lerpSpeed = value;
        camSmoothnessText.text = value.ToString();
    }

    public void OnClick_ToggleDynamicCam()
    {
        camTarget.dynamicCam = !camTarget.dynamicCam;
        dynCamOn = camTarget.dynamicCam;
    }



    // ****** MOVEMENT ******

    public void OnClick_ToggleSliding()
    {
        // TODO

        //motorScript.sliding = !motorScript.sliding;
    }

    public void OnClick_MovementSpeed(float value)
    {
        motorScript.ChangeMoveRate(value, player.GetComponent<NetworkIdentity>().netId);
        movementSpeedText.text = value.ToString();
    }

    public void OnClick_MaxMovement(float value)
    {
        motorScript.ChangeMaxMoveRate(value, player.GetComponent<NetworkIdentity>().netId);
        maxSpeedText.text = value.ToString();
    }

    public void OnClick_CounterMovement(float value)
    {
        motorScript.ChangeCounterMovement(value, player.GetComponent<NetworkIdentity>().netId);
        counterMovementText.text = value.ToString();
    }



    // ****** COLLISION DAMAGE ******

    public void OnClick_CollisionDuration(float value)
    {
        collisionDamage.ChangeCollisionDuration(value, player.GetComponent<NetworkIdentity>().netId);
        collisionDurationText.text = value.ToString();
    }

    public void OnClick_MinCollisionThreshold(float value)
    {
        collisionDamage.ChangeMinCollisionThreshold(value, player.GetComponent<NetworkIdentity>().netId);
        minCollisionThresholdText.text = value.ToString();
    }

    public void OnClick_MaxCollisionThreshold(float value)
    {
        collisionDamage.ChangeMaxCollisionThreshold(value, player.GetComponent<NetworkIdentity>().netId);
        maxCollisionThresholdText.text = value.ToString();
    }

    public void OnClick_MaxCollisionDamage(float value)
    {
        collisionDamage.ChangeMaxCollisionDamage(value, player.GetComponent<NetworkIdentity>().netId);
        maxCollisionDamageText.text = value.ToString();
    }

    public void OnClick_CollisionDamageFactor(float value)
    {
        collisionDamage.ChangeCollisionDamageFactor(value, player.GetComponent<NetworkIdentity>().netId);
        collisionDamageFactorText.text = value.ToString();
    }

    public void OnClick_KnockbackForce2(float value)
    {
        collisionDamage.ChangeKnockbackForce(value, player.GetComponent<NetworkIdentity>().netId);
        knockbackForceText2.text = value.ToString();
    }



    // ****** HOOK ******

    public void OnClick_PlayerHookDuration(float value)
    {
        motorScript.maxPlayerHookDuration = value;
        playerHookDurationText.text = value.ToString();
    }

    public void OnClick_MaxHookDistance(float value)
    {
        hookScript.maxDistance = value;
        maxHookDistanceText.text = value.ToString();
    }

    public void OnClick_SpringWallHook(float value)
    {
        hookScript.springWallHook = value;
        springWallHookText.text = value.ToString();
    }

    public void OnClick_SpringPlayerHook(float value)
    {
        hookScript.springPlayerHook = value;
        springPlayerHookText.text = value.ToString();
    }

    public void OnClick_Damper(float value)
    {
        hookScript.damper = value;
        damperText.text = value.ToString();
    }

    public void OnClick_MassScale(float value)
    {
        hookScript.massScale = value;
        massScaleText.text = value.ToString();
    }

    public void OnClick_HookCooldown(float value)
    {
        motorScript.ChangeHookCooldown(value, player.GetComponent<NetworkIdentity>().netId);
        hookCooldownText.text = value.ToString();
    }



    // ****** PLAYER ******

    public void OnClick_MaxHealth(float value)
    {
        playerManager.ChangeMaxHealth((int)value);
        maxHealthText.text = value.ToString();
    }

    public void OnClick_Mass(float value)
    {
        motorScript.ChangeMass(value, player.GetComponent<NetworkIdentity>().netId);
        massText.text = value.ToString();
    }

    public void OnClick_Drag(float value)
    {
        motorScript.ChangeDrag(value, player.GetComponent<NetworkIdentity>().netId);
        dragText.text = value.ToString();
    }

    public void OnClick_AngularDrag(float value)
    {
        motorScript.ChangeAngularDrag(value, player.GetComponent<NetworkIdentity>().netId);
        angularDragText.text = value.ToString();
    }



    // ****** Shielder ******

    public void OnClick_MaxShieldHealth(float value)
    {
        shield.maxHealth = value;
        maxShieldHealthText.text = value.ToString();
    }

    public void OnClick_RegenerationAmount(float value)
    {
        shield.regenerationAmount = value;
        regenerationAmountText.text = value.ToString();
    }

    public void OnClick_ShockwaveRadius(float value)
    {
        shield.shockWaveRadius = value;
        shockwaveRadiusText.text = value.ToString();
    }

    public void OnClick_ShockwaveRate(float value)
    {
        shield.showWaveRate = value;
        shockwaveRateText.text = value.ToString();
    }

    public void OnClick_ShockwaveSpeed(float value)
    {
        shield.shockWaveSpeed = value;
        shockwaveSpeedText.text = value.ToString();
    }

    public void OnClick_ShockwaveDamage(float value)
    {
        shield.shockWaveDamage = value;
        shockwaveDamageText.text = value.ToString();
    }

    public void OnClick_DragShieldActive(float value)
    {
        shield.drag_ShieldActive = value;
        dragShieldActiveText.text = value.ToString();
    }

    public void OnClick_MassShieldActive(float value)
    {
        shield.mass_ShieldActive = value;
        massShieldActiveText.text = value.ToString();
    }

    public void OnClick_SpeedShieldActive(float value)
    {
        shield.movementSpeed_ShieldActive = value;
        speedShieldActiveText.text = value.ToString();
    }

    public void OnClick_DragShieldNotActive(float value)
    {
        shield.drag_ShieldNotActive = value;
        dragShieldNotActiveText.text = value.ToString();
    }

    public void OnClick_MassShieldNotActive(float value)
    {
        shield.mass_ShieldNotActive = value;
        massShieldNotActiveText.text = value.ToString();
    }

    public void OnClick_SpeedShieldNotActive(float value)
    {
        shield.movementSpeed_ShieldNotActive = value;
        speedShieldNotActiveText.text = value.ToString();
    }

    public void OnClick_ShieldWidth(float value)
    {
        shield.shieldWidth = value;
        shieldWidthText.text = value.ToString();
    }

    public void OnClick_ShieldHeight(float value)
    {
        shield.shieldHeight = value;
        shieldHeightText.text = value.ToString();
    }



    // ****** RIFLE ******

    public void OnClick_MaxDistance(float value)
    { 
        rifle.range = value;
        maxDistanceText.text = value.ToString();
    }

    public void OnClick_FireRate(float value)
    {
        rifle.fireRate = value;
        fireRateText.text = value.ToString();
    }

    public void OnClick_ReloadEnergyTime(float value)
    {
        rifle.reloadEnergyTime = value;
        reloadEnergyTimeText.text = value.ToString();
    }

    public void OnClick_MaxEnergy(float value)
    {
        rifle.maxEnergy = value;
        maxEnergyText.text = value.ToString();
    }

    public void OnClick_EnergyPerReloadFiring(float value)
    {
        rifle.energyPerReloadWhileShooting = value;
        energyPerReloadFiring.text = value.ToString();
    }

    public void OnClick_EnergyPerReloadNotFiring(float value)
    {
        rifle.energyPerReloadNotShooting = value;
        energyPerReloadNotFiring.text = value.ToString();
    }

    public void OnClick_EnergyCostsPerShot(float value)
    {
        rifle.energyCostPerShot = value;
        energyCostsPerShot.text = value.ToString();
    }

    public void OnClick_Damage(float value)
    {
        rifle.damage = (int)value;
        damageText.text = value.ToString();
    }

    public void OnClick_WallShotDamage(float value)
    {
        rifle.reflectDamage = (int)value;
        wallShotDamageText.text = value.ToString();
    }

    public void OnClick_WallShots(float value)
    {
        rifle.wallShots = (int)value;
        wallShotsText.text = value.ToString();
    }

    public void OnClick_LazerThickness(float value)
    {
        rifle.collisionRadius = value;
        lazerThicknessText.text = value.ToString();
    }

    public void OnClick_LazerLineThickness(float value)
    {
        rifle.lazerLineThickness = value;
        lazerLineThicknessText.text = value.ToString();
    }



    // ****** HANDGUN ******

    public void OnClick_MaxAmmo(float value)
    {
        handgun.maxAmmo = (int)value;
        maxAmmoText.text = value.ToString();
    }

    public void OnClick_ReloadTimeNotFiring(float value)
    {
        handgun.reloadAmmoTimeNotFiring = value;
        reloadTimeNotFiringText.text = value.ToString();
    }

    public void OnClick_ReloadTimeFiring(float value)
    {
        handgun.reloadAmmoTimeFiring = value;
        reloadTimeFiringText.text = value.ToString();
    }

    public void OnClick_ProjectileSpeed(float value)
    {
        handgun.projectile.projectileSpeed = value;
        projectileSpeedText.text = value.ToString();
    }

    public void OnClick_KnockbackForce(float value)
    {
        handgun.projectile.knockbackForce = (int)value;
        knockbackForceText.text = value.ToString();
    }

    public void OnClick_Damage1(float value)
    {
        handgun.projectile.damage = (int)value;
        damageText1.text = value.ToString();
    }

    public void OnClick_ReloadTime(float value)
    {
        handgun.reloadTime = value;
        reloadTimeText.text = value.ToString();
    }

    public void OnClick_FireRate3(float value)
    {
        handgun.projectile.rapidFireCooldown = value;
        fireRateText3.text = value.ToString();
    }

    public void OnClick_ProjectileThickness(float value)
    {
        handgun.projectileThickness = value;
        projectileThickness.text = value.ToString();
    }

    public void OnClick_ProjectileSize(float value)
    {
        handgun.projectileSize = value;
        projectileSizeText.text = value.ToString();
    }



    // ****** SHOTGUN ******

    public void OnClick_FireCooldown(float value)
    {
        shotgun.projectile.fireCooldown = value;
        fireCooldownText.text = value.ToString();
    }

    public void OnClick_MaxAmmo1(float value)
    {
        shotgun.maxAmmo = (int)value;
        maxAmmoText2.text = value.ToString();
    }

    public void OnClick_ReloadAmmoTime(float value)
    {
        shotgun.reloadAmmoTime = value;
        reloadAmmoTimeText.text = value.ToString();
    }

    public void OnClick_ProjectileSpeed1(float value)
    {
        shotgun.projectile.projectileSpeed = value;
        projectileSpeedText1.text = value.ToString();
    }

    public void OnClick_KnockbackForce1(float value)
    {
        shotgun.projectile.knockbackForce = (int)value;
        knockbackForceText1.text = value.ToString();
    }

    public void OnClick_Damage2(float value)
    {
        shotgun.projectile.damage = (int)value;
        damageText2.text = value.ToString();
    }

    public void OnClick_DestroyBulletTime(float value)
    {
        shotgun.projectile.destroyTime = value;
        destroyBulletTimeText.text = value.ToString();
    }

    public void OnClick_ShotgunPellets(float value)
    {
        shotgun.projectile.shotgunPellets = (int)value;
        shotgunPelletsText.text = value.ToString();
        shotgun.CalculateSpread();
    }

    public void OnClick_ShotgunSpread(float value)
    {
        shotgun.projectile.spread = (int)value;
        shotgunSpreadText.text = value.ToString();
        shotgun.CalculateSpread();
    }

    public void OnClick_ShotgunDistributionFactor(float value)
    {
        shotgun.projectile.distributionFactor = value;
        shotgunDistributionFactorText.text = value.ToString();
        shotgun.CalculateSpread();
    }

    public void OnClick_ShotgunProjectileSize(float value)
    {
        shotgun.projectileSize = value;
        shotgunProjectileSizeText.text = value.ToString();
    }



    // ****** SHURIKEN ******

    public void OnClick_ShurikenAmount(float value)
    {
        boomerang.SetShurikenAmount((int)value);
        shurikenAmountText.text = value.ToString();
    }

    public void OnClick_TimeTillNextThrow(float value)
    {
        boomerang.throwDelay = value;
        timeTillNextThrowText.text = value.ToString();
    }

    public void OnClick_ShurikenSpeed(float value)
    {
        boomerang.shurikenSpeed = value;
        shurikenSpeedText.text = value.ToString();
    }

    public void OnClick_ShurikenWallSpeed(float value)
    {
        boomerang.shurikenPathSpeed = value;
        shurikenWallSpeedText.text = value.ToString();
    }

    public void OnClick_ReturnSpeed(float value)
    {
        boomerang.returnSpeed = value;
        returnSpeedText.text = value.ToString();
    }

    public void OnClick_RotationSpeed(float value)
    {
        boomerang.rotationSpeed = value;
        rotationSpeedText.text = value.ToString();
    }

    public void OnClick_Damage3(float value)
    {
        boomerang.damage = (int)value;
        damageText3.text = value.ToString();
    }

    public void OnClick_MaxDistance1(float value)
    {
        boomerang.maxDistance = (int)value;
        maxDistanceText3.text = value.ToString();
    }

    public void OnClick_BoomerangScale(float value)
    {
        boomerang.boomerangScale = value;
        boomerangScaleText.text = value.ToString();
    }

    public void OnClick_CatchForce(float value)
    {
        boomerang.catchForce = value;
        catchForceText.text = value.ToString();
    }
}
