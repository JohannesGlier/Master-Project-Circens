using FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms;
using Mirror;
using System;
using UnityEngine;

public class Hook : MonoBehaviour
{
    // EVENTS
    public static event Action OnPlayerHook;
    public static event Action OnWallHook;
    public static event Action OnHookCanceled;

    // INSPECTOR VARIABLES
    [Header("Hook Attributes")]
    public GameObject player;
    public LayerMask grappleLayersBlue;
    public LayerMask grappleLayersRed;
    public float maxDistance = 100f;
    public float collisionRadius = 0.3f;

    [Header("Spring Joint Attributes")]
    public float maxHookDistance = 0.8f;
    public float minHookDistance = 0.25f;
    public float springWallHook = 4.5f;
    public float springPlayerHook = 4.5f;
    public float damper = 7f;
    public float massScale = 4.5f;

    [Header("Hook Materials")]
    public Material hookLineMatSummer;
    public Material hookLineMatWinter;

    [Header("References")]
    public Motor motorScript;
    public LineRenderer lineRenderer;
    public Camera playerCam;
    public SpringJoint springJoint;
    public GameObject trackerPointPrefab;
    [HideInInspector] public SpringJoint sp;
    [HideInInspector] public GameObject target;

    [Header("Hooking State")]
    public bool hooking = false;
    public bool hookingPlayer = false;
    public bool drawLine = true;
    public bool shieldHook = false;

    // PRIVATE VARIABLES
    private GameObject target_Save;
    private float distanceFromPoint_Save;
    [HideInInspector] public Vector3 grapplePoint;
    [HideInInspector] public Vector3 grapplePoint_Save;
    [HideInInspector] public Vector3 grapplePoint_Shield;
    [HideInInspector] public uint hookedPlayerID_Save;

    private GameObject shieldTrackerPoint;
    private GameObject shieldTrackerPoint_Save;



    // ***** UNITY METHODS *****

    private void Update()
    {
        if(shieldTrackerPoint != null && shieldHook)
        {
            grapplePoint = shieldTrackerPoint.transform.position;
            grapplePoint_Shield = grapplePoint;
        }
    }



    // ***** PUBLIC METHODS *****

    public void Reset_Saves()
    {
        target_Save = null;
        shieldTrackerPoint_Save = null;
        grapplePoint_Save = Vector3.zero;
        grapplePoint_Shield = Vector3.zero;     // NEU
        distanceFromPoint_Save = 0;
        hookedPlayerID_Save = 0;
        motorScript.shieldHook = false;
    }

