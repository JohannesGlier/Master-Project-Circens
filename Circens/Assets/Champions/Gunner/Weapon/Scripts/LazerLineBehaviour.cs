using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;


public class LazerLineBehaviour : NetworkBehaviour
{
    // INSPECTOR VARIABLES
    [Header("Line Positions")]
    [SyncVar(hook = "SetPosition1")] public Vector3 pos1;
    [SyncVar(hook = "SetPosition2")] public Vector3 pos2;
    [SyncVar(hook = "SetPosition3")] public Vector3 pos3;

    [Header("Team Materials")]
    public Material matBlue;
    public Material matRed;



    // ***** PUBLIC METHODS *****

    [Server]
    public void SetPositions(int index, Vector3 position)
    {
        this.GetComponent<LineRenderer>().SetPosition(index, position);
        RpcSetPosition(index, position);
    }

    [Server]
    public void SetPositionCount(int count)
    {
        this.GetComponent<LineRenderer>().positionCount = count;
        RpcSetPositionCount(count);
    }

    [Server]
    public void SetSize(float thickness)
    {
        this.GetComponent<LineRenderer>().startWidth = thickness;
        this.GetComponent<LineRenderer>().endWidth = thickness;
        RpcSetSize(thickness);
    }

    public void SetLazerColor(string tag)
    {
        RpcSetLazerColor(tag);
    }

    public void DeleteLazerLine(float duration)
    {
        StartCoroutine(DeleteLine(duration));
    }



    // ***** UNITY METHODS *****

    private void Start()
    {
        //SetPosition1(pos1, pos1);
        //SetPosition2(pos2, pos2);
        //SetPosition3(pos3, pos3);   
    }



    // ***** PRIVATE CLIENT RPC METHODS *****

    [ClientRpc]
    private void RpcSetPosition(int index, Vector3 position)
    {
        this.GetComponent<LineRenderer>().SetPosition(index, position);
    }

    [ClientRpc]
    private void RpcSetPositionCount(int count)
    {
        this.GetComponent<LineRenderer>().positionCount = count;
    }

    [ClientRpc]
    private void RpcSetSize(float thickness)
    {
        this.GetComponent<LineRenderer>().startWidth = thickness;
        this.GetComponent<LineRenderer>().endWidth = thickness;
    }

    [ClientRpc]
    private void RpcSetLazerColor(string tag)
    {
        if (tag == "Player_Blue")
            GetComponent<LineRenderer>().material = matBlue;
        else
            GetComponent<LineRenderer>().material = matRed;
    }

    [ClientRpc]
    private void RpcFadeLazerLine(float alpha)
    {
        GetComponent<LineRenderer>().material.SetColor("_BaseColor", new Color(0.3f, 0.3f, 0.3f, alpha));
    }



    // ***** HELPER METHODS *****

    private IEnumerator DeleteLine(float duration)
    {
        float fadeSpeed = duration;
        float timeElapsed = 0f;
        float alpha = 0.8f;

        while (timeElapsed < fadeSpeed)
        {
            alpha = Mathf.Lerp(0.8f, 0f, timeElapsed / fadeSpeed);
            RpcFadeLazerLine(alpha);
            timeElapsed += Time.deltaTime;
            yield return null;
        }

        NetworkServer.Destroy(this.gameObject);
    }



    // ***** SYNC VAR 'HOOK' METHODS *****

    public void SetPosition1(Vector3 oldPos, Vector3 Position)
    {
        this.GetComponent<LineRenderer>().SetPosition(0, Position);
    }

    public void SetPosition2(Vector3 oldPos, Vector3 Position)
    {
        this.GetComponent<LineRenderer>().SetPosition(1, Position);
    }

    public void SetPosition3(Vector3 oldPos, Vector3 Position)
    {
        this.GetComponent<LineRenderer>().SetPosition(2, Position);
    }
}
