using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : NetworkBehaviour
{
    
    // ****** PLAY LOOP SOUNDS ******

    [Client]
    public void PlayLoopSoundForAll(string name, Vector3 position, uint playerID)
    {
        if (hasAuthority)
            AudioManager.Instance.PlayLoopSoundForMe(name, position, playerID);

        CmdPlayLoopSound(name, position, playerID);
    }

    [Command]
    public void CmdPlayLoopSound(string name, Vector3 position, uint playerID)
    {
        RpcPlayLoopSound(name, position, playerID);
    }

    [ClientRpc]
    public void RpcPlayLoopSound(string name, Vector3 position, uint playerID)
    {
        if (!hasAuthority)
            AudioManager.Instance.PlayLoopSound(name, position, playerID);
    }



    // ****** DELETE LOOP SOUNDS ******

    [Client]
    public void DeleteLoopSoundForAll(string name, uint playerID)
    {
        if (hasAuthority)
            AudioManager.Instance.DeleteLoopSound(name, playerID);

        CmdDeleteLoopSound(name, playerID);
    }

    [Command]
    public void CmdDeleteLoopSound(string name, uint playerID)
    {
        RpcDeleteLoopSound(name, playerID);
    }

    [ClientRpc]
    public void RpcDeleteLoopSound(string name, uint playerID)
    {
        if (!hasAuthority)
            AudioManager.Instance.DeleteLoopSound(name, playerID);
    }



    // ****** PLAY SOUNDS FOR CLIENT WITH OR WITHOUT AUTHORITY ******

    [Client]
    public void PlaySoundForMe(string name, Vector3 position)
    {
        if (!isServer)
            AudioManager.Instance.PlaySound(name, position);
    }

    [Client]
    public void PlaySoundForAuthorityMe(string name, Vector3 position)
    {
        if (!isServer && hasAuthority)
            AudioManager.Instance.PlaySoundForMe(name, position);
    }


    [Client]
    public void PlaySoundForMeWithoutPaning(string name, Vector3 position)
    {
        if (!isServer)
            AudioManager.Instance.PlaySoundForMe(name, position);
    }



    // ****** PLAY SOUNDS FOR ALL ******

    [Client]
    public void PlaySoundForAll(string name, Vector3 position)
    {
        if(hasAuthority)
            AudioManager.Instance.PlaySoundForMe(name, position);

        CmdPlaySound(name, position);
    } 

    [Command]
    public void CmdPlaySound(string name, Vector3 position)
    {
        RpcPlaySound(name, position);
    }

    [ClientRpc]
    public void RpcPlaySound(string name, Vector3 position)
    {
        if (!hasAuthority)
            AudioManager.Instance.PlaySound(name, position);
    }

    [ClientRpc]
    public void RpcPlaySoundForAllForDuration(string name, Vector3 position, float duration)
    {
        AudioManager.Instance.PlaySound(name, position, duration);
    }

    [ClientRpc]
    public void RpcPlaySoundForAll(string name, Vector3 position)
    {
        AudioManager.Instance.PlaySound(name, position);
    }

    [ClientRpc]
    public void RpcPlaySoundForAllWithoutPanning(string name, Vector3 position)
    {
        AudioManager.Instance.PlaySoundForMe(name, position);
    }



    // ****** GAME SOUNDS ONLY FOR ME (Victory, defeat, captured the flag, ...) ******

    [ClientRpc]
    public void RpcPlaySoundForMe(string name, Vector3 position)
    {
        if (hasAuthority)
            AudioManager.Instance.PlaySoundForMe(name, position);
    }
}
