using UnityEngine;
using Mirror;

public class Aiming : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("References")]
    [SerializeField]
    private Camera playerCam;
    [SerializeField]
    private Transform target;
    [SerializeField]
    private AudioListener audioListener;

    [Header("Gunner Champion?")]
    [SerializeField]
    private bool rifle;

    // PRIVATE VARIABLES
    private GunnerCursorUI cursorUI;



    // ***** UNITY METHODS *****

    private void Start()
    {
        if (hasAuthority)
        {
            if (rifle)
                cursorUI = GetComponent<GunnerCursorUI>();

            GameObject sceneCam = GameObject.FindGameObjectWithTag("SceneCamera");

            if (sceneCam != null)
                sceneCam.SetActive(false);

            playerCam.gameObject.SetActive(true);
            audioListener.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        if (hasAuthority && !GameMenu.Instance.gameMenuOpen)
        {
            float mouseSensitivity = SettingsManager.Instance.controlsSettingsData.mouseSensitivity;

            Ray mouseRay;
            if (rifle)
                mouseRay = playerCam.ScreenPointToRay(cursorUI.GetCursorPosition());
            else
                mouseRay = playerCam.ScreenPointToRay(Input.mousePosition * mouseSensitivity);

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
