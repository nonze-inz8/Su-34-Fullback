using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Su34;

public class Su34Gear : MonoBehaviour
{
	public LandingGear gear;

	public Aircraft aircraft;

	public Transform[] parts;

	public int[] flags;

	public Vector3[] sPos;

	public Vector3[] centers;

	public Quaternion[] sRot;

	public float[] frames;

	public float radius = 0.4f;

	public float scale = 1f;

	public float doorCloseDur = 2.2f;

	public float doorOpenDur = 1f;

	public float[] doorMap;

	public Vector3 steerPivot;

	private const float GEAR_END = 123f;

	private const float DOOR_END = 180f;

	private static readonly AccessTools.FieldRef<LandingGear, float> fold = AccessTools.FieldRefAccess<LandingGear, float>("foldAmount");

	private static readonly AccessTools.FieldRef<LandingGear, float> comp = AccessTools.FieldRefAccess<LandingGear, float>("compressionDistance");

	private static readonly AccessTools.FieldRef<LandingGear, float> wspeed = AccessTools.FieldRefAccess<LandingGear, float>("wheelSpeed");

	private static readonly AccessTools.FieldRef<LandingGear, float> steer = AccessTools.FieldRefAccess<LandingGear, float>("steeringAngle");

	private LandingGear.GearState last = (LandingGear.GearState)(-1);

	private float spin;

	private float lastFrame = -1f;

	private float shownF;

	private float doorProgress;

	private bool broken;

	private bool fInit;

	private float DoorFrame(float t)
	{
		if (doorMap == null || doorMap.Length < 2)
		{
			return 123f + Mathf.Clamp01(t) * 57f;
		}
		float num = Mathf.Clamp01(t) * (float)(doorMap.Length - 1);
		int num2 = (int)num;
		if (num2 >= doorMap.Length - 1)
		{
			return doorMap[doorMap.Length - 1];
		}
		return Mathf.Lerp(doorMap[num2], doorMap[num2 + 1], num - (float)num2);
	}

