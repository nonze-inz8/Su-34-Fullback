using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Su34;

public class Su34Debris : MonoBehaviour
{
	private class Piece
	{
		public readonly List<Material> mats = new List<Material>();

		public readonly List<List<int>> tris = new List<List<int>>();

		public readonly List<Vector3> v = new List<Vector3>();

		public readonly List<Vector3> n = new List<Vector3>();

		public readonly List<Vector2> uv = new List<Vector2>();

		public Bounds b;

		public bool any;

		public MaterialPropertyBlock mpb;

		public int Sub(Material m)
		{
			int num = mats.IndexOf(m);
			if (num < 0)
			{
				mats.Add(m);
				tris.Add(new List<int>());
				num = mats.Count - 1;
			}
			return num;
		}
	}

	public Aircraft aircraft;

	public UnitPart[] parts;

	public Transform[] chunks;

	public int[] chunkPart;

	public bool[] core;

	public Vector3[] sizes;

	public bool enabledDebris = true;

	private bool[] done;

	private float next;

	private float deadSince = -1f;

	private const float CELL = 0.8f;

	private const float LIFE = 30f;

	private const int MAX_PIECES = 60;

	private void Update()
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Expected Obj, but got Unknown
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Expected Obj, but got Unknown
		if (!enabledDebris || parts == null || chunks == null || Time.time < next)
		{
			return;
		}
		next = Time.time + 0.1f;
		if (done == null)
		{
			done = new bool[parts.Length];
		}
		bool flag = (Object)aircraft == (Object)null || ((Unit)aircraft).disabled;
		if (flag && deadSince < 0f)
		{
			deadSince = Time.time;
		}
		for (int i = 0; i < parts.Length; i++)
		{
			if (done[i] || (Object)parts[i] == (Object)null)
			{
				continue;
			}
			UnitPart val = parts[i];
			if (val.IsDetached() || (flag && (Object)aircraft != (Object)null && !aircraft.IsLanded() && (val.hitPoints < 60f || (Time.time - deadSince > 0.6f && ((Unit)aircraft).speed > 15f && val.hitPoints < 90f))))
			{
				done[i] = true;
				try
				{
					Burst(i);
				}
				catch (Exception ex)
				{
					Su34Plugin.Log.LogWarning((object)("Su-34 debris: " + ex.Message));
				}
			}
		}
	}

	private void Burst(int p)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Expected Obj, but got Unknown
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Expected Obj, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e4: Expected Obj, but got Unknown
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Expected Obj, but got Unknown
		//IL_08f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0903: Expected Obj, but got Unknown
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Expected Obj, but got Unknown
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Expected Obj, but got Unknown
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Expected Obj, but got Unknown
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_089d: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ac: Expected Obj, but got Unknown
		//IL_04ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c6: Expected Obj, but got Unknown
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Expected Obj, but got Unknown
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_051c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_062e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0633: Unknown result type (might be due to invalid IL or missing references)
		//IL_0647: Expected Obj, but got Unknown
		//IL_0654: Unknown result type (might be due to invalid IL or missing references)
		//IL_0656: Unknown result type (might be due to invalid IL or missing references)
		//IL_0665: Unknown result type (might be due to invalid IL or missing references)
		//IL_0674: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0741: Unknown result type (might be due to invalid IL or missing references)
		//IL_0746: Unknown result type (might be due to invalid IL or missing references)
		//IL_0748: Unknown result type (might be due to invalid IL or missing references)
		//IL_074a: Unknown result type (might be due to invalid IL or missing references)
		//IL_074b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0750: Unknown result type (might be due to invalid IL or missing references)
		//IL_0754: Unknown result type (might be due to invalid IL or missing references)
		//IL_0759: Unknown result type (might be due to invalid IL or missing references)
		//IL_075e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0769: Expected Obj, but got Unknown
		//IL_0773: Unknown result type (might be due to invalid IL or missing references)
		//IL_0775: Unknown result type (might be due to invalid IL or missing references)
		//IL_076b: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0794: Unknown result type (might be due to invalid IL or missing references)
		//IL_0799: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_07de: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0801: Unknown result type (might be due to invalid IL or missing references)
		//IL_080b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0810: Unknown result type (might be due to invalid IL or missing references)
		//IL_081a: Unknown result type (might be due to invalid IL or missing references)
		//IL_081f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0850: Unknown result type (might be due to invalid IL or missing references)
		//IL_0862: Expected Obj, but got Unknown
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_036e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_0316: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		//IL_0322: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03da: Unknown result type (might be due to invalid IL or missing references)
		//IL_03df: Unknown result type (might be due to invalid IL or missing references)
		UnitPart val = parts[p];
		Rigidbody val2;
		if ((Object)val.rb != (Object)null)
		{
			val2 = val.rb;
		}
		else
		{
			val2 = (((Object)aircraft != (Object)null) ? ((Unit)aircraft).rb : null);
		}
		Vector3 position = ((Component)val).transform.position;
		Transform val3 = null;
		try
		{
			val3 = Datum.origin;
		}
		catch
		{
		}
		Random rnd = new Random(((Object)val).GetInstanceID() ^ (int)(Time.time * 1000f));
		HashSet<Renderer> gone = new HashSet<Renderer>();
		int num = 0;
		for (int i = 0; i < chunks.Length; i++)
		{
			if (chunkPart[i] != p || core[i] || (Object)chunks[i] == (Object)null)
			{
				continue;
			}
			Transform val4 = chunks[i];
			Dictionary<Vector3Int, Piece> dictionary = new Dictionary<Vector3Int, Piece>();
			Matrix4x4 worldToLocalMatrix = val4.worldToLocalMatrix;
			MeshFilter[] componentsInChildren = ((Component)val4).GetComponentsInChildren<MeshFilter>(true);
			MeshFilter[] array = componentsInChildren;
			Vector3 val13;
			foreach (MeshFilter val5 in array)
			{
				MeshRenderer component = ((Component)val5).GetComponent<MeshRenderer>();
				Mesh sharedMesh = val5.sharedMesh;
				if ((Object)component == (Object)null || (Object)sharedMesh == (Object)null || !sharedMesh.isReadable)
				{
					continue;
				}
				gone.Add((Renderer)component);
				Matrix4x4 val6 = worldToLocalMatrix * ((Component)val5).transform.localToWorldMatrix;
				Vector3[] vertices = sharedMesh.vertices;
				Vector3[] normals = sharedMesh.normals;
				Vector2[] uv = sharedMesh.uv;
				bool flag = normals != null && normals.Length == vertices.Length;
				bool flag2 = uv != null && uv.Length == vertices.Length;
				MaterialPropertyBlock val7 = new MaterialPropertyBlock();
				((Renderer)component).GetPropertyBlock(val7);
				Material[] sharedMaterials = ((Renderer)component).sharedMaterials;
				for (int k = 0; k < sharedMesh.subMeshCount; k++)
				{
					int[] triangles = sharedMesh.GetTriangles(k);
					Material m = sharedMaterials[Mathf.Min(k, sharedMaterials.Length - 1)];
					for (int l = 0; l + 2 < triangles.Length; l += 3)
					{
						Vector3 val8 = val6.MultiplyPoint3x4(vertices[triangles[l]]);
						Vector3 val9 = val6.MultiplyPoint3x4(vertices[triangles[l + 1]]);
						Vector3 val10 = val6.MultiplyPoint3x4(vertices[triangles[l + 2]]);
						Vector3 val11 = (val8 + val9 + val10) / 3f;
						Vector3Int key = new Vector3Int(Mathf.FloorToInt(val11.x / 0.8f), Mathf.FloorToInt(val11.y / 0.8f), Mathf.FloorToInt(val11.z / 0.8f));
						if (!dictionary.TryGetValue(key, out var value))
						{
							Piece piece = new Piece
							{
								mpb = val7
							};
							Piece piece2 = piece;
							dictionary[key] = piece;
							value = piece2;
						}
						int index = value.Sub(m);
						for (int n = 0; n < 3; n++)
						{
							int num2 = triangles[l + n];
							Vector3 val12 = n switch
							{
								1 => val9, 
								0 => val8, 
								_ => val10, 
							};
							value.tris[index].Add(value.v.Count);
							value.v.Add(val12);
							List<Vector3> n2 = value.n;
							Vector3 item;
							if (!flag)
							{
								item = Vector3.up;
							}
							else
							{
								val13 = val6.MultiplyVector(normals[num2]);
								item = val13.normalized;
							}
							n2.Add(item);
							value.uv.Add(flag2 ? uv[num2] : Vector2.zero);
							if (!value.any)
							{
								value.b = new Bounds(val12, Vector3.zero);
								value.any = true;
							}
							else
							{
								value.b.Encapsulate(val12);
							}
						}
					}
				}
			}
			foreach (Piece value2 in dictionary.Values)
			{
				if (value2.any && value2.v.Count >= 3 && num < 60)
				{
					Vector3 center = value2.b.center;
					Mesh val14 = new Mesh
					{
						name = "su34_debris"
					};
					if (value2.v.Count > 65000)
					{
						val14.indexFormat = (IndexFormat)1;
					}
					Vector3[] array2 = new Vector3[value2.v.Count];
					for (int num3 = 0; num3 < array2.Length; num3++)
					{
						array2[num3] = value2.v[num3] - center;
					}
					val14.vertices = array2;
					val14.normals = value2.n.ToArray();
					val14.uv = value2.uv.ToArray();
					val14.uv2 = val14.uv;
					Color32[] array3 = new Color32[array2.Length];
					for (int num4 = 0; num4 < array3.Length; num4++)
					{
						array3[num4] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
					}
					val14.colors32 = array3;
					val14.subMeshCount = value2.mats.Count;
					for (int num5 = 0; num5 < value2.mats.Count; num5++)
					{
						val14.SetTriangles(value2.tris[num5], num5, false);
					}
					val14.RecalculateBounds();
					val14.RecalculateTangents();
					GameObject val15 = new GameObject("Su34_debris")
					{
						layer = ((Component)val).gameObject.layer
					};
					Transform transform = val15.transform;
					transform.position = val4.TransformPoint(center);
					transform.rotation = val4.rotation;
					transform.localScale = val4.lossyScale;
					transform.SetParent(val3, true);
					val15.AddComponent<MeshFilter>().sharedMesh = val14;
					MeshRenderer val16 = val15.AddComponent<MeshRenderer>();
					((Renderer)val16).sharedMaterials = value2.mats.ToArray();
					((Renderer)val16).SetPropertyBlock(value2.mpb);
					Rigidbody val17 = val15.AddComponent<Rigidbody>();
					Vector3 val18 = Vector3.Scale(value2.b.size, transform.lossyScale);
					val17.mass = Mathf.Clamp(val18.x * val18.y * val18.z * 90f, 6f, 120f);
					val17.drag = 0.08f;
					val17.angularDrag = 0.05f;
					val17.interpolation = (RigidbodyInterpolation)1;
					Vector3 position2 = transform.position;
					val13 = position2 - position;
					Vector3 normalized = val13.normalized;
					val17.linearVelocity = (((Object)val2 != (Object)null) ? val2.GetPointVelocity(position2) : Vector3.zero) + normalized * (3f + (float)rnd.NextDouble() * 7f) + new Vector3(R(), R(), R()) * 3f;
					val17.angularVelocity = new Vector3(R(), R(), R()) * 6f;
					val15.AddComponent<BoxCollider>().size = Vector3.Max(value2.b.size * 0.8f, Vector3.one * 0.05f);
					float num6 = 30f + (float)rnd.NextDouble() * 10f;
					Object.Destroy((Object)(object)val15, num6);
					Object.Destroy((Object)val14, num6 + 0.5f);
					num++;
				}
			}
			((Component)val4).gameObject.SetActive(false);
			Object.Destroy((Object)((Component)val4).gameObject, 0.1f);
			chunks[i] = null;
		}
		LODGroup val19 = (((Object)aircraft != (Object)null) ? ((Component)aircraft).GetComponent<LODGroup>() : null);
		if (!((Object)val19 != (Object)null) || gone.Count <= 0)
		{
			return;
		}
		LOD[] lODs = val19.GetLODs();
		for (int num7 = 0; num7 < lODs.Length; num7++)
		{
			lODs[num7].renderers = lODs[num7].renderers.Where((Renderer r) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Expected Obj, but got Unknown
				return (Object)r != (Object)null && !gone.Contains(r);
			}).ToArray();
		}
		val19.SetLODs(lODs);
		float R()
		{
			return (float)(rnd.NextDouble() * 2.0 - 1.0);
		}
	}
}
