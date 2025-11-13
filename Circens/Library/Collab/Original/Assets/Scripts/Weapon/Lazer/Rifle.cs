using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using FirstGearGames.Mirrors.Assets.ColliderRollbacks;

public class Rifle : NetworkBehaviour
{
    [Header("Cursor")]
    public Texture2D cursorTexture;
    public CursorMode cursorMode = CursorMode.Auto;
    public float radius = 100f;
    public Vector2 cursorPosition;

    [Header("Gun Attributes")]
    public int damage = 40;
    public float range = 10;
    public float fireRate = 0.2f;
    public LayerMask shootable;

    //public LayerMask shootingLayer;
    public Transform gunTip;
    public Camera playerCam;
    public GameObject lazerLinePrefab;
    public LineRenderer laserLineRenderer;
    public GameObject player;

    // Next time player may fire.
    private float nextFire = 0f;
    private Vector3 pos1;
    private Vector3 pos2;
    private Vector3 pos3;
    private bool dead = false;



    // ***** UNITY METHODS *****

    private void OnEnable()
    {
        PlayerManager.OnPlayerDied += PlayerManager_OnPlayerDied;
        PlayerManager.OnPlayerRespawned += PlayerManager_OnPlayerRespawned;
    }

    private void OnDisable()
    {
        PlayerManager.OnPlayerDied -= PlayerManager_OnPlayerDied;
        PlayerManager.OnPlayerRespawned -= PlayerManager_OnPlayerRespawned;
    }

    private void Start()
    {
        if (hasAuthority)
            Cursor.visible = false;
    }

    private void Update()
    {
        if (base.hasAuthority && !dead)
            CheckFire();

        if (hasAuthority)
        {
            Vector2 pos = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
            Vector2 center = new Vector2(Screen.width / 2, Screen.height / 2);

            Vector2 direction = pos - center;
            direction = ClampMagnitudeMin(direction, radius); //direction from Center to Cursor

            cursorPosition = direction + center;
        }
    }

    public void OnGUI()
    {
        GUI.DrawTexture(new Rect(cursorPosition.x - (32 / 2), Screen.height - cursorPosition.y - (32 / 2), 32, 32), cursorTexture);
    }

    private static Vector3 ClampMagnitudeMin(Vector3 vector, float minLength)
    {
        if (vector.sqrMagnitude < minLength * minLength)
            return vector.normalized * minLength;
        return vector;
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


  
    // ***** SHOOTING *****

    private void CheckFire()
    {
        if (Time.time < nextFire)
            return;
        //Only fire on mouse0 down.
        if (!Input.GetKeyDown(KeyCode.Mouse0))
            return;

        nextFire = Time.time + fireRate;

        uint frame = FixedTimeSync.FixedFrame;

        // Get Mouse Position
        Ray screenRay = playerCam.ScreenPointToRay(cursorPosition);
        Vector3 pos = player.transform.position;
        //pos.y += 1;
        Plane p = new Plane(Vector3.up, pos);
  
        if (p.Raycast(screenRay, out float hitDist))
        {
            Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, gunTip.position.y, screenRay.GetPoint(hitDist).z);           
            Vector3 rayDirection = -(gunTip.position - myPoint).normalized;
            CmdFire(frame, gunTip.position, rayDirection);
        }
    }

    // Fires using a specified fixed frame.
    [Command]
    private void CmdFire(uint fixedFrame, Vector3 start, Vector3 direction)
    {
        //Notes
        /* Rollback using the frame sent in while
         * also including the interpolated reduction value. */
        //RollbackManager.RollbackSteps((float)fixedFrame - FixedTimeSync.InterpolationReduction, RollbackManager.PhysicsTypes.ThreeDimensional);
        //RollbackManager.RollbackSteps((float)fixedFrame, RollbackManager.PhysicsTypes.ThreeDimensional);

        /* Perform your raycast here using typical values.
         * EG: Trace from start, to direction, on whatever hit
         * layers you would normally use. Process hit results normally. */
        PerformRaycastShoot(start, direction);

        /* After performing your trace it's important to call RollbackManager.ReturnForward(). */
        //RollbackManager.ReturnForward();
    }

