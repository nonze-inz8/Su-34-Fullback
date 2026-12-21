using System;
using UnityEngine;

namespace Su34;

internal static class Hud
{
	private const int W = 384;

	private const int H = 320;

	private static Page page;

	private static bool[] mask;

	private static Su34Cockpit maskOwner;

	private static readonly Color32 G;

	private static readonly Color32 K;

	private static void Setup(Su34Cockpit c)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Expected Obj, but got Unknown
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Expected Obj, but got Unknown
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		if (page == null)
		{
			page = new Page(384, 320)
			{
				alpha = true
			};
		}
		maskOwner = c;
		mask = new bool[122880];
		Vector2[] array = new Vector2[c.hudPoly.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = ToPx(c, c.hudPoly[i]);
		}
		for (int j = 0; j < 320; j++)
		{
			for (int k = 0; k < 384; k++)
			{
				mask[(319 - j) * 384 + k] = Inside(array, new Vector2((float)k + 0.5f, (float)j + 0.5f), 3f);
			}
		}
		((Renderer)c.hud).sharedMaterial.SetTexture("_EmissionMap", (Texture)page.tex);
		((Renderer)c.hud).sharedMaterial.SetTexture("_BaseMap", (Texture)page.tex);
		((Renderer)c.hud).sharedMaterial.SetColor("_BaseColor", new Color(0f, 0f, 0f, 1f));
	}

	private static Vector2 ToPx(Su34Cockpit c, Vector2 p)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		Vector4 hudRect = c.hudRect;
		return new Vector2((p.x - hudRect.x) / (hudRect.y - hudRect.x) * 384f, (hudRect.w - p.y) / (hudRect.w - hudRect.z) * 320f);
	}

	private static bool Inside(Vector2[] poly, Vector2 q, float margin)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		bool flag = false;
		int num = 0;
		int num2 = poly.Length - 1;
		while (num < poly.Length)
		{
			Vector2 val = poly[num];
			Vector2 val2 = poly[num2];
			if (val.y > q.y != val2.y > q.y && q.x < (val2.x - val.x) * (q.y - val.y) / (val2.y - val.y) + val.x)
			{
				flag = !flag;
			}
			num2 = num++;
		}
		if (!flag)
		{
			return false;
		}
		int num3 = 0;
		int num4 = poly.Length - 1;
		while (num3 < poly.Length)
		{
			Vector2 val3 = poly[num4];
			Vector2 val4 = poly[num3] - val3;
			float num5 = Mathf.Clamp01(Vector2.Dot(q - val3, val4) / Mathf.Max(1E-06f, val4.sqrMagnitude));
			Vector2 val5 = val3 + val4 * num5 - q;
			if (val5.sqrMagnitude < margin * margin)
			{
				return false;
			}
			num4 = num3++;
		}
		return true;
	}

	private static bool Proj(Su34Cockpit c, Vector3 d, out float x, out float y)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		x = (y = 0f);
		float num = Vector3.Dot(d, c.hudN);
		if (Mathf.Abs(num) < 1E-05f)
		{
			return false;
		}
		float num2 = Vector3.Dot(c.hudC - c.hudEye, c.hudN) / num;
		if (num2 <= 0f)
		{
			return false;
		}
		Vector3 val = c.hudEye + d * num2 - c.hudC;
		Vector2 val2 = ToPx(c, new Vector2(Vector3.Dot(val, c.hudR), Vector3.Dot(val, c.hudU)));
		x = val2.x;
		y = val2.y;
		if (x > -400f && x < 784f && y > -400f)
		{
			return y < 720f;
		}
		return false;
	}

	private static void Line(float x0, float y0, float x1, float y1, int t = 3)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		page.LineUp(x0, 319f - y0, x1, 319f - y1, G, t);
	}

	private static void Circle(float cx, float cy, float r, int t = 3)
	{
		for (int i = 0; i < 20; i++)
		{
			float num = (float)i * (float)Math.PI * 2f / 20f;
			float num2 = (float)(i + 1) * (float)Math.PI * 2f / 20f;
			Line(cx + Mathf.Cos(num) * r, cy + Mathf.Sin(num) * r, cx + Mathf.Cos(num2) * r, cy + Mathf.Sin(num2) * r, t);
		}
	}

	private static void TextC(float cx, float cy, string s)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		page.Text(Mathf.RoundToInt(cx - (float)(s.Length * 12) * 0.5f), Mathf.RoundToInt(cy - 10f), s, G);
	}

	private static void Box(float cx, float cy, string s, int minChars)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Max(s.Length, minChars) * 12 + 8;
		int num2 = 24;
		int num3 = Mathf.RoundToInt(cx - (float)num * 0.5f);
		int num4 = Mathf.RoundToInt(cy - (float)num2 * 0.5f);
		page.Frame(num3, num4, num, num2, G);
		page.Frame(num3 + 1, num4 + 1, num - 2, num2 - 2, G);
		TextC(cx, cy + 1f, s);
	}

	public static void Draw(Su34Cockpit c, float bright)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Expected Obj, but got Unknown
		//IL_0052: Expected Obj, but got Unknown
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0451: Unknown result type (might be due to invalid IL or missing references)
		//IL_045c: Expected Obj, but got Unknown
		//IL_0468: Unknown result type (might be due to invalid IL or missing references)
		//IL_046d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0491: Unknown result type (might be due to invalid IL or missing references)
		//IL_0496: Unknown result type (might be due to invalid IL or missing references)
		//IL_049d: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0827: Unknown result type (might be due to invalid IL or missing references)
		//IL_084b: Unknown result type (might be due to invalid IL or missing references)
		//IL_088a: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d5: Expected Obj, but got Unknown
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0900: Expected Obj, but got Unknown
		//IL_09d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_09dc: Invalid comparison between Unknown and I4
		//IL_09ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ef: Invalid comparison between Unknown and I4
		//IL_0a3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a3e: Invalid comparison between Unknown and I4
		//IL_0979: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0af2: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)c.hud == (Object)null || c.hudPoly == null || c.hudPoly.Length < 3)
		{
			return;
		}
		if (mask == null || (Object)maskOwner != (Object)c)
		{
			Setup(c);
		}
		((Renderer)c.hud).sharedMaterial.SetColor("_EmissionColor", Color.white * Mathf.Clamp(1.6f * bright, 0.9f, 4f));
		page.Clear(K);
		Aircraft aircraft = c.aircraft;
		Transform tr = ((Component)aircraft).transform;
		bool flag = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
		Proj(c, Vector3.forward, out var x, out var y);
		Line(x - 18f, y, x - 9f, y);
		Line(x - 9f, y, x - 4.5f, y + 7f);
		Line(x - 4.5f, y + 7f, x, y);
		Line(x, y, x + 4.5f, y + 7f);
		Line(x + 4.5f, y + 7f, x + 9f, y);
		Line(x + 9f, y, x + 18f, y);
		Vector3 forward = tr.forward;
		Vector3 f = new Vector3(forward.x, 0f, forward.z);
		if (f.sqrMagnitude < 0.0025f)
		{
			Vector3 up = tr.up;
			f = new Vector3(0f - up.x, 0f, 0f - up.z) * Mathf.Sign(forward.y);
		}
		f.Normalize();
		Vector3 rgt = Vector3.Cross(Vector3.up, f);
		int num = Mathf.FloorToInt((c.pitch - 15f) / 5f) * 5;
		int num2 = Mathf.CeilToInt((c.pitch + 15f) / 5f) * 5;
		for (int i = Mathf.Max(-85, num); i <= Mathf.Min(85, num2); i += 5)
		{
			float num3 = ((i == 0) ? 1.6f : 1.2f);
			float num4 = ((i == 0) ? 9f : 3.6f);
			for (int j = -1; j <= 1; j += 2)
			{
				if (!Proj(c, D(i, (float)j * num3), out var x2, out var y2) || !Proj(c, D(i, (float)j * num4), out var x3, out var y3))
				{
					continue;
				}
				if (i >= 0)
				{
					Line(x2, y2, x3, y3);
				}
				else
				{
					for (int k = 0; k < 3; k++)
					{
						float num5 = (float)k / 3f;
						float num6 = num5 + 0.2f;
						Line(Mathf.Lerp(x2, x3, num5), Mathf.Lerp(y2, y3, num5), Mathf.Lerp(x2, x3, num6), Mathf.Lerp(y2, y3, num6));
					}
				}
				if (i != 0)
				{
					if (Proj(c, D((float)i + ((i > 0) ? (-0.8f) : 0.8f), (float)j * num4), out var x4, out var y4))
					{
						Line(x3, y3, x4, y4);
					}
					if (Proj(c, D(i, (float)j * (num4 + 1.1f)), out var x5, out var y5))
					{
						TextC(x5, y5, Mathf.Abs(i).ToString());
					}
				}
			}
		}
		Rigidbody rb = ((Unit)aircraft).rb;
		if ((Object)rb != (Object)null)
		{
			Vector3 velocity = rb.linearVelocity;
			if (velocity.sqrMagnitude > 400f)
			{
				Transform val = tr;
				velocity = rb.linearVelocity;
				if (Proj(c, val.InverseTransformDirection(velocity.normalized), out var x6, out var y6))
				{
					x6 = Mathf.Clamp(x6, 20f, 364f);
					y6 = Mathf.Clamp(y6, 20f, 300f);
					Circle(x6, y6, 7f);
					Line(x6 - 7f, y6, x6 - 19f, y6);
					Line(x6 + 7f, y6, x6 + 19f, y6);
					Line(x6, y6 - 7f, x6, y6 - 14f);
				}
			}
		}
		float num7 = Mathf.Clamp(y + 30f, 40f, 200f);
		Box(72.96f, num7, $"{c.kmh:0}", 4);
		Box(311.04f, num7, $"{c.altitude:0}", 5);
		float radarAlt = ((Unit)aircraft).radarAlt;
		if (radarAlt < 1500f)
		{
			TextC(311.04f, num7 + 24f, $"R{radarAlt:0}");
		}
		TextC(192f, Mathf.Max(14f, y - 34f), $"{c.heading:000}");
		Line(192f, Mathf.Max(14f, y - 34f) + 11f, 192f, Mathf.Max(14f, y - 34f) + 17f);
		float num8 = num7 + 34f;
		float num9 = Mathf.Min(256f, num8 + 96f);
		float num10 = 103.68001f;
		float num11 = 280.32f;
		Line(num10, num8, num10, num9);
		Line(num11, num8, num11, num9);
		for (int l = 0; l <= 6; l++)
		{
			float num12 = Mathf.Lerp(num9, num8, (float)l / 6f);
			Line(num10 - (float)((l % 2 == 0) ? 7 : 4), num12, num10, num12);
			Line(num11, num12, num11 + (float)((l % 3 == 0) ? 7 : 4), num12);
		}
		float num13 = Mathf.Lerp(num9, num8, Mathf.Clamp01(c.aoa / 30f));
		Line(num10 + 3f, num13, num10 + 11f, num13 - 5f);
		Line(num10 + 3f, num13, num10 + 11f, num13 + 5f);
		Line(num10 + 11f, num13 - 5f, num10 + 11f, num13 + 5f);
		float num14 = Mathf.Lerp(num9, num8, Mathf.Clamp01((c.vs + 30f) / 60f));
		Line(num11 - 3f, num14, num11 - 11f, num14 - 5f);
		Line(num11 - 3f, num14, num11 - 11f, num14 + 5f);
		Line(num11 - 11f, num14 - 5f, num11 - 11f, num14 + 5f);
		page.Text((int)num10 + 16, (int)num8 - 4, "AoA", G);
		page.Text((int)num11 - 16 - 24, (int)num8 - 4, "Vy", G);
		float num15 = Mathf.Min(274f, num9 + 4f);
		page.Text(30, (int)num15, $"M{c.mach:0.00}", G);
		page.Text(30, (int)num15 + 21, $"n{c.gLoad:0.0}", G);
		WeaponStation val2 = (((Object)aircraft.weaponManager != (Object)null) ? aircraft.weaponManager.currentWeaponStation : null);
		if ((Object)(val2?.WeaponInfo) != (Object)null)
		{
			string text = ((!string.IsNullOrEmpty(val2.WeaponInfo.shortName)) ? val2.WeaponInfo.shortName : (val2.WeaponInfo.weaponName ?? ""));
			if (text.Length > 8)
			{
				text = text.Substring(0, 8);
			}
			page.Text(353 - text.Length * 12, (int)num15, text, G);
			string text2 = val2.Ammo.ToString();
			page.Text(353 - text2.Length * 12, (int)num15 + 21, text2, G);
		}
		float num16 = Mathf.Min(290f, num9 - 8f);
		GearState gearState = aircraft.gearState;
		if ((int)gearState != 1)
		{
			float cy = num16;
			string s;
			if ((int)gearState != 2)
			{
				s = (flag ? "GEAR" : "");
			}
			else
			{
				s = "GEAR";
			}
			TextC(192f, cy, s);
		}
		if ((radarAlt < 250f && c.vs < -15f && (int)gearState == 1) & flag)
		{
			TextC(192f, num16 - 44f, "PULL UP");
		}
		else if ((aircraft.GetFuelLevel() < 0.1f) & flag)
		{
			TextC(192f, num16 - 44f, "FUEL");
		}
		if ((c.gLoad > 7.2f) & flag)
		{
			TextC(192f, num16 - 22f, "G-LIM");
		}
		Color32[] px = page.px;
		for (int m = 0; m < px.Length; m++)
		{
			if (!mask[m])
			{
				px[m] = K;
			}
		}
		page.Upload();
		Vector3 D(float th, float az)
		{
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			float num17 = th * ((float)Math.PI / 180f);
			float num18 = az * ((float)Math.PI / 180f);
			return tr.InverseTransformDirection((Mathf.Cos(num18) * f + Mathf.Sin(num18) * rgt) * Mathf.Cos(num17) + Vector3.up * Mathf.Sin(num17));
		}
	}

	static Hud()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		G = new Color32((byte)80, byte.MaxValue, (byte)120, byte.MaxValue);
		K = new Color32((byte)0, (byte)0, (byte)0, (byte)0);
	}
}
