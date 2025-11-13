using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class WeaponAim : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("References")]
    public Transform player;
    public Transform weapon;

    // PRIVATE VARIABLES
    private GunnerCursorUI cursorUI;



    // ***** UNITY METHODS *****

    private void Start()
    {
        if (hasAuthority)
        {
            cursorUI = GetComponent<GunnerCursorUI>();
        }
    }

    private void FixedUpdate()
    {
        if (hasAuthority)
        {
            Ray mouseRay = Camera.main.ScreenPointToRay(cursorUI.GetCursorPosition());
            Vector3 pos = player.position;
            //pos.y += 1;
            Plane p = new Plane(Vector3.up, pos);
            if (p.Raycast(mouseRay, out float hitDist))
            {
                Vector3 hitPoint = mouseRay.GetPoint(hitDist);
                weapon.LookAt(hitPoint);
                weapon.rotation = Quaternion.Euler(new Vector3(-90, weapon.rotation.eulerAngles.y, 0));
            }
        }
    }
}
