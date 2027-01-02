using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Su34.Ordnance;

internal sealed class OrdnancePack
{
	public sealed class AnimFrame
	{
		public Vector3 pos;
		public Quaternion rot;
	}

	public sealed class MatDef
	{
		public string name;
		public Color color;
		public float metallic;
		public float smoothness;
		public bool isGlass;
	}

	public sealed class SubmeshData
	{
		public int matIdx;
		public int[] indices;
	}

	public sealed class NodeData
	{
		public string name;
		public int parentIdx;
		public Vector3 localPos;
		public Quaternion localRot;
		public Vector3 localScale;
		public bool hasMesh;
		public Vector3[] verts;
		public Vector3[] normals;
		public Vector2[] uvs;
		public SubmeshData[] submeshes;
		public AnimFrame[] animFrames;
	}

	public sealed class SocketData
	{
		public string name;
		public Vector3 pos;
	}

	public sealed class PrefabData
	{
		public string name;
		public bool isRack;
		public bool hasAnim;
		public float animDuration;
		public NodeData[] nodes;
		public SocketData[] sockets;
	}

	private static OrdnancePack _instance;
	private static Material _matTemplate;
	private static Material _glassTemplate;
	private static Texture2D _detailAlbedo;
	private static Texture2D _detailBump;
	private static GameObject _holder;

