using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerOnBase : NetworkBehaviour
{
    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector] public bool isPlayerOnBase = false;
    [HideInInspector] public Base baseScript;



    // ****** UNITY METHODS ******

    public void OnTriggerEnter(Collider other)
    {
        if (isServer)
        {
            if (other.tag == "Base")
            {
                isPlayerOnBase = true;
                baseScript = other.gameObject.GetComponent<Base>();
            }
        }
    }

    public void OnTriggerStay(Collider other)
    {
        if (isServer)
        {
            if (other.tag == "Base")
            {
                isPlayerOnBase = true;
                baseScript = other.gameObject.GetComponent<Base>();
            }
        }
    }

    public void OnTriggerExit(Collider other)
    {
        if (isServer)
        {
            if (other.tag == "Base")
            {
                isPlayerOnBase = false;
                baseScript = null;
            }
        }
    }
}
