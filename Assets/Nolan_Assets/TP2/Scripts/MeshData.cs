using UnityEngine;

public class MeshData
{
    public int VertexCount { get; set; }
    public int FaceCount { get; set; }
    public int EdgeCount { get; set; }
    public Vector3[] Vertices { get; set; }
    public int[] Triangles { get; set; }
    public Vector3[] Normals;
}
