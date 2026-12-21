using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Su34;

public class Su34Cockpit : MonoBehaviour
{
	public Aircraft aircraft;

	public Cockpit kr;

	public Transform[] pilotBones;

	public Transform[] navBones;

	public GameObject navigator;

	public Transform stickP;

	public Transform stickN;

	public Transform thrP;

	public Transform thrN;

	public Transform gripStickP;

	public Transform gripStickN;

	public Transform gripThrP;

	public Transform gripThrN;

	public GameObject[] crew;

	public Transform[] needles;

	public string[] needleKinds;

	public int[] needleHands;

	public string[] screenNames;

	public MeshRenderer[] screens;

	public MeshRenderer hud;

	public Vector3 hudEye;

	public Vector3 hudC;

	public Vector3 hudR;

	public Vector3 hudU;

	public Vector3 hudN;

	public Vector4 hudRect;

	public Vector2[] hudPoly;

	private Quaternion rSP;

	private Quaternion rSN;

	private Quaternion rTP;

	private Quaternion rTN;

	private Vector3 pTP;

	private Vector3 pTN;

	private float[] cur;

	private bool isLocal;

	private bool ejectedDone;

	private bool started;

	private float nextLocal;

	internal float altitude;

	internal float vs;

	internal float gLoad;

	internal float gMax;

	internal float aoa;

	internal float heading;

	internal float pitch;

	internal float roll;

	internal float mach;

	internal float kmh;

	internal float fuelFlow;

	internal float cabinAlt;

	private float lastFuel = -1f;

	private float lastFuelT;

	internal UnitPart[] sysParts;

	internal static readonly string[] SysNames = new string[10] { "nose", "cockpit", "fuselage_F", "fuselage_R", "wing1_L", "wing1_R", "engine_L", "engine_R", "tail_L", "tail_R" };

	internal static readonly string[] SysLabels = new string[10] { "NOSE", "CKPT", "FUS F", "FUS R", "WING L", "WING R", "ENG L", "ENG R", "TAIL L", "TAIL R" };

	private Vector3 lastV;

	private float lastT;

	private Vector3[] palmP;

	private Vector3[] palmN;

	private static readonly Dictionary<Mesh, Vector3[]> palmCache = new Dictionary<Mesh, Vector3[]>();