	private void LateUpdate()
	{
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Expected I4, but got Unknown
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Invalid comparison between Unknown and I4
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected Obj, but got Unknown
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0354: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_039f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0402: Unknown result type (might be due to invalid IL or missing references)
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_040e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0410: Unknown result type (might be due to invalid IL or missing references)
		//IL_0412: Unknown result type (might be due to invalid IL or missing references)
		//IL_0417: Unknown result type (might be due to invalid IL or missing references)
		//IL_041c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Unknown result type (might be due to invalid IL or missing references)
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_042b: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Unknown result type (might be due to invalid IL or missing references)
		//IL_042f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0431: Unknown result type (might be due to invalid IL or missing references)
		//IL_0433: Unknown result type (might be due to invalid IL or missing references)
		//IL_0435: Unknown result type (might be due to invalid IL or missing references)
		//IL_043a: Unknown result type (might be due to invalid IL or missing references)
		//IL_043f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0444: Unknown result type (might be due to invalid IL or missing references)
		//IL_0446: Unknown result type (might be due to invalid IL or missing references)
		//IL_0448: Unknown result type (might be due to invalid IL or missing references)
		//IL_044a: Unknown result type (might be due to invalid IL or missing references)
		//IL_044f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_047c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0481: Unknown result type (might be due to invalid IL or missing references)
		//IL_0483: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_0487: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_048e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0493: Unknown result type (might be due to invalid IL or missing references)
		//IL_0498: Unknown result type (might be due to invalid IL or missing references)
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_049e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04be: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c3: Unknown result type (might be due to invalid IL or missing references)
		if (parts == null || (Object)(object)aircraft == (Object)null)
		{
			return;
		}
		if ((Object)(object)gear == (Object)null)
		{
			if (broken)
			{
				return;
			}
			broken = true;
			for (int i = 0; i < parts.Length; i++)
			{
				if ((flags[i] & 8) == 0 && (Object)parts[i] != (Object)null)
				{
					((Component)parts[i]).gameObject.SetActive(false);
				}
			}
			return;
		}
		LandingGear.GearState gearState = aircraft.gearState;
		if (gearState != last)
		{
			last = gearState;
		}
		float num = fold.Invoke(gear);
		float num2;
		switch ((int)gearState - 1)
		{
		case 0:
			doorProgress = Mathf.MoveTowards(doorProgress, 1f, Time.deltaTime / Mathf.Max(0.01f, doorCloseDur));
			num2 = DoorFrame(doorProgress);
			break;
		case 2:
			if (num < 0.999f)
			{
				doorProgress = 0f;
				num2 = num * 123f;
			}
			else
			{
				doorProgress = Mathf.MoveTowards(doorProgress, 1f, Time.deltaTime / Mathf.Max(0.01f, doorCloseDur));
				num2 = DoorFrame(doorProgress);
			}
			break;
		case 3:
		{
			doorProgress = Mathf.MoveTowards(doorProgress, 0f, Time.deltaTime / Mathf.Max(0.01f, doorOpenDur));
			float num3 = DoorFrame(doorProgress);
			float num4 = num * 123f;
			num2 = ((doorProgress > 0.001f) ? num3 : num4);
			break;
		}
		default:
			doorProgress = 0f;
			num2 = num * 123f;
			break;
		}
		if (!fInit)
		{
			if ((int)gearState == 1 || num >= 0.99f)
			{
				doorProgress = 1f;
				num2 = 180f;
			}
			else
			{
				doorProgress = 0f;
				num2 = num * 123f;
			}
			shownF = num2;
			fInit = true;
		}
		else
		{
			shownF = Mathf.MoveTowards(shownF, num2, 80f * Time.deltaTime);
		}
		num2 = shownF;
		bool flag = num2 < 2f;
		float num5 = (flag ? (comp.Invoke(gear) / Mathf.Max(0.01f, scale)) : 0f);
		float num6 = (flag ? steer.Invoke(gear) : 0f);
		if (flag)
		{
			spin = (spin + wspeed.Invoke(gear) / (6.28318f * radius * scale) * 360f * Time.deltaTime) % 360f;
		}
		if (!flag && Mathf.Abs(num2 - lastFrame) < 0.01f)
		{
			return;
		}
		lastFrame = num2;
		int num7 = frames.Length;
		float num8 = ((frames.Length > 1) ? (frames[1] - frames[0]) : 1f);
		float num9 = Mathf.Clamp(num2 / num8, 0f, (float)num7 - 1.001f);
		int num10 = (int)num9;
		float num11 = num9 - (float)num10;
		Quaternion val = Quaternion.AngleAxis(num6, Vector3.up);
		for (int j = 0; j < parts.Length; j++)
		{
			Transform val2 = parts[j];
			if (!((Object)(object)val2 == (Object)null))
			{
				int num12 = j * num7;
				Vector3 val3 = Vector3.Lerp(sPos[num12 + num10], sPos[num12 + num10 + 1], num11);
				Quaternion val4 = Quaternion.Slerp(sRot[num12 + num10], sRot[num12 + num10 + 1], num11);
				int num13 = flags[j];
				if ((num13 & 4) != 0 && spin != 0f)
				{
					Vector3 val5 = val4 * centers[j] + val3;
					Vector3 val6 = val4 * Vector3.right;
					Quaternion val7 = Quaternion.AngleAxis(spin, val6);
					val3 = val5 + val7 * (val3 - val5);
					val4 = val7 * val4;
				}
				if ((num13 & 2) != 0 && num6 != 0f)
				{
					Vector3 val8 = new Vector3(steerPivot.x, 0f, steerPivot.z);
					val3 = val8 + val * (val3 - val8);
					val4 = val * val4;
				}
				if ((num13 & 1) != 0 && num5 > 0f)
				{
					val3 += Vector3.up * num5;
				}
				val2.localPosition = val3;
				val2.localRotation = val4;
			}
		}
	}

	public Su34Gear()
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
	}
}