	private readonly List<MatDef> _matDefs = new List<MatDef>();
	private readonly Dictionary<int, Material> _matCache = new Dictionary<int, Material>();
	private readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, PrefabData> _prefabs = new Dictionary<string, PrefabData>(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Mesh> _meshCache = new Dictionary<string, Mesh>();

	public static OrdnancePack Current => _instance;
	public int PrefabCount => _prefabs.Count;
	public int MaterialCount => _matDefs.Count;
	public int IconCount => _icons.Count;

	public PrefabData GetData(string name)
	{
		if (string.IsNullOrEmpty(name)) return null;
		_prefabs.TryGetValue(name, out var d);
		return d;
	}

	public static OrdnancePack Load()
	{
		if (_instance != null) return _instance;
		var asm = Assembly.GetExecutingAssembly();
		using var s = asm.GetManifestResourceStream("Su34.res.ordnance.bin.gz");
		if (s == null)
		{
			Su34Plugin.Log.LogWarning("Su34.res.ordnance.bin.gz missing from assembly resources");
			return null;
		}
		var pack = new OrdnancePack();
		using (var gz = new GZipStream(s, CompressionMode.Decompress))
		using (var ms = new MemoryStream())
		{
			gz.CopyTo(ms);
			ms.Position = 0;
			using var br = new BinaryReader(ms);
			string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
			if (magic != "NOOR")
				throw new Exception("Su34 ordnance pack bad magic: " + magic);
			int ver = br.ReadInt32();
			if (ver != 2)
				throw new Exception("Su34 ordnance pack unsupported version: " + ver);

			int matCount = br.ReadInt32();
			for (int i = 0; i < matCount; i++)
			{
				pack._matDefs.Add(new MatDef
				{
					name = ReadStr(br),
					color = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle()),
					metallic = br.ReadSingle(),
					smoothness = br.ReadSingle(),
					isGlass = br.ReadByte() != 0
				});
			}

			int iconCount = br.ReadInt32();
			for (int i = 0; i < iconCount; i++)
			{
				string key = ReadStr(br);
				int len = br.ReadInt32();
				byte[] png = br.ReadBytes(len);
				var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false, false) { name = "su34_icon_" + key };
				var loadImg = typeof(ImageConversion).GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
				if ((bool)loadImg.Invoke(null, new object[] { tex, png, false }))
				{
					tex.wrapMode = TextureWrapMode.Clamp;
					tex.filterMode = FilterMode.Bilinear;
					tex.Apply(false, true);
					var sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
					sp.name = "su34_sp_" + key;
					pack._icons[key] = sp;
				}
				else
				{
					Object.Destroy(tex);
				}
			}

			int pfCount = br.ReadInt32();
			for (int i = 0; i < pfCount; i++)
			{
				var pf = new PrefabData
				{
					name = ReadStr(br),
					isRack = br.ReadByte() != 0,
					hasAnim = br.ReadByte() != 0,
					animDuration = br.ReadSingle()
				};
				int nCount = br.ReadInt32();
				pf.nodes = new NodeData[nCount];
				for (int j = 0; j < nCount; j++)
				{
					var nd = new NodeData
					{
						name = ReadStr(br),
						parentIdx = br.ReadInt32(),
						localPos = ReadV3(br),
						localRot = ReadQ(br),
						localScale = ReadV3(br),
						hasMesh = br.ReadByte() != 0
					};
					if (nd.hasMesh)
					{
						int vc = br.ReadInt32();
						nd.verts = ReadV3Array(br, vc);
						nd.normals = ReadV3Array(br, vc);
						nd.uvs = ReadV2Array(br, vc);
						int sc = br.ReadInt32();
						nd.submeshes = new SubmeshData[sc];
						for (int k = 0; k < sc; k++)
						{
							int mIdx = br.ReadInt32();
							int ic = br.ReadInt32();
							byte[] ib = br.ReadBytes(ic * 4);
							int[] indices = new int[ic];
							Buffer.BlockCopy(ib, 0, indices, 0, ib.Length);
							nd.submeshes[k] = new SubmeshData { matIdx = mIdx, indices = indices };
						}
					}
					int ac = br.ReadInt32();
					if (ac > 0)
					{
						nd.animFrames = new AnimFrame[ac];
						for (int f = 0; f < ac; f++)
							nd.animFrames[f] = new AnimFrame { pos = ReadV3(br), rot = ReadQ(br) };
					}
					pf.nodes[j] = nd;
				}
				int skCount = br.ReadInt32();
				pf.sockets = new SocketData[skCount];
				for (int j = 0; j < skCount; j++)
					pf.sockets[j] = new SocketData { name = ReadStr(br), pos = ReadV3(br) };
				pack._prefabs[pf.name] = pf;
			}
		}
		_instance = pack;
		return pack;
	}

	public bool HasPrefab(string name) => _prefabs.ContainsKey(name);

	public Sprite GetIcon(string key)
	{
		if (string.IsNullOrEmpty(key)) return null;
		_icons.TryGetValue(key, out var sp);
		return sp;
	}

	public static Transform EnsureHolder()
	{
		if (_holder == null)
		{
			_holder = new GameObject("Su34_Ordnance_Prefabs");
			_holder.SetActive(false);
			Object.DontDestroyOnLoad(_holder);
		}
		return _holder.transform;
	}

	private static Material FindGameMaterial(string namePart)
	{
		foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
		{
			if (m != null && m.name != null && m.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
				return m;
		}
		return null;
	}

	private static Material GetMatTemplate()
	{
		if (_matTemplate != null) return _matTemplate;
		var g = FindGameMaterial("Multirole1_gear");
		var shader = g != null ? g.shader : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
		_matTemplate = new Material(shader) { name = "su34_ord_lit_tpl" };
		return _matTemplate;
	}

	private static Material GetGlassTemplate()
	{
		if (_glassTemplate != null) return _glassTemplate;
		var g = FindGameMaterial("multirole1_canopy");
		if (g != null)
		{
			_glassTemplate = new Material(g) { name = "su34_ord_glass_tpl" };
			return _glassTemplate;
		}
		return GetMatTemplate();
	}

	private static void BuildDetailTextures()
	{
		if (_detailAlbedo != null && _detailBump != null) return;
		const int sz = 512;
		_detailAlbedo = new Texture2D(sz, sz, TextureFormat.RGBA32, true, false) { name = "su34_ord_detail_alb" };
		_detailBump = new Texture2D(sz, sz, TextureFormat.RGBA32, true, true) { name = "su34_ord_detail_nrm" };
		var alb = new Color32[sz * sz];
		var nrm = new Color32[sz * sz];
		var hgt = new float[sz * sz];
		uint seed = 0x34A1F713u;
		float Rand()
		{
			seed = seed * 1664525u + 1013904223u;
			return (seed & 0xFFFF) / 65535f;
		}
		for (int y = 0; y < sz; y++)
		{
			float rowStreak = (Mathf.Sin(y * 0.43f) * 0.008f + Mathf.Sin(y * 1.37f) * 0.005f);
			bool seamY = (y % 128 == 0) || (y % 128 == 1);
			bool rivetBandY = ((y % 128 == 8) || (y % 128 == 120));
			for (int x = 0; x < sz; x++)
			{
				bool seamX = (x % 256 == 0) || (x % 256 == 1);
				float grime = (Rand() - 0.5f) * 0.045f + rowStreak;
				float panel = ((x / 256 + y / 128) & 1) == 0 ? 0.0f : -0.025f;
				float v = 0.965f + panel + grime;
				float h = 0.5f + grime * 0.8f;

				if (seamX || seamY)
				{
					v -= 0.14f;
					h -= 0.35f;
				}
				else if (rivetBandY && (x % 32 == 16))
				{
					v -= 0.06f;
					h -= 0.18f;
				}
				else if (((x % 256 == 8) || (x % 256 == 248)) && (y % 32 == 16))
				{
					v -= 0.06f;
					h -= 0.18f;
				}
				int dx = Mathf.Min(x % 256, 255 - (x % 256));
				int dy = Mathf.Min(y % 128, 127 - (y % 128));
				int dEdge = Mathf.Min(dx, dy);
				if (dEdge > 1 && dEdge < 10)
					v -= (10 - dEdge) * 0.006f;

				byte bv = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 190, 255);
				alb[y * sz + x] = new Color32(bv, bv, bv, 255);
				hgt[y * sz + x] = h;
			}
		}
		for (int y = 0; y < sz; y++)
		{
			int ym = (y + sz - 1) % sz, yp = (y + 1) % sz;
			for (int x = 0; x < sz; x++)
			{
				int xm = (x + sz - 1) % sz, xp = (x + 1) % sz;
				float gx = (hgt[y * sz + xp] - hgt[y * sz + xm]) * 2.2f;
				float gy = (hgt[yp * sz + x] - hgt[ym * sz + x]) * 2.2f;
				Vector3 n = new Vector3(-gx, -gy, 1f).normalized;
				nrm[y * sz + x] = new Color32(
					(byte)Mathf.Clamp(Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), 0, 255),
					(byte)Mathf.Clamp(Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), 0, 255),
					(byte)Mathf.Clamp(Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 0, 255),
					255);
			}
		}
		_detailAlbedo.SetPixels32(alb);
		_detailAlbedo.wrapMode = TextureWrapMode.Repeat;
		_detailAlbedo.filterMode = FilterMode.Trilinear;
		_detailAlbedo.anisoLevel = 8;
		_detailAlbedo.Apply(true, true);

		_detailBump.SetPixels32(nrm);
		_detailBump.wrapMode = TextureWrapMode.Repeat;
		_detailBump.filterMode = FilterMode.Trilinear;
		_detailBump.anisoLevel = 8;
		_detailBump.Apply(true, true);
	}

	private Material GetMat(int idx)
	{
		if (_matCache.TryGetValue(idx, out var cached) && cached != null) return cached;
		if (idx < 0 || idx >= _matDefs.Count) idx = 0;
		var def = _matDefs[idx];
		var mat = new Material(def.isGlass ? GetGlassTemplate() : GetMatTemplate())
		{
			name = "su34_ord_" + def.name
		};
		if (!def.isGlass) BuildDetailTextures();
		if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", def.color);
		if (mat.HasProperty("_Color")) mat.SetColor("_Color", def.color);
		if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", def.isGlass ? null : _detailAlbedo);
		if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", def.isGlass ? null : _detailAlbedo);
		if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", def.metallic);
		if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", def.smoothness);
		if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", def.smoothness);
		if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
		if (!def.isGlass && mat.HasProperty("_BumpMap"))
		{
			mat.SetTexture("_BumpMap", _detailBump);
			mat.SetFloat("_BumpScale", 0.30f);
			mat.EnableKeyword("_NORMALMAP");
		}
		if (def.isGlass && mat.HasProperty("_EmissionColor"))
		{
			mat.SetColor("_EmissionColor", new Color(0.05f, 0.08f, 0.11f));
		}
		_matCache[idx] = mat;
		return mat;
	}

	public GameObject InstantiateVisual(string prefabName, Transform parent, bool attachAnimator = true)
	{
		if (!_prefabs.TryGetValue(prefabName, out var pf)) return null;
		var goList = new GameObject[pf.nodes.Length];
		var animTracks = new List<OrdnanceDeployAnimator.Track>();

		for (int i = 0; i < pf.nodes.Length; i++)
		{
			var nd = pf.nodes[i];
			var go = new GameObject("su34_" + nd.name);
			goList[i] = go;
			Transform p = (nd.parentIdx >= 0 && nd.parentIdx < i) ? goList[nd.parentIdx].transform : parent;
			go.transform.SetParent(p, false);
			go.transform.localPosition = nd.localPos;
			go.transform.localRotation = nd.localRot;
			go.transform.localScale = nd.localScale;

			if (nd.hasMesh && nd.submeshes != null && nd.submeshes.Length > 0)
			{
				string mKey = $"{prefabName}::{nd.name}::{i}";
				if (!_meshCache.TryGetValue(mKey, out var mesh) || mesh == null)
				{
					mesh = new Mesh { name = "su34_mesh_" + nd.name };
					if (nd.verts.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
					mesh.vertices = nd.verts;
					mesh.normals = nd.normals;
					mesh.uv = nd.uvs;
					mesh.subMeshCount = nd.submeshes.Length;
					for (int s = 0; s < nd.submeshes.Length; s++)
						mesh.SetTriangles(nd.submeshes[s].indices, s);
					mesh.RecalculateBounds();
					try { mesh.RecalculateTangents(); } catch { }
					_meshCache[mKey] = mesh;
				}
				var mf = go.AddComponent<MeshFilter>();
				mf.sharedMesh = mesh;
				var mr = go.AddComponent<MeshRenderer>();
				var mats = new Material[nd.submeshes.Length];
				for (int s = 0; s < nd.submeshes.Length; s++)
					mats[s] = GetMat(nd.submeshes[s].matIdx);
				mr.sharedMaterials = mats;
				mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
				mr.receiveShadows = true;
			}

			if (attachAnimator && nd.animFrames != null && nd.animFrames.Length > 1)
			{
				animTracks.Add(new OrdnanceDeployAnimator.Track
				{
					target = go.transform,
					frames = nd.animFrames
				});
			}
		}

		var rootGo = goList.Length > 0 ? goList[0] : null;
		if (attachAnimator && rootGo != null && pf.hasAnim)
		{
			var anim = rootGo.AddComponent<OrdnanceDeployAnimator>();
			anim.prefabName = prefabName;
			anim.duration = pf.animDuration > 0.05f ? pf.animDuration : 0.45f;
			anim.deployDelay = 0.20f;
		}
		return rootGo;
	}

	public Vector3 FindSocket(string prefabName, string socketPrefix, Vector3 fallback)
	{
		if (!_prefabs.TryGetValue(prefabName, out var pf) || pf.sockets == null) return fallback;
		foreach (var s in pf.sockets)
		{
			if (s.name.IndexOf(socketPrefix, StringComparison.OrdinalIgnoreCase) >= 0)
				return s.pos;
		}
		return fallback;
	}

	public List<Vector3> FindSocketsContaining(string prefabName, string token)
	{
		var res = new List<Vector3>();
		if (!_prefabs.TryGetValue(prefabName, out var pf) || pf.sockets == null) return res;
		foreach (var s in pf.sockets)
		{
			if (s.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
				res.Add(s.pos);
		}
		return res;
	}

	private static string ReadStr(BinaryReader br)
	{
		int len = br.ReadInt32();
		if (len <= 0) return string.Empty;
		return Encoding.UTF8.GetString(br.ReadBytes(len));
	}

	private static Vector3 ReadV3(BinaryReader br) => new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
	private static Quaternion ReadQ(BinaryReader br) => new Quaternion(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());

	private static Vector3[] ReadV3Array(BinaryReader br, int count)
	{
		var arr = new Vector3[count];
		for (int i = 0; i < count; i++) arr[i] = ReadV3(br);
		return arr;
	}

	private static Vector2[] ReadV2Array(BinaryReader br, int count)
	{
		var arr = new Vector2[count];
		for (int i = 0; i < count; i++) arr[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
		return arr;
	}
}
