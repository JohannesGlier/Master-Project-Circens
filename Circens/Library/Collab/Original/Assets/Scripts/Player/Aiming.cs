using UnityEngine;
using Mirror;

public class Aiming : NetworkBehaviour
{
    [SerializeField]
    private Camera playerCam;

    [SerializeField]
    private Transform target;

    public void Start()
    {
        if (hasAuthority)
        {
            GameObject.FindGameObjectWithTag("SceneCamera").SetActive(false);
            playerCam.gameObject.SetActive(true);
        }
    }

    private void FixedUpdate()
    {
        if (hasAuthority)
        {
            Ray mouseRay = playerCam.ScreenPointToRay(GetComponent<Rifle>().cursorPosition);
            Vector3 pos = transform.position;
            //pos.y += 1;
            Plane p = new Plane(Vector3.up, pos);
            if (p.Raycast(mouseRay, out float hitDist))
            {
                Vector3 hitPoint = mouseRay.GetPoint(hitDist);
                target.LookAt(hitPoint);
                target.rotation = Quaternion.Euler(new Vector3(0, target.rotation.eulerAngles.y, 0));
            }
        }
    }
}
