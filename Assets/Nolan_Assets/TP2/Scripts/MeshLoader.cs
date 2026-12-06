using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class MeshLoader : MonoBehaviour
{
    [SerializeField] private string _fileName;
    [SerializeField] private int _facesToRemove;
    [SerializeField] private string _exportFileName;
    private MeshData _meshData;

    void Start()
    {
        string fullPath = Path.Combine(Application.streamingAssetsPath, this._fileName);

        if (!File.Exists(fullPath))
        {
            Debug.LogError($"File doesn't exist : {fullPath}");
            return;
        }

        this._meshData = MeshLoader.LoadMesh(fullPath);
        this.CenterMesh();
        this.NormalizeMesh();

        if (this._facesToRemove > 0)
        {
            this.RemoveFaces(this._facesToRemove);
        }

        if (this._exportFileName != "")
        {
            string exportPath = Path.Combine(Application.streamingAssetsPath, this._exportFileName);
            MeshLoader.ExportMesh(exportPath, this._meshData);
        }

        this.ComputeNormals();
        this.ApplyMesh();
    }

    private static MeshData LoadMesh(string path)
    {
        string[] lines = File.ReadAllLines(path);

        // Extension line
        int currentLine = 0;
        if (lines[currentLine].Trim() != "OFF")
        {
            Debug.LogError($"File isn't mesh : {path}");
            return null;
        }

        // Number of vertices, faces and edges line
        currentLine++;
        string[] counts = lines[currentLine].Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
        MeshData data = new()
        {
            VertexCount = int.Parse(counts[0]),
            FaceCount = int.Parse(counts[1]),
            EdgeCount = int.Parse(counts[2])
        };

        // All vertices
        currentLine++;
        data.Vertices = new Vector3[data.VertexCount];

        for (int i = 0; i < data.VertexCount; i++)
        {
            string[] coords = lines[currentLine].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            float x = float.Parse(coords[0], CultureInfo.InvariantCulture);
            float y = float.Parse(coords[1], CultureInfo.InvariantCulture);
            float z = float.Parse(coords[2], CultureInfo.InvariantCulture);
            data.Vertices[i] = new Vector3(x, y, z);
            currentLine++;
        }

        // All faces
        data.Triangles = new int[data.FaceCount * 3];
        for (int i = 0; i < data.FaceCount; i++)
        {
            string[] face = lines[currentLine].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            int vertices = int.Parse(face[0]);
            if (vertices != 3)
            {
                Debug.LogWarning($"Face hasn't 3 vertices.");
                currentLine++;
                continue;
            }

            data.Triangles[i * 3] = int.Parse(face[1]);
            data.Triangles[i * 3 + 1] = int.Parse(face[2]);
            data.Triangles[i * 3 + 2] = int.Parse(face[3]);
            currentLine++;
        }

        return data;
    }

    private static void ExportMesh(string path, MeshData data)
    {
        using (StreamWriter writer = new(path))
        {
            // Extension line
            writer.WriteLine("OFF");

            // Number of vertices, faces and edges line
            writer.WriteLine($"{data.VertexCount} {data.FaceCount} 0");

            // All vertices
            for (int i = 0; i < data.VertexCount; i++)
            {
                Vector3 vertex = data.Vertices[i];
                string x = vertex.x.ToString(CultureInfo.InvariantCulture);
                string y = vertex.y.ToString(CultureInfo.InvariantCulture);
                string z = vertex.z.ToString(CultureInfo.InvariantCulture);
                writer.WriteLine($"{x} {y} {z}");
            }

            // All faces
            for (int i = 0; i < data.FaceCount; i++)
            {
                int indexA = data.Triangles[i * 3];
                int indexB = data.Triangles[i * 3 + 1];
                int indexC = data.Triangles[i * 3 + 2];
                writer.WriteLine($"3 {indexA} {indexB} {indexC}");
            }
        }
    }

    private static Vector3 ExtractCenter(MeshData data)
    {
        Vector3 sum = Vector3.zero;

        // Sum from all vertices
        for (int i = 0; i < data.VertexCount; i++)
        {
            sum += data.Vertices[i];
        }

        return sum / data.VertexCount;
    }

    private static float ExtractBiggestCoordinate(MeshData data)
    {
        float maxCoordinate = 0f;

        // Check all vertices
        for (int i = 0; i < data.VertexCount; i++)
        {
            Vector3 vertex = data.Vertices[i];

            float x = Mathf.Abs(vertex.x);
            float y = Mathf.Abs(vertex.y);
            float z = Mathf.Abs(vertex.z);

            float vertexMax = Mathf.Max(x, Mathf.Max(y, z));

            if (vertexMax > maxCoordinate)
            {
                maxCoordinate = vertexMax;
            }
        }

        return maxCoordinate;
    }

    private void CenterMesh()
    {
        Vector3 center = MeshLoader.ExtractCenter(this._meshData);

        for (int i = 0; i < this._meshData.VertexCount; i++)
        {
            this._meshData.Vertices[i] -= center;
        }
    }

    private void NormalizeMesh()
    {
        float maxCoordinate = MeshLoader.ExtractBiggestCoordinate(this._meshData);
        for (int i = 0; i < this._meshData.VertexCount; i++)
        {
            this._meshData.Vertices[i] /= maxCoordinate;
        }
    }

    private void ComputeNormals()
    {
        this._meshData.Normals = new Vector3[this._meshData.VertexCount];

        // For each face
        for (int i = 0; i < this._meshData.FaceCount; i++)
        {
            // Vertices
            int indexA = this._meshData.Triangles[i * 3];
            int indexB = this._meshData.Triangles[i * 3 + 1];
            int indexC = this._meshData.Triangles[i * 3 + 2];

            Vector3 vertexA = this._meshData.Vertices[indexA];
            Vector3 vertexB = this._meshData.Vertices[indexB];
            Vector3 vertexC = this._meshData.Vertices[indexC];

            // Face edges
            Vector3 u = vertexB - vertexA;
            Vector3 v = vertexC - vertexA;

            // Normal
            Vector3 faceNormal = Vector3.Cross(u, v).normalized;
            this._meshData.Normals[indexA] += faceNormal;
            this._meshData.Normals[indexB] += faceNormal;
            this._meshData.Normals[indexC] += faceNormal;
        }

        // Normalise vertices
        for (int i = 0; i < this._meshData.VertexCount; i++)
        {
            this._meshData.Normals[i] = this._meshData.Normals[i].normalized;
        }
    }

    private void RemoveFaces(int count)
    {
        int facesToRemove = Mathf.Clamp(count, 0, this._meshData.FaceCount);
        int newFaceCount = this._meshData.FaceCount - facesToRemove;

        List<Vector3> newVertices = new();
        int[] newTriangles = new int[newFaceCount * 3];

        Dictionary<int, int> oldToNewIndex = new();

        // Faces to keep
        for (int i = 0; i < newFaceCount * 3; i++)
        {
            int oldIndex = this._meshData.Triangles[i];

            if (!oldToNewIndex.TryGetValue(oldIndex, out int newIndex))
            {
                newIndex = newVertices.Count;
                newVertices.Add(this._meshData.Vertices[oldIndex]);
                oldToNewIndex[oldIndex] = newIndex;
            }

            newTriangles[i] = newIndex;
        }

        // Update mesh data
        this._meshData.Vertices = newVertices.ToArray();
        this._meshData.Triangles = newTriangles;
        this._meshData.VertexCount = newVertices.Count;
        this._meshData.FaceCount = newFaceCount;
        this._meshData.EdgeCount = 0;
    }

    private void ApplyMesh()
    {
        Mesh mesh = new()
        {
            vertices = this._meshData.Vertices,
            triangles = this._meshData.Triangles,
            normals = this._meshData.Normals
        };

        // mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        this.GetComponent<MeshFilter>().mesh = mesh;
    }
}
