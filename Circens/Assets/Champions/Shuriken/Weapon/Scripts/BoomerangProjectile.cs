using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PathCreation;

public class BoomerangProjectile : MonoBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Boomerang Settings")]
    [SerializeField]
    private float projectileSpeed;
    [SerializeField]
    private float pathSpeed;
    [SerializeField]
    private float returnSpeed;
    [SerializeField]
    private float rotationSpeed;
    [SerializeField]
    private float maxDistance;
    [SerializeField]
    private float catchThreshold = 0.2f;
    [SerializeField]
    private float catchForce;
    [SerializeField]
    private int damage;

    [Header("Boomerang Effects")]
    [SerializeField]
    private GameObject hitParticleEffect;
    [SerializeField]
    private GameObject catchParticleEffect;

    // PRIVATE VARIABLES
    private Vector3 direction;
    private Vector3 oldPos;
    private GameObject player;
    private float currentDistance = 0;
    private bool wayBack = false;
    private float catchupDistance = 0f;
    private bool server;                // Wether or not the projectile is fired on server or client
    private bool onPath = false;
    private bool clockWise = true;
    private float distanceTravelled;
    private bool playReturnSound = true;
    private bool insideWall = false;
    private PathCreator pathCreator;



    // ***** PUBLIC METHODS *****

    public void Initialize(float duration, Vector3 dir, GameObject player, bool server, float projectileSpeed, float pathSpeed, float returnSpeed, float rotationSpeed, float maxDistance, int damage, float boomerangScale, float catchForce, bool insideWall)
    {
        catchupDistance = (duration * projectileSpeed);
        this.player = player;
        oldPos = transform.position;
        direction = dir;
        this.server = server;
        this.projectileSpeed = projectileSpeed;
        this.pathSpeed = pathSpeed;
        this.returnSpeed = returnSpeed;
        this.rotationSpeed = rotationSpeed;
        this.maxDistance = maxDistance;
        this.damage = damage;
        this.transform.localScale = new Vector3(boomerangScale, boomerangScale, boomerangScale);
        this.catchForce = catchForce;
        this.insideWall = insideWall;

        if(player.tag == "Player_Blue")
            this.gameObject.transform.GetChild(0).gameObject.SetActive(true);
        else
            this.gameObject.transform.GetChild(1).gameObject.SetActive(true);
    }



    // ***** UNITY METHODS *****

    private void FixedUpdate()
    {
        if (player == null)
            Destroy(this.gameObject);

        float moveValue = projectileSpeed * Time.deltaTime;
        float catchupValue = 0f;

        //Apply catchup time.
        if (catchupDistance > 0f)
        {
            float step = (catchupDistance * Time.deltaTime);
            //Subtract step from catchup distance to eliminate traveled distance.
            catchupDistance -= step;

            catchupValue = step;

            if (catchupDistance < (moveValue * 0.1f))
            {
                catchupValue += catchupDistance;
                catchupDistance = 0f;
            }
        }

        if (currentDistance <= maxDistance && !wayBack)
        {
            transform.Rotate(Vector3.down * Time.deltaTime * rotationSpeed);

            if (!onPath)
                transform.position += direction * (moveValue + catchupValue);
            else
            {
                if (clockWise)
                {
                    distanceTravelled += pathSpeed * Time.deltaTime;
                    transform.position = pathCreator.path.GetPointAtDistance(distanceTravelled);
                }
                else
                {
                    distanceTravelled -= pathSpeed * Time.deltaTime;
                    transform.position = pathCreator.path.GetPointAtDistance(distanceTravelled);
                }
            }
        }
        else
        {
            wayBack = true;
            if (playReturnSound && !server)
            {
                player.GetComponent<SoundManager>().PlaySoundForMe("Shuriken_Return", player.transform.position);
                playReturnSound = false;
            }
        }

        if (wayBack)
        {
            transform.Rotate(Vector3.up * Time.deltaTime * (rotationSpeed + 200));

            float step = returnSpeed * Time.deltaTime; // calculate distance to move
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(player.transform.position.x, player.transform.position.y + 1, player.transform.position.z), step);

            if (Vector3.Distance(transform.position, new Vector3(player.transform.position.x, player.transform.position.y + 1, player.transform.position.z)) < catchThreshold)
            {
                if(!server)
                    player.GetComponent<Boomerang>().ReturnBoomerang();

                if(player.GetComponent<Rigidbody>().velocity.magnitude > 0.5f && !player.GetComponent<PlayerManager>().IsDead())
                    player.GetComponent<Rigidbody>().AddForce(player.GetComponent<Motor>().currentDirection * catchForce, ForceMode.Impulse);

                Destroy(this.gameObject);
            }
        }

        Vector3 distanceVector = transform.position - oldPos;
        float distanceThisFrame = distanceVector.magnitude;
        currentDistance += distanceThisFrame;
        oldPos = transform.position;
    }

    public void OnTriggerEnter(Collider other)
    {        
        if (other.gameObject.tag == "Wall" && !onPath)
        {
            if (insideWall)
            {
                // This makes the shuriken fly along the wall in the event of a collision
                Vector3 collisionPoint = other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position);
                Vector3 flugRichtung = player.transform.position - collisionPoint;

                if (flugRichtung.x >= 0 && flugRichtung.z >= 0)
                {
                    // Top right
                    if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                    {
                        // Counter-clockwise for Horizontal
                        clockWise = true;
                    }
                    else
                    {
                        // Clockwise for Pillar, Vertical
                        clockWise = false;
                    }
                }
                else if (flugRichtung.x >= 0 && flugRichtung.z <= 0)
                {
                    // Bottom right
                    if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                    {
                        // Clockwise for Horizontal
                        clockWise = false;
                    }
                    else
                    {
                        // Counterclockwise for Pillar, Corner, Ring and Vertical
                        clockWise = true;
                    }
                }
                else if (flugRichtung.x <= 0 && flugRichtung.z <= 0)
                {
                    // Bottom left
                    if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                    {
                        // Counterclockwise for Horizontal
                        clockWise = true;
                    }
                    else
                    {
                        // Clockwise for Pillar, Corner, Ring and Vertical
                        clockWise = false;
                    }
                }
                else if (flugRichtung.x <= 0 && flugRichtung.z >= 0)
                {
                    // Top left
                    if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                    {
                        // Clockwise for Horizontal
                        clockWise = false;
                    }
                    else
                    {
                        // Counterclockwise for Pillar, Corner, Ring and Vertical
                        clockWise = true;
                    }
                }

                // Get Path of Wall
                if (other.name == "M_A_ArenaWall")
                {
                    pathCreator = other.transform.Find("Outer_Path").GetComponent<PathCreator>();
                }
                else if (other.transform.parent.name == "Wall_19_Red" || other.transform.parent.name == "Wall_30_Red" || other.transform.parent.name == "Wall_17_Blue" || other.transform.parent.name == "Wall_7_Blue")
                {
                    Transform parent = other.transform.parent;
                    Transform grandParent = parent.transform.parent;
                    pathCreator = grandParent.Find("M_A_ArenaWall").Find("Outer_Path").GetComponent<PathCreator>();
                }
                else
                {
                    Transform parent = other.transform.parent;
                    pathCreator = parent.Find("Path").GetComponent<PathCreator>();
                }

                // Get Point on Path
                Vector3 closestPoint = pathCreator.path.GetClosestPointOnPath(collisionPoint);
                distanceTravelled = pathCreator.path.GetClosestDistanceAlongPath(closestPoint);

                onPath = true;

                if (!server)
                    player.GetComponent<SoundManager>().PlaySoundForMe("Shuriken_Hit_Wall", collisionPoint);
            }
            else
            {
                if (currentDistance >= 0.52f)
                {
                    // This makes the shuriken fly along the wall in the event of a collision
                    Vector3 collisionPoint = other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position);
                    Vector3 flugRichtung = player.transform.position - collisionPoint;

                    if (flugRichtung.x >= 0 && flugRichtung.z >= 0)
                    {
                        // Top right
                        if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                        {
                            // Counter-clockwise for Horizontal
                            clockWise = true;
                        }
                        else
                        {
                            // Clockwise for Pillar, Vertical
                            clockWise = false;
                        }
                    }
                    else if (flugRichtung.x >= 0 && flugRichtung.z <= 0)
                    {
                        // Bottom right
                        if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                        {
                            // Clockwise for Horizontal
                            clockWise = false;
                        }
                        else
                        {
                            // Counterclockwise for Pillar, Corner, Ring and Vertical
                            clockWise = true;
                        }
                    }
                    else if (flugRichtung.x <= 0 && flugRichtung.z <= 0)
                    {
                        // Bottom left
                        if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                        {
                            // Counter-clockwise for Horizontal
                            clockWise = true;
                        }
                        else
                        {
                            // Clockwise for Pillar, Corner, Ring and Vertical
                            clockWise = false;
                        }
                    }
                    else if (flugRichtung.x <= 0 && flugRichtung.z >= 0)
                    {
                        // Top left
                        if (other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.HORIZONTAL || other.gameObject.GetComponent<WallScript>().wallTpye == WallScript.WallType.RING)
                        {
                            // Clockwise for Horizontal
                            clockWise = false;
                        }
                        else
                        {
                            // Counterclockwise for Pillar, Corner, Ring and Vertical
                            clockWise = true;
                        }
                    }

                    // Get Path of Wall
                    if (other.name == "M_A_ArenaWall")
                    {
                        pathCreator = other.transform.Find("Outer_Path").GetComponent<PathCreator>();
                    }
                    else if (other.transform.parent.name == "Wall_19_Red" || other.transform.parent.name == "Wall_30_Red" || other.transform.parent.name == "Wall_17_Blue" || other.transform.parent.name == "Wall_7_Blue")
                    {
                        Transform parent = other.transform.parent;
                        Transform grandParent = parent.transform.parent;
                        pathCreator = grandParent.Find("M_A_ArenaWall").Find("Outer_Path").GetComponent<PathCreator>();
                    }
                    else
                    {
                        Transform parent = other.transform.parent;
                        pathCreator = parent.Find("Path").GetComponent<PathCreator>();
                    }

                    // Get Point on Path
                    Vector3 closestPoint = pathCreator.path.GetClosestPointOnPath(collisionPoint);
                    distanceTravelled = pathCreator.path.GetClosestDistanceAlongPath(closestPoint);

                    onPath = true;

                    if (!server)
                        player.GetComponent<SoundManager>().PlaySoundForMe("Shuriken_Hit_Wall", collisionPoint);
                }
            }
        }
        else if (other.gameObject.tag == "PlayerCollider")
        {
            GameObject target = other.transform.parent.gameObject;

            // Is the player from the other team?
            if (target.tag != player.gameObject.tag)
            {
                // Deal Damage
                if (server)
                    target.GetComponent<PlayerManager>().ServerTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);

                if (!server)
                {
                    player.GetComponent<SoundManager>().PlaySoundForMe("Shuriken_Hit_Champion", other.gameObject.transform.position);
                    player.GetComponent<SoundManager>().PlaySoundForAuthorityMe("Hitmarker", other.gameObject.transform.position);
                    player.GetComponent<ShurikenCursorUI>().ShowHitMarker();
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, hitParticleEffect, other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position), Quaternion.identity);
                }
            }
            else if (target.tag == player.gameObject.tag && target == player)
            {
                if (!server)
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, catchParticleEffect, other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position), Quaternion.identity);
            }
        }
        else if (other.gameObject.tag == "Shield")
        {
            GameObject target = other.transform.root.gameObject;

            // Is shield from the other team?
            if (target.tag != player.gameObject.tag)
            {
                // Deal Damage
                if (server)
                    target.GetComponent<ShieldScript>().DamageShield(damage, target.GetComponent<NetworkIdentity>().netId);

                if (!server)
                {
                    player.GetComponent<SoundManager>().PlaySoundForMe("Shield_Deflect_Single_Hit", other.gameObject.transform.position);
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, hitParticleEffect, other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position), Quaternion.identity);
                }

                wayBack = true;
            }
            else if (target.tag == player.gameObject.tag && target == player)
            {
                if (!server)
                    FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, catchParticleEffect, other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position), Quaternion.identity);
            }
        }
        else if (other.gameObject.tag == "Safezone")
        {
            if (!server)
            {
                player.GetComponent<SoundManager>().PlaySoundForMe("Shuriken_Hit_Wall", other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position));
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, hitParticleEffect, other.gameObject.GetComponent<Collider>().ClosestPointOnBounds(transform.position), Quaternion.identity);
            }

            wayBack = true;
        }
    }
}
