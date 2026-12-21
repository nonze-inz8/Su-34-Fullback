using HarmonyLib;
using UnityEngine;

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
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Expected I4, but got Unknown
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Invalid comparison between Unknown and I4
		//IL_03d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03de: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0401: Expected Obj, but got Unknown
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0432: Unknown result type (might be due to invalid IL or missing references)
		//IL_0439: Unknown result type (might be due to invalid IL or missing references)
		//IL_043e: Unknown result type (might be due to invalid IL or missing references)
		//IL_044b: Unknown result type (might be due to invalid IL or missing references)
		//IL_045d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0464: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_0496: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_052e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0533: Unknown result type (might be due to invalid IL or missing references)
		//IL_0535: Unknown result type (might be due to invalid IL or missing references)
		//IL_0537: Unknown result type (might be due to invalid IL or missing references)
		//IL_0539: Unknown result type (might be due to invalid IL or missing references)
		//IL_053b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0540: Unknown result type (might be due to invalid IL or missing references)
		//IL_0545: Unknown result type (might be due to invalid IL or missing references)
		//IL_054a: Unknown result type (might be due to invalid IL or missing references)
		//IL_054c: Unknown result type (might be due to invalid IL or missing references)
		//IL_054e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0550: Unknown result type (might be due to invalid IL or missing references)
		//IL_0555: Unknown result type (might be due to invalid IL or missing references)
		//IL_0589: Unknown result type (might be due to invalid IL or missing references)
		//IL_0593: Unknown result type (might be due to invalid IL or missing references)
		//IL_0571: Unknown result type (might be due to invalid IL or missing references)
		//IL_0573: Unknown result type (might be due to invalid IL or missing references)
		//IL_057a: Unknown result type (might be due to invalid IL or missing references)
		//IL_057f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0584: Unknown result type (might be due to invalid IL or missing references)
		if (parts == null || (Object)aircraft == (Object)null)
		{
			return;
		}
		if ((Object)gear == (Object)null)
		{
			if (broken)
			{
				return;
			}
			broken = true;
			for (int i = 0; i < parts.Length; i++)
			{
				if ((flags[i] & 8) == 0 && (Object)(object)parts[i] != (Object)null)
				{
					((Component)parts[i]).gameObject.SetActive(false);
				}
			}
			return;
		}
		GearState gearState = aircraft.gearState;
		if (gearState != last)
		{
			last = gearState;
		}
		float num = fold.Invoke(gear);
		GearState val = gearState;
		GearState val2 = val;
		float num2;
		switch ((int)val2 - 1)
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
		Quaternion val3 = Quaternion.AngleAxis(num6, Vector3.up);
		for (int j = 0; j < parts.Length; j++)
		{
			Transform val4 = parts[j];
			if (!((Object)val4 == (Object)null))
			{
				int num12 = j * num7;
				Vector3 val5 = Vector3.Lerp(sPos[num12 + num10], sPos[num12 + num10 + 1], num11);
				Quaternion val6 = Quaternion.Slerp(sRot[num12 + num10], sRot[num12 + num10 + 1], num11);
				int num13 = flags[j];
				if ((num13 & 4) != 0 && spin != 0f)
				{
					Vector3 val7 = val6 * centers[j] + val5;
					Vector3 val8 = val6 * Vector3.right;
					Quaternion val9 = Quaternion.AngleAxis(spin, val8);
					val5 = val7 + val9 * (val5 - val7);
					val6 = val9 * val6;
				}
				if ((num13 & 2) != 0 && num6 != 0f)
				{
					Vector3 val10 = new Vector3(steerPivot.x, 0f, steerPivot.z);
					val5 = val10 + val3 * (val5 - val10);
					val6 = val3 * val6;
				}
				if ((num13 & 1) != 0 && num5 > 0f)
				{
					val5 += Vector3.up * num5;
				}
				val4.localPosition = val5;
				val4.localRotation = val6;
			}
		}
	}

	public Su34Gear()
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
	}
}
