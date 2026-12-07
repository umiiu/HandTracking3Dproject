using System.Collections.Generic;
using HandTrackingProject.Processing;
using UnityEngine;

namespace HandTrackingProject.Visuals
{
  // "Boc da" len bo xuong ban tay: tu dung mesh (ong tron cho ngon tay + khoi cho long ban tay)
  // bam theo 21 diem da lam muot cua LandmarkProcessor. Khong can model 3D ben ngoai.
  [DefaultExecutionOrder(200)]
  public class HandSkinView : MonoBehaviour
  {
    [Header("Hinh dang (ti le theo chieu dai long ban tay: co tay -> khop giua)")]
    [Tooltip("Ban kinh ngon tay o goc ngon. Tang = ngon map hon.")]
    [SerializeField] private float _fingerRadius = 0.10f;
    [Tooltip("Dau ngon nho di bao nhieu so voi goc ngon (1 = khong nho).")]
    [SerializeField, Range(0.4f, 1f)] private float _tipRadiusScale = 0.75f;
    [Tooltip("Do day cua nua long ban tay (tu mat giua ra moi mat).")]
    [SerializeField] private float _palmHalfThickness = 0.12f;
    [Tooltip("Do rong co tay so voi do rong long ban tay (tu goc ngon tro den goc ngon ut).")]
    [SerializeField, Range(0.5f, 1.2f)] private float _wristWidth = 0.9f;
    [Tooltip("So canh cua ong ngon tay. Cao = tron hon nhung nang hon. Chi doi duoc truoc khi bam Play.")]
    [SerializeField, Range(6, 16)] private int _sides = 10;

    [Header("Hien thi")]
    [Tooltip("Keo mot Material URP (vd DebugMat) vao day, neu khong ban build se bi mau hong.")]
    [SerializeField] private Material _material;
    [SerializeField] private Color _skinColor = new Color(0.93f, 0.74f, 0.62f);
    [Tooltip("Bat neu thay ban tay bi thieu mat hoac 'trong suot' (ve ca mat sau cua mesh).")]
    [SerializeField] private bool _doubleSided = false;

    private const int HandCount = 2;
    private const int RingsPerFinger = 5;   // 4 khop + 1 vong "mu" o dau ngon
    private const int PalmEdgeCount = 7;    // so dinh chu vi long ban tay
    private const float PalmBulge = 1.15f;  // tam long ban tay phong len mot chut cho mem

    // 4 khop cua tung ngon: cai, tro, giua, ap ut, ut (chuan MediaPipe)
    private static readonly int[][] Chains =
    {
      new[] { 1, 2, 3, 4 },
      new[] { 5, 6, 7, 8 },
      new[] { 9, 10, 11, 12 },
      new[] { 13, 14, 15, 16 },
      new[] { 17, 18, 19, 20 }
    };

    // He so be ngang tung ngon (cai to hon, ut nho hon)
    private static readonly float[] FingerWidth = { 1.15f, 1.0f, 1.05f, 0.97f, 0.85f };

    private LandmarkProcessor _processor;
    private readonly GameObject[] _roots = new GameObject[HandCount];
    private readonly Mesh[] _meshes = new Mesh[HandCount];
    private readonly Vector3[][] _vertices = new Vector3[HandCount][];
    private readonly Vector3[] _edge = new Vector3[PalmEdgeCount];
    private Material _materialInstance;
    private float[] _cos;
    private float[] _sin;
    private int _fingerVertexCount;
    private int _palmBase;
    private int _vertexCount;