    public void StartGrapple(bool hasAuthority, int grapplePointCounter, bool wallHook, bool shieldHook)
    {
        if (grapplePointCounter == 0)
        {
            if (!hooking && hasAuthority)
            {
                // Get Mouse Position
                Ray screenRay = playerCam.ScreenPointToRay(Input.mousePosition * SettingsManager.Instance.controlsSettingsData.mouseSensitivity);
                Plane p = new Plane(Vector3.up, player.transform.position);
                RaycastHit hit;

                LayerMask grappleLayers;
                if (gameObject.transform.root.tag == "Player_Blue")
                {
                    grappleLayers = grappleLayersBlue;
                    lineRenderer.material = hookLineMatWinter;
                }
                else
                {
                    grappleLayers = grappleLayersRed;
                    lineRenderer.material = hookLineMatSummer;
                }

                if (p.Raycast(screenRay, out float hitDist))
                {
                    Vector3 myPoint = new Vector3(screenRay.GetPoint(hitDist).x, this.transform.position.y, screenRay.GetPoint(hitDist).z);
                    Vector3 rayDirection = -(this.transform.position - myPoint).normalized;
                    if (Physics.SphereCast(this.transform.position, collisionRadius, rayDirection, out hit, maxDistance, grappleLayers))
                    {
                        float distanceFromPoint = Vector3.Distance(player.transform.position, hit.point);
                        if (distanceFromPoint <= maxDistance)
                        {
                            if (hit.collider.tag == "Wall" || hit.collider.tag == "Shield" || hit.collider.tag == "Safezone")
                            {
                                motorScript.wallHook = true;

                                if (hit.collider.tag == "Shield")
                                    motorScript.shieldHook = true;
                                else
                                    motorScript.shieldHook = false;

                                motorScript.grapplePointCounter++;
                                WallHook(hit, distanceFromPoint);                               
                            }
                            else if (hit.collider.tag == "PlayerCollider")
                            {
                                motorScript.wallHook = false;
                                motorScript.shieldHook = false;
                                motorScript.grapplePointCounter++;
                                PlayerHook(hit, distanceFromPoint, false);                                
                            }
                            else if(hit.collider.tag == "Flag_Blue")
                            {
                                // Ich versuche meine TeamFlagge zu hooken
                                if (gameObject.transform.root.tag == "Player_Blue")
                                {
                                    // Ist meine Teamflagge am Platz?
                                    if (!hit.collider.GetComponent<Flag>().onPlace)
                                    {
                                        // GRAPPLE MY OWN FLAG
                                        Debug.Log("Hook my own flag");

                                        motorScript.wallHook = false;
                                        motorScript.shieldHook = false;
                                        motorScript.grapplePointCounter++;
                                        PlayerHook(hit, distanceFromPoint, true);
                                    }
                                    else
                                    {
                                        Debug.Log("Can't hook my own flag while on place");
                                    }
                                }
                                else
                                {
                                    // Hooke die gegnerische Flagge
                                    Debug.Log("Hook enemy flag");

                                    motorScript.wallHook = false;
                                    motorScript.shieldHook = false;
                                    motorScript.grapplePointCounter++;
                                    PlayerHook(hit, distanceFromPoint, true);
                                }
                            }
                            else if(hit.collider.tag == "Flag_Red")
                            {
                                // Ich versuche meine TeamFlagge zu hooken
                                if (gameObject.transform.root.tag == "Player_Red")
                                {
                                    // Ist meine Teamflagge am Platz?
                                    if (!hit.collider.GetComponent<Flag>().onPlace)
                                    {
                                        // GRAPPLE MY OWN FLAG
                                        Debug.Log("Hook my own flag");

                                        motorScript.wallHook = false;
                                        motorScript.shieldHook = false;
                                        motorScript.grapplePointCounter++;
                                        PlayerHook(hit, distanceFromPoint, true); 
                                    }
                                    else
                                    {
                                        Debug.Log("Can't hook my own flag while on place");
                                    }
                                }
                                else
                                {
                                    // Hooke die gegnerische Flagge

                                    Debug.Log("Hook enemy flag");
                                    motorScript.wallHook = false;
                                    motorScript.shieldHook = false;
                                    motorScript.grapplePointCounter++;
                                    PlayerHook(hit, distanceFromPoint, true);                                   
                                }
                            }
                            else
                            {
                                OnHookCanceled?.Invoke();
                                player.GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", player.GetComponent<NetworkIdentity>().netId);
                            }
                        }
                        else
                        {
                            OnHookCanceled?.Invoke();
                            player.GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", player.GetComponent<NetworkIdentity>().netId);
                        }
                    }
                    else
                    {
                        hooking = true;
                        drawLine = false;

                        OnHookCanceled?.Invoke();
                        player.GetComponent<SoundManager>().DeleteLoopSoundForAll("Hook", player.GetComponent<NetworkIdentity>().netId);
                    }
                }
            }
        }
        else
        {
            if (wallHook)
            {
                // Wall Hook
                motorScript.wallHook = true;

                if (shieldHook)
                    motorScript.shieldHook = true;
                else
                    motorScript.shieldHook = false;

                WallHook_Save();
            }
            else
            {
                // Player Hook
                motorScript.wallHook = false;
                motorScript.shieldHook = false;
                PlayerHook_Save();
            }
        }
    }

    public void DrawRope()
    {
        if (!hooking || !drawLine)
            return;

        if (target != null && shieldTrackerPoint == null)
            grapplePoint = target.transform.Find("Hook").position;

        lineRenderer.SetPosition(0, this.transform.position);
        lineRenderer.SetPosition(1, grapplePoint);
    }

    public void StopGrapple(bool hasAuthority)
    {
        if (hooking && hasAuthority)
        {
            hooking = false;
            hookingPlayer = false;
            drawLine = true;

            player.GetComponent<HookManager>().EndHookDetails(player.GetComponent<NetworkIdentity>().netId);

            shieldHook = false;
            motorScript.shieldHook = false;

            if (shieldTrackerPoint != null)
            {
                shieldTrackerPoint = null;        
            }
            
            lineRenderer.positionCount = 0;
            grapplePoint = Vector3.zero;
            if (target != null)
            {
                player.GetComponent<HookManager>().CmdCanclePlayerHook(target.GetComponent<NetworkIdentity>().netId);
                target = null;
            }
            springJoint.connectedBody = null;
            springJoint.connectedAnchor = new Vector3(0, 0, 0);
            springJoint.spring = 0;
            springJoint.damper = 0;
            springJoint.massScale = 0;
        }
    }



    // ***** PRIVATE METHODS *****

