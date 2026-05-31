using System;
using UnityEngine;
[System.Serializable]
public struct QuaternionSerializable
{
    public float x, y, z, w;

    public QuaternionSerializable(Quaternion quaternion)
    {
        x = quaternion.x;
        y = quaternion.y;
        z = quaternion.z;
        w = quaternion.w;
    }

    public Quaternion ToQuaternion()
    {
        return new Quaternion(x, y, z, w);
    }

    public static explicit operator QuaternionSerializable(Quaternion quaternion)
    {
        return new QuaternionSerializable(quaternion);
    }

}
