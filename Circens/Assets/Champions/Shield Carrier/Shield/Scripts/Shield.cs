using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shield : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [ColorUsage(true, true)]
    public Color dyingColor;
    public MeshRenderer shieldMeshRenderer;
    public GameObject fracturedShieldPrefab;
    public Transform spawnPoint;

    // PRIVATE VARIABLES
    private GameObject fracturedShield;
    private float crackCounter;



    // ****** PUBLIC METHODS ******

    public void StartDestroyShield()
    {
        StartCoroutine(DestroyShield());
    }



    // ****** HELPER METHODS ******

    private IEnumerator DestroyShield()
    {
        /**
        iTween.ColorTo(transform.GetChild(3).gameObject, dyingColor, 1.2f);

        crackCounter = shieldMeshRenderer.material.GetFloat("CracksAmount_");
        float counter = shieldMeshRenderer.material.GetFloat("CracksAmount_");

        while (counter < 1)
        {
            counter += 0.05f;
            shieldMeshRenderer.material.SetFloat("CracksAmount_", counter);
            yield return new WaitForSeconds(0.05f);
        }
        **/

        yield return new WaitForSeconds(0.2f);

        fracturedShield = FirstGearGames.FlexSceneManager.SceneSpawner.Instantiate(gameObject.scene.handle, fracturedShieldPrefab, spawnPoint.position, spawnPoint.rotation);

        //shieldMeshRenderer.material.SetFloat("CracksAmount_", crackCounter);

        gameObject.transform.root.GetComponent<SoundManager>().PlaySoundForMe("Shield_Break", gameObject.transform.root.GetComponent<ShieldScript>().shieldVFX.transform.position);

        if (isClient)
        {
            gameObject.transform.root.GetComponent<ShieldScript>().DestroyShieldChilds();
        }

        this.gameObject.SetActive(false);
    }
}