    private void WallHook(RaycastHit hit, float distanceFromPoint)
    {
        if (!hooking)
        {
            player.GetComponent<SoundManager>().PlaySoundForAll("Hook_Hit_Wall", hit.point);          
        }

        hooking = true;
        drawLine = true;

        grapplePoint = hit.point;
        grapplePoint_Save = hit.point;
        grapplePoint_Shield = hit.point;

        springJoint.enableCollision = true;                
        springJoint.autoConfigureConnectedAnchor = false;
        springJoint.connectedAnchor = grapplePoint;

        springJoint.maxDistance = distanceFromPoint * maxHookDistance;
        springJoint.minDistance = distanceFromPoint * minHookDistance;
        distanceFromPoint_Save = distanceFromPoint;

        springJoint.spring = springWallHook;
        springJoint.damper = damper;
        springJoint.massScale = massScale;

        lineRenderer.positionCount = 2;

        // NEU
        if (hit.collider.tag == "Shield")
        {
            target = hit.collider.transform.root.gameObject;
            target_Save = target;
            player.GetComponent<HookManager>().CmdHookedPlayer(target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, true);
            hookedPlayerID_Save = target.GetComponent<NetworkIdentity>().netId;

            shieldTrackerPoint = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, trackerPointPrefab, hit.point, Quaternion.identity, hit.collider.transform);

            shieldTrackerPoint_Save = shieldTrackerPoint;
            shieldHook = true;
        }
    }

    private void WallHook_Save()
    {
        hooking = true;
        drawLine = true;

        grapplePoint = grapplePoint_Shield;       

        springJoint.autoConfigureConnectedAnchor = false;
        springJoint.enableCollision = true;               

        // NEU
        if(shieldTrackerPoint_Save != null)
            springJoint.connectedAnchor = grapplePoint_Shield;
        else
            springJoint.connectedAnchor = grapplePoint_Save;

        springJoint.maxDistance = distanceFromPoint_Save * maxHookDistance;
        springJoint.minDistance = distanceFromPoint_Save * minHookDistance;

        springJoint.spring = springWallHook;
        springJoint.damper = damper;
        springJoint.massScale = massScale;

        lineRenderer.positionCount = 2;

        player.GetComponent<HookManager>().HookDetails(grapplePoint, player.GetComponent<NetworkIdentity>().netId);

        // NEU
        if (shieldTrackerPoint_Save != null)
        {
            target = target_Save;
            player.GetComponent<HookManager>().CmdHookedPlayer(target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, true);
            shieldTrackerPoint = shieldTrackerPoint_Save;
            shieldHook = true;
        }

        OnWallHook?.Invoke();
    }

    private void PlayerHook(RaycastHit hit, float distanceFromPoint, bool flag)
    {
        if (!flag && !hooking)
        {
            player.GetComponent<SoundManager>().PlaySoundForAll("Hook_Hit_Champion", hit.point);
        }

        hooking = true;
        hookingPlayer = true;
        drawLine = true;

        if (!flag)
        {  
            target = hit.collider.transform.parent.gameObject;
            target_Save = target;
            player.GetComponent<HookManager>().CmdHookedPlayer(target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);
            hookedPlayerID_Save = target.GetComponent<NetworkIdentity>().netId;

            grapplePoint = target.transform.Find("Hook").position;
        }
        else
        {            
            target = hit.collider.gameObject;
            target_Save = target;
            hookedPlayerID_Save = target.GetComponent<NetworkIdentity>().netId;

            grapplePoint = target.transform.Find("Hook").position;
            grapplePoint_Save = grapplePoint;

            hit.collider.GetComponent<Flag>().StartMoving(gameObject.transform.root.gameObject.GetComponent<NetworkIdentity>().netId);

            lineRenderer.positionCount = 2;
            return;
        }

        grapplePoint_Save = grapplePoint;        

        springJoint.connectedBody = target.GetComponent<Rigidbody>();
        springJoint.enableCollision = true;
        springJoint.autoConfigureConnectedAnchor = false;
        springJoint.connectedAnchor = Vector3.zero;

        springJoint.maxDistance = distanceFromPoint * maxHookDistance;
        springJoint.minDistance = distanceFromPoint * minHookDistance;
        distanceFromPoint_Save = distanceFromPoint;

        springJoint.spring = springPlayerHook;
        springJoint.damper = damper;
        springJoint.massScale = massScale;

        lineRenderer.positionCount = 2;
    }

    private void PlayerHook_Save()
    {
        hooking = true;
        hookingPlayer = true;
        drawLine = true;

        OnPlayerHook?.Invoke();

        target = target_Save;

        if (target != null)
        {
            if (target.tag == "Player_Blue" || target.tag == "Player_Red")
                player.GetComponent<HookManager>().CmdHookedPlayer(target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);

            grapplePoint = target.transform.Find("Hook").position;

            if (target.TryGetComponent(out Flag flag))
            {
                lineRenderer.positionCount = 2;
                return;
            }

            player.GetComponent<HookManager>().HookDetails(grapplePoint, player.GetComponent<NetworkIdentity>().netId);

            springJoint.connectedBody = target.GetComponent<Rigidbody>();
            springJoint.enableCollision = true;
            springJoint.autoConfigureConnectedAnchor = false;
            springJoint.connectedAnchor = Vector3.zero;

            springJoint.maxDistance = distanceFromPoint_Save * maxHookDistance;
            springJoint.minDistance = distanceFromPoint_Save * minHookDistance;

            springJoint.spring = springPlayerHook;
            springJoint.damper = damper;
            springJoint.massScale = massScale;

            lineRenderer.positionCount = 2;
        }
    }
}
