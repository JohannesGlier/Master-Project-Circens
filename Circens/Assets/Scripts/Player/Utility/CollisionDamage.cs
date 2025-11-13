using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollisionDamage : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Collision Settings")]
    [SerializeField]
    public float collisionDuration = 0.5f;
    [SerializeField]
    public float minCollisionThreshold = 850;
    [SerializeField]
    public float maxCollisionThreshold = 3000;
    [SerializeField]
    public float maxCollisionDamage = 100;
    [SerializeField]
    public float collisionDamageFactor = 100;
    [SerializeField]
    public float knockbackForce = 100;

    [Header("Collision Effects")]
    [SerializeField]
    private GameObject collisionEffect;
    [SerializeField]
    private GameObject wallCollisionEffect;
    [SerializeField]
    private GameObject playerCollisionEffect;
    [SerializeField]
    private GameObject shieldCollisionEffect;

    // PRIVATE VARIABLES
    private float timer = 0;
    private bool markedForCollision = false;
    private bool startTimer = false;
    private Rigidbody myRigidbody;
    private PlayerManager playerManager;
    private uint lastPlayerTouched = 0;



    // ****** PUBLIC METHODS ******

    [Server]
    public void Reset()
    {
        markedForCollision = false;        
        startTimer = false;
        timer = 0;
        lastPlayerTouched = 0;
    }

    [Server]
    public void StartHook(uint playerID)
    {
        if (isServer)
        {
            markedForCollision = true;
            startTimer = false;
            lastPlayerTouched = playerID;
        }
    }

    [Server]
    public void StopHook()
    {
        if (isServer)
        {
            timer = 0;
            markedForCollision = true;
            startTimer = true;
        }
    }

    [Server]
    public bool isMarked()
    {
        return markedForCollision;
    }



    // ****** UNITY METHODS ******

    private void Start()
    {
        if (isServer)
        {
            myRigidbody = GetComponent<Rigidbody>();
            playerManager = GetComponent<PlayerManager>();
        }
    }

    private void Update()
    {
        if (isServer)
        {
            if (markedForCollision && startTimer)
            {
                timer += Time.deltaTime;

                if(timer >= collisionDuration)
                {
                    markedForCollision = false;
                    startTimer = false;
                    timer = 0;                 
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ist das Objekt ein Projektil?
        if (other.gameObject.layer == 20)   // 20 == Projectile (Layer)
        {
            // Ich wurde von einem Projektil getroffen
            GameObject projektile = other.gameObject;

            // Wenn das Projektil von einem Shotgunner kommt
            if (projektile.TryGetComponent(out GunProjectile projectile))
            {
                // Wenn das Projektil Knockback verursacht und vom Gegner ist
                if (projectile.GetKnockbackForce() > 0 && projectile.GetPlayer().tag != gameObject.tag)
                {
                    timer = 0;
                    markedForCollision = true;
                    startTimer = true;

                    lastPlayerTouched = projectile.GetPlayer().GetComponent<NetworkIdentity>().netId;
                }
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isServer)
        {
            if (collision.collider.gameObject.tag == "PlayerCollider" && gameObject.tag != collision.gameObject.tag)
            {
                // Ich stoße mit einem Gegner zusammen
                if (Vector3.Distance(collision.contacts[0].point, gameObject.transform.position) < 1.5f) 
                {
                    timer = 0;
                    markedForCollision = true;
                    startTimer = true;

                    Vector3 collisionForce = collision.impulse / Time.fixedDeltaTime;
                    bool isPlayerMarked = collision.gameObject.GetComponent<CollisionDamage>().isMarked();
                    float mass = collision.gameObject.GetComponent<Rigidbody>().mass;
                    uint playerID = collision.gameObject.GetComponent<NetworkIdentity>().netId;
                    Vector3 moveDirection = collision.gameObject.GetComponent<Motor>().currentDirection;

                    lastPlayerTouched = playerID;

                    if (CollisionCheckPlayer(collisionForce, isPlayerMarked, mass, playerID, collision.contacts[0].point))
                        AddKnockbackForce(moveDirection);
                }
            }
            else if (collision.collider.gameObject.tag == "PlayerCollider" && gameObject.tag == collision.gameObject.tag)
            {
                // Ich stoße mit einem Verbündeten zusammen
                Vector3 collisionForce = collision.impulse / Time.fixedDeltaTime;
                bool isPlayerMarked = collision.gameObject.GetComponent<CollisionDamage>().isMarked();
                float mass = collision.gameObject.GetComponent<Rigidbody>().mass;
                uint playerID = collision.gameObject.GetComponent<NetworkIdentity>().netId;
                Vector3 moveDirection = collision.gameObject.GetComponent<Motor>().currentDirection;

                if (CollisionCheckPlayer(collisionForce, isPlayerMarked, mass, playerID, collision.contacts[0].point))
                    AddKnockbackForce(moveDirection);
            }
            else if (collision.gameObject.tag == "Wall" || collision.gameObject.tag == "Safezone")
            {
                // Ich stoße mit einer Wand zusammen
                Vector3 collisionForce = collision.impulse / Time.fixedDeltaTime;

                CollisionCheckWall(collisionForce, collision.contacts[0].point);
            }         
            else if (collision.collider.gameObject.tag == "Shield" && gameObject.tag != collision.collider.gameObject.transform.root.tag)
            {
                // Ich stoße mit einem gegnerischen Schild zusammen
                if (Vector3.Distance(collision.contacts[0].point, gameObject.transform.position) < 1.5f)
                {
                    timer = 0;
                    markedForCollision = true;
                    startTimer = true;

                    Vector3 collisionForce = collision.impulse / Time.fixedDeltaTime;
                    bool isPlayerMarked = collision.collider.gameObject.transform.root.GetComponent<CollisionDamage>().isMarked();
                    float mass = collision.collider.gameObject.transform.root.GetComponent<Rigidbody>().mass;
                    uint playerID = collision.collider.gameObject.transform.root.GetComponent<NetworkIdentity>().netId;

                    lastPlayerTouched = playerID;

                    CollisionCheckShield(collisionForce, isPlayerMarked, mass, playerID, collision.collider.gameObject.transform.root.gameObject, collision.contacts[0].point);
                }
            }
        }
    }



    // ****** COLLISION METHODS ******

    [Server]
    private bool CollisionCheckPlayer(Vector3 collisionForce, bool isOtherPlayerMarked, float otherPlayerMass, uint otherPlayerID, Vector3 collisionPos)
    {
        // Am I or the other player I collide with marked?
        if (markedForCollision || isOtherPlayerMarked)
        {
            // Is the collision strong enough?
            if (collisionForce.magnitude >= minCollisionThreshold)
            {
                if (collisionForce.magnitude > maxCollisionThreshold)
                {
                    int damage = (int)(maxCollisionDamage * (otherPlayerMass / (otherPlayerMass + myRigidbody.mass)));
                    playerManager.ServerTakeDamage(damage, playerManager.team, GetComponent<NetworkIdentity>().netId, otherPlayerID, false);

                    RpcSpawnCollisionEffect(collisionPos);
                    RpcSpawnPlayerCollisionEffect(collisionPos);

                    // Play Sound Effect
                    GetComponent<SoundManager>().RpcPlaySoundForAllWithoutPanning("Champion_Collision", collisionPos);
                    GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", collisionPos);

                    RpcShowHitmarkerForPlayer(GetComponent<NetworkIdentity>().netId);

                    return true;
                }
                else
                {
                    // Calculate Damage
                    int collisionDamage = (int)(collisionForce.magnitude / collisionDamageFactor);

                    //Debug.Log("Player: CollisionForce is bigger than threshold --> Deal Damage: " + collisionDamage + " in respect to collisionForceMagnitude: " + collisionForce.magnitude);

                    int damage = (int)(collisionDamage * (otherPlayerMass / (otherPlayerMass + myRigidbody.mass)));

                    //Debug.Log("Player: Calculated Damage: " + damage);

                    playerManager.ServerTakeDamage(damage, playerManager.team, GetComponent<NetworkIdentity>().netId, otherPlayerID, false);

                    RpcSpawnCollisionEffect(collisionPos);
                    RpcSpawnPlayerCollisionEffect(collisionPos);

                    // Play Sound Effect
                    GetComponent<SoundManager>().RpcPlaySoundForAllWithoutPanning("Champion_Collision", collisionPos);
                    GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", collisionPos);

                    RpcShowHitmarkerForPlayer(GetComponent<NetworkIdentity>().netId);

                    return true;
                }
            }
        }
        return false;
    }

    [Server]
    private void CollisionCheckWall(Vector3 collisionForce, Vector3 collisionPos)
    {
        // Am I marked?
        if (markedForCollision)
        {
            markedForCollision = false;

            // Is the collision strong enough?
            if (collisionForce.magnitude >= minCollisionThreshold)
            {
                if (collisionForce.magnitude > maxCollisionThreshold)
                {
                    int damage = (int)(maxCollisionDamage * 0.33333f);

                    //Debug.Log("Wall: Calculated Damage: " + damage);

                    playerManager.ServerTakeDamage(damage, playerManager.team, GetComponent<NetworkIdentity>().netId, lastPlayerTouched, false);

                    GameObject collisionCauser = GameManager.FindPlayerByID(lastPlayerTouched, gameObject.scene.handle);
                    if(collisionCauser != null)
                        collisionCauser.GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", collisionPos);

                    RpcShowHitmarkerForPlayer(lastPlayerTouched);
                }
                else
                {
                    // Calculate Damage
                    int collisionDamage = (int)(collisionForce.magnitude / collisionDamageFactor);

                    //Debug.Log("Wall: CollisionForce is bigger than threshold --> Deal Damage: " + collisionDamage + " in respect to collisionForceMagnitude: " + collisionForce.magnitude);

                    // Apply Damage
                    int damage = (int)(collisionDamage * 0.33333f);

                    //Debug.Log("Wall: Calculated Damage: " + damage);

                    playerManager.ServerTakeDamage(damage, playerManager.team, GetComponent<NetworkIdentity>().netId, lastPlayerTouched, false);

                    GameObject collisionCauser = GameManager.FindPlayerByID(lastPlayerTouched, gameObject.scene.handle);
                    if (collisionCauser != null)
                        collisionCauser.GetComponent<SoundManager>().RpcPlaySoundForMe("Hitmarker", collisionPos);

                    RpcShowHitmarkerForPlayer(lastPlayerTouched);
                }

                RpcSpawnCollisionEffect(collisionPos);
                RpcSpawnWallCollisionEffect(collisionPos);
            }
        }
    }

    [Server]
    private void CollisionCheckShield(Vector3 collisionForce, bool isOtherPlayerMarked, float otherPlayerMass, uint otherPlayerID, GameObject shieldChamp, Vector3 collisionPos)
    {
        // Am I or the other player I collide with marked?
        if (markedForCollision || isOtherPlayerMarked)
        {
            // Is the collision strong enough?
            if (collisionForce.magnitude >= minCollisionThreshold)
            {
                if (collisionForce.magnitude > maxCollisionThreshold)
                {
                    int myDamage = (int)(maxCollisionDamage * (otherPlayerMass / (otherPlayerMass + myRigidbody.mass)));
                    int otherDamage = (int)(maxCollisionDamage * (myRigidbody.mass / (otherPlayerMass + myRigidbody.mass)));

                    //Debug.Log("Shield: Calculated My Damage: " + myDamage + " | Calculated other Damage: " + otherDamage);

                    playerManager.ServerTakeDamage(myDamage, playerManager.team, GetComponent<NetworkIdentity>().netId, otherPlayerID, false);
                    shieldChamp.GetComponent<ShieldScript>().DamageShield(otherDamage, shieldChamp.GetComponent<NetworkIdentity>().netId);       
                }
                else
                {
                    // Calculate Damage
                    int collisionDamage = (int)(collisionForce.magnitude / collisionDamageFactor);

                    //Debug.Log("Shield: CollisionForce is bigger than threshold --> Deal Damage: " + collisionDamage + " in respect to collisionForceMagnitude: " + collisionForce.magnitude);

                    // Apply Damage
                    int myDamage = (int)(collisionDamage * (otherPlayerMass / (otherPlayerMass + myRigidbody.mass)));
                    int otherDamage = (int)(collisionDamage * (myRigidbody.mass / (otherPlayerMass + myRigidbody.mass)));

                    //Debug.Log("Shield: Calculated My Damage: " + myDamage + " | Calculated other Damage: " + otherDamage);

                    playerManager.ServerTakeDamage(myDamage, playerManager.team, GetComponent<NetworkIdentity>().netId, otherPlayerID, false);
                    shieldChamp.GetComponent<ShieldScript>().DamageShield(otherDamage, shieldChamp.GetComponent<NetworkIdentity>().netId);
                }

                RpcShowHitmarkerForMe();
                RpcShowHitmarkerForPlayer(shieldChamp.GetComponent<NetworkIdentity>().netId);

                float yRotation = shieldChamp.transform.Find("Capsule Mesh").transform.rotation.y;
                RpcSpawnCollisionEffect(collisionPos);
                RpcSpawnShieldCollisionEffect(collisionPos, yRotation);
            }
        }
    }

    [Server]
    private void AddKnockbackForce(Vector3 direction)
    {
        if (knockbackForce > 0)
        {
            // Knockback
            myRigidbody.velocity = Vector3.zero;
            myRigidbody.AddForce(knockbackForce * direction, ForceMode.Impulse);
        }
    }



    // ****** SPAWN COLLISION EFFECTS FOR CLIENTS ******

    [ClientRpc]
    private void RpcSpawnCollisionEffect(Vector3 position)
    {
        FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, collisionEffect, position, Quaternion.Euler(-90, 0, 0));
    }

    [ClientRpc]
    private void RpcSpawnPlayerCollisionEffect(Vector3 position)
    {
        FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, playerCollisionEffect, new Vector3(position.x, 0.5f, position.z), Quaternion.Euler(-90, 0, 0));
    }

    [ClientRpc]
    private void RpcSpawnWallCollisionEffect(Vector3 position)
    {
        FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, wallCollisionEffect, position, Quaternion.Euler(-90, 0, 0));
    }

    [ClientRpc]
    private void RpcSpawnShieldCollisionEffect(Vector3 position, float yRotation)
    {
        FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, shieldCollisionEffect, position, Quaternion.Euler(0, yRotation, 0));
    }



    // ****** SHOW CURSOR HITMARKER FOR DAMAGING PLAYER ******

    [ClientRpc]
    private void RpcShowHitmarkerForMe()
    {
        if (hasAuthority)
        {
            if (TryGetComponent(out HandGuns handgun))
            {
                GetComponent<AkimboCursorUI>().ShowHitMarker();
            }
            else if (TryGetComponent(out Shotgun shotgun))
            {
                GetComponent<ShotgunCursorUI>().ShowHitMarker();
            }
            else if (TryGetComponent(out Rifle rifle))
            {
                GetComponent<GunnerCursorUI>().ShowHitMarker();
            }
            else if (TryGetComponent(out ShieldScript shield))
            {
                GetComponent<ShielderCursorUI>().ShowHitMarker();
            }
            else if (TryGetComponent(out Boomerang boomerang))
            {
                GetComponent<ShurikenCursorUI>().ShowHitMarker();
            }
        }
    }

    [ClientRpc]
    private void RpcShowHitmarkerForPlayer(uint playerID)
    {
        GameObject player = GameManager.FindPlayerByID(playerID, gameObject.scene.handle);

        if (player != null)
        {
            if (player.TryGetComponent(out HandGuns handgun))
            {
                player.GetComponent<AkimboCursorUI>().ShowHitMarker();
            }
            else if (player.TryGetComponent(out Shotgun shotgun))
            {
                player.GetComponent<ShotgunCursorUI>().ShowHitMarker();
            }
            else if (player.TryGetComponent(out Rifle rifle))
            {
                player.GetComponent<GunnerCursorUI>().ShowHitMarker();
            }
            else if (player.TryGetComponent(out ShieldScript shield))
            {
                player.GetComponent<ShielderCursorUI>().ShowHitMarker();
            }
            else if (player.TryGetComponent(out Boomerang boomerang))
            {
                player.GetComponent<ShurikenCursorUI>().ShowHitMarker();
            }
        }
    }



    // ****** COLLISION SETTINGS METHODS ******

    public void ChangeCollisionDuration(float value, uint playerID)
    {
        if (hasAuthority)
            CmdChangeCollisionDuration(value, playerID);
    }

    public void ChangeMinCollisionThreshold(float value, uint playerID)
    {
        if (hasAuthority)
            CmdChangeMinCollisionThreshold(value, playerID);
    }

    public void ChangeMaxCollisionThreshold(float value, uint playerID)
    {
        if (hasAuthority)
            CmdChangeMaxCollisionThreshold(value, playerID);
    }

    public void ChangeMaxCollisionDamage(float value, uint playerID)
    {
        if (hasAuthority)
            CmdChangeMaxCollisionDamage(value, playerID);
    }

    public void ChangeCollisionDamageFactor(float value, uint playerID)
    {
        if (hasAuthority)
            CmdChangeCollisionDamageFactor(value, playerID);
    }

    public void ChangeKnockbackForce(float value, uint playerID)
    {
        if (hasAuthority)
            CmdChangeKnockbackForce(value, playerID);
    }

    [Command]
    private void CmdChangeCollisionDuration(float value, uint playerID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            player.GetComponent<CollisionDamage>().collisionDuration = value;
        }
        foreach (GameObject player in redPlayers)
        {
            player.GetComponent<CollisionDamage>().collisionDuration = value;
        }
    }

    [Command]
    private void CmdChangeMinCollisionThreshold(float value, uint playerID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            player.GetComponent<CollisionDamage>().minCollisionThreshold = value;
        }
        foreach (GameObject player in redPlayers)
        {
            player.GetComponent<CollisionDamage>().minCollisionThreshold = value;
        }
    }

    [Command]
    private void CmdChangeMaxCollisionThreshold(float value, uint playerID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            player.GetComponent<CollisionDamage>().maxCollisionThreshold = value;
        }
        foreach (GameObject player in redPlayers)
        {
            player.GetComponent<CollisionDamage>().maxCollisionThreshold = value;
        }
    }

    [Command]
    private void CmdChangeMaxCollisionDamage(float value, uint playerID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            player.GetComponent<CollisionDamage>().maxCollisionDamage = value;
        }
        foreach (GameObject player in redPlayers)
        {
            player.GetComponent<CollisionDamage>().maxCollisionDamage = value;
        }
    }

    [Command]
    private void CmdChangeCollisionDamageFactor(float value, uint playerID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            player.GetComponent<CollisionDamage>().collisionDamageFactor = value;
        }
        foreach (GameObject player in redPlayers)
        {
            player.GetComponent<CollisionDamage>().collisionDamageFactor = value;
        }
    }

    [Command]
    private void CmdChangeKnockbackForce(float value, uint playerID)
    {
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");

        foreach (GameObject player in bluePlayers)
        {
            player.GetComponent<CollisionDamage>().knockbackForce = value;
        }
        foreach (GameObject player in redPlayers)
        {
            player.GetComponent<CollisionDamage>().knockbackForce = value;
        }
    }
}
