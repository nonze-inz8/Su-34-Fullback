using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using Mirage;
using UnityEngine;
using UnityEngine.Rendering;

namespace Su34;

internal static class Builder
{
	internal class Made
	{
		public Pack.Obj o;

		public GameObject go;

		public MeshRenderer mr;

		public Transform attach;
	}

	internal const int F_EXT = 1;

	internal const int F_COCKPIT = 2;

	internal const int F_GLASS = 4;

	internal const int F_SCREEN = 8;

	internal const int F_CHUNK = 16;

	internal const int F_CREW = 32;

	internal const int G_LOWER = 1;

	internal const int G_STEER = 2;

	internal const int G_WHEEL = 4;

	internal const int G_HATCH = 8;

	private static readonly StringBuilder report = new StringBuilder();

	private static Sprite silhouette;

	private static bool silhouetteTried;

	internal static Vector3 OFF;

	private static Transform root;

	internal static Pack pack;

	private static readonly Dictionary<string, (int kind, float speed)> SurfKinds = new Dictionary<string, (int, float)>
	{
		["stab"] = (0, 40f),
		["canard"] = (1, 20f),
		["rudder"] = (2, 40f),
		["flaperon"] = (3, 30f),
		["slat"] = (4, 15f)
	};

	private static readonly Dictionary<string, Faction> factionMap = new Dictionary<string, Faction>();

	internal static void R(string s)
	{
		report.AppendLine(s);
	}