	private void Start()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Expected Obj, but got Unknown
		if ((Object)(object)stickP != (Object)null)
		{
			rSP = stickP.localRotation;
		}
		if ((Object)(object)stickN != (Object)null)
		{
			rSN = stickN.localRotation;
		}
		if ((Object)(object)thrP != (Object)null)
		{
			rTP = thrP.localRotation;
			pTP = thrP.localPosition;
		}
		if ((Object)(object)thrN != (Object)null)
		{
			rTN = thrN.localRotation;
			pTN = thrN.localPosition;
		}
		cur = new float[needles?.Length ?? 0];
		UnitPart[] all = (((Object)aircraft != (Object)null) ? ((Component)aircraft).GetComponentsInChildren<UnitPart>(true) : new UnitPart[0]);
		sysParts = SysNames.Select((string n) => all.FirstOrDefault((UnitPart p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)p != (Object)null && ((Object)p).name == n;
		})).ToArray();
		started = true;
	}

	private void LateUpdate()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected Obj, but got Unknown
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Expected Obj, but got Unknown
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Expected Obj, but got Unknown
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Expected Obj, but got Unknown
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Expected Obj, but got Unknown
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Expected Obj, but got Unknown
		if (!started || (Object)aircraft == (Object)null)
		{
			return;
		}
		float time = Time.time;
		if (time >= nextLocal)
		{
			nextLocal = time + 1f;
			try
			{
				isLocal = GameManager.IsLocalAircraft(aircraft);
			}
			catch
			{
				isLocal = false;
			}
		}
		if (!ejectedDone && aircraft.pilots != null && aircraft.pilots.Length != 0 && (Object)aircraft.pilots[0] != (Object)null && aircraft.pilots[0].ejected)
		{
			Ejected();
		}
		bool flag = isLocal;
		if (!flag)
		{
			Camera main = Camera.main;
			int num;
			if ((Object)main != (Object)null)
			{
				Vector3 val = ((Component)main).transform.position - ((Component)this).transform.position;
				num = ((val.sqrMagnitude < 8100f) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			flag = (byte)num != 0;
		}
		if (!flag)
		{
			if ((Object)hud != (Object)null && ((Renderer)hud).enabled)
			{
				((Renderer)hud).enabled = false;
			}
			return;
		}
		Sample();
		ControlInputs inputs = aircraft.GetInputs();
		if (inputs != null)
		{
			Controls(inputs);
		}
		Needles();
		if (!ejectedDone && inputs != null)
		{
			if (palmP == null)
			{
				palmP = Palms(((Component)aircraft.pilots[0]).transform, pilotBones);
				palmN = (((Object)navigator != (Object)null) ? Palms(navigator.transform, navBones) : palmP);
			}
			Arms(pilotBones, gripStickP, gripThrP, palmP);
			if ((Object)navigator != (Object)null && navigator.activeSelf)
			{
				Arms(navBones, gripStickN, gripThrN, palmN);
			}
		}
		if ((Object)hud != (Object)null && ((Renderer)hud).enabled != (isLocal && !ejectedDone))
		{
			((Renderer)hud).enabled = isLocal && !ejectedDone;
		}
		if (!isLocal)
		{
			return;
		}
		try
		{
			Displays.Tick(this);
		}
		catch (Exception e)
		{
			Displays.Fail(e);
		}
	}

	private void Ejected()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected Obj, but got Unknown
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Expected Obj, but got Unknown
		ejectedDone = true;
		if ((Object)navigator != (Object)null)
		{
			navigator.SetActive(false);
		}
		if (crew != null)
		{
			GameObject[] array = crew;
			GameObject[] array2 = array;
			foreach (GameObject val in array2)
			{
				if ((Object)val != (Object)null)
				{
					val.SetActive(false);
				}
			}
		}
		try
		{
			SkinnedMeshRenderer[] componentsInChildren = ((Component)aircraft.pilots[0]).GetComponentsInChildren<SkinnedMeshRenderer>(true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				((Renderer)componentsInChildren[j]).enabled = false;
			}
		}
		catch
		{
		}
	}

	private void Sample()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Expected Obj, but got Unknown
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Expected Obj, but got Unknown
		Transform transform = ((Component)aircraft).transform;
		float num = 0f;
		try
		{
			num = Datum.LocalSeaY;
		}
		catch
		{
		}
		altitude = transform.position.y - num;
		Rigidbody rb = ((Unit)aircraft).rb;
		Vector3 val = (((Object)rb != (Object)null) ? rb.linearVelocity : (transform.forward * ((Unit)aircraft).speed));
		vs = Mathf.Lerp(vs, val.y, 0.2f);
		kmh = ((Unit)aircraft).speed * 3.6f;
		mach = ((Unit)aircraft).speed / Mathf.Max(290f, -0.005f * altitude + 340f);
		float num2 = aircraft.gForce;
		if (float.IsNaN(num2) || num2 == 0f)
		{
			float num3 = Time.time - lastT;
			if (num3 > 0.001f)
			{
				num2 = Vector3.Dot((val - lastV) / num3 + Vector3.up * 9.81f, transform.up) / 9.81f;
			}
			lastV = val;
			lastT = Time.time;
		}
		gLoad = Mathf.Lerp(gLoad, num2, 0.25f);
		if (((Unit)aircraft).radarAlt > 2f)
		{
			gMax = Mathf.Max(gMax, gLoad);
		}
		Vector3 forward = transform.forward;
		heading = Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * 57.29578f, 360f);
		pitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * 57.29578f;
		roll = Mathf.Atan2(0f - transform.right.y, transform.up.y) * 57.29578f;
		aoa = ((val.sqrMagnitude > 25f) ? (Mathf.Atan2(0f - Vector3.Dot(val, transform.up), Vector3.Dot(val, forward)) * 57.29578f) : 0f);
		bool flag = sysParts == null || (Object)sysParts[1] == (Object)null || (sysParts[1].hitPoints > 40f && !sysParts[1].IsDetached());
		ref float reference = ref cabinAlt;
		float num4;
		if (flag)
		{
			num4 = ((altitude < 2000f) ? altitude : Mathf.Min(7000f, 2000f + (altitude - 2000f) * 0.3f));
		}
		else
		{
			num4 = altitude;
		}
		reference = num4;
		float fuelQuantity = aircraft.GetFuelQuantity();
		if (lastFuel < 0f)
		{
			lastFuel = fuelQuantity;
			lastFuelT = Time.time;
		}
		else if (Time.time - lastFuelT > 2f)
		{
			float num5 = (lastFuel - fuelQuantity) / (Time.time - lastFuelT) * 60f;
			if (num5 >= 0f)
			{
				fuelFlow = Mathf.Lerp(fuelFlow, num5, 0.5f);
			}
			lastFuel = fuelQuantity;
			lastFuelT = Time.time;
		}
	}

	internal float Rpm(int i)
	{
		List<IEngine> engines = aircraft.engines;
		if (engines == null || i >= engines.Count || engines[i] == null)
		{
			return 0f;
		}
		try
		{
			return engines[i].GetRPMRatio() * 100f;
		}
		catch
		{
			return 0f;
		}
	}

	internal float Thrust(int i)
	{
		List<IEngine> engines = aircraft.engines;
		if (engines == null || i >= engines.Count || engines[i] == null)
		{
			return 0f;
		}
		try
		{
			return engines[i].GetThrust() / 1000f;
		}
		catch
		{
			return 0f;
		}
	}

	private void Controls(ControlInputs inp)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		Quaternion val = Quaternion.Euler(Mathf.Clamp(inp.pitch, -1f, 1f) * 12f, 0f, (0f - Mathf.Clamp(inp.roll, -1f, 1f)) * 12f);
		if ((Object)(object)stickP != (Object)null)
		{
			stickP.localRotation = rSP * val;
		}
		if ((Object)(object)stickN != (Object)null)
		{
			stickN.localRotation = rSN * val;
		}
		float num = Mathf.Clamp01(inp.throttle);
		Quaternion val2 = Quaternion.Euler(Mathf.Lerp(-5f, 7f, num), 0f, 0f);
		Vector3 val3 = Vector3.forward * Mathf.Lerp(-0.06f, 0.06f, num);
		if ((Object)(object)thrP != (Object)null)
		{
			thrP.localRotation = rTP * val2;
			thrP.localPosition = pTP + val3;
		}
		if ((Object)(object)thrN != (Object)null)
		{
			thrN.localRotation = rTN * val2;
			thrN.localPosition = pTN + val3;
		}
	}

	private static float Sweep(float v, float v0, float v1)
	{
		return -135f + 270f * Mathf.Clamp01((v - v0) / (v1 - v0));
	}

	private void Needles()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Expected Obj, but got Unknown
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		if (needles == null)
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		for (int i = 0; i < needles.Length; i++)
		{
			Transform val = needles[i];
			if (!((Object)val == (Object)null))
			{
				float num = needleKinds[i] switch
				{
					"speed" => Sweep(kmh, 0f, 1400f), 
					"alt" => (needleHands[i] == 0) ? (Mathf.Repeat(altitude, 1000f) / 1000f * 360f) : (Mathf.Repeat(Mathf.Max(0f, altitude), 10000f) / 10000f * 360f), 
					"vario" => Sweep(vs, -30f, 30f), 
					"rpm" => Sweep(Rpm(needleHands[i]), 0f, 110f), 
					"cabin" => Sweep(cabinAlt / 1000f, 0f, 10f), 
					"hsi" => 0f - heading, 
					_ => 0f, 
				};
				cur[i] = Mathf.LerpAngle(cur[i], num, 1f - Mathf.Exp(-10f * deltaTime));
				val.localRotation = Quaternion.AngleAxis(cur[i], Vector3.forward);
			}
		}
	}

	private static Vector3[] Palms(Transform figure, Transform[] b)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Expected Obj, but got Unknown
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] array = new Vector3[2];
		if ((Object)figure == (Object)null || b == null || b.Length < 8)
		{
			return array;
		}
		SkinnedMeshRenderer[] componentsInChildren = ((Component)figure).GetComponentsInChildren<SkinnedMeshRenderer>(true);
		SkinnedMeshRenderer[] array2 = componentsInChildren;
		foreach (SkinnedMeshRenderer val in array2)
		{
			Mesh sharedMesh = val.sharedMesh;
			Transform[] bones = val.bones;
			if ((Object)sharedMesh == (Object)null || bones == null)
			{
				continue;
			}
			int num = Array.IndexOf(bones, b[2]);
			int num2 = Array.IndexOf(bones, b[5]);
			if (num >= 0 || num2 >= 0)
			{
				if (palmCache.TryGetValue(sharedMesh, out var value))
				{
					return value;
				}
				if (sharedMesh.isReadable)
				{
					Vector3[] vertices = sharedMesh.vertices;
					BoneWeight[] boneWeights = sharedMesh.boneWeights;
					Matrix4x4[] bindposes = sharedMesh.bindposes;
					array[0] = PalmOf(vertices, boneWeights, bindposes, num, b[6]);
					array[1] = PalmOf(vertices, boneWeights, bindposes, num2, b[7]);
				}
				palmCache[sharedMesh] = array;
				Su34Plugin.Log.LogInfo((object)$"Su-34 crew hands: palm R {array[0]} L {array[1]} (mesh readable {sharedMesh.isReadable})");
				return array;
			}
		}
		return array;
	}

	private static Vector3 PalmOf(Vector3[] vs, BoneWeight[] bw, Matrix4x4[] bp, int bi, Transform end)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected Obj, but got Unknown
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected Obj, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_032a: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0338: Unknown result type (might be due to invalid IL or missing references)
		//IL_033d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0342: Unknown result type (might be due to invalid IL or missing references)
		//IL_0344: Unknown result type (might be due to invalid IL or missing references)
		//IL_0345: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0354: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_035a: Unknown result type (might be due to invalid IL or missing references)
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_0368: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_038e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		if (bi < 0 || bw == null || bw.Length != vs.Length || bi >= bp.Length)
		{
			return Vector3.zero;
		}
		Vector3 val;
		Vector3 val2;
		if ((Object)end != (Object)null)
		{
			val = end.localPosition;
			if (val.sqrMagnitude > 1E-12f)
			{
				val = end.localPosition;
				val2 = val.normalized;
				goto IL_007b;
			}
		}
		val2 = Vector3.up;
		goto IL_007b;
		IL_007b:
		Vector3 val3 = val2;
		float num;
		if (!((Object)end != (Object)null))
		{
			num = 1f;
		}
		else
		{
			val = end.localPosition;
			num = val.magnitude;
		}
		float num2 = num;
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < vs.Length; i++)
		{
			BoneWeight val4 = bw[i];
			if (((val4.boneIndex0 == bi) ? val4.weight0 : ((val4.boneIndex1 == bi) ? val4.weight1 : ((val4.boneIndex2 == bi) ? val4.weight2 : ((val4.boneIndex3 == bi) ? val4.weight3 : 0f)))) > 0.5f)
			{
				list.Add(bp[bi].MultiplyPoint3x4(vs[i]));
			}
		}
		if (list.Count < 10)
		{
			return Vector3.zero;
		}
		Vector3 val5 = Vector3.zero;
		foreach (Vector3 item in list)
		{
			val5 += item;
		}
		val5 /= (float)list.Count;
		val = Vector3.Cross(val3, (Mathf.Abs(val3.x) < 0.9f) ? Vector3.right : Vector3.forward);
		Vector3 normalized = val.normalized;
		Vector3 val6 = Vector3.Cross(val3, normalized);
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		foreach (Vector3 item2 in list)
		{
			float num8 = Vector3.Dot(item2, normalized);
			float num9 = Vector3.Dot(item2, val6);
			num6 += num8;
			num7 += num9;
		}
		num6 /= (float)list.Count;
		num7 /= (float)list.Count;
		foreach (Vector3 item3 in list)
		{
			float num10 = Vector3.Dot(item3, normalized) - num6;
			float num11 = Vector3.Dot(item3, val6) - num7;
			num3 += num10 * num10;
			num4 += num11 * num11;
			num5 += num10 * num11;
		}
		float num12 = 0.5f * Mathf.Atan2(2f * num5, num3 - num4);
		Vector3 val7 = normalized * Mathf.Cos(num12) + val6 * Mathf.Sin(num12);
		val = Vector3.Cross(val3, val7);
		Vector3 normalized2 = val.normalized;
		Vector3 val8 = normalized * num6 + val6 * num7;
		if (val8.magnitude > 0.18f * num2)
		{
			return val8.normalized;
		}
		return normalized2 * ((Vector3.Dot(val8, normalized2) >= 0f) ? 1f : (-1f));
	}

	private void Arms(Transform[] b, Transform stick, Transform thr, Vector3[] palms)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected Obj, but got Unknown
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Expected Obj, but got Unknown
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		if (b != null && b.Length >= 6)
		{
			Transform transform = ((Component)aircraft).transform;
			float x = transform.lossyScale.x;
			Vector3 val;
			if ((Object)stick != (Object)null && (Object)(object)b[0] != (Object)null && (Object)(object)b[1] != (Object)null && (Object)(object)b[2] != (Object)null)
			{
				val = stick.TransformDirection(new Vector3(-0.12f, 0.05f, 1f));
				Vector3 normalized = val.normalized;
				val = stick.TransformDirection(new Vector3(-1f, 0f, 0.1f));
				Vector3 normalized2 = val.normalized;
				Hand(b[0], b[1], b[2], (b.Length > 6) ? b[6] : null, stick.position, normalized, normalized2, (palms != null) ? palms[0] : Vector3.zero, 0.034f * x, transform.right * 0.5f - transform.up * 0.9f - transform.forward * 0.1f);
			}
			if ((Object)thr != (Object)null && (Object)(object)b[3] != (Object)null && (Object)(object)b[4] != (Object)null && (Object)(object)b[5] != (Object)null)
			{
				val = thr.TransformDirection(new Vector3(0.12f, 0f, 1f));
				Vector3 normalized3 = val.normalized;
				val = thr.TransformDirection(new Vector3(1f, -0.25f, 0.05f));
				Vector3 normalized4 = val.normalized;
				Hand(b[3], b[4], b[5], (b.Length > 7) ? b[7] : null, thr.position + transform.up * 0.008f * x, normalized3, normalized4, (palms != null) ? palms[1] : Vector3.zero, 0.036f * x, -transform.right * 0.7f - transform.up * 0.7f - transform.forward * 0.1f);
			}
		}
	}

	private static void Hand(Transform upper, Transform fore, Transform hand, Transform end, Vector3 grip, Vector3 dir, Vector3 palm, Vector3 palmLocal, float back, Vector3 pole)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected Obj, but got Unknown
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Expected Obj, but got Unknown
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		float num;
		Vector3 val;
		if (!((Object)end != (Object)null))
		{
			num = 0.09f * hand.lossyScale.x;
		}
		else
		{
			val = end.position - hand.position;
			num = val.magnitude;
		}
		float num2 = num;
		if (num2 < 0.0001f)
		{
			num2 = 0.09f;
		}
		TwoBone(upper, fore, hand, grip - dir * num2 * 0.5f - palm * back, pole);
		if ((Object)end == (Object)null)
		{
			return;
		}
		Vector3 val2 = end.position - hand.position;
		if (val2.sqrMagnitude < 1E-10f)
		{
			return;
		}
		hand.rotation = Quaternion.FromToRotation(val2, dir) * hand.rotation;
		if (!(palmLocal.sqrMagnitude < 0.5f))
		{
			val = end.position - hand.position;
			Vector3 normalized = val.normalized;
			Vector3 val3 = Vector3.ProjectOnPlane(hand.TransformDirection(palmLocal), normalized);
			Vector3 val4 = Vector3.ProjectOnPlane(palm, normalized);
			if (val3.sqrMagnitude > 1E-06f && val4.sqrMagnitude > 1E-06f)
			{
				hand.rotation = Quaternion.FromToRotation(val3, val4) * hand.rotation;
			}
		}
	}

	private static void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		Vector3 position = a.position;
		Vector3 position2 = b.position;
		Vector3 position3 = c.position;
		Vector3 val = position2 - position;
		float magnitude = val.magnitude;
		val = position3 - position2;
		float magnitude2 = val.magnitude;
		if (!(magnitude < 0.0001f) && !(magnitude2 < 0.0001f))
		{
			Vector3 val2 = target - position;
			float num = Mathf.Clamp(val2.magnitude, Mathf.Abs(magnitude - magnitude2) + 0.001f, (magnitude + magnitude2) * 0.999f);
			Vector3 normalized = val2.normalized;
			Vector3 val3 = Vector3.Cross(normalized, pole);
			if (!(val3.sqrMagnitude < 1E-08f))
			{
				val3.Normalize();
				float num2 = Mathf.Acos(Mathf.Clamp((magnitude * magnitude + num * num - magnitude2 * magnitude2) / (2f * magnitude * num), -1f, 1f)) * 57.29578f;
				Vector3 val4 = position + Quaternion.AngleAxis(num2, val3) * normalized * magnitude;
				a.rotation = Quaternion.FromToRotation(position2 - position, val4 - position) * a.rotation;
				position2 = b.position;
				position3 = c.position;
				b.rotation = Quaternion.FromToRotation(position3 - position2, position + normalized * num - position2) * b.rotation;
			}
		}
	}
}
