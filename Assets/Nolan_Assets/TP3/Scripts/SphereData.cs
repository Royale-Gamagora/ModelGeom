using System;
using UnityEngine;

[Serializable]
public struct SphereData
{
        public Vector3 Center;
        public float Radius;

        public SphereData(Vector3 center, float radius)
        {
            this.Center = center;
            this.Radius = radius;
        }    
}
