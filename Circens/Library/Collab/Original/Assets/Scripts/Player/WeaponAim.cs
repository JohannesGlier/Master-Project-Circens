using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class WeaponAim : NetworkBehaviour
{
    public Transform player;
    public Transform weapon;

    public void FixedUpdate()
    {
        if (hasAuthority)
        {
            Ray mouseRay = Camera.main.ScreenPointToRay(GetComponent<Rifle>().cursorPosition);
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
