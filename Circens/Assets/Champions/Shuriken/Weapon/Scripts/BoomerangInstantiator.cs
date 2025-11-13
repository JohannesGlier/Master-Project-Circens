using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoomerangInstantiator : MonoBehaviour
{ 
    [SerializeField]
    private Boomerang boomerangScript;

    public void SpawnBoomerang()
    {
        boomerangScript.SpawnBoomerang();
    }

    public void DeactivateBoomerang()
    {
        this.gameObject.SetActive(false);
    }

}