    [Server]
    private void PerformRaycastShoot(Vector3 start, Vector3 direction)
    {
        PhysicsScene ps = gameObject.scene.GetPhysicsScene();
        RaycastHit hit;
        RaycastHit newHit;

        if (ps.Raycast(start, direction, out hit, range, shootable))
        {
            // Habe ich einen Spieler getroffen?
            if (hit.collider.tag == "PlayerCollider" && hit.collider.transform.parent.gameObject != player)
            {
                GameObject target = hit.collider.transform.parent.gameObject;

                // Ist der Spieler aus dem anderen Team?
                if(target.tag != this.gameObject.tag)
                {
                    // Damage, Dying, Respawning
                    Debug.Log("Spieler aus gegnerischen Team getroffen");
                    target.GetComponent<PlayerManager>().RpcTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId);
                }
                else
                {
                    Debug.Log("Spieler aus eigenem Team getroffen");
                }

                pos1 = gunTip.position;
                pos2 = hit.point;
                pos3 = hit.point;

                DisableLine();
                return;
            }
            // Wall shot case (Man trifft auf einen Collider, hat aber noch Reichweite übrig)
            if (hit.distance <= range)
            {
                pos1 = gunTip.position;
                pos2 = hit.point;

                // Berechne übrige Reichweite
                float newRange = range - Vector3.Distance(hit.point, start);
                // Einfallswinkel = Ausfallswinkel
                Vector3 newDir = Vector3.Reflect(direction, hit.normal);

                Debug.Log("New Range: " + newRange);
                Debug.Log("New Direction: " + newDir);

                // Erneut Schießen
                if (ps.Raycast(hit.point, newDir, out newHit, newRange, shootable))
                {
                    // Habe ich einen Spieler getroffen?
                    if (newHit.collider.tag == "PlayerCollider" && newHit.collider.transform.parent.gameObject != player)
                    {
                        GameObject target = newHit.collider.transform.parent.gameObject;

                        // Ist der Spieler aus dem anderen Team?
                        if (target.tag != this.gameObject.tag)
                        {
                            // Damage, Dying, Respawning
                            Debug.Log("Spieler aus gegnerischen Team getroffen");
                            target.GetComponent<PlayerManager>().RpcTakeDamage(damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId);
                        }
                        else
                        {
                            Debug.Log("Spieler aus eigenem Team getroffen");
                        }

                        pos3 = newHit.point;

                        DisableLine();
                        return;
                    }

                    // Wallshot nur einmal erlaubt, er kann nicht 2 mal abprallen
                    if (newHit.distance <= newRange)
                        pos3 = newHit.point;
                    else
                        pos3 = hit.point + (newRange * newDir);

                    DisableLine();
                }
                else
                {
                    pos3 = hit.point + (newRange * newDir);
                    DisableLine();
                }
            }
            else
            {
                // Schuss der nichts trifft
                pos1 = start;
                pos2 = start + (range * direction);
                pos3 = start + (range * direction);
            }

            DisableLine();
        }
        else
        {
            // Schuss der nichts trifft
            pos1 = start;
            pos2 = start + (range * direction);
            pos3 = start + (range * direction);

            DisableLine();
        }
    }

    [Server]
    private void DisableLine()
    {
        GameObject lazerLine = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, lazerLinePrefab);
        lazerLine.GetComponent<LazerLineBehaviour>().pos1 = pos1;
        lazerLine.GetComponent<LazerLineBehaviour>().pos2 = pos2;
        lazerLine.GetComponent<LazerLineBehaviour>().pos3 = pos3;
        lazerLine.GetComponent<LazerLineBehaviour>().DeleteLazerLine(0.115f);
        NetworkServer.Spawn(lazerLine);
    }
}
