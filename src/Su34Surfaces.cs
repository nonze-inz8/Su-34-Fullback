using UnityEngine;

namespace Su34;

public class Su34Surfaces : MonoBehaviour
{
	public Aircraft aircraft;

	public Transform[] pivots;

	public int[] kinds;

	public float[] sides;

	public float[] speeds;

	public UnitPart[] parts;

	public Quaternion[] rest;

	private float[] cur;

	private void LateUpdate()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Invalid comparison between Unknown and I4
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Invalid comparison between Unknown and I4
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Expected Obj, but got Unknown
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Expected Obj, but got Unknown
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)aircraft == (Object)null || pivots == null)
		{
			return;
		}
		ControlInputs inputs = aircraft.GetInputs();
		if (inputs == null)
		{
			return;
		}
		if (cur == null || cur.Length != pivots.Length)
		{
			cur = new float[pivots.Length];
		}
		GearState gearState = aircraft.gearState;
		bool flag = (int)gearState == 2 || (int)gearState == 4;
		float num = Mathf.Clamp01(1f - (((Unit)aircraft).speed - 100f) / 30f);
		float num2 = Mathf.Max(flag ? 1f : 0f, num);
		float deltaTime = Time.deltaTime;
		for (int i = 0; i < pivots.Length; i++)
		{
			Transform val = pivots[i];
			if (!((Object)val == (Object)null) && (!((Object)parts[i] != (Object)null) || !parts[i].IsDetached()))
			{
				float num3 = sides[i];
				float num4 = kinds[i] switch
				{
					0 => inputs.pitch * -25f + inputs.roll * 8f * num3, 
					1 => inputs.pitch * 10f, 
					2 => inputs.yaw * -25f, 
					3 => inputs.roll * 20f * num3 - num2 * 25f, 
					_ => num2 * 22f, 
				};
				cur[i] = Mathf.MoveTowards(cur[i], num4, speeds[i] * deltaTime);
				val.localRotation = rest[i] * Quaternion.AngleAxis(cur[i], Vector3.right);
			}
		}
	}
}
