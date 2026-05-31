using System;
using UnityEngine;
[System.Serializable]
public struct Vector3Serializable
{
    public float x, y, z;

    public Vector3Serializable(Vector3 vector)
    {
        x = vector.x;
        y = vector.y;
        z = vector.z;
    }

    public Vector3 ToVector3()
    {
        return new Vector3(x, y, z);
    }

    public static explicit operator Vector3Serializable(Vector3 vector)
    {
        return new Vector3Serializable(vector);
    }

}
