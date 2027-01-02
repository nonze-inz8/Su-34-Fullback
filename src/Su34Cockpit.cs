using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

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
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected Obj, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Expected Obj, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Expected Obj, but got Unknown
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)stickP != (Object)null)
		{
			rSP = stickP.localRotation;
		}
		if ((Object)stickN != (Object)null)
		{
			rSN = stickN.localRotation;
		}
		if ((Object)thrP != (Object)null)
		{
			rTP = thrP.localRotation;
			pTP = thrP.localPosition;
		}
		if ((Object)thrN != (Object)null)
		{
			rTN = thrN.localRotation;
			pTN = thrN.localPosition;
		}
		cur = new float[needles?.Length ?? 0];
		UnitPart[] all = (((Object)(object)aircraft != (Object)null) ? ((Component)aircraft).GetComponentsInChildren<UnitPart>(true) : new UnitPart[0]);
		sysParts = SysNames.Select((string n) => all.FirstOrDefault((UnitPart p) => (Object)(object)p != (Object)null && ((Object)p).name == n)).ToArray();
		started = true;
	}

	private void LateUpdate()
	{
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		if (!started || (Object)(object)aircraft == (Object)null)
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
		if (!ejectedDone && aircraft.pilots != null && aircraft.pilots.Length != 0 && (Object)(object)aircraft.pilots[0] != (Object)null && aircraft.pilots[0].ejected)
		{
			Ejected();
		}
		bool flag = isLocal;
		if (!flag)
		{
			Camera main = Camera.main;
			int num;
			if ((Object)(object)main != (Object)null)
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
			if ((Object)(object)hud != (Object)null && ((Renderer)hud).enabled)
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
				palmN = (((Object)(object)navigator != (Object)null) ? Palms(navigator.transform, navBones) : palmP);
			}
			Arms(pilotBones, gripStickP, gripThrP, palmP);
			if ((Object)(object)navigator != (Object)null && navigator.activeSelf)
			{
				Arms(navBones, gripStickN, gripThrN, palmN);
			}
		}
		if ((Object)(object)hud != (Object)null && ((Renderer)hud).enabled != (isLocal && !ejectedDone))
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
		ejectedDone = true;
		if ((Object)(object)navigator != (Object)null)
		{
			navigator.SetActive(false);
		}
		if (crew != null)
		{
			GameObject[] array = crew;
			foreach (GameObject val in array)
			{
				if ((Object)(object)val != (Object)null)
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
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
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
		Vector3 val = (((Object)(object)rb != (Object)null) ? rb.linearVelocity : (transform.forward * ((Unit)aircraft).speed));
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
		bool num4 = sysParts == null || (Object)(object)sysParts[1] == (Object)null || (sysParts[1].hitPoints > 40f && !sysParts[1].IsDetached());
		ref float reference = ref cabinAlt;
		float num5;
		if (num4)
		{
			num5 = ((altitude < 2000f) ? altitude : Mathf.Min(7000f, 2000f + (altitude - 2000f) * 0.3f));
		}
		else
		{
			num5 = altitude;
		}
		reference = num5;
		float fuelQuantity = aircraft.GetFuelQuantity();
		if (lastFuel < 0f)
		{
			lastFuel = fuelQuantity;
			lastFuelT = Time.time;
		}
		else if (Time.time - lastFuelT > 2f)
		{
			float num6 = (lastFuel - fuelQuantity) / (Time.time - lastFuelT) * 60f;
			if (num6 >= 0f)
			{
				fuelFlow = Mathf.Lerp(fuelFlow, num6, 0.5f);
			}
			lastFuel = fuelQuantity;
			lastFuelT = Time.time;
		}
	}

	private Turbojet[] cachedJets;

	private void EnsureJets()
	{
		if (cachedJets != null && cachedJets.Length > 0) return;
		if (aircraft != null)
		{
			cachedJets = aircraft.GetComponentsInChildren<Turbojet>(true);
		}
	}

	internal float Rpm(int i)
	{
		if (aircraft == null) return 0f;
		try
		{
			List<IEngine> engines = aircraft.engines;
			if (engines != null && i < engines.Count && engines[i] != null)
			{
				float r = engines[i].GetRPMRatio() * 100f;
				if (r > 0.1f) return r;
			}
			List<IEngine> states = aircraft.engineStates;
			if (states != null && i < states.Count && states[i] != null)
			{
				float r = states[i].GetRPMRatio() * 100f;
				if (r > 0.1f) return r;
			}
			EnsureJets();
			if (cachedJets != null && i < cachedJets.Length && cachedJets[i] != null)
			{
				float r = cachedJets[i].GetRPMRatio() * 100f;
				if (r > 0.1f) return r;
			}
			ControlInputs inp = aircraft.GetInputs();
			if (inp != null && inp.throttle > 0.01f)
			{
				return Mathf.Lerp(55f, 104f, Mathf.Clamp01(inp.throttle));
			}
		}
		catch
		{
		}
		return 0f;
	}

	internal float Thrust(int i)
	{
		if (aircraft == null) return 0f;
		try
		{
			List<IEngine> engines = aircraft.engines;
			if (engines != null && i < engines.Count && engines[i] != null)
			{
				float t = engines[i].GetThrust() / 1000f;
				if (t > 0.1f) return t;
			}
			List<IEngine> states = aircraft.engineStates;
			if (states != null && i < states.Count && states[i] != null)
			{
				float t = states[i].GetThrust() / 1000f;
				if (t > 0.1f) return t;
			}
			EnsureJets();
			if (cachedJets != null && i < cachedJets.Length && cachedJets[i] != null)
			{
				float t = cachedJets[i].GetThrust() / 1000f;
				if (t > 0.1f) return t;
			}
			ControlInputs inp = aircraft.GetInputs();
			if (inp != null && inp.throttle > 0.01f)
			{
				return Mathf.Clamp01(inp.throttle) * 125f;
			}
		}
		catch
		{
		}
		return 0f;
	}

	private void Controls(ControlInputs inp)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected Obj, but got Unknown
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Expected Obj, but got Unknown
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Expected Obj, but got Unknown
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Expected Obj, but got Unknown
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		Quaternion val = Quaternion.Euler(Mathf.Clamp(inp.pitch, -1f, 1f) * 12f, 0f, (0f - Mathf.Clamp(inp.roll, -1f, 1f)) * 12f);
		if ((Object)stickP != (Object)null)
		{
			stickP.localRotation = rSP * val;
		}
		if ((Object)stickN != (Object)null)
		{
			stickN.localRotation = rSN * val;
		}
		float num = Mathf.Clamp01(inp.throttle);
		Quaternion val2 = Quaternion.Euler(Mathf.Lerp(-5f, 7f, num), 0f, 0f);
		Vector3 val3 = Vector3.forward * Mathf.Lerp(-0.06f, 0.06f, num);
		if ((Object)thrP != (Object)null)
		{
			thrP.localRotation = rTP * val2;
			thrP.localPosition = pTP + val3;
		}
		if ((Object)thrN != (Object)null)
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
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		if (needles == null)
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		for (int i = 0; i < needles.Length; i++)
		{
			Transform val = needles[i];
			if (!((Object)(object)val == (Object)null))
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
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] array = new Vector3[2];
		if ((Object)(object)figure == (Object)null || b == null || b.Length < 8)
		{
			return array;
		}
		SkinnedMeshRenderer[] componentsInChildren = ((Component)figure).GetComponentsInChildren<SkinnedMeshRenderer>(true);
		foreach (SkinnedMeshRenderer obj in componentsInChildren)
		{
			Mesh sharedMesh = obj.sharedMesh;
			Transform[] bones = obj.bones;
			if ((Object)(object)sharedMesh == (Object)null || bones == null)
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
				else
				{
					array[0] = FallbackPalm(b[2], b[6]);
					array[1] = FallbackPalm(b[5], b[7]);
				}
				palmCache[sharedMesh] = array;
				return array;
			}
		}
		return array;
	}

	private static Vector3 FallbackPalm(Transform hand, Transform end)
	{
		if ((Object)(object)hand != (Object)null && hand.childCount > 0)
		{
			Vector3 sum = Vector3.zero;
			int cnt = 0;
			for (int i = 0; i < hand.childCount; i++)
			{
				Transform ch = hand.GetChild(i);
				if ((Object)(object)ch != (Object)null && (Object)(object)ch != (Object)(object)end)
				{
					sum += ch.localPosition;
					cnt++;
				}
			}
			if (cnt > 0 && sum.sqrMagnitude > 1E-5f)
			{
				return sum / cnt;
			}
		}
		return new Vector3(0f, 0.08f, 0f);
	}

	private static Vector3 PalmOf(Vector3[] vs, BoneWeight[] bw, Matrix4x4[] bp, int bi, Transform end)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0315: Unknown result type (might be due to invalid IL or missing references)
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		if (bi < 0 || bw == null || bw.Length != vs.Length || bi >= bp.Length)
		{
			return Vector3.zero;
		}
		Vector3 val;
		Vector3 val2;
		if ((Object)(object)end != (Object)null)
		{
			val = end.localPosition;
			if (val.sqrMagnitude > 1E-12f)
			{
				val = end.localPosition;
				val2 = val.normalized;
				goto IL_0053;
			}
		}
		val2 = Vector3.up;
		goto IL_0053;
		IL_0053:
		Vector3 val3 = val2;
		float num;
		if (!((Object)(object)end != (Object)null))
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
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected Obj, but got Unknown
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Expected Obj, but got Unknown
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected Obj, but got Unknown
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Expected Obj, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Expected Obj, but got Unknown
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Expected Obj, but got Unknown
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		if (b != null && b.Length >= 6)
		{
			Transform transform = ((Component)aircraft).transform;
			float x = transform.lossyScale.x;
			Vector3 val;
			if ((Object)(object)stick != (Object)null && (Object)b[0] != (Object)null && (Object)b[1] != (Object)null && (Object)b[2] != (Object)null)
			{
				val = stick.TransformDirection(new Vector3(-0.12f, 0.05f, 1f));
				Vector3 normalized = val.normalized;
				val = stick.TransformDirection(new Vector3(-1f, 0f, 0.1f));
				Vector3 normalized2 = val.normalized;
				Hand(b[0], b[1], b[2], (b.Length > 6) ? b[6] : null, stick.position, normalized, normalized2, (palms != null) ? palms[0] : Vector3.zero, 0.034f * x, transform.right * 0.5f - transform.up * 0.9f - transform.forward * 0.1f);
			}
			if ((Object)(object)thr != (Object)null && (Object)b[3] != (Object)null && (Object)b[4] != (Object)null && (Object)b[5] != (Object)null)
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
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		float num;
		Vector3 val;
		if (!((Object)(object)end != (Object)null))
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
		if ((Object)(object)end == (Object)null)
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
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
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
