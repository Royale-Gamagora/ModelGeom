using System.Collections.Generic;

using UnityEngine;

public class VoxelSphere : MonoBehaviour
{
    public List<SphereData> _spheres = new();
    [SerializeField, Min(0.1f)] private float _voxelSize = 0.5f;
    [SerializeField] private EBlendOperator _operator = EBlendOperator.Union;

    public enum EBlendOperator { Union, Intersection }

    void Start()
    {
        this.Generate();
    }

    private Bounds CalculateGlobalBounds()
    {
        if (this._spheres.Count == 0)
        {
            return new Bounds(Vector3.zero, Vector3.zero);
        }

        // Create box for each spheres
        Bounds globalBounds = new(this._spheres[0].Center, Vector3.one * (this._spheres[0].Radius * 2f));

        for (int i = 1; i < this._spheres.Count; i++)
        {
            Vector3 minPoint = this._spheres[i].Center - Vector3.one * this._spheres[i].Radius;
            Vector3 maxPoint = this._spheres[i].Center + Vector3.one * this._spheres[i].Radius;
            globalBounds.Encapsulate(minPoint);
            globalBounds.Encapsulate(maxPoint);
        }

        return globalBounds;
    }

    private void Generate()
    {
        if (this._spheres.Count == 0)
        {
            return;
        }

        // Global bounds
        Bounds bounds = this.CalculateGlobalBounds();

        // Number of cubes for each axis (based on size)
        int countX = Mathf.CeilToInt(bounds.size.x / this._voxelSize);
        int countY = Mathf.CeilToInt(bounds.size.y / this._voxelSize);
        int countZ = Mathf.CeilToInt(bounds.size.z / this._voxelSize);

        // Start back bottom left
        Vector3 startPosition = bounds.min;

        // Create all the spheres within the box
        for (int x = 0; x < countX; x++)
        {
            for (int y = 0; y < countY; y++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    Vector3 voxelCenter = startPosition + new Vector3(
                        (x + 0.5f) * this._voxelSize,
                        (y + 0.5f) * this._voxelSize,
                        (z + 0.5f) * this._voxelSize
                    );

                    if (this.IsVoxelInside(voxelCenter))
                    {
                        this.CreateVoxel(voxelCenter, this._voxelSize);
                    }
                }
            }
        }
    }

    private bool IsVoxelInside(Vector3 voxelCenter)
    {
        switch (this._operator)
        {
            // Union operator
            case EBlendOperator.Union:
                {
                    foreach (SphereData sphere in this._spheres)
                    {
                        if (Vector3.Distance(voxelCenter, sphere.Center) <= sphere.Radius)
                        {
                            return true;
                        }
                    }
                    return false;
                }

            // Intersection operator
            case EBlendOperator.Intersection:
                {
                    foreach (SphereData sphere in this._spheres)
                    {
                        if (Vector3.Distance(voxelCenter, sphere.Center) > sphere.Radius)
                        {
                            return false;
                        }
                    }
                    return true;
                }
            default:
                {
                    return false;
                }
        }
    }

    private void CreateVoxel(Vector3 localPosition, float size)
    {
        // Create cube
        GameObject voxel = GameObject.CreatePrimitive(PrimitiveType.Cube);

        // Set cube as children
        voxel.transform.SetParent(this.transform);
        voxel.transform.localPosition = localPosition;
        voxel.transform.localScale = Vector3.one * size;

        // Remove collider
        Object.Destroy(voxel.GetComponent<Collider>());
    }

    void OnDrawGizmos()
    {
        if (this._spheres.Count == 0)
        {
            return;
        }

        // Draw spheres
        Gizmos.color = Color.cyan;
        foreach (SphereData sphere in this._spheres)
        {
            Gizmos.DrawWireSphere(transform.position + sphere.Center, sphere.Radius);
        }
    }
}

