using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WallScript : MonoBehaviour
{
    public enum WallType
    {
        HORIZONTAL,
        VERTICAL,
        PILLAR,
        RING
    }

    public WallType wallTpye;
}
