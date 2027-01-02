using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;
using Object = UnityEngine.Object;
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
		if (!enabledDebris || parts == null || chunks == null || Time.time < next)
		{
			return;
		}
		next = Time.time + 0.1f;
		if (done == null)
		{
			done = new bool[parts.Length];
		}
		bool flag = (Object)(object)aircraft == (Object)null || ((Unit)aircraft).disabled;
		if (flag && deadSince < 0f)
		{
			deadSince = Time.time;
		}
		for (int i = 0; i < parts.Length; i++)
		{
			if (done[i] || (Object)(object)parts[i] == (Object)null)
			{
				continue;
			}
			UnitPart val = parts[i];
			if (val.IsDetached() || (flag && (Object)(object)aircraft != (Object)null && !aircraft.IsLanded() && (val.hitPoints < 60f || (Time.time - deadSince > 0.6f && ((Unit)aircraft).speed > 15f && val.hitPoints < 90f))))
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
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0421: Unknown result type (might be due to invalid IL or missing references)
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_0428: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Unknown result type (might be due to invalid IL or missing references)
		//IL_043a: Expected Obj, but got Unknown
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Expected Obj, but got Unknown
		//IL_047a: Unknown result type (might be due to invalid IL or missing references)
		//IL_047f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0481: Unknown result type (might be due to invalid IL or missing references)
		//IL_0486: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0503: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_0578: Unknown result type (might be due to invalid IL or missing references)
		//IL_057d: Unknown result type (might be due to invalid IL or missing references)
		//IL_058e: Unknown result type (might be due to invalid IL or missing references)
		//IL_059a: Unknown result type (might be due to invalid IL or missing references)
		//IL_059c: Unknown result type (might be due to invalid IL or missing references)
		//IL_05aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_060a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0611: Unknown result type (might be due to invalid IL or missing references)
		//IL_0616: Unknown result type (might be due to invalid IL or missing references)
		//IL_061b: Unknown result type (might be due to invalid IL or missing references)
		//IL_061e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0625: Unknown result type (might be due to invalid IL or missing references)
		//IL_062d: Unknown result type (might be due to invalid IL or missing references)
		//IL_066e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0673: Unknown result type (might be due to invalid IL or missing references)
		//IL_0675: Unknown result type (might be due to invalid IL or missing references)
		//IL_0677: Unknown result type (might be due to invalid IL or missing references)
		//IL_0678: Unknown result type (might be due to invalid IL or missing references)
		//IL_067d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0681: Unknown result type (might be due to invalid IL or missing references)
		//IL_0686: Unknown result type (might be due to invalid IL or missing references)
		//IL_069a: Unknown result type (might be due to invalid IL or missing references)
		//IL_069c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0692: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0702: Unknown result type (might be due to invalid IL or missing references)
		//IL_070c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0716: Unknown result type (might be due to invalid IL or missing references)
		//IL_0723: Unknown result type (might be due to invalid IL or missing references)
		//IL_072d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0732: Unknown result type (might be due to invalid IL or missing references)
		//IL_073c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0741: Unknown result type (might be due to invalid IL or missing references)
		//IL_0766: Expected Obj, but got Unknown
		//IL_0765: Unknown result type (might be due to invalid IL or missing references)
		//IL_0771: Expected Obj, but got Unknown
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_0336: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0368: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		UnitPart val = parts[p];
		Rigidbody val2;
		if ((Object)(object)val.rb != (Object)null)
		{
			val2 = val.rb;
		}
		else
		{
			val2 = (((Object)(object)aircraft != (Object)null) ? ((Unit)aircraft).rb : null);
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
			if (chunkPart[i] != p || core[i] || (Object)(object)chunks[i] == (Object)null)
			{
				continue;
			}
			Transform val4 = chunks[i];
			Dictionary<Vector3Int, Piece> dictionary = new Dictionary<Vector3Int, Piece>();
			Matrix4x4 worldToLocalMatrix = val4.worldToLocalMatrix;
			MeshFilter[] componentsInChildren = ((Component)val4).GetComponentsInChildren<MeshFilter>(true);
			Vector3 val13;
			foreach (MeshFilter val5 in componentsInChildren)
			{
				MeshRenderer component = ((Component)val5).GetComponent<MeshRenderer>();
				Mesh sharedMesh = val5.sharedMesh;
				if ((Object)(object)component == (Object)null || (Object)(object)sharedMesh == (Object)null || !sharedMesh.isReadable)
				{
					continue;
				}
				gone.Add((Renderer)(object)component);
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
							dictionary[key] = piece;
							value = piece;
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
					Vector3[] array = new Vector3[value2.v.Count];
					for (int num3 = 0; num3 < array.Length; num3++)
					{
						array[num3] = value2.v[num3] - center;
					}
					val14.vertices = array;
					val14.normals = value2.n.ToArray();
					val14.uv = value2.uv.ToArray();
					val14.uv2 = val14.uv;
					Color32[] array2 = new Color32[array.Length];
					for (int num4 = 0; num4 < array2.Length; num4++)
					{
						array2[num4] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
					}
					val14.colors32 = array2;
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
					val17.linearVelocity = (((Object)(object)val2 != (Object)null) ? val2.GetPointVelocity(position2) : Vector3.zero) + normalized * (3f + (float)rnd.NextDouble() * 7f) + new Vector3(R(), R(), R()) * 3f;
					val17.angularVelocity = new Vector3(R(), R(), R()) * 6f;
					val15.AddComponent<BoxCollider>().size = Vector3.Max(value2.b.size * 0.8f, Vector3.one * 0.05f);
					float num6 = 30f + (float)rnd.NextDouble() * 10f;
					Object.Destroy((Object)val15, num6);
					Object.Destroy((Object)(object)val14, num6 + 0.5f);
					num++;
				}
			}
			((Component)val4).gameObject.SetActive(false);
			Object.Destroy((Object)(object)((Component)val4).gameObject, 0.1f);
			chunks[i] = null;
		}
		LODGroup val19 = (((Object)(object)aircraft != (Object)null) ? ((Component)aircraft).GetComponent<LODGroup>() : null);
		if (!((Object)(object)val19 != (Object)null) || gone.Count <= 0)
		{
			return;
		}
		LOD[] lODs = val19.GetLODs();
		for (int num7 = 0; num7 < lODs.Length; num7++)
		{
			lODs[num7].renderers = lODs[num7].renderers.Where((Renderer r) => (Object)(object)r != (Object)null && !gone.Contains(r)).ToArray();
		}
		val19.SetLODs(lODs);
		float R()
		{
			return (float)(rnd.NextDouble() * 2.0 - 1.0);
		}
	}
}
