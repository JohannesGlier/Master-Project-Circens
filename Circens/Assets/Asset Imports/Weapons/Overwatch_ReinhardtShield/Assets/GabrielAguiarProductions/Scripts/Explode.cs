using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Explode : MonoBehaviour
{
    public float minForce;
    public float maxForce;
    public float radius;
    public float colliderDuration;
    public float lifetime;

    void Start()
    {
        StartCoroutine(ExplosionForce());
    }

    IEnumerator ExplosionForce()
    {
        foreach (Transform t in transform)
        {
            var rb = t.GetComponent<Rigidbody>();

            if (rb != null)
                rb.AddExplosionForce(Random.Range(minForce, maxForce), transform.position, radius);
        }

        yield return new WaitForSecondsRealtime(colliderDuration);

        foreach (Transform t in transform)
        {
            var rb = t.GetComponent<MeshCollider>();

            if (rb != null)
                rb.enabled = false;
        }

        yield return new WaitForSecondsRealtime(lifetime);

        Destroy(this.gameObject);
    }
}
