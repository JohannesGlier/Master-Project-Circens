using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shockwave : MonoBehaviour
{
    // PRIVATE VARIABLES
    private GameObject target;
    private GameObject player;

    private float speed;
    private float damage;
    
    private float catchupDistance = 0f;
    private bool server;



    // ****** PUBLIC METHODS ******

    public void Init(float duration, bool server, float speed, float damage, GameObject target, GameObject player)
    {
        this.speed = speed;
        this.damage = damage;
        this.target = target;
        this.player = player;
        this.server = server;
        catchupDistance = (duration * speed);
    }



    // ****** UNITY METHODS ******

    private void Update()
    {
        var moveValue = speed * Time.deltaTime; // calculate distance to move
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

        // Move our position a step closer to the target.    
        transform.position = Vector3.MoveTowards(transform.position, target.transform.Find("Capsule Mesh").transform.position, (moveValue + catchupValue));

        // Check if the position of the cube and sphere are approximately equal.
        if (Vector3.Distance(transform.position, target.transform.Find("Capsule Mesh").transform.position) < 0.001f)
        {
            // Deal Damage To Target
            if (server)
            {
                target.GetComponent<PlayerManager>().ServerTakeDamage((int)damage, target.GetComponent<PlayerManager>().team, target.GetComponent<NetworkIdentity>().netId, player.GetComponent<NetworkIdentity>().netId, false);
                player.GetComponent<SoundManager>().RpcPlaySoundForAllForDuration("Shield_Hit_Champion", target.gameObject.transform.Find("Collider").transform.position, 0.2f);
            }

            if (!server)
            {
                player.GetComponent<SoundManager>().PlaySoundForAuthorityMe("Hitmarker", player.gameObject.transform.Find("Collider").transform.position);
                player.GetComponent<ShielderCursorUI>().ShowHitMarker();
            }

            Destroy(this.gameObject);
        }
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Shield")
        {
            GameObject target = other.transform.root.gameObject;

            // Ist das Schild aus dem anderen Team?
            if (target.tag != player.gameObject.tag)
            {
                // Deal Damage
                if (server)
                    target.GetComponent<ShieldScript>().DamageShield(damage, target.GetComponent<NetworkIdentity>().netId);

                Destroy(this.gameObject);
            }
        }
        else if (other.gameObject.tag == "Safezone")
            Destroy(this.gameObject);
        else if (other.gameObject.tag == "Wall")
            Destroy(this.gameObject);
    }

    public void OnTriggerStay(Collider other)
    {
        if (other.gameObject.tag == "Safezone")
            Destroy(this.gameObject);
        else if (other.gameObject.tag == "Wall")
            Destroy(this.gameObject);
    }

    public void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == "Safezone")
            Destroy(this.gameObject);
        else if (other.gameObject.tag == "Wall")
            Destroy(this.gameObject);
    }
}
