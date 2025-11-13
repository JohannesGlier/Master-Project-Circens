using UnityEngine;
using Mirror;

public class GunProjectile : MonoBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Explosion Effect")]
    [SerializeField]
    private GameObject impactPrefab;

    [Header("Projectile Settings")]
    [SerializeField]
    private LayerMask shootable; 
    [SerializeField]
    private float projectileSpeed;
    [SerializeField]
    private float collisionRadius;
    [SerializeField]
    private float knockbackForce;
    [SerializeField]
    private int damage;
    [SerializeField]
    private float projectileSize;

    // PRIVATE VARIABLES
    private GameObject player;          // Reference to the player object
    private Vector3 lastPosition;
    private float catchupDistance = 0f;
    private float destroyTime = -1f;   
    private bool server;                // Wether or not the projectile is fired on server or client



    // ***** PUBLIC METHODS *****

    public float GetKnockbackForce()
    {
        return knockbackForce;
    }

    public GameObject GetPlayer()
    {
        return player;
    }

    public void Initialize(float duration, GameObject player, bool server, int damage, int knockbackForce, float projectileSpeed, float destroyTime, float projectileThickness, float projectileSize)
    {
        catchupDistance = (duration * projectileSpeed);
        //Destroy projectile after 5 seconds.
        this.destroyTime = Time.time + destroyTime;
        this.player = player;
        this.server = server;
        this.damage = damage;
        this.knockbackForce = knockbackForce;
        this.projectileSpeed = projectileSpeed;
        this.collisionRadius = projectileThickness;

        float add = 0;
        int toInt = Mathf.FloorToInt(projectileSize);
        for(int i = 1; i < toInt; i++)
        {
            add += 0.5f;
        }
        this.transform.Find("bullet").transform.localPosition = new Vector3(0, 0, -2.74f - add);
        this.transform.Find("bullet").transform.localScale = new Vector3(1.225674f, projectileSize, projectileSize);
        if(projectileSize >= 2)
            this.transform.Find("flarespikes_thin").transform.localScale = new Vector3(projectileSize - 1, projectileSize - 1, projectileSize - 1);
        else
            this.transform.Find("flarespikes_thin").transform.localScale = new Vector3(projectileSize, projectileSize, projectileSize);
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void FixedUpdate()
    {
        //Not initialized.
        if (destroyTime < 0.0f)
            return;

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

        CheckCollision(lastPosition);

        lastPosition = transform.position;
        transform.position += transform.forward * (moveValue + catchupValue);

        if (Time.time > destroyTime)
            Destroy(gameObject);
    }



    // ***** HELPER METHODS *****

    private void CheckCollision(Vector3 lastPos)
    {
        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        RaycastHit hit;

        Vector3 direction = transform.position - lastPos;
        Ray ray = new Ray(lastPos, direction);
        float dist = Vector3.Distance(transform.position, lastPos);

        if (ps.SphereCast(ray.origin, collisionRadius, ray.direction, out hit, dist, shootable))
        {
            // Hit a player?
            if (server)
            {
                if (hit.collider.tag == "PlayerCollider")
                {
                    GameObject target = hit.collider.transform.parent.gameObject;

                    // Is the player from the other team?
                    if (target.tag != player.gameObject.tag)
                    {
                        // Damage, Dying, Respawning
                        target.GetComponent<PlayerManager>().ServerTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);

                        // Knockback
                        target.GetComponent<Rigidbody>().AddForce(knockbackForce * direction, ForceMode.Impulse);
                    }
                    else
                    {
                        // Don't knockback allies
                        //target.GetComponent<Rigidbody>().AddForce(knockbackForce * direction);
                    }
                }
                else if(hit.collider.tag == "Shield")
                {
                    GameObject target = hit.collider.transform.root.gameObject;

                    // Is shield from the other team?
                    if (target.tag != player.gameObject.tag)
                    {
                        // Damage Shield
                        target.GetComponent<ShieldScript>().DamageShield(damage, target.GetComponent<NetworkIdentity>().netId);
                    }
                }
                else if(hit.collider.tag == "Safezone")
                {
                    Debug.Log("Safezone Shot");
                }
            }

            // Calculations
            transform.position = hit.point;
            Quaternion rot = Quaternion.FromToRotation(Vector3.forward, hit.normal);
            Vector3 pos = hit.point;

            if(hit.collider.tag == "Wall")
            {
                // Explosion Effect
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, impactPrefab, pos, rot);
                if (!server)
                {
                    if(knockbackForce == 0)
                        player.GetComponent<SoundManager>().PlaySoundForMe("Akimbo_Hit_Wall", hit.point);
                    else
                        player.GetComponent<SoundManager>().PlaySoundForMe("Shotgun_Hit_Wall", hit.point);
                }                   
            }
            else if(hit.collider.tag == "PlayerCollider")
            {
                // Explosion Effect
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, impactPrefab, pos, rot, hit.collider.gameObject.transform);
                if (!server)
                {
                    if (knockbackForce == 0)
                        player.GetComponent<SoundManager>().PlaySoundForMe("Akimbo_Hit_Champion", hit.point);
                    else
                    {
                        if (player.TryGetComponent<Shotgun>(out Shotgun shotgunScript))
                        {
                            uint targetID = hit.collider.transform.parent.gameObject.GetComponent<NetworkIdentity>().netId;

                            // Shotgunner
                            if (!shotgunScript.hitPlayersList2.Contains(targetID))
                            {
                                player.GetComponent<SoundManager>().PlaySoundForMe("Shotgun_Hit_Champion", hit.point);
                                shotgunScript.hitPlayersList2.Add(targetID);
                            }
                        }
                    }

                    if (hit.collider.transform.parent.gameObject.tag != player.gameObject.tag)
                    {                   
                        if (player.TryGetComponent<Shotgun>(out Shotgun shotgunScript))
                        {
                            uint targetID = hit.collider.transform.parent.gameObject.GetComponent<NetworkIdentity>().netId;

                            // Shotgunner
                            if (!shotgunScript.hitPlayersList.Contains(targetID))
                            {
                                player.GetComponent<SoundManager>().PlaySoundForMe("Hitmarker", player.transform.Find("Collider").transform.position);
                                player.GetComponent<ShotgunCursorUI>().ShowHitMarker();
                                shotgunScript.hitPlayersList.Add(targetID);
                            }                        
                        }
                        else
                        {
                            // Akimbo
                            player.GetComponent<SoundManager>().PlaySoundForMe("Hitmarker", player.transform.Find("Collider").transform.position);
                            player.GetComponent<AkimboCursorUI>().ShowHitMarker();
                        }
                    }
                }
            }
            else if(hit.collider.tag == "Shield")
            {
                // Explosion Effect
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, impactPrefab, pos, rot, hit.collider.gameObject.transform);
                if (!server)
                {
                    if (knockbackForce == 0)
                        player.GetComponent<SoundManager>().PlaySoundForMe("Shield_Deflect_Single_Hit", hit.point);
                    else
                    {
                        if (player.TryGetComponent<Shotgun>(out Shotgun shotgunScript))
                        {
                            uint targetID = hit.collider.transform.parent.gameObject.GetComponent<NetworkIdentity>().netId;

                            // Shotgunner
                            if (!shotgunScript.hitPlayersList3.Contains(targetID))
                            {
                                player.GetComponent<SoundManager>().PlaySoundForMe("Shield_Deflect_Single_Hit", hit.point);
                                shotgunScript.hitPlayersList3.Add(targetID);
                            }
                        }
                    }                    
                }
            }
            else if (hit.collider.tag == "Safezone")
            {
                // Explosion Effect
                FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, impactPrefab, pos, rot, hit.collider.gameObject.transform);
                if (!server)
                {
                    if (knockbackForce == 0)
                        player.GetComponent<SoundManager>().PlaySoundForMe("Akimbo_Hit_Wall", hit.point);
                    else
                        player.GetComponent<SoundManager>().PlaySoundForMe("Shotgun_Hit_Wall", hit.point);
                }
            }

            // Destroy projectile
            Destroy(gameObject);
        }
    }
}