    private void Awake()
    {
      _processor = GetComponent<LandmarkProcessor>();
      if (_processor == null)
      {
        Debug.LogError("HandSkinView needs LandmarkProcessor on the same GameObject.");
        enabled = false;
        return;
      }
      if (_material == null)
      {
        Debug.LogError("HandSkinView: Material is not assigned.");
        enabled = false;
        return;
      }

      // Bang sin/cos tinh san cho cac dinh tren vong tron
      _cos = new float[_sides];
      _sin = new float[_sides];
      for (var i = 0; i < _sides; i++)
      {
        var angle = 2f * Mathf.PI * i / _sides;
        _cos[i] = Mathf.Cos(angle);
        _sin[i] = Mathf.Sin(angle);
      }

      _fingerVertexCount = RingsPerFinger * _sides + 2;          // cac vong + 2 diem giua cua nap
      _palmBase = Chains.Length * _fingerVertexCount;
      _vertexCount = _palmBase + PalmEdgeCount * 2 + 2;          // mat tren + mat duoi + 2 tam

      var triangles = BuildTriangles();

      // Ban sao Material rieng de doi mau ma khong anh huong Material goc
      _materialInstance = new Material(_material) { color = _skinColor };
      if (_doubleSided && _materialInstance.HasProperty("_Cull")) _materialInstance.SetFloat("_Cull", 0f);

      for (var h = 0; h < HandCount; h++)
      {
        _vertices[h] = new Vector3[_vertexCount];
        var mesh = new Mesh { name = "HandSkin" + h };
        mesh.MarkDynamic();
        mesh.vertices = _vertices[h];
        mesh.triangles = triangles;
        _meshes[h] = mesh;

        var root = new GameObject(h == LandmarkProcessor.LeftIndex ? "LeftHandSkin" : "RightHandSkin");
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = _materialInstance;
        root.SetActive(false);
        _roots[h] = root;
      }
    }

    // Danh sach tam giac chi tinh MOT lan (cau truc khong doi, chi toa do dinh doi).
    // Thu tu dinh cua moi tam giac duoc chon sao cho mat ngoai huong ra ngoai.
    private int[] BuildTriangles()
    {
      var s = _sides;
      var tris = new List<int>(2048);

      for (var f = 0; f < Chains.Length; f++)
      {
        var b = f * _fingerVertexCount;
        var startCenter = b + RingsPerFinger * s;
        var tipCenter = startCenter + 1;

        // Ong noi cac vong ke nhau
        for (var k = 0; k < RingsPerFinger - 1; k++)
        {
          var a = b + k * s;
          var c = b + (k + 1) * s;
          for (var i = 0; i < s; i++)
          {
            var i2 = (i + 1) % s;
            tris.Add(a + i); tris.Add(a + i2); tris.Add(c + i);
            tris.Add(a + i2); tris.Add(c + i2); tris.Add(c + i);
          }
        }

        // Nap o goc ngon va nap bo tron o dau ngon
        var first = b;
        var last = b + (RingsPerFinger - 1) * s;
        for (var i = 0; i < s; i++)
        {
          var i2 = (i + 1) % s;
          tris.Add(first + i2); tris.Add(first + i); tris.Add(startCenter);
          tris.Add(last + i); tris.Add(last + i2); tris.Add(tipCenter);
        }
      }

      // Long ban tay: mat tren, mat duoi, thanh ben
      var topBase = _palmBase;
      var botBase = _palmBase + PalmEdgeCount;
      var topCenter = _palmBase + PalmEdgeCount * 2;
      var botCenter = topCenter + 1;
      for (var i = 0; i < PalmEdgeCount; i++)
      {
        var j = (i + 1) % PalmEdgeCount;
        tris.Add(topCenter); tris.Add(topBase + i); tris.Add(topBase + j);
        tris.Add(botCenter); tris.Add(botBase + j); tris.Add(botBase + i);
        tris.Add(topBase + i); tris.Add(botBase + i); tris.Add(topBase + j);
        tris.Add(topBase + j); tris.Add(botBase + i); tris.Add(botBase + j);
      }

      return tris.ToArray();
    }

    // LateUpdate chay sau Update, nen LandmarkProcessor da xu ly xong
    private void LateUpdate()
    {
      for (var h = 0; h < HandCount; h++)
      {
        var hand = _processor.GetHand(h);
        var shown = hand.IsTracked && UpdateMesh(h, hand.Positions);
        _roots[h].SetActive(shown);
      }
    }

    private bool UpdateMesh(int h, Vector3[] p)
    {
      var palmLength = Vector3.Distance(p[0], p[9]);
      var acrossVector = p[17] - p[5];
      var palmWidth = acrossVector.magnitude;
      var normal = Vector3.Cross(p[5] - p[0], p[17] - p[0]);
      if (palmLength < 0.0001f || palmWidth < 0.0001f || normal.sqrMagnitude < 1e-8f) return false;

      normal.Normalize();                          // phap tuyen long ban tay
      var across = acrossVector / palmWidth;       // huong ngang: tu ngon tro sang ngon ut

      var vertices = _vertices[h];
      var baseRadius = palmLength * _fingerRadius;
      for (var f = 0; f < Chains.Length; f++)
      {
        WriteFinger(vertices, f * _fingerVertexCount, Chains[f], p, baseRadius * FingerWidth[f], normal, across);
      }
      WritePalm(vertices, p, palmLength, palmWidth, normal, across);

      var mesh = _meshes[h];
      mesh.SetVertices(vertices);
      mesh.RecalculateNormals();
      mesh.RecalculateBounds();
      return true;
    }