	internal static void FlushReport()
	{
		try
		{
			File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "Su34_report.txt"), report.ToString());
		}
		catch
		{
		}
	}

	internal static Stream Res(string name)
	{
		return Assembly.GetExecutingAssembly().GetManifestResourceStream("Su34.res." + name) ?? throw new Exception("missing resource " + name);
	}

	internal static bool HasRes(string name)
	{
		return Assembly.GetExecutingAssembly().GetManifestResourceInfo("Su34.res." + name) != null;
	}

	internal static byte[] ResBytes(string name)
	{
		using Stream stream = Res(name);
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	internal static Texture2D Tex(byte[] data, bool linear, string name, bool compress = true)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		Texture2D val = new Texture2D(4, 4, (TextureFormat)4, true, linear)
		{
			name = name
		};
		if (!ImageConversion.LoadImage(val, data, false))
		{
			throw new Exception("texture decode " + name);
		}
		((Texture)val).wrapMode = (TextureWrapMode)0;
		((Texture)val).anisoLevel = 4;
		((Texture)val).filterMode = (FilterMode)2;
		if (compress && ((Texture)val).width % 4 == 0 && ((Texture)val).height % 4 == 0)
		{
			val.Compress(false);
		}
		val.Apply(false, true);
		return val;
	}

	internal static Texture2D Tex(string res, bool linear)
	{
		return Tex(ResBytes(res), linear, "su34_" + res);
	}

	internal static Sprite Silhouette()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)silhouette == (Object)null && !silhouetteTried)
		{
			silhouetteTried = true;
			try
			{
				if (HasRes("silhouette.png"))
				{
					Texture2D val = Tex(ResBytes("silhouette.png"), linear: false, "su34_silhouette", compress: false);
					((Texture)val).wrapMode = (TextureWrapMode)1;
					((Texture)val).filterMode = (FilterMode)1;
					silhouette = Sprite.Create(val, new Rect(0f, 0f, (float)((Texture)val).width, (float)((Texture)val).height), new Vector2(0.5f, 0.5f), 100f);
					((Object)silhouette).name = "Su34_silhouette";
				}
			}
			catch
			{
			}
		}
		return silhouette;
	}

	internal static Transform Find(string name)
	{
		if (name == "@root")
		{
			return root;
		}
		Transform[] componentsInChildren = ((Component)root).GetComponentsInChildren<Transform>(true);
		Transform[] array = componentsInChildren;
		foreach (Transform val in array)
		{
			if (((Object)val).name == name)
			{
				return val;
			}
		}
		return null;
	}

	internal static Transform FindUnder(Transform t, string name)
	{
		Transform[] componentsInChildren = ((Component)t).GetComponentsInChildren<Transform>(true);
		Transform[] array = componentsInChildren;
		foreach (Transform val in array)
		{
			if (((Object)val).name == name)
			{
				return val;
			}
		}
		return null;
	}

	internal static bool HasE(string name)
	{
		return pack.emps.ContainsKey(name);
	}

	internal static Vector3 E(string name)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		if (pack.emps.TryGetValue(name, out var value))
		{
			return value.pos + OFF;
		}
		throw new Exception("no empty " + name);
	}

	internal static string V(Vector3 v)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		return $"({v.x:F3},{v.y:F3},{v.z:F3})";
	}

	private static void Step(string name, Action a)
	{
		try
		{
			a();
		}
		catch (Exception arg)
		{
			R($"!! step {name} failed: {arg}");
			Su34Plugin.Log.LogWarning((object)$"Su-34 step {name} failed: {arg}");
		}
	}

	internal static T Get<T>(object o, string f)
	{
		return Traverse.Create(o).Field<T>(f).Value;
	}

	internal static void Set<T>(object o, string f, T v)
	{
		Traverse val = Traverse.Create(o).Field(f);
		if (val.FieldExists())
		{
			val.SetValue((object)v);
		}
	}

	internal static void Mul(object o, string f, float k)
	{
		Traverse val = Traverse.Create(o).Field(f);
		if (val.FieldExists())
		{
			val.SetValue((object)((float)val.GetValue() * k));
		}
	}

	public static void Build(Encyclopedia enc)
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Expected Obj, but got Unknown
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Expected Obj, but got Unknown
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Expected Obj, but got Unknown
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Expected Obj, but got Unknown
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ea: Expected Obj, but got Unknown
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fd: Expected Obj, but got Unknown
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Expected Obj, but got Unknown
		//IL_032a: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0369: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0636: Unknown result type (might be due to invalid IL or missing references)
		//IL_0641: Unknown result type (might be due to invalid IL or missing references)
		//IL_0646: Unknown result type (might be due to invalid IL or missing references)
		//IL_0667: Unknown result type (might be due to invalid IL or missing references)
		//IL_066c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0677: Unknown result type (might be due to invalid IL or missing references)
		//IL_0682: Unknown result type (might be due to invalid IL or missing references)
		//IL_068d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0698: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a8: Expected Obj, but got Unknown
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bf: Expected Obj, but got Unknown
		//IL_072e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0738: Expected Obj, but got Unknown
		//IL_0775: Unknown result type (might be due to invalid IL or missing references)
		//IL_077f: Expected Obj, but got Unknown
		report.Clear();
		R(string.Format("Su-34 Fullback {0}  {1}", "1.3.0", DateTime.Now));
		AircraftDefinition donor = enc.aircraft.FirstOrDefault((AircraftDefinition a) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)a != (Object)null && ((UnitDefinition)a).jsonKey == "Multirole1";
		});
		if ((Object)donor == (Object)null || (Object)((UnitDefinition)donor).unitPrefab == (Object)null)
		{
			throw new Exception("KR-67 (Multirole1) not found in the encyclopedia");
		}
		if (enc.aircraft.Any((AircraftDefinition a) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)a != (Object)null && ((UnitDefinition)a).jsonKey == "Su34_Fullback";
		}))
		{
			R("already present");
			return;
		}
		Su34Plugin.Donor = donor;
		using (Stream s = Res("su34.bin.gz"))
		{
			pack = Pack.Load(s);
		}
		R($"mesh pack: {pack.objs.Count} objects, {pack.emps.Count} empties, {pack.hinges.Count} hinges, {pack.gauges.Count} gauges");
		GameObject val = new GameObject("Su34_TemplateHolder");
		val.SetActive(false);
		Object.DontDestroyOnLoad((Object)val);
		((Object)val).hideFlags = (HideFlags)1;
		GameObject tpl = Object.Instantiate<GameObject>(((UnitDefinition)donor).unitPrefab, val.transform);
		((Object)tpl).name = "Su34Fullback";
		tpl.transform.localPosition = Vector3.zero;
		tpl.transform.localRotation = Quaternion.identity;
		tpl.transform.localScale = Vector3.one;
		root = tpl.transform;
		Su34Plugin.Template = tpl;
		LandingGear[] gears = tpl.GetComponentsInChildren<LandingGear>(true);
		LandingGear lgL = gears.FirstOrDefault((LandingGear g) =>
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return CastPoint(g).position.x < -0.5f;
		});
		LandingGear lgR = gears.FirstOrDefault((LandingGear g) =>
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return CastPoint(g).position.x > 0.5f;
		});
		LandingGear lgF = gears.FirstOrDefault((LandingGear g) =>
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return CastPoint(g).position.z > 2f;
		});
		if ((Object)lgL == (Object)null || (Object)lgR == (Object)null || (Object)lgF == (Object)null)
		{
			throw new Exception("KR-67 landing gear not found");
		}
		Bounds val2 = WheelGroupBounds("L");
		float num = Travel(lgL);
		Vector3 position = CastPoint(lgL).position;
		OFF = new Vector3(0f, position.y - num - val2.min.y, position.z - val2.center.z);
		R($"KR main contact {V(position - Vector3.up * num)}  Su-34 main wheels {V(val2.center)} r={val2.extents.y:F3}  -> model offset {V(OFF)}");
		Materials mats = Materials.Create(tpl);
		HashSet<GameObject> keepFx = CollectAfterburnerVisuals(tpl);
		HideDonorMeshes(tpl, keepFx);
		List<Made> made = BuildVisuals(tpl, mats);
		Step("gear", () =>
		{
			SetupGear(tpl, lgF, lgL, lgR, made);
		});
		Step("surfaces", () =>
		{
			SetupSurfaces(tpl, made);
		});
		Step("cockpit", () =>
		{
			SetupCockpit(tpl, made, mats);
		});
		Step("effects", () =>
		{
			SetupEffects(tpl);
		});
		Step("weapons", () =>
		{
			SetupWeapons(tpl);
		});
		Step("debris", () =>
		{
			SetupDebris(tpl, made);
		});
		Step("lod", () =>
		{
			SetupLod(tpl, made);
		});
		Step("runtime", () =>
		{
			SetupRuntime(tpl, made);
		});
		Step("flight model", () =>
		{
			SetupFlightModel(tpl, gears);
		});
		Step("canopy", () =>
		{
			SetupCanopy(tpl);
		});
		float k = Mathf.Clamp(1.2f, 0.5f, 2f);
		AircraftParameters par = Object.Instantiate<AircraftParameters>(donor.aircraftParameters);
		((Object)par).name = "Su34_parameters";
		par.aircraftName = "Su-34 Fullback";
		par.rankRequired = 3;
		Step("parameters", () =>
		{
			SetupParameters(par, donor.aircraftParameters);
		});
		AircraftDefinition val3 = Object.Instantiate<AircraftDefinition>(donor);
		((Object)val3).name = "Su34_Fullback";
		((UnitDefinition)val3).jsonKey = "Su34_Fullback";
		((UnitDefinition)val3).WorkshopTag = "Su-34 Fullback";
		((UnitDefinition)val3).unitName = "Su-34 Fullback";
		((UnitDefinition)val3).code = "Su-34";
		((UnitDefinition)val3).description = "A two-seat, twin-engine strike fighter built for deep interdiction. The Su-34 Fullback carries a heavy air-to-ground load over long range: an armoured side-by-side cockpit, canards and twelve hardpoints. Heavy and stable rather than nimble.";
		((UnitDefinition)val3).length = 23.3f;
		((UnitDefinition)val3).width = 14.7f;
		((UnitDefinition)val3).height = 6.1f;
		((UnitDefinition)val3).value = ((UnitDefinition)donor).value + 10f;
		((UnitDefinition)val3).radarSize = 0.35f;
		((UnitDefinition)val3).armorTier = 2f;
		((UnitDefinition)val3).spawnOffset = ((UnitDefinition)donor).spawnOffset * k;
		((UnitDefinition)val3).unitPrefab = tpl;
		val3.aircraftParameters = par;
		val3.aircraftInfo = new AircraftInfo
		{
			emptyWeight = 22500f,
			maxSpeed = 1900f,
			stallSpeed = 240f,
			maneuverability = 6f,
			maxWeight = 45100f
		};
		((Unit)tpl.GetComponent<Aircraft>()).definition = (UnitDefinition)val3;
		NetworkIdentity component = tpl.GetComponent<NetworkIdentity>();
		component.PrefabHash = UniqueHash();
		Step("scale", () =>
		{
			ApplyScale(tpl, gears, k);
		});
		enc.aircraft.Add(val3);
		((UnitDefinition)val3).CacheMass();
		if (Encyclopedia.Lookup == null)
		{
			Encyclopedia.Lookup = new Dictionary<string, UnitDefinition>();
		}
		Encyclopedia.Lookup[((UnitDefinition)val3).jsonKey] = (UnitDefinition)val3;
		if (enc.IndexLookup == null)
		{
			enc.IndexLookup = new List<INetworkDefinition>();
		}
		((INetworkDefinition)val3).LookupIndex = enc.IndexLookup.Count;
		enc.IndexLookup.Add((INetworkDefinition)val3);
		try
		{
			AccessTools.Field(typeof(Encyclopedia), "aircraftAndVehiclesCache").SetValue(enc, null);
		}
		catch
		{
		}
		try
		{
			enc.SortByValue();
		}
		catch
		{
		}
		Su34Plugin.Def = val3;
		R($"registered {((UnitDefinition)val3).jsonKey} prefabHash {component.PrefabHash:X8}  mass {((UnitDefinition)val3).mass:F0} kg  lookup {((INetworkDefinition)val3).LookupIndex}  scale {k}");
	}

	private static Transform CastPoint(LandingGear g)
	{
		return Get<Transform>(g, "castPoint");
	}

	private static float Travel(LandingGear g)
	{
		return Get<float>(g, "suspensionTravel");
	}

	private static Bounds WheelGroupBounds(string grp)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		Bounds result = default;
		bool flag = false;
		foreach (Pack.Obj obj in pack.objs)
		{
			if (obj.kind == 2 && obj.grp == grp && (obj.gflags & 4) != 0)
			{
				if (!flag)
				{
					result = obj.bounds;
					flag = true;
				}
				else
				{
					result.Encapsulate(obj.bounds);
				}
			}
		}
		if (!flag)
		{
			throw new Exception("no wheels in group " + grp);
		}
		return result;
	}

	private static int UniqueHash()
	{
		HashSet<int> hashSet = new HashSet<int>();
		NetworkIdentity[] array = Resources.FindObjectsOfTypeAll<NetworkIdentity>();
		NetworkIdentity[] array2 = array;
		foreach (NetworkIdentity val in array2)
		{
			if ((Object)(object)val != (Object)null)
			{
				hashSet.Add(val.PrefabHash);
			}
		}
		uint num = 2166136261u;
		string text = "Su34_Fullback/NuclearOption";
		string text2 = text;
		foreach (char c in text2)
		{
			num ^= c;
			num *= 16777619;
		}
		int k = (int)(num & 0x7FFFFFFF);
		if (k == 0)
		{
			k = 1;
		}
		for (; hashSet.Contains(k); k++)
		{
		}
		return k;
	}

	private static HashSet<GameObject> CollectAfterburnerVisuals(GameObject tpl)
	{
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Obj, but got Unknown
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected Obj, but got Unknown
		HashSet<GameObject> hashSet = new HashSet<GameObject>();
		JetNozzle[] componentsInChildren = tpl.GetComponentsInChildren<JetNozzle>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(Traverse.Create((object)componentsInChildren[i]).Field("afterburners").GetValue() is Array array))
			{
				continue;
			}
			foreach (object item in array)
			{
				Traverse val = Traverse.Create(item);
				Renderer value = val.Field("flameRenderer").GetValue<Renderer>();
				Renderer value2 = val.Field("nozzleGlowRenderer").GetValue<Renderer>();
				if ((Object)value != (Object)null)
				{
					hashSet.Add(((Component)value).gameObject);
				}
				if ((Object)value2 != (Object)null)
				{
					hashSet.Add(((Component)value2).gameObject);
				}
			}
		}
		return hashSet;
	}

	private static void HideDonorMeshes(GameObject tpl, HashSet<GameObject> keepFx)
	{
		int num = 0;
		Transform transform = ((Component)tpl.GetComponent<Aircraft>().pilots[0]).transform;
		MeshFilter[] componentsInChildren = tpl.GetComponentsInChildren<MeshFilter>(true);
		MeshFilter[] array = componentsInChildren;
		foreach (MeshFilter val in array)
		{
			if (!keepFx.Contains(((Component)val).gameObject))
			{
				val.sharedMesh = null;
				num++;
			}
		}
		SkinnedMeshRenderer[] componentsInChildren2 = tpl.GetComponentsInChildren<SkinnedMeshRenderer>(true);
		SkinnedMeshRenderer[] array2 = componentsInChildren2;
		foreach (SkinnedMeshRenderer val2 in array2)
		{
			if (!((Component)val2).transform.IsChildOf(transform))
			{
				val2.sharedMesh = null;
				num++;
			}
		}
		R($"hid {num} KR-67 meshes (kept {keepFx.Count} afterburner visuals)");
	}

	private static List<Made> BuildVisuals(GameObject tpl, Materials mats)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected Obj, but got Unknown
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected Obj, but got Unknown
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Expected Obj, but got Unknown
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		List<Made> list = new List<Made>();
		int num = 0;
		foreach (Pack.Obj obj in pack.objs)
		{
			Transform val = Find(obj.attach);
			if ((Object)val == (Object)null)
			{
				R("!! missing attach " + obj.attach + " for " + obj.name);
				val = root;
			}
			Mesh val2 = new Mesh
			{
				name = obj.name
			};
			if (obj.v.Length > 65000)
			{
				val2.indexFormat = (IndexFormat)1;
			}
			val2.vertices = obj.v;
			val2.normals = obj.n;
			val2.uv = obj.uv;
			val2.uv2 = obj.uv;
			Color32[] array = new Color32[obj.v.Length];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
			}
			val2.colors32 = array;
			val2.subMeshCount = obj.idx.Length;
			for (int j = 0; j < obj.idx.Length; j++)
			{
				val2.SetTriangles(obj.idx[j], j, false);
				num += obj.idx[j].Length / 3;
			}
			val2.RecalculateBounds();
			if (obj.mats.Any((int m) => m != 8 && m != 9 && m != 10))
			{
				val2.RecalculateTangents();
			}
			GameObject val3 = new GameObject("Su34_" + obj.name.Replace("Su34_", ""));
			val3.layer = 14;
			val3.transform.SetParent((obj.kind == 2) ? root : val, false);
			val3.transform.position = OFF;
			val3.transform.rotation = Quaternion.identity;
			val3.AddComponent<MeshFilter>().sharedMesh = val2;
			MeshRenderer val4 = val3.AddComponent<MeshRenderer>();
			bool cabinFrame = obj.name == "Su34_Frame_Inner" || (obj.name.Contains("Cockpit") && obj.name.EndsWith("_IN"));
			((Renderer)val4).sharedMaterials = obj.mats.Select((int m) => mats.Get((cabinFrame && m == 2) ? 12 : m)).ToArray();
			bool flag = (obj.flags & 4) != 0 || obj.mats.All((int m) => m == 8 || m == 9);
			((Renderer)val4).shadowCastingMode = (ShadowCastingMode)((!flag && (obj.flags & 8) == 0) ? 1 : 0);
			((Renderer)val4).receiveShadows = !flag;
			list.Add(new Made
			{
				o = obj,
				go = val3,
				mr = val4,
				attach = val
			});
		}
		R($"built {list.Count} Su-34 objects, {num} triangles");
		return list;
	}

	private static void SetupGear(GameObject tpl, LandingGear lgF, LandingGear lgL, LandingGear lgR, List<Made> made)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Expected Obj, but got Unknown
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Expected Obj, but got Unknown
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Unknown result type (might be due to invalid IL or missing references)
		//IL_041c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_0421: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04be: Expected Obj, but got Unknown
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_052d: Unknown result type (might be due to invalid IL or missing references)
		//IL_056c: Unknown result type (might be due to invalid IL or missing references)
		//IL_057d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		(string, LandingGear)[] array = new (string, LandingGear)[3]
		{
			("F", lgF),
			("L", lgL),
			("R", lgR)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, LandingGear) tuple = array[i];
			string grp = tuple.Item1;
			LandingGear item = tuple.Item2;
			Bounds val = WheelGroupBounds(grp);
			Transform val2 = CastPoint(item);
			float num = Travel(item);
			Vector3 val3 = new Vector3(val.center.x, val.min.y, val.center.z) + OFF;
			Vector3 val4 = val2.position - Vector3.up * num;
			Vector3 val5 = val3 - val4;
			Transform val6 = Get<Transform>(item, "gearHinge");
			val6.position += val5;
			Set(item, "wheelRadius", val.extents.y);
			R($"gear {grp}: castPoint {V(val2.position)} moved {V(val5)}  wheel radius {val.extents.y:F3}");
			Transform parent = val6.parent;
			while ((Object)parent != (Object)null && (Object)((Component)parent).GetComponent<UnitPart>() == (Object)null)
			{
				parent = parent.parent;
			}
			Transform transform = new GameObject("Su34_gear_" + grp).transform;
			transform.SetParent(parent ?? root, false);
			transform.position = OFF;
			transform.rotation = Quaternion.identity;
			Su34Gear su34Gear = tpl.AddComponent<Su34Gear>();
			su34Gear.gear = item;
			su34Gear.aircraft = tpl.GetComponent<Aircraft>();
			su34Gear.radius = val.extents.y;
			su34Gear.frames = pack.frames;
			su34Gear.doorCloseDur = 2.2f;
			su34Gear.doorOpenDur = 1f;
			List<Made> list = made.Where((Made m) => m.o.kind == 2 && m.o.grp == grp).ToList();
			int num2 = pack.frames.Length;
			su34Gear.parts = new Transform[list.Count];
			su34Gear.flags = new int[list.Count];
			su34Gear.sPos = new Vector3[list.Count * num2];
			su34Gear.sRot = new Quaternion[list.Count * num2];
			su34Gear.centers = new Vector3[list.Count];
			for (int num3 = 0; num3 < list.Count; num3++)
			{
				Made made2 = list[num3];
				made2.go.transform.SetParent(transform, false);
				made2.go.transform.localPosition = Vector3.zero;
				made2.go.transform.localRotation = Quaternion.identity;
				su34Gear.parts[num3] = made2.go.transform;
				su34Gear.flags[num3] = made2.o.gflags;
				su34Gear.centers[num3] = made2.o.bounds.center;
				Array.Copy(made2.o.sPos, 0, su34Gear.sPos, num3 * num2, num2);
				Array.Copy(made2.o.sRot, 0, su34Gear.sRot, num3 * num2, num2);
			}
			Made made3 = list.FirstOrDefault((Made m) => m.o.name.EndsWith("_02") && (m.o.gflags & 1) != 0);
			su34Gear.steerPivot = ((made3 != null) ? made3.o.bounds.center : val.center);
			su34Gear.doorMap = BuildDoorMap(su34Gear, num2);
			R($"   {list.Count} pieces under {((Object)transform.parent).name}");
			if (grp == "F")
			{
				Transform val7 = FindUnder(root, "gearLight_F_effects");
				Made made4 = list.FirstOrDefault((Made m) => m.o.name == "Su34_Chassis_Front_01");
				if ((Object)val7 != (Object)null && made4 != null && HasE("Light_Landing_Gear_F"))
				{
					Vector3 val8 = E("Light_Landing_Gear_F") + new Vector3(0f, 0.14f, 0f);
					val7.SetParent(made4.go.transform, true);
					AimGearLight(val7, val8 + new Vector3(0.215f, 0f, 0f));
					R("   landing light in right nose lens");
					Transform transform2 = Object.Instantiate<GameObject>(((Component)val7).gameObject, val7.parent).transform;
					((Object)transform2).name = "gearLight_F_effects_2";
					AimGearLight(transform2, val8 + new Vector3(-0.215f, 0f, 0f));
					R("   taxi light in left nose lens");
				}
			}
		}
	}

	private static void AimGearLight(Transform eff, Vector3 at)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Invalid comparison between Unknown and I4
		Quaternion rotation = Quaternion.Euler(9f, 0f, 0f);
		eff.position = at + new Vector3(0f, 0f, 0.12f);
		eff.rotation = rotation;
		Light[] componentsInChildren = ((Component)eff).GetComponentsInChildren<Light>(true);
		Light[] array = componentsInChildren;
		foreach (Light val in array)
		{
			((Component)val).transform.rotation = rotation;
			if ((int)val.type == 0)
			{
				val.spotAngle = Mathf.Clamp(val.spotAngle, 28f, 42f);
				val.range = Mathf.Min((val.range <= 0f) ? 90f : val.range, 110f);
				val.intensity *= 0.5f;
			}
		}
	}

	private static float[] BuildDoorMap(Su34Gear drv, int nf)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		float num = ((drv.frames.Length > 1) ? (drv.frames[1] - drv.frames[0]) : 3f);
		int num2 = Mathf.Clamp(Mathf.RoundToInt(123f / num), 0, nf - 2);
		int num3 = drv.parts.Length;
		float[] array = new float[nf];
		for (int i = num2 + 1; i < nf; i++)
		{
			float num4 = 0f;
			for (int j = 0; j < num3; j++)
			{
				float num5 = num4;
				Vector3 val = drv.sPos[j * nf + i] - drv.sPos[j * nf + i - 1];
				num4 = num5 + val.magnitude;
			}
			array[i] = array[i - 1] + num4;
		}
		float num6 = array[nf - 1];
		float[] array2 = new float[33];
		for (int k = 0; k < 33; k++)
		{
			float num7 = num6 * (float)k / 32f;
			if (num6 < 0.0001f)
			{
				array2[k] = Mathf.Lerp(123f, 180f, (float)k / 32f);
				continue;
			}
			int l;
			for (l = num2; l < nf - 1 && array[l + 1] < num7; l++)
			{
			}
			float num8 = array[l + 1] - array[l];
			float num9 = ((num8 > 1E-06f) ? ((num7 - array[l]) / num8) : 0f);
			array2[k] = ((float)l + num9) * num;
		}
		array2[0] = 123f;
		array2[32] = 180f;
		return array2;
	}

	private static void SetupSurfaces(GameObject tpl, List<Made> made)
	{
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		Su34Surfaces su34Surfaces = tpl.AddComponent<Su34Surfaces>();
		su34Surfaces.aircraft = tpl.GetComponent<Aircraft>();
		List<Transform> list = new List<Transform>();
		List<int> list2 = new List<int>();
		List<float> list3 = new List<float>();
		List<float> list4 = new List<float>();
		List<UnitPart> list5 = new List<UnitPart>();
		foreach (IGrouping<string, Made> item in from m in made
			where m.o.kind == 1
			group m by m.o.surf)
		{
			string key = item.Key;
			if (!pack.hinges.TryGetValue(key, out (Vector3, Vector3) value))
			{
				R("!! no hinge " + key);
				continue;
			}
			(int, float) tuple = SurfKinds[key.Substring(0, key.Length - 2)];
			Vector3 val = value.Item2.normalized;
			if (tuple.Item1 == 2)
			{
				if (val.y < 0f)
				{
					val = -val;
				}
			}
			else if (val.x < 0f)
			{
				val = -val;
			}
			Vector3 val2 = Vector3.ProjectOnPlane(Vector3.forward, val);
			Vector3 normalized = val2.normalized;
			Vector3 val3 = Vector3.Cross(normalized, val);
			Transform attach = item.First().attach;
			Transform transform = new GameObject("Su34_pivot_" + key).transform;
			transform.SetParent(attach, false);
			transform.position = value.Item1 + OFF;
			transform.rotation = Quaternion.LookRotation(normalized, val3);
			foreach (Made item2 in item)
			{
				item2.go.transform.SetParent(transform, true);
			}
			list.Add(transform);
			list2.Add(tuple.Item1);
			list3.Add(key.EndsWith("_L") ? (-1f) : 1f);
			list4.Add(tuple.Item2);
			list5.Add(((Component)attach).GetComponentInParent<UnitPart>(true));
		}
		su34Surfaces.pivots = list.ToArray();
		su34Surfaces.kinds = list2.ToArray();
		su34Surfaces.sides = list3.ToArray();
		su34Surfaces.speeds = list4.ToArray();
		su34Surfaces.parts = list5.ToArray();
		su34Surfaces.rest = list.Select((Transform p) =>
		{
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			return p.localRotation;
		}).ToArray();
		R($"{list.Count} control surfaces");
	}

	private static void SetupCockpit(GameObject tpl, List<Made> made, Materials mats)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Expected Obj, but got Unknown
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Expected Obj, but got Unknown
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d9: Expected Obj, but got Unknown
		//IL_0496: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a1: Expected Obj, but got Unknown
		//IL_04b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bf: Expected Obj, but got Unknown
		//IL_04d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04dd: Expected Obj, but got Unknown
		//IL_04f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fb: Expected Obj, but got Unknown
		//IL_05e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f2: Expected Obj, but got Unknown
		//IL_06cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_06dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e9: Unknown result type (might be due to invalid IL or missing references)
		Aircraft component = tpl.GetComponent<Aircraft>();
		Transform transform = ((Component)component.pilots[0]).transform;
		Transform cockpitViewPoint = ((Unit)component).cockpitViewPoint;
		Vector3 eye = E("Eye_Pilot") + new Vector3(0f, -0.05f, 0f);
		Vector3 val = eye - cockpitViewPoint.position;
		transform.position += val;
		R("pilot moved " + V(val) + "  eye " + V(cockpitViewPoint.position));
		Transform cockpitPart = Find("cockpit");
		Su34Cockpit ck = tpl.AddComponent<Su34Cockpit>();
		ck.aircraft = component;
		ck.kr = tpl.GetComponentInChildren<Cockpit>(true);
		ck.pilotBones = ArmBones(transform);
		Transform val2 = ((IEnumerable)transform).Cast<Transform>().FirstOrDefault((Transform c) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Expected Obj, but got Unknown
			return (Object)((Component)c).GetComponent<Animator>() != (Object)null;
		});
		if ((Object)val2 != (Object)null)
		{
			GameObject val3 = Object.Instantiate<GameObject>(((Component)val2).gameObject, transform.parent);
			((Object)val3).name = "Su34_navigator";
			val3.transform.position = val2.position + (E("Eye_Navigator") - E("Eye_Pilot"));
			val3.transform.rotation = val2.rotation;
			Collider[] componentsInChildren = val3.GetComponentsInChildren<Collider>(true);
			for (int num = 0; num < componentsInChildren.Length; num++)
			{
				Object.DestroyImmediate((Object)componentsInChildren[num]);
			}
			ck.navigator = val3;
			ck.navBones = ArmBones(val3.transform);
			R("navigator figure added");
		}
		ck.stickP = Pivot("Pilot", "Stick");
		ck.stickN = Pivot("Navigator", "Stick");
		ck.thrP = Pivot("Pilot", "Throttle");
		ck.thrN = Pivot("Navigator", "Throttle");
		ck.gripStickP = (((Object)(object)ck.stickP != (Object)null) ? ck.stickP.GetChild(ck.stickP.childCount - 1) : null);
		ck.gripStickN = (((Object)(object)ck.stickN != (Object)null) ? ck.stickN.GetChild(ck.stickN.childCount - 1) : null);
		ck.gripThrP = (((Object)(object)ck.thrP != (Object)null) ? ck.thrP.GetChild(ck.thrP.childCount - 1) : null);
		ck.gripThrN = (((Object)(object)ck.thrN != (Object)null) ? ck.thrN.GetChild(ck.thrN.childCount - 1) : null);
		Transform[] array = new Transform[4] { ck.gripStickP, ck.gripStickN, ck.gripThrP, ck.gripThrN };
		Transform[] array2 = array;
		foreach (Transform val4 in array2)
		{
			if ((Object)val4 != (Object)null && !((Object)val4).name.StartsWith("Su34_grip"))
			{
				R("!! grip order " + ((Object)val4).name);
			}
		}
		ck.crew = (from m in made
			where (m.o.flags & 0x20) != 0 && m.o.name.Contains("Seat")
			select m.go).ToArray();
		R($"controls: stickP {(Object)ck.stickP != (Object)null} stickN {(Object)ck.stickN != (Object)null} thrP {(Object)ck.thrP != (Object)null} thrN {(Object)ck.thrN != (Object)null}  seats {ck.crew.Length}");
		Step("gauges", () =>
		{
			BuildGauges(ck, cockpitPart, mats);
		});
		Step("hud", () =>
		{
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			BuildHud(ck, cockpitPart, mats, eye);
		});
		string[] array3 = new string[9] { "MFD_Pilot_Left", "MFD_Pilot_Right", "MFD_Nav_Left", "MFD_Nav_Center", "MFD_Nav_Right", "MFD_Console_Pilot", "MFD_Console_Navigator", "Display_ADI", "Display_Pilot_Strip" };
		ck.screenNames = array3;
		ck.screens = array3.Select((string n) => made.FirstOrDefault((Made m) => m.o.name == n)?.mr).ToArray();
		for (int num3 = 0; num3 < ck.screens.Length; num3++)
		{
			if ((Object)ck.screens[num3] != (Object)null)
			{
				((Renderer)ck.screens[num3]).sharedMaterial = mats.Screen(array3[num3]);
				Pack.Obj obj = pack.Get(array3[num3]);
				float num4;
				if (array3[num3].StartsWith("MFD_Console"))
				{
					num4 = 0.0045f;
				}
				else if (array3[num3].StartsWith("MFD_"))
				{
					num4 = 0.0062f;
				}
				else
				{
					num4 = ((array3[num3] == "Display_ADI") ? 0.003f : 0f);
				}
				if (obj != null && obj.n.Length != 0 && num4 > 0f)
				{
					Transform transform2 = ((Component)ck.screens[num3]).transform;
					transform2.position += obj.n[0].normalized * num4;
				}
			}
		}
		R($"screens: {ck.screens.Count((MeshRenderer s) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)s != (Object)null;
		})}/{array3.Length}");
		Transform Pivot(string who, string what)
		{
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			Made made2 = made.FirstOrDefault((Made m) => m.o.name == "Su34_" + what + "_" + who);
			if (made2 == null || !HasE("Pivot_" + what + "_" + who))
			{
				return null;
			}
			Transform transform3 = new GameObject("Su34_pivot_" + what + "_" + who).transform;
			transform3.SetParent(cockpitPart, false);
			transform3.position = E("Pivot_" + what + "_" + who);
			transform3.rotation = Quaternion.identity;
			made2.go.transform.SetParent(transform3, true);
			Transform transform4 = new GameObject("Su34_grip_" + what + "_" + who).transform;
			transform4.SetParent(transform3, false);
			transform4.position = E("Grip_" + what + "_" + who);
			return transform3;
		}
	}

	private static Transform[] ArmBones(Transform figure)
	{
		return new string[8] { "upperarm_R", "forearm_R", "hand_R", "upperarm_L", "forearm_L", "hand_L", "hand_R_end", "hand_L_end" }.Select((string x) => FindUnder(figure, x)).ToArray();
	}

	private static void BuildHud(Su34Cockpit ck, Transform cockpitPart, Materials mats, Vector3 eye)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected Obj, but got Unknown
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Expected Obj, but got Unknown
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0340: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0352: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_0378: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0391: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03da: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_040f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0414: Unknown result type (might be due to invalid IL or missing references)
		//IL_0425: Unknown result type (might be due to invalid IL or missing references)
		//IL_042a: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0440: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_046e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_048e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_050c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Expected Obj, but got Unknown
		//IL_052d: Unknown result type (might be due to invalid IL or missing references)
		//IL_053f: Unknown result type (might be due to invalid IL or missing references)
		//IL_058c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0591: Unknown result type (might be due to invalid IL or missing references)
		//IL_0598: Unknown result type (might be due to invalid IL or missing references)
		//IL_059d: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0606: Unknown result type (might be due to invalid IL or missing references)
		//IL_060c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0613: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Unknown result type (might be due to invalid IL or missing references)
		//IL_061d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0631: Unknown result type (might be due to invalid IL or missing references)
		//IL_0637: Unknown result type (might be due to invalid IL or missing references)
		//IL_063e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0643: Unknown result type (might be due to invalid IL or missing references)
		//IL_0648: Unknown result type (might be due to invalid IL or missing references)
		//IL_065c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0662: Unknown result type (might be due to invalid IL or missing references)
		//IL_0669: Unknown result type (might be due to invalid IL or missing references)
		//IL_066e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0673: Unknown result type (might be due to invalid IL or missing references)
		//IL_0687: Unknown result type (might be due to invalid IL or missing references)
		//IL_068d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0694: Unknown result type (might be due to invalid IL or missing references)
		//IL_0699: Unknown result type (might be due to invalid IL or missing references)
		//IL_069e: Unknown result type (might be due to invalid IL or missing references)
		Pack.Obj obj = pack.Get("HUD_Glass_1");
		if (obj == null || (Object)mats.Hud == (Object)null)
		{
			R("!! no HUD (glass or additive material missing)");
			return;
		}
		Vector3[] array = obj.v.Select((Vector3 p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			return p + OFF;
		}).ToArray();
		Vector3 c = Vector3.zero;
		Vector3[] array2 = array;
		Vector3[] array3 = array2;
		foreach (Vector3 val in array3)
		{
			c += val;
		}
		c /= (float)array.Length;
		Vector3 val2 = Vector3.zero;
		array2 = obj.n;
		Vector3[] array4 = array2;
		foreach (Vector3 val3 in array4)
		{
			val2 += val3;
		}
		val2.Normalize();
		if (Vector3.Dot(val2, eye - c) < 0f)
		{
			val2 = -val2;
		}
		Vector3 val4 = Vector3.ProjectOnPlane(Vector3.right, val2);
		Vector3 r = val4.normalized;
		val4 = Vector3.Cross(val2, r);
		Vector3 u = val4.normalized;
		if (u.y < 0f)
		{
			u = -u;
		}
		Vector2[] source = ((IEnumerable<Vector3>)array).Select((Func<Vector3, Vector2>)((Vector3 p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0003: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			return new Vector2(Vector3.Dot(p - c, r), Vector3.Dot(p - c, u));
		})).ToArray();
		float num3 = source.Min((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return q.x;
		});
		float num4 = source.Max((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return q.x;
		});
		float num5 = source.Min((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return q.y;
		});
		float num6 = source.Max((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return q.y;
		});
		Vector2 ctr = new Vector2(source.Average((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return q.x;
		}), source.Average((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return q.y;
		}));
		Vector2[] hudPoly = source.OrderBy((Vector2 q) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			return Mathf.Atan2(q.y - ctr.y, q.x - ctr.x);
		}).ToArray();
		Vector3 val5 = val2 * 0.0015f;
		Mesh val6 = new Mesh
		{
			name = "su34_hud"
		};
		val6.vertices = new Vector3[4]
		{
			c + r * num3 + u * num5 + val5,
			c + r * num4 + u * num5 + val5,
			c + r * num4 + u * num6 + val5,
			c + r * num3 + u * num6 + val5
		};
		val6.uv = new Vector2[4]
		{
			new Vector2(0f, 0f),
			new Vector2(1f, 0f),
			new Vector2(1f, 1f),
			new Vector2(0f, 1f)
		};
		val6.colors32 = new Color32[4]
		{
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue),
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue),
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue),
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue)
		};
		val6.triangles = new int[6] { 0, 1, 2, 0, 2, 3 };
		val6.RecalculateNormals();
		val6.RecalculateBounds();
		GameObject val7 = new GameObject("Su34_HUD")
		{
			layer = 14
		};
		val7.transform.SetParent(cockpitPart, true);
		val7.transform.position = Vector3.zero;
		val7.transform.rotation = Quaternion.identity;
		val7.AddComponent<MeshFilter>().sharedMesh = val6;
		MeshRenderer val8 = val7.AddComponent<MeshRenderer>();
		((Renderer)val8).sharedMaterial = mats.Hud;
		((Renderer)val8).shadowCastingMode = (ShadowCastingMode)0;
		((Renderer)val8).receiveShadows = false;
		ck.hud = val8;
		ck.hudEye = eye;
		ck.hudC = c;
		ck.hudR = r;
		ck.hudU = u;
		ck.hudN = val2;
		ck.hudRect = new Vector4(num3, num4, num5, num6);
		ck.hudPoly = hudPoly;
		R($"HUD: {num4 - num3:F3} x {num6 - num5:F3} m, view az {Ang(c + r * num3).x:F1}..{Ang(c + r * num4).x:F1} el {Ang(c + u * num5).y:F1}..{Ang(c + u * num6).y:F1} deg");
		Vector2 Ang(Vector3 p)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0003: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			Vector3 val9 = p - eye;
			float num7 = Mathf.Atan2(val9.x, val9.z) * 57.29578f;
			float y = val9.y;
			Vector2 val10 = new Vector2(val9.x, val9.z);
			return new Vector2(num7, Mathf.Atan2(y, val10.magnitude) * 57.29578f);
		}
	}

	private static void BuildGauges(Su34Cockpit ck, Transform cockpitPart, Materials mats)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_034d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		List<Transform> list = new List<Transform>();
		List<string> list2 = new List<string>();
		List<int> list3 = new List<int>();
		foreach (Pack.Gauge gauge in pack.gauges)
		{
			Vector3 val = gauge.o + OFF;
			Transform transform = new GameObject("Su34_gauge_" + gauge.kind).transform;
			transform.SetParent(cockpitPart, false);
			transform.position = val + gauge.z.normalized * 0.0012f;
			transform.rotation = Quaternion.LookRotation(gauge.z, gauge.y);
			if (gauge.kind == "hsi")
			{
				if (pack.rects.TryGetValue("g_hsi_card", out var value))
				{
					Mesh m = Disc("su34_hsi_card", gauge.r * 0.96f, value);
					GameObject val2 = MeshGo("Su34_hsi_card", transform, m, mats.Cockpit);
					list.Add(val2.transform);
					list2.Add("hsi");
					list3.Add(0);
				}
				Mesh m2 = Needle(gauge.r * 0.62f, gauge.r * 0.1f, gauge.r * 0.04f, 0f);
				MeshGo("Su34_hsi_lubber", transform, m2, mats.Yellow).transform.localPosition = new Vector3(0f, 0f, 0.0012f);
				continue;
			}
			int num = ((!(gauge.kind == "alt") && !(gauge.kind == "clock") && !(gauge.kind == "rpm")) ? 1 : 2);
			for (int i = 0; i < num; i++)
			{
				float len;
				if (i != 0)
				{
					len = ((gauge.kind == "rpm") ? (gauge.r * 0.66f) : (gauge.r * 0.52f));
				}
				else
				{
					len = gauge.r * 0.82f;
				}
				Mesh m3 = Needle(len, gauge.r * ((i == 0) ? 0.075f : 0.11f), gauge.r * 0.025f, gauge.r * 0.22f);
				GameObject val3 = MeshGo("Su34_needle_" + gauge.kind + i, transform, m3, mats.Needle);
				val3.transform.localPosition = new Vector3(0f, 0f, 0.0006f * (float)(i + 1));
				list.Add(val3.transform);
				list2.Add(gauge.kind);
				list3.Add(i);
			}
			Mesh m4 = Disc("su34_hub", gauge.r * 0.09f, Vector4.zero);
			MeshGo("Su34_hub", transform, m4, mats.Hub).transform.localPosition = new Vector3(0f, 0f, 0.0016f);
		}
		ck.needles = list.ToArray();
		ck.needleKinds = list2.ToArray();
		ck.needleHands = list3.ToArray();
		R(string.Format("gauges: {0} moving parts ({1})", list.Count, string.Join(",", list2.Distinct())));
	}

	private static GameObject MeshGo(string name, Transform parent, Mesh m, Material mat)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		GameObject val = new GameObject(name)
		{
			layer = 14
		};
		val.transform.SetParent(parent, false);
		val.AddComponent<MeshFilter>().sharedMesh = m;
		MeshRenderer val2 = val.AddComponent<MeshRenderer>();
		((Renderer)val2).sharedMaterial = mat;
		((Renderer)val2).shadowCastingMode = (ShadowCastingMode)0;
		return val;
	}

	private static Mesh Needle(float len, float w0, float w1, float tail)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Expected Obj, but got Unknown
		Vector3[] array = new Vector3[5]
		{
			new Vector3((0f - w0) / 2f, 0f - tail, 0f),
			new Vector3(w0 / 2f, 0f - tail, 0f),
			new Vector3(w1 / 2f, len, 0f),
			new Vector3((0f - w1) / 2f, len, 0f),
			new Vector3(0f, len + w1, 0f)
		};
		Mesh val = new Mesh
		{
			name = "su34_needle"
		};
		val.vertices = array;
		val.triangles = FrontTris(array, new int[9] { 0, 1, 2, 0, 2, 3, 3, 2, 4 });
		val.uv = array.Select((Vector3 p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			return Vector2.zero;
		}).ToArray();
		val.RecalculateNormals();
		val.RecalculateBounds();
		return val;
	}

	private static Mesh Disc(string name, float r, Vector4 rc, int seg = 40)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Expected Obj, but got Unknown
		List<Vector3> list = new List<Vector3> { Vector3.zero };
		List<Vector2> list2 = new List<Vector2>();
		float num = (rc.x + rc.z) / 2f;
		float num2 = (rc.y + rc.w) / 2f;
		float num3 = (rc.z - rc.x) / 2f * 0.985f;
		float num4 = (rc.w - rc.y) / 2f * 0.985f;
		list2.Add(new Vector2(num, num2));
		for (int i = 0; i < seg; i++)
		{
			float num5 = (float)Math.PI * 2f * (float)i / (float)seg;
			Vector3 val = new Vector3(Mathf.Cos(num5) * r, Mathf.Sin(num5) * r, 0f);
			list.Add(val);
			list2.Add(new Vector2(num - val.x / r * num3, num2 + val.y / r * num4));
		}
		List<int> list3 = new List<int>();
		for (int j = 0; j < seg; j++)
		{
			list3.Add(0);
			list3.Add(1 + j);
			list3.Add(1 + (j + 1) % seg);
		}
		Mesh val2 = new Mesh
		{
			name = name
		};
		val2.SetVertices(list);
		val2.SetUVs(0, list2);
		val2.triangles = FrontTris(list.ToArray(), list3.ToArray());
		val2.RecalculateNormals();
		val2.RecalculateBounds();
		return val2;
	}

	private static int[] FrontTris(Vector3[] v, int[] t)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		int[] array = (int[])t.Clone();
		for (int i = 0; i + 2 < array.Length; i += 3)
		{
			if (Vector3.Dot(Vector3.Cross(v[array[i + 1]] - v[array[i]], v[array[i + 2]] - v[array[i]]), Vector3.forward) < 0f)
			{
				int num = array[i + 1];
				array[i + 1] = array[i + 2];
				array[i + 2] = num;
			}
		}
		return array;
	}

	private static void SetupEffects(GameObject tpl)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Expected Obj, but got Unknown
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0565: Unknown result type (might be due to invalid IL or missing references)
		//IL_056a: Unknown result type (might be due to invalid IL or missing references)
		//IL_056e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0579: Expected Obj, but got Unknown
		//IL_05d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e4: Expected Obj, but got Unknown
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ac: Expected Obj, but got Unknown
		//IL_05b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Expected Obj, but got Unknown
		//IL_0611: Unknown result type (might be due to invalid IL or missing references)
		//IL_0616: Unknown result type (might be due to invalid IL or missing references)
		//IL_061b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0634: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Expected Obj, but got Unknown
		//IL_0785: Unknown result type (might be due to invalid IL or missing references)
		//IL_0790: Expected Obj, but got Unknown
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Expected Obj, but got Unknown
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_030d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Expected Obj, but got Unknown
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Expected Obj, but got Unknown
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0404: Expected Obj, but got Unknown
		//IL_0352: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_0376: Unknown result type (might be due to invalid IL or missing references)
		//IL_0497: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a2: Expected Obj, but got Unknown
		//IL_04ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0465: Unknown result type (might be due to invalid IL or missing references)
		//IL_0477: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		JetNozzle[] componentsInChildren = tpl.GetComponentsInChildren<JetNozzle>(true);
		Vector3 val = new Vector3(1.205f, 0.025f, -8.74f) + OFF;
		Vector3 val2 = new Vector3(-1.205f, 0.025f, -8.74f) + OFF;
		JetNozzle[] array = componentsInChildren;
		foreach (JetNozzle val3 in array)
		{
			Set(val3, "IRMin", 1.8f);
			Set(val3, "IRMax", 7.5f);
			Transform value = Traverse.Create((object)val3).Field("thrustTransform").GetValue<Transform>();
			float num2 = 0f;
			num2 = ((!((Object)value != (Object)null)) ? tpl.transform.InverseTransformPoint(((Component)val3).transform.position).x : tpl.transform.InverseTransformPoint(value.position).x);
			string text = ((num2 >= 0f) ? "R" : "L");
			Vector3 val4 = ((text == "L") ? val2 : val);
			if ((Object)value != (Object)null)
			{
				value.position = val4;
				value.rotation = tpl.transform.rotation;
			}
			object value2 = Traverse.Create((object)val3).Field("heatHaze").GetValue();
			if (value2 != null)
			{
				ParticleSystem value3 = Traverse.Create(value2).Field("system").GetValue<ParticleSystem>();
				if ((Object)value3 != (Object)null)
				{
					((Component)value3).transform.position = val4;
					((Component)value3).transform.rotation = tpl.transform.rotation;
					((Component)value3).gameObject.SetActive(true);
					if (!value3.isPlaying)
					{
						value3.Play();
					}
					R("heat haze " + text + " -> " + V(val4));
				}
			}
			if (!(Traverse.Create((object)val3).Field("afterburners").GetValue() is Array array2))
			{
				continue;
			}
			foreach (object item in array2)
			{
				Traverse val5 = Traverse.Create(item);
				Renderer value4 = val5.Field("flameRenderer").GetValue<Renderer>();
				Renderer value5 = val5.Field("nozzleGlowRenderer").GetValue<Renderer>();
				Transform value6 = val5.Field("thrustDirection").GetValue<Transform>();
				GameObject val6 = new GameObject($"Su34_FlameScaler_{text}_{num}");
				val6.transform.SetParent(tpl.transform, false);
				val6.transform.position = val4;
				val6.transform.rotation = tpl.transform.rotation;
				val6.transform.localScale = new Vector3(0.795f, 1.545f, 1.2f);
				if ((Object)value4 != (Object)null)
				{
					((Component)value4).gameObject.SetActive(true);
					value4.enabled = true;
					((Component)value4).transform.SetParent(val6.transform, false);
					((Component)value4).transform.localPosition = Vector3.zero;
					((Component)value4).transform.localRotation = Quaternion.identity;
					((Component)value4).transform.localScale = Vector3.one;
				}
				GameObject val7 = new GameObject($"Su34_GlowScaler_{text}_{num}");
				val7.transform.SetParent(tpl.transform, false);
				val7.transform.position = val4;
				val7.transform.rotation = tpl.transform.rotation;
				val7.transform.localScale = new Vector3(0.9f, 1.83f, 1f);
				if ((Object)value5 != (Object)null)
				{
					((Component)value5).gameObject.SetActive(true);
					value5.enabled = true;
					((Component)value5).transform.SetParent(val7.transform, false);
					((Component)value5).transform.localPosition = new Vector3((text == "L") ? (-0.046f) : 0.046f, 0.008f, 0f);
					((Component)value5).transform.localRotation = Quaternion.identity;
					((Component)value5).transform.localScale = Vector3.one;
				}
				if ((Object)value6 != (Object)null)
				{
					value6.position = val4;
					value6.rotation = tpl.transform.rotation;
				}
				num++;
			}
		}
		R($"afterburner: circularized {num} authentic nozzle flame/glow & heat haze to Su-34 exits");
		string[] array3 = new string[2] { "L", "R" };
		string[] array4 = array3;
		foreach (string text2 in array4)
		{
			Transform val8 = Find("thrustTransform_" + text2);
			Vector3 position = E("Thrust_" + text2);
			if ((Object)val8 != (Object)null)
			{
				val8.position = position;
				Transform val9 = FindUnder(val8, "heat_haze_" + text2);
				if ((Object)val9 != (Object)null)
				{
					val9.position = position;
				}
			}
			Transform val10 = Find("navlight_" + text2 + "_effects");
			if ((Object)val10 != (Object)null)
			{
				val10.position = new Vector3((text2 == "L") ? (-7.375f) : 7.375f, 0.495f, -2.45f) + OFF;
				R("navlight " + text2 + " -> " + V(val10.position));
			}
			Move("wingtipvortex_" + text2, "WingtipVortex_" + text2);
			Move("wingVapor_" + text2, "WingVapor_" + text2);
			Move("flareEjector_" + text2, "Countermeasures_" + text2);
		}
		float num3 = 12100f;
		FuelTank[] componentsInChildren2 = tpl.GetComponentsInChildren<FuelTank>(true);
		float num4 = 0f;
		FuelTank[] array5 = componentsInChildren2;
		foreach (FuelTank o in array5)
		{
			num4 += Get<float>(o, "fuelCapacity");
		}
		float num5 = ((num4 > 0f) ? (num3 / num4) : 1.4756f);
		float num6 = 0f;
		FuelTank[] array6 = componentsInChildren2;
		foreach (FuelTank o2 in array6)
		{
			Mul(o2, "fuelCapacity", num5);
			num6 += Get<float>(o2, "fuelCapacity");
		}
		R($"fuel: calibrated to real-world Su-34 capacity: {num6:F0} kg (x{num5:F3})");
		Radar componentInChildren = tpl.GetComponentInChildren<Radar>(true);
		if ((Object)componentInChildren != (Object)null)
		{
			componentInChildren.RadarParameters.maxRange *= 1.25f;
			componentInChildren.RadarParameters.maxSignal *= 1.2f;
			Traverse.Create((object)componentInChildren).Field("jamTolerance").SetValue((object)0.85f);
			Traverse.Create((object)componentInChildren).Field("radarCone").SetValue((object)75f);
		}
	}

	private static void Move(string kr, string emp)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		Transform val = Find(kr);
		if ((Object)val == (Object)null || !HasE(emp))
		{
			R("!! move " + kr + " -> " + emp + " failed");
		}
		else
		{
			val.position = E(emp);
		}
	}

	private static void SetupWeapons(GameObject tpl)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected Obj, but got Unknown
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Expected Obj, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		WeaponManager weaponManager = tpl.GetComponent<Aircraft>().weaponManager;
		if ((Object)weaponManager == (Object)null || weaponManager.hardpointSets == null)
		{
			R("!! no weapon manager");
			return;
		}
		weaponManager.hardpointSets = weaponManager.hardpointSets.Where((HardpointSet s) => s != null && s.name != "Dorsal Mount").ToArray();
		HardpointSet[] hardpointSets = weaponManager.hardpointSets;
		HardpointSet[] array = hardpointSets;
		foreach (HardpointSet val in array)
		{
			for (int num2 = 0; num2 < val.hardpoints.Count; num2++)
			{
				Hardpoint val2 = val.hardpoints[num2];
				if ((Object)(val2?.transform) == (Object)null)
				{
					continue;
				}
				string text = ((val2.transform.position.x < 0f) ? "L" : "R");
				Vector3? val3 = null;
				bool flag = false;
				switch (val.name)
				{
				case "Internal Cannon":
					val3 = E("Gun_Muzzle") + new Vector3(0f, 0f, 0.05f);
					break;
				case "Forward Weapon Bay":
					val3 = new Vector3(0f, Belly(1f) - 0.02f, 1f) + new Vector3(0f, OFF.y, OFF.z);
					flag = true;
					break;
				case "Rear Weapon Bay":
					val3 = new Vector3(0f, Belly(-2f) - 0.02f, -2f) + new Vector3(0f, OFF.y, OFF.z);
					flag = true;
					break;
				case "Side Weapon Bays":
					val3 = Pylon(text + "1");
					flag = true;
					break;
				case "Outer Wing Pylons":
					val3 = Pylon(text + "3");
					break;
				default:
					if (((Object)val2.transform).name.StartsWith("hardpoint_pylon_") && ((Object)val2.transform).name.EndsWith("1"))
					{
						val3 = Pylon(text + "2");
					}
					else if (((Object)val2.transform).name.StartsWith("hardpoint_pylon_") && ((Object)val2.transform).name.EndsWith("2"))
					{
						val3 = Pylon(text + "3");
					}
					break;
				case "Tail Hook":
					break;
				}
				if (val3.HasValue)
				{
					val2.transform.position = val3.Value;
					if (flag)
					{
						val2.bayDoors = new BayDoor[0];
						val2.doorOpenDuration = 0f;
					}
					R($"hardpoint {val.name}[{num2}] {((Object)val2.transform).name} -> {V(val3.Value)}");
				}
			}
		}
		AddOuterPylons(tpl, weaponManager);
		RelocateGun(tpl);
		static float Belly(float rawZ)
		{
			List<Vector2> list = pack.belly.OrderBy((Vector2 b) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return Mathf.Abs(b.x - rawZ);
			}).Take(2).ToList();
			if (list.Count != 0)
			{
				return list.Min((Vector2 p) =>
				{
					//IL_0001: Unknown result type (might be due to invalid IL or missing references)
					return p.y;
				});
			}
			return 0.08f;
		}
		static Vector3 Pylon(string n)
		{
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			return E("Su34_Pylon_" + n + "_Mount");
		}
	}

	private static void RelocateGun(GameObject tpl)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Expected Obj, but got Unknown
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Expected Obj, but got Unknown
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Expected Obj, but got Unknown
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = new Vector3(1.15f, 0.68f, 4.35f) + OFF;
		if (pack.emps.TryGetValue("Gun_Muzzle", out var value))
		{
			value.pos = new Vector3(1.15f, 0.68f, 4.35f);
			value.fwd = Vector3.forward;
			value.up = Vector3.up;
		}
		Vector3 val2 = (HasE("Gun_Muzzle") ? E("Gun_Muzzle") : val);
		int num = 0;
		int num2 = 0;
		Gun[] componentsInChildren = tpl.GetComponentsInChildren<Gun>(true);
		Gun[] array = componentsInChildren;
		foreach (Gun o in array)
		{
			num2++;
			Transform[] array2 = Get<Transform[]>(o, "muzzles");
			if (array2 != null)
			{
				Transform[] array3 = array2;
				Transform[] array4 = array3;
				foreach (Transform val3 in array4)
				{
					if ((Object)val3 != (Object)null)
					{
						val3.position = val2;
						val3.rotation = tpl.transform.rotation;
						num++;
					}
				}
			}
			ParticleSystem[] array5 = Get<ParticleSystem[]>(o, "muzzleParticles");
			if (array5 != null)
			{
				ParticleSystem[] array6 = array5;
				ParticleSystem[] array7 = array6;
				foreach (ParticleSystem val4 in array7)
				{
					if ((Object)val4 != (Object)null)
					{
						((Component)val4).transform.position = val2;
						((Component)val4).transform.rotation = tpl.transform.rotation;
					}
				}
			}
			Transform val5 = Get<Transform>(o, "ejectionTransform");
			if ((Object)val5 != (Object)null)
			{
				val5.position = val2 + new Vector3(0.08f, -0.15f, -0.5f);
			}
		}
		R($"gun: {num2} gun(s), {num} muzzle(s) -> Su-34 gun port {V(val2)}");
	}

	private static void AddOuterPylons(GameObject tpl, WeaponManager wm)
	{
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Expected Obj, but got Unknown
		HardpointSet val = wm.hardpointSets.FirstOrDefault((HardpointSet s) => s != null && s.name == "Outer Wing Pylons");
		if (val == null || val.hardpoints == null || val.hardpoints.Count < 2)
		{
			R("!! outer pylon source set not found");
			return;
		}
		FieldInfo pylonField = AccessTools.Field(typeof(Hardpoint), "pylonOptions");
		Array emptyPylons = Array.CreateInstance(pylonField.FieldType.GetElementType(), 0);
		Hardpoint val2 = val.hardpoints.First((Hardpoint h) =>
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Expected Obj, but got Unknown
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			return (Object)h.transform != (Object)null && h.transform.position.x < 0f;
		});
		Hardpoint val3 = val.hardpoints.First((Hardpoint h) =>
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Expected Obj, but got Unknown
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			return (Object)h.transform != (Object)null && h.transform.position.x > 0f;
		});
		HardpointSet val4 = new HardpointSet
		{
			name = "Outer Wing Pylons II",
			weaponOptions = val.weaponOptions,
			precludingHardpointSets = new List<byte>(),
			hardpoints = new List<Hardpoint>
			{
				MakeHp(val2, "L4"),
				MakeHp(val3, "R4")
			}
		};
		wm.hardpointSets = CollectionExtensions.AddToArray<HardpointSet>(wm.hardpointSets, val4);
		R($"added outer wing station (2 hardpoints) with {val4.weaponOptions?.Count ?? 0} weapon options");
		Hardpoint MakeHp(Hardpoint val6, string pylon)
		{
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Expected Obj, but got Unknown
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Expected Obj, but got Unknown
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_0079: Unknown result type (might be due to invalid IL or missing references)
			//IL_0084: Expected Obj, but got Unknown
			//IL_009e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00af: Expected Obj, but got Unknown
			Vector3 position = E("Su34_Pylon_" + pylon + "_Mount");
			GameObject val5 = new GameObject("Su34_hardpoint_" + pylon);
			val5.transform.SetParent(((Object)val6.part != (Object)null) ? ((Component)val6.part).transform : tpl.transform, false);
			val5.transform.position = position;
			val5.transform.rotation = (((Object)val6.transform != (Object)null) ? val6.transform.rotation : tpl.transform.rotation);
			Hardpoint val7 = new Hardpoint();
			val7.transform = val5.transform;
			val7.part = val6.part;
			val7.bayDoors = new BayDoor[0];
			val7.doorOpenDuration = 0f;
			val7.Pylon = null;
			val7.Plug = null;
			val7.BuiltInWeapons = new Weapon[0];
			val7.BuiltInTurrets = new Turret[0];
			val7.HardpointIndex = -1;
			Hardpoint val8 = val7;
			pylonField.SetValue(val8, emptyPylons);
			return val8;
		}
	}

	private static void SetupDebris(GameObject tpl, List<Made> made)
	{
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		List<IGrouping<string, Made>> list = (from m in made
			where (m.o.flags & 0x10) != 0
			group m by m.o.surf).ToList();
		List<Transform> list2 = new List<Transform>();
		List<int> list3 = new List<int>();
		List<bool> list4 = new List<bool>();
		List<Vector3> list5 = new List<Vector3>();
		List<UnitPart> list6 = new List<UnitPart>();
		foreach (IGrouping<string, Made> item in list)
		{
			Transform attach = item.First().attach;
			UnitPart componentInParent = ((Component)attach).GetComponentInParent<UnitPart>(true);
			int num = list6.IndexOf(componentInParent);
			if (num < 0)
			{
				list6.Add(componentInParent);
				num = list6.Count - 1;
			}
			Bounds bounds = item.First().o.bounds;
			foreach (Made item2 in item)
			{
				bounds.Encapsulate(item2.o.bounds);
			}
			Transform transform = new GameObject("Su34_chunk_" + item.Key.Replace(':', '_')).transform;
			transform.SetParent(attach, false);
			transform.position = bounds.center + OFF;
			transform.rotation = Quaternion.identity;
			foreach (Made item3 in item)
			{
				item3.go.transform.SetParent(transform, true);
			}
			list2.Add(transform);
			list3.Add(num);
			list5.Add(bounds.size);
			list4.Add(item: false);
		}
		for (int num2 = 0; num2 < list6.Count; num2++)
		{
			int num3 = -1;
			float num4 = float.MaxValue;
			for (int num5 = 0; num5 < list2.Count; num5++)
			{
				if (list3[num5] == num2)
				{
					Vector3 val = list2[num5].position - ((Component)list6[num2]).transform.position;
					float sqrMagnitude = val.sqrMagnitude;
					if (sqrMagnitude < num4)
					{
						num4 = sqrMagnitude;
						num3 = num5;
					}
				}
			}
			if (num3 >= 0)
			{
				list4[num3] = true;
			}
		}
		Su34Debris su34Debris = tpl.AddComponent<Su34Debris>();
		su34Debris.aircraft = tpl.GetComponent<Aircraft>();
		su34Debris.parts = list6.ToArray();
		su34Debris.chunks = list2.ToArray();
		su34Debris.chunkPart = list3.ToArray();
		su34Debris.core = list4.ToArray();
		su34Debris.sizes = list5.ToArray();
		su34Debris.enabledDebris = true;
		R($"debris: {list2.Count} chunks on {list6.Count} parts");
	}

	private static void SetupLod(GameObject tpl, List<Made> made)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Expected Obj, but got Unknown
		LODGroup component = tpl.GetComponent<LODGroup>();
		if ((Object)component == (Object)null)
		{
			return;
		}
		LOD[] lODs = component.GetLODs();
		if (lODs.Length == 0)
		{
			return;
		}
		List<Renderer> list = (from r in tpl.GetComponentsInChildren<MeshRenderer>(true)
			where ((Object)r).name.StartsWith("Su34_")
			select r).Select((Func<MeshRenderer, Renderer>)((MeshRenderer r) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Expected Obj, but got Unknown
			return (Renderer)r;
		})).ToList();
		List<Renderer> list2 = made.Where((Made m) => (m.o.flags & 1) != 0 || m.o.kind == 2).Select((Func<Made, Renderer>)((Made m) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Renderer)m.mr;
		})).ToList();
		MeshRenderer[] componentsInChildren = tpl.GetComponentsInChildren<MeshRenderer>(true);
		MeshRenderer[] array = componentsInChildren;
		foreach (MeshRenderer val in array)
		{
			if (((Object)val).name.StartsWith("Su34_flame_"))
			{
				list2.Add((Renderer)val);
			}
		}
		lODs[0].renderers = lODs[0].renderers.Where((Renderer r) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)r != (Object)null;
		}).Concat(list).Distinct()
			.ToArray();
		if (lODs.Length > 1)
		{
			lODs[1].renderers = lODs[1].renderers.Where((Renderer r) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Expected Obj, but got Unknown
				return (Object)r != (Object)null;
			}).Concat(list2).Distinct()
				.ToArray();
		}
		component.SetLODs(lODs);
		component.RecalculateBounds();
		R($"LOD0 +{list.Count}, LOD1 +{list2.Count}");
	}

	private static void SetupRuntime(GameObject tpl, List<Made> made)
	{
		Su34Runtime su34Runtime = tpl.AddComponent<Su34Runtime>();
		su34Runtime.aircraft = tpl.GetComponent<Aircraft>();
		List<Made> source = made.Where((Made m) => m.o.mats.Contains(0)).ToList();
		su34Runtime.skin = ((IEnumerable<Made>)source).Select((Func<Made, Renderer>)((Made m) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Renderer)m.mr;
		})).ToArray();
		su34Runtime.skinParts = source.Select((Made m) => ((Component)m.go.transform).GetComponentInParent<UnitPart>(true)).ToArray();
		su34Runtime.gameShader = Materials.GameSkin;
	}

	private static void SetupFlightModel(GameObject tpl, LandingGear[] gears)
	{
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Expected Obj, but got Unknown
		//IL_04ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d0: Unknown result type (might be due to invalid IL or missing references)
		float num = Mathf.Clamp(1.45f, 0.5f, 3f);
		float num2 = Mathf.Clamp(0.85f, 0.3f, 1.5f);
		float num3 = Mathf.Clamp(1.2f, 0.5f, 2f);
		float num4 = Mathf.Lerp(1f, num3 * num3, 0.6f);
		float num5 = Mathf.Lerp(1f, num3 * num3, 0.12f);
		float num6 = 0f;
		float num7 = 0f;
		UnitPart[] componentsInChildren = tpl.GetComponentsInChildren<UnitPart>(true);
		UnitPart[] array = componentsInChildren;
		foreach (UnitPart val in array)
		{
			num6 += val.mass;
			val.mass *= num;
			num7 += val.mass;
			string text = ((Object)val).name.ToLowerInvariant();
			if (text.Contains("cockpit") || text.Contains("cabin") || text.Contains("nose"))
			{
				Traverse val2 = Traverse.Create((object)val).Field("armorProperties");
				if (val2.FieldExists())
				{
					val2.Field("pierceArmor").SetValue((object)45f);
					val2.Field("pierceTolerance").SetValue((object)25f);
					val2.Field("blastArmor").SetValue((object)120f);
					val2.Field("blastTolerance").SetValue((object)12f);
				}
				val.hitPoints = 250f;
			}
			AeroPart val3 = (AeroPart)((val is AeroPart) ? val : null);
			if ((Object)(object)val3 == (Object)null)
			{
				continue;
			}
			Mul(val3, "wingArea", num4);
			val3.dragArea *= num5;
			if (!(Traverse.Create((object)val3).Field("joints").GetValue() is Array array2))
			{
				continue;
			}
			foreach (object item in array2)
			{
				if (item != null)
				{
					Mul(item, "breakForce", num * num3 * 1.2f);
					Mul(item, "breakTorque", num * num3 * num3 * 1.2f);
				}
			}
		}
		ControlSurface[] componentsInChildren2 = tpl.GetComponentsInChildren<ControlSurface>(true);
		ControlSurface[] array3 = componentsInChildren2;
		foreach (ControlSurface o in array3)
		{
			Mul(o, "pitchRange", Mathf.Lerp(1f, num2, 0.7f));
			Mul(o, "rollRange", num2);
			Mul(o, "yawRange", Mathf.Lerp(1f, num2, 0.5f));
		}
		float num8 = Mathf.Clamp(1.7f, 0.5f, 2.5f);
		float num9 = 0f;
		float num10 = 0f;
		int num11 = 0;
		Turbojet[] componentsInChildren3 = tpl.GetComponentsInChildren<Turbojet>(true);
		Turbojet[] array4 = componentsInChildren3;
		foreach (Turbojet val4 in array4)
		{
			Set<Vector3>(val4, "thrustVectoring", Vector3.zero);
			num9 += val4.maxThrust;
			num10 += Get<float>(val4, "maxSpeed");
			num11++;
			val4.maxThrust *= num8;
			Set(val4, "maxSpeed", 528f);
		}
		if (num11 > 0)
		{
			R($"engines: {num11}x  base maxThrust/engine {num9 / (float)num11:F0} -> {num9 / (float)num11 * num8:F0} N, Vmax {528f:F0} m/s (1900 km/h)");
		}
		ControlsFilter[] componentsInChildren4 = tpl.GetComponentsInChildren<ControlsFilter>(true);
		for (int l = 0; l < componentsInChildren4.Length; l++)
		{
			object value = Traverse.Create((object)componentsInChildren4[l]).Field("flyByWire").GetValue();
			if (value != null)
			{
				Set(value, "gLimitPositive", 7.5f);
				Mul(value, "maxRollSpeed", num2);
				Mul(value, "maxRollAngularVel", num2);
				Mul(value, "maxPitchAngularVel", Mathf.Lerp(1f, num2, 0.8f));
				Set(value, "alphaLimiter", 22f);
				Mul(value, "cornerSpeed", 1.15f);
				Set<Vector3>(value, "inputSmoothing", new Vector3(0.06f, 0.05f, 0.05f) / num2);
			}
		}
		foreach (LandingGear o2 in gears)
		{
			Mul(o2, "foldSpeed", Mathf.Clamp(0.5f, 0.2f, 2f));
			Mul(o2, "springRate", num);
			Mul(o2, "dampingRate", num);
			Mul(o2, "mass", num);
		}
		R($"flight model: mass {num6:F0} -> {num7:F0} kg, wing area x{num4:F2}, drag x{num5:F2}, thrust x{num8}, agility {num2}, no TVC, g limit 7.5, gear speed x{0.5f}");
	}

	private static void SetupParameters(AircraftParameters par, AircraftParameters donor)
	{
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Expected Obj, but got Unknown
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Expected Obj, but got Unknown
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Expected Obj, but got Unknown
		par.aircraftGLimit = 7.5f;
		par.cornerSpeed = donor.cornerSpeed * 1.12f;
		par.turningRadius = donor.turningRadius * 1.4f;
		par.takeoffSpeed = donor.takeoffSpeed * 1.1f;
		par.takeoffDistance = donor.takeoffDistance * 1.3f;
		par.landingSpeed = donor.landingSpeed * 1.08f;
		par.approachSpeed = donor.approachSpeed * 1.08f;
		float maxSpeed = par.maxSpeed;
		par.maxSpeed = 528f;
		R($"maxSpeed: donor {maxSpeed:F0} -> {par.maxSpeed:F0} m/s (1900 km/h); cornerSpeed {par.cornerSpeed:F0}");
		AssetReferenceLiveryData assetReference = donor.liveries.FirstOrDefault((Livery l) => l != null && l.assetReference != null)?.assetReference;
		List<Livery> list = new List<Livery>();
		for (int num = 0; num < Materials.SkinLabels.Length; num++)
		{
			list.Add(new Livery
			{
				name = Materials.SkinLabels[num],
				faction = GetFaction(Materials.SkinFactions[num]),
				assetReference = assetReference
			});
		}
		par.liveries = list;
		R(string.Format("liveries: {0} (3 neutral, 2 Boscali, 2 Primeva); faction lookup Boscali={1} Primeva={2}", list.Count, (Object)GetFaction("Boscali") != (Object)null, (Object)GetFaction("Primeva") != (Object)null));
	}

	private static Faction GetFaction(string name)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Expected Obj, but got Unknown
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Expected Obj, but got Unknown
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Expected Obj, but got Unknown
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Expected Obj, but got Unknown
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Expected Obj, but got Unknown
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Expected Obj, but got Unknown
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		if (factionMap.TryGetValue(name, out var value))
		{
			return value;
		}
		Faction val = null;
		try
		{
			val = FactionRegistry.FactionFromName(name);
		}
		catch
		{
		}
		if ((Object)val == (Object)null)
		{
			try
			{
				val = GameAssets.i?.defaultFactions?.FirstOrDefault((Faction x) =>
				{
					//IL_0001: Unknown result type (might be due to invalid IL or missing references)
					//IL_000c: Expected Obj, but got Unknown
					return (Object)x != (Object)null && x.factionName == name;
				});
			}
			catch
			{
			}
		}
		if ((Object)val == (Object)null)
		{
			try
			{
				Encyclopedia i = Encyclopedia.i;
				if ((Object)i != (Object)null)
				{
					foreach (AircraftDefinition item in i.aircraft)
					{
						List<Livery> list = item?.aircraftParameters?.liveries;
						if (list == null)
						{
							continue;
						}
						foreach (Livery item2 in list)
						{
							if ((Object)(item2?.faction) != (Object)null && item2.faction.factionName == name)
							{
								val = item2.faction;
								break;
							}
						}
						if (!((Object)val != (Object)null))
						{
							continue;
						}
						break;
					}
				}
			}
			catch
			{
			}
		}
		if ((Object)val == (Object)null)
		{
			val = ScriptableObject.CreateInstance<Faction>();
			val.factionName = name;
			((Object)val).name = "Su34_faction_" + name;
			R("   faction '" + name + "': synthesized (game object not resolvable at load)");
		}
		else
		{
			R("   faction '" + name + "': resolved from game");
		}
		factionMap[name] = val;
		return val;
	}

	private static void SetupCanopy(GameObject tpl)
	{
		Canopy[] componentsInChildren = tpl.GetComponentsInChildren<Canopy>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(Traverse.Create((object)componentsInChildren[i]).Field("canopyHinges").GetValue() is Array array))
			{
				continue;
			}
			foreach (object item in array)
			{
				if (item != null)
				{
					Set(item, "hingeAngle", 0f);
				}
			}
		}
		R("canopy fixed shut (opens only on ejection)");
	}

	private static void ApplyScale(GameObject tpl, LandingGear[] gears, float k)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Expected Obj, but got Unknown
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Expected Obj, but got Unknown
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		if (Mathf.Abs(k - 1f) < 0.001f)
		{
			return;
		}
		root.localScale = Vector3.one * k;
		foreach (LandingGear o in gears)
		{
			Mul(o, "suspensionTravel", k);
			Mul(o, "maxCompression", k);
			Mul(o, "wheelRadius", k);
			Mul(o, "extendedDrag", k * k);
		}
		Su34Gear[] components = tpl.GetComponents<Su34Gear>();
		for (int j = 0; j < components.Length; j++)
		{
			components[j].scale = k;
		}
		WeaponManager weaponManager = tpl.GetComponent<Aircraft>().weaponManager;
		HashSet<Transform> hashSet = new HashSet<Transform>();
		if ((Object)weaponManager != (Object)null)
		{
			HardpointSet[] hardpointSets = weaponManager.hardpointSets;
			for (int l = 0; l < hardpointSets.Length; l++)
			{
				foreach (Hardpoint hardpoint in hardpointSets[l].hardpoints)
				{
					if ((Object)(hardpoint?.transform) != (Object)null && hashSet.Add(hardpoint.transform))
					{
						hardpoint.transform.localScale = hardpoint.transform.localScale / k;
					}
				}
			}
		}
		R($"scaled x{k}");
	}
}
