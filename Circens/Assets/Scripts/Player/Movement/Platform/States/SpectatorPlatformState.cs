using UnityEngine;

namespace FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms
{

    /// <summary>
    /// State of the motor sent from the server.
    /// </summary>
    public struct SpectatorPlatformState
    {
        public Vector3 Position;
        public bool MovingUp;
    }


}