    private void WriteFinger(Vector3[] v, int offset, int[] chain, Vector3[] p, float radius,
      Vector3 palmNormal, Vector3 across)
    {
      var startDir = Vector3.up;
      var tipDir = Vector3.up;
      var startRadius = radius;
      var tipRadius = radius;
      var last = chain.Length - 1;

      for (var k = 0; k <= last; k++)
      {
        // Huong ong tai khop: trung binh 2 doan ke nhau (dau/cuoi thi lay doan duy nhat)
        Vector3 dir;
        if (k == 0) dir = p[chain[1]] - p[chain[0]];
        else if (k == last) dir = p[chain[k]] - p[chain[k - 1]];
        else dir = p[chain[k + 1]] - p[chain[k - 1]];
        dir = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector3.up;

        var r = radius * Mathf.Lerp(1f, _tipRadiusScale, (float)k / last);
        WriteRing(v, offset + k * _sides, p[chain[k]], dir, r, palmNormal, across);

        if (k == 0) { startDir = dir; startRadius = r; }
        if (k == last) { tipDir = dir; tipRadius = r; }
      }

      // Vong "mu" nho hon o dau ngon + diem chop, tao hinh dau ngon bo tron
      var tip = p[chain[last]];
      WriteRing(v, offset + RingsPerFinger * 0 + (RingsPerFinger - 1) * _sides,
        tip + tipDir * (0.7f * tipRadius), tipDir, 0.7f * tipRadius, palmNormal, across);

      v[offset + RingsPerFinger * _sides] = p[chain[0]] - startDir * (0.5f * startRadius);   // tam nap goc ngon
      v[offset + RingsPerFinger * _sides + 1] = tip + tipDir * tipRadius;                    // chop dau ngon
    }

    // Mot vong tron vuong goc voi huong ong. Truc "len xuong" lay tu phap tuyen long ban tay
    // de cac vong cua mot ngon luon cung huong (ong khong bi xoan).
    private void WriteRing(Vector3[] v, int offset, Vector3 center, Vector3 dir, float radius,
      Vector3 palmNormal, Vector3 across)
    {
      var u = palmNormal - dir * Vector3.Dot(palmNormal, dir);
      if (u.sqrMagnitude < 1e-6f) u = across - dir * Vector3.Dot(across, dir);
      u.Normalize();
      var w = Vector3.Cross(dir, u);

      for (var i = 0; i < _sides; i++)
      {
        v[offset + i] = center + (u * _cos[i] + w * _sin[i]) * radius;
      }
    }

    private void WritePalm(Vector3[] v, Vector3[] p, float palmLength, float palmWidth,
      Vector3 normal, Vector3 across)
    {
      var half = normal * (palmLength * _palmHalfThickness);
      var halfWrist = across * (palmWidth * 0.5f * _wristWidth);

      // Chu vi theo thu tu: co tay (phia ngon cai), goc ngon cai, 4 goc ngon, co tay (phia ngon ut)
      _edge[0] = p[0] - halfWrist;
      _edge[1] = p[1];
      _edge[2] = p[5];
      _edge[3] = p[9];
      _edge[4] = p[13];
      _edge[5] = p[17];
      _edge[6] = p[0] + halfWrist;

      var topBase = _palmBase;
      var botBase = _palmBase + PalmEdgeCount;
      var sum = Vector3.zero;
      for (var i = 0; i < PalmEdgeCount; i++)
      {
        sum += _edge[i];
        v[topBase + i] = _edge[i] + half;
        v[botBase + i] = _edge[i] - half;
      }

      var center = sum / PalmEdgeCount;
      v[topBase + PalmEdgeCount * 2] = center + half * PalmBulge;
      v[topBase + PalmEdgeCount * 2 + 1] = center - half * PalmBulge;
    }

    private void OnDisable()
    {
      foreach (var root in _roots)
      {
        if (root != null) root.SetActive(false);
      }
    }

    private void OnDestroy()
    {
      foreach (var root in _roots)
      {
        if (root != null) Destroy(root);
      }
      foreach (var mesh in _meshes)
      {
        if (mesh != null) Destroy(mesh);
      }
      if (_materialInstance != null) Destroy(_materialInstance);
    }
  }
}