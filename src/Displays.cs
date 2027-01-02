using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Su34;

internal static class Displays
{
	private const int P_LEFT = 0;

	private const int P_RIGHT = 1;

	private const int N_LEFT = 2;

	private const int N_CENTER = 3;

	private const int N_RIGHT = 4;

	private const int C_PILOT = 5;

	private const int C_NAV = 6;

	private const int ADI = 7;

	private const int STRIP = 8;

	private static Su34Cockpit owner;

	private static Material[] mats;

	private static Page flight;

	private static Page stores;

	private static Page targets;

	private static Page engines;

	private static Page systems;

	private static Page adi;

	private static Page strip;

	private static Page nomap;

	private static Page radar;

	private static float nextSlow;

	private static float nextFast;

	private static float bright;

	private static Component ts;

	private static RenderTexture rt;

	private static GameObject tgtObj;

	private static GameObject landObj;

	private static RectTransform iconRT;

	private static Camera tsCam;

	private static Vector4 mapST;

	private static bool layoutLogged;

	private static bool mapLogged;

	private static Texture2D hudTex;

	private static int fails;

	private static bool camOn;

	private static RectTransform pageLeft;

	private static RectTransform pageRight;

	private static RectTransform radarRT;

	private static Transform radarCtr;

	private static Vector4? mapCrop;

	private static float nextDetect;

	private static Texture2D probe;

	private static readonly Vector3[] corners;

	private static readonly Color32 BG;

	private static readonly Color32 GRN;

	private static readonly Color32 DIM;

	private static readonly Color32 WHT;

	private static readonly Color32 AMB;

	private static readonly Color32 RED;

	private static readonly Color32 CYN;

	private static void Log(string line)
	{
		try
		{
			File.AppendAllText(Path.Combine(Paths.BepInExRootPath, "Su34_report.txt"), line + Environment.NewLine);
		}
		catch
		{
		}
	}

	internal static void Fail(Exception e)
	{
		if (fails++ < 3)
		{
			Su34Plugin.Log.LogWarning((object)("Su-34 displays: " + e));
		}
	}

	private static void Bind(Su34Cockpit c)
	{
		mapLogged = false;
		mapCrop = null;
		nextDetect = 0f;
		owner = c;
		ts = null;
		rt = null;
		tgtObj = (landObj = null);
		iconRT = null;
		tsCam = null;
		pageLeft = (pageRight = (radarRT = null));
		radarCtr = null;
		hudTex = null;
		mats = new Material[c.screens?.Length ?? 0];
		for (int i = 0; i < mats.Length; i++)
		{
			mats[i] = (((Object)(object)c.screens[i] != (Object)null) ? ((Renderer)c.screens[i]).sharedMaterial : null);
		}
		if (flight == null)
		{
			flight = new Page(256, 256);
			stores = new Page(256, 256);
			targets = new Page(256, 256);
			nomap = new Page(256, 256);
			radar = new Page(256, 256);
			engines = new Page(128, 256);
			systems = new Page(128, 256);
			adi = new Page(192, 192);
			strip = new Page(64, 192);
		}
		BootAnim.Reset(c);
		Set(5, (Texture)(object)engines.tex);
		Set(6, (Texture)(object)systems.tex);
		Set(1, (Texture)(object)flight.tex);
		Set(4, (Texture)(object)stores.tex);
		Set(7, (Texture)(object)adi.tex);
		Set(8, (Texture)(object)strip.tex);
		Set(0, (Texture)(object)radar.tex);
		Set(3, (Texture)(object)targets.tex);
		Set(2, (Texture)(object)targets.tex);
		nextSlow = (nextFast = 0f);
	}

	private static void Set(int i, Texture t)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		Set(i, t, new Vector4(1f, 1f, 0f, 0f));
	}

	private static void Set(int i, Texture t, Vector4 st)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		if (mats != null && i < mats.Length && !((Object)(object)mats[i] == (Object)null))
		{
			Material val = mats[i];
			if ((Object)(object)val.GetTexture("_EmissionMap") != (Object)(object)t)
			{
				val.SetTexture("_EmissionMap", t);
			}
			val.SetTextureScale("_BaseMap", new Vector2(st.x, st.y));
			val.SetTextureOffset("_BaseMap", new Vector2(st.z, st.w));
		}
	}

	private static void Bright(int i, float k)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		if (mats != null && i < mats.Length && !((Object)(object)mats[i] == (Object)null))
		{
			mats[i].SetColor("_EmissionColor", Color.white * k);
		}
	}

	internal static void Tick(Su34Cockpit c)
	{
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)owner != (Object)(object)c || mats == null)
		{
			Bind(c);
		}
		float unscaledTime = Time.unscaledTime;
		if (BootAnim.Update(c) && BootAnim.CurrentTexture != null)
		{
			Texture bt = BootAnim.CurrentTexture;
			Set(0, bt);
			Set(1, bt);
			Set(2, bt);
			Set(3, bt);
			Set(4, bt);
			for (int bi = 0; bi < mats.Length; bi++)
			{
				Bright(bi, Mathf.Max(1.0f, bright));
			}
			DrawEngines(c);
			engines.Upload();
			DrawSystems(c);
			systems.Upload();
			Set(5, (Texture)(object)engines.tex);
			Set(6, (Texture)(object)systems.tex);
			return;
		}
		if (unscaledTime >= nextFast)
		{
			nextFast = unscaledTime + 0.05f;
			DrawAdi(c);
			adi.Upload();
			DrawStrip(c);
			strip.Upload();
			if ((Object)(object)c.hud != (Object)null && ((Renderer)c.hud).enabled)
			{
				Hud.Draw(c, bright);
			}
		}
		if (!(unscaledTime < nextSlow))
		{
			nextSlow = unscaledTime + 0.25f;
			Material screenTemplate = Materials.ScreenTemplate;
			if ((Object)(object)screenTemplate != (Object)null)
			{
				Color color = screenTemplate.GetColor("_EmissionColor");
				bright = Mathf.Clamp(Mathf.Max(color.r, Mathf.Max(color.g, color.b)), 0.25f, 3f);
			}
			Tac(c);
			DrawFlight(c);
			flight.Upload();
			Set(1, (Texture)(object)flight.tex);
			DrawStores(c);
			stores.Upload();
			Set(4, (Texture)(object)stores.tex);
			DrawRadar(c);
			radar.Upload();
			Set(0, (Texture)(object)radar.tex);
			DrawTargets(c);
			targets.Upload();
			Set(3, (Texture)(object)targets.tex);
			DrawEngines(c);
			engines.Upload();
			Set(5, (Texture)(object)engines.tex);
			DrawSystems(c);
			systems.Upload();
			Set(6, (Texture)(object)systems.tex);
			for (int i = 0; i < mats.Length; i++)
			{
				Bright(i, (i == 0 || i == 3 || (i == 2 && camOn)) ? bright : (bright * 0.85f));
			}
		}
	}

	private static void Tac(Su34Cockpit c)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected Obj, but got Unknown
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0390: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Expected Obj, but got Unknown
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)ts == (Object)null && (Object)(object)c.kr != (Object)null)
		{
			object value = Traverse.Create((object)c.kr).Field("tacScreen").GetValue();
			ts = (Component)((value is Component) ? value : null);
			if ((Object)(object)ts != (Object)null)
			{
				Resolve(c);
			}
		}
		bool flag = (Object)(object)ts != (Object)null && (Object)(object)rt != (Object)null;
		// Screen 0 (P_LEFT) and Screen 3 (N_CENTER) are always dedicated Radar & Target List pages.
		// ONLY Screen 2 (N_LEFT) displays the live targeting pod camera feed when a target is active.
		camOn = false;
		if (flag)
		{
			GameObject val6;
			if ((Object)(object)tgtObj != (Object)null && tgtObj.activeInHierarchy)
			{
				val6 = tgtObj;
			}
			else
			{
				val6 = (((Object)(object)landObj != (Object)null && landObj.activeInHierarchy) ? landObj : null);
			}
			if ((Object)(object)val6 != (Object)null)
			{
				Transform transform = val6.transform;
				Rect? val7 = UV((RectTransform)((transform is RectTransform) ? transform : null), unrotated: false);
				if (val7.HasValue)
				{
					Set(2, (Texture)(object)rt, Fit(val7.Value, 1.15f, cover: true));
					camOn = true;
				}
			}
		}
		if (!camOn)
		{
			Set(2, (Texture)(object)targets.tex);
		}
	}

	private static void DrawRadar(Su34Cockpit c)
	{
		Page page = radar;
		page.Clear(BG);
		Header(page, "RADAR 80KM", $"HDG {c.heading:000}");
		const float cx = 128f;
		const float cy = 112f;
		const float maxRange = 80000f;
		const float maxR = 94f;
		// Range rings (20, 40, 80 km)
		for (int ri = 1; ri <= 3; ri++)
		{
			float rr = maxR * (ri == 1 ? 0.25f : (ri == 2 ? 0.50f : 1.0f));
			int segs = 36;
			for (int s = 0; s < segs; s++)
			{
				float a0 = s * (Mathf.PI * 2f / segs);
				float a1 = (s + 1) * (Mathf.PI * 2f / segs);
				page.LineUp(cx + Mathf.Cos(a0) * rr, cy + Mathf.Sin(a0) * rr, cx + Mathf.Cos(a1) * rr, cy + Mathf.Sin(a1) * rr, DIM, 1);
			}
		}
		// Radar azimuth scan cone (+/- 65 deg)
		float cone = 65f * Mathf.Deg2Rad;
		page.LineUp(cx, cy, cx - Mathf.Sin(cone) * maxR, cy + Mathf.Cos(cone) * maxR, DIM, 1);
		page.LineUp(cx, cy, cx + Mathf.Sin(cone) * maxR, cy + Mathf.Cos(cone) * maxR, DIM, 1);
		// Animated sweep line
		float sweep = Mathf.Sin(Time.unscaledTime * 1.8f) * cone;
		page.LineUp(cx, cy, cx + Mathf.Sin(sweep) * maxR, cy + Mathf.Cos(sweep) * maxR, GRN, 1);
		// Ownship symbol
		page.TriUp(cx, cy, 0f, 1f, 6f, WHT);

		int shown = 0;
		Transform tf = c.aircraft != null ? c.aircraft.transform : null;
		if (tf != null)
		{
			Vector3 myPos = tf.position;
			float hdgRad = tf.eulerAngles.y * Mathf.Deg2Rad;
			float cosH = Mathf.Cos(hdgRad);
			float sinH = Mathf.Sin(hdgRad);
			List<Unit> tgts = c.aircraft.weaponManager != null ? c.aircraft.weaponManager.GetTargetList() : null;
			HashSet<Unit> locked = tgts != null ? new HashSet<Unit>(tgts) : null;
			foreach (Unit u in UnitRegistry.allUnits)
			{
				if (u == null || u == c.aircraft || u.disabled) continue;
				Vector3 d = u.transform.position - myPos;
				float dist = d.magnitude;
				if (dist > maxRange || dist < 100f) continue;
				// Heading-up rotation
				float rx = (d.x * cosH - d.z * sinH) / maxRange * maxR;
				float ry = (d.x * sinH + d.z * cosH) / maxRange * maxR;
				int px = Mathf.RoundToInt(cx + rx);
				int py = Mathf.RoundToInt(cy + ry);
				if (px < 6 || px > 250 || py < 22 || py > 232) continue;
				bool sameHQ = c.aircraft.NetworkHQ != null && u.NetworkHQ == c.aircraft.NetworkHQ;
				bool isLocked = locked != null && locked.Contains(u);
				Color32 col = isLocked ? RED : (sameHQ ? CYN : AMB);
				int sz = isLocked ? 5 : 3;
				page.Rect(px - sz / 2, 255 - py - sz / 2, sz, sz, col);
				if (isLocked)
				{
					page.Frame(px - 5, 255 - py - 5, 11, 11, RED);
				}
				shown++;
				if (shown > 40) break;
			}
		}
		page.Text(6, 232, $"CNT:{shown:00}", GRN);
		page.Text(152, 232, $"ALT:{c.altitude:0000}", WHT);
	}

	private static Vector4 Exact(Rect uv)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		return new Vector4(uv.width, uv.height, uv.x, uv.y);
	}

	private static Vector4? DetectRadar(Rect page)
	{
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Expected Obj, but got Unknown
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0527: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)rt == (Object)null)
		{
			return null;
		}
		int width = ((Texture)rt).width;
		int height = ((Texture)rt).height;
		int num = Mathf.Clamp(Mathf.FloorToInt(page.xMin * (float)width), 0, width - 1);
		int num2 = Mathf.Clamp(Mathf.FloorToInt(page.yMin * (float)height), 0, height - 1);
		int num3 = Mathf.Clamp(Mathf.FloorToInt(page.width * (float)width), 8, width - num);
		int num4 = Mathf.Clamp(Mathf.FloorToInt(page.height * (float)height), 8, height - num2);
		if ((Object)(object)probe == (Object)null || ((Texture)probe).width != num3 || ((Texture)probe).height != num4)
		{
			probe = new Texture2D(num3, num4, (TextureFormat)4, false, false);
		}
		RenderTexture active = RenderTexture.active;
		try
		{
			RenderTexture.active = rt;
			probe.ReadPixels(new Rect((float)num, (float)num2, (float)num3, (float)num4), 0, 0, false);
		}
		finally
		{
			RenderTexture.active = active;
		}
		Color32[] pixels = probe.GetPixels32();
		List<Vector2> pts = new List<Vector2>();
		for (int i = 0; i < num4; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				Color32 val = pixels[i * num3 + j];
				int num5 = Math.Max(val.r, Math.Max(val.g, val.b));
				int num6 = Math.Min(val.r, Math.Min(val.g, val.b));
				if (num5 > 18 && num5 < 200 && (float)(num5 - num6) < 0.3f * (float)num5 + 6f)
				{
					pts.Add(new Vector2((float)j, (float)i));
				}
			}
		}
		if (pts.Count < 150)
		{
			return null;
		}
		if (pts.Count > 3000)
		{
			List<Vector2> list = new List<Vector2>(3000);
			float num7 = (float)pts.Count / 3000f;
			for (float num8 = 0f; num8 < (float)pts.Count; num8 += num7)
			{
				if (list.Count >= 3000)
				{
					break;
				}
				list.Add(pts[(int)num8]);
			}
			pts = list;
		}
		int bins = (int)(Mathf.Sqrt((float)(num3 * num3 + num4 * num4)) * 1.4f / 1.5f) + 4;
		int[] hist = new int[bins];
		float num9 = (float)Mathf.Max(num3, num4) / 24f;
		float num10 = -1f;
		float num11 = (float)num3 * 0.5f;
		float num12 = (float)num4 * 0.5f;
		for (float num13 = -0.15f * (float)num4; num13 <= 1.15f * (float)num4; num13 += num9)
		{
			for (float num14 = -0.15f * (float)num3; num14 <= 1.15f * (float)num3; num14 += num9)
			{
				float num15 = Score(num14, num13);
				if (num15 > num10)
				{
					num10 = num15;
					num11 = num14;
					num12 = num13;
				}
			}
		}
		for (float num16 = num9 * 0.5f; num16 > 0.6f; num16 *= 0.5f)
		{
			float num17 = num11;
			float num18 = num12;
			for (int k = -1; k <= 1; k++)
			{
				for (int l = -1; l <= 1; l++)
				{
					float num19 = Score(num11 + (float)l * num16, num12 + (float)k * num16);
					if (num19 > num10)
					{
						num10 = num19;
						num17 = num11 + (float)l * num16;
						num18 = num12 + (float)k * num16;
					}
				}
			}
			num11 = num17;
			num12 = num18;
		}
		Score(num11, num12);
		int num20 = 0;
		for (int m = 6; m < bins; m++)
		{
			if (hist[m] > num20)
			{
				num20 = hist[m];
			}
		}
		float num21 = 0f;
		for (int n = 6; n < bins - 1; n++)
		{
			if ((float)hist[n] >= (float)num20 * 0.3f && hist[n] >= hist[n - 1] && hist[n] >= hist[n + 1])
			{
				num21 = ((float)n + 0.5f) * 1.5f;
			}
		}
		if (num21 < 30f || num11 < -0.1f * (float)num3 || num11 > 1.1f * (float)num3 || num12 < -0.1f * (float)num4 || num12 > 1.1f * (float)num4)
		{
			return null;
		}
		float num22 = Mathf.Max(num21 * 0.62f, Mathf.Min(num21 * 1.12f, Mathf.Min(Mathf.Min(num11, (float)num3 - num11), Mathf.Min(num12, (float)num4 - num12))));
		return new Vector4(2f * num22 / (float)width, 2f * num22 / (float)height, ((float)num + num11 - num22) / (float)width, ((float)num2 + num12 - num22) / (float)height);
		float Score(float cx_, float cy_)
		{
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			Array.Clear(hist, 0, bins);
			foreach (Vector2 item in pts)
			{
				int num23 = (int)(Mathf.Sqrt((item.x - cx_) * (item.x - cx_) + (item.y - cy_) * (item.y - cy_)) / 1.5f);
				if (num23 < bins)
				{
					hist[num23]++;
				}
			}
			float num24 = 0f;
			for (int num25 = 0; num25 < bins; num25++)
			{
				num24 += (float)hist[num25] * (float)hist[num25];
			}
			return num24;
		}
	}

	private static RectTransform FindRT(Canvas canvas, string parent, string child)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Expected Obj, but got Unknown
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected Obj, but got Unknown
		if ((Object)(object)canvas == (Object)null)
		{
			return null;
		}
		RectTransform[] componentsInChildren = ((Component)canvas).GetComponentsInChildren<RectTransform>(true);
		foreach (RectTransform val in componentsInChildren)
		{
			if (!(((Object)val).name == parent))
			{
				continue;
			}
			if (child == null)
			{
				return val;
			}
			foreach (Transform item in (Transform)val)
			{
				Transform val2 = item;
				if (((Object)val2).name == child)
				{
					return (RectTransform)((val2 is RectTransform) ? val2 : null);
				}
			}
		}
		return null;
	}

	private static void Resolve(Su34Cockpit c)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected Obj, but got Unknown
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected Obj, but got Unknown
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected Obj, but got Unknown
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Expected Obj, but got Unknown
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Expected Obj, but got Unknown
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Expected Obj, but got Unknown
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Expected Obj, but got Unknown
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Expected Obj, but got Unknown
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Expected Obj, but got Unknown
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_034d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0400: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		Traverse val = Traverse.Create((object)ts);
		object value = val.Field("renderTexture").GetValue();
		rt = (RenderTexture)((value is RenderTexture) ? value : null);
		object value2 = val.Field("cam").GetValue();
		tsCam = (Camera)((value2 is Camera) ? value2 : null);
		object value3 = val.Field("canvas").GetValue();
		Canvas val2 = (Canvas)((value3 is Canvas) ? value3 : null);
		if ((Object)(object)tsCam == (Object)null && (Object)(object)val2 != (Object)null)
		{
			tsCam = val2.worldCamera;
		}
		if ((Object)(object)rt == (Object)null && (Object)(object)tsCam != (Object)null)
		{
			rt = tsCam.targetTexture;
		}
		if ((Object)(object)rt == (Object)null)
		{
			Material screenTemplate = Materials.ScreenTemplate;
			object obj;
			if (!((Object)(object)screenTemplate != (Object)null))
			{
				obj = null;
			}
			else
			{
				Texture texture = screenTemplate.GetTexture("_EmissionMap");
				obj = ((texture is RenderTexture) ? texture : null);
			}
			rt = (RenderTexture)obj;
		}
		object value4 = val.Field("iconLayer").GetValue();
		iconRT = (RectTransform)((!(((value4 is Transform) ? value4 : null) is RectTransform)) ? null : ((value4 is Transform) ? value4 : null));
		object value5 = val.Field("radarCenter").GetValue();
		radarCtr = (Transform)((value5 is Transform) ? value5 : null);
		object obj2;
		if (!((Object)(object)radarCtr != (Object)null))
		{
			obj2 = null;
		}
		else
		{
			Transform parent = radarCtr.parent;
			obj2 = ((parent is RectTransform) ? parent : null);
		}
		radarRT = (RectTransform)obj2;
		pageLeft = FindRT(val2, "PortalHalfLeft", "PageArea");
		pageRight = FindRT(val2, "PortalHalfRight", "PageArea");
		object value6 = val.Field("targetCamDisplay").GetValue();
		tgtObj = (GameObject)((value6 is GameObject) ? value6 : null);
		object value7 = val.Field("landingCamDisplay").GetValue();
		landObj = (GameObject)((value7 is GameObject) ? value7 : null);
		Rect? val3 = UV(iconRT, unrotated: true);
		if (val3.HasValue && (Object)(object)rt != (Object)null)
		{
			mapST = Fit(val3.Value, 1f, cover: false);
		}
		if (layoutLogged)
		{
			return;
		}
		layoutLogged = true;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(string.Format("--- tactical display ({0:T}): rt {1} cam {2} canvas {3}", DateTime.Now, ((Object)(object)rt != (Object)null) ? (((Texture)rt).width + "x" + ((Texture)rt).height) : "none", ((Object)(object)tsCam != (Object)null) ? ((Object)tsCam).name : "none", ((Object)(object)val2 != (Object)null) ? ((object)val2.renderMode).ToString() : "none"));
		string text;
		Rect value8;
		if (!val3.HasValue)
		{
			text = "n/a";
		}
		else
		{
			value8 = val3.Value;
			text = value8.ToString("F3");
		}
		stringBuilder.AppendLine("map rect " + text + " -> uv scale/offset " + mapST.ToString("F3"));
		Rect? val4 = UV(pageLeft, unrotated: false);
		Rect? val5 = UV(pageRight, unrotated: false);
		string[] array = new string[6] { "MFD crops: left page ", null, null, null, null, null };
		string text2;
		if (!val4.HasValue)
		{
			text2 = "n/a";
		}
		else
		{
			value8 = val4.Value;
			text2 = value8.ToString("F3");
		}
		array[1] = text2;
		array[2] = "  right page ";
		string text3;
		if (!val5.HasValue)
		{
			text3 = "n/a";
		}
		else
		{
			value8 = val5.Value;
			text3 = value8.ToString("F3");
		}
		array[3] = text3;
		array[4] = "  radar centre ";
		array[5] = (((Object)(object)radarCtr != (Object)null) ? ((Object)radarCtr).name : "n/a");
		stringBuilder.AppendLine(string.Concat(array));
		if ((Object)(object)val2 != (Object)null)
		{
			RectTransform[] componentsInChildren = ((Component)val2).GetComponentsInChildren<RectTransform>(true);
			foreach (RectTransform val6 in componentsInChildren)
			{
				int num = 0;
				Transform val7 = (Transform)(object)val6;
				while ((Object)(object)val7 != (Object)null && (Object)(object)val7 != (Object)(object)((Component)val2).transform)
				{
					num++;
					val7 = val7.parent;
				}
				if (num <= 4)
				{
					Rect? val8 = UV(val6, unrotated: false);
					string[] array2 = new string[5]
					{
						new string(' ', num * 2),
						((Object)val6).name,
						" ",
						((Component)val6).gameObject.activeSelf ? "" : "(off) ",
						null
					};
					string text4;
					if (!val8.HasValue)
					{
						text4 = "";
					}
					else
					{
						value8 = val8.Value;
						text4 = value8.ToString("F3");
					}
					array2[4] = text4;
					stringBuilder.AppendLine(string.Concat(array2));
				}
			}
		}
		try
		{
			File.AppendAllText(Path.Combine(Paths.BepInExRootPath, "Su34_report.txt"), stringBuilder.ToString());
		}
		catch
		{
		}
	}

	private static Rect? UV(RectTransform r, bool unrotated)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)r == (Object)null || (Object)(object)tsCam == (Object)null)
		{
			return null;
		}
		if (unrotated && (Object)(object)((Transform)r).parent != (Object)null)
		{
			Transform parent = ((Transform)r).parent;
			Rect rect = r.rect;
			Vector3 lossyScale = ((Transform)r).lossyScale;
			Vector3 val = ((Transform)r).TransformPoint((Vector3)rect.center);
			Vector3 val2 = parent.right * rect.width * 0.5f * lossyScale.x;
			Vector3 val3 = parent.up * rect.height * 0.5f * lossyScale.y;
			corners[0] = val - val2 - val3;
			corners[1] = val - val2 + val3;
			corners[2] = val + val2 + val3;
			corners[3] = val + val2 - val3;
		}
		else
		{
			r.GetWorldCorners(corners);
		}
		float num = 9f;
		float num2 = 9f;
		float num3 = -9f;
		float num4 = -9f;
		Vector3[] array = corners;
		foreach (Vector3 val4 in array)
		{
			Vector3 val5 = tsCam.WorldToViewportPoint(val4);
			num = Mathf.Min(num, val5.x);
			num2 = Mathf.Min(num2, val5.y);
			num3 = Mathf.Max(num3, val5.x);
			num4 = Mathf.Max(num4, val5.y);
		}
		if (float.IsNaN(num) || num3 - num < 0.03f || num4 - num2 < 0.03f || num < -0.5f || num2 < -0.5f || num3 > 1.5f || num4 > 1.5f)
		{
			return null;
		}
		return Rect.MinMaxRect(Mathf.Max(0f, num), Mathf.Max(0f, num2), Mathf.Min(1f, num3), Mathf.Min(1f, num4));
	}

	private static Vector4 Fit(Rect uv, float aspect, bool cover)
	{
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		float num = ((!((Object)(object)rt != (Object)null)) ? 1 : ((Texture)rt).width);
		float num2 = ((!((Object)(object)rt != (Object)null)) ? 1 : ((Texture)rt).height);
		float num3 = uv.width * num;
		float num4 = uv.height * num2;
		bool flag = num3 / num4 > aspect;
		float num5;
		float num6;
		if (cover == flag)
		{
			num5 = num4;
			num6 = num4 * aspect;
		}
		else
		{
			num6 = num3;
			num5 = num3 / aspect;
		}
		float num7 = num6 / num;
		float num8 = num5 / num2;
		return new Vector4(num7, num8, uv.center.x - num7 * 0.5f, uv.center.y - num8 * 0.5f);
	}

	private static void Header(Page p, string s, string right = null)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		p.Rect(0, 0, p.W, 22, new Color32((byte)10, (byte)40, (byte)20, byte.MaxValue));
		p.Text(5, 1, s, WHT);
		if (right != null)
		{
			p.Text(p.W - 5 - right.Length * 12, 1, right, AMB);
		}
	}

	private static string Clock()
	{
		try
		{
			float timeOfDay = NetworkSceneSingleton<LevelInfo>.i.timeOfDay;
			int num = (int)timeOfDay;
			int num2 = (int)((timeOfDay - (float)num) * 60f);
			return $"{num:00}:{num2:00}";
		}
		catch
		{
			return "";
		}
	}

	private static void DrawFlight(Su34Cockpit c)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Invalid comparison between Unknown and I4
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0370: Unknown result type (might be due to invalid IL or missing references)
		//IL_0371: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Invalid comparison between Unknown and I4
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Invalid comparison between Unknown and I4
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_0398: Invalid comparison between Unknown and I4
		//IL_03ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_039a: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Invalid comparison between Unknown and I4
		//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0443: Unknown result type (might be due to invalid IL or missing references)
		//IL_043c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0470: Unknown result type (might be due to invalid IL or missing references)
		Page page = flight;
		page.Clear(BG);
		page.Rect(0, 0, 256, 34, new Color32((byte)8, (byte)28, (byte)14, byte.MaxValue));
		for (int i = -60; i <= 60; i += 5)
		{
			float num = Mathf.Repeat(Mathf.Round(c.heading / 5f) * 5f + (float)i, 360f);
			float num2 = 128f + Mathf.DeltaAngle(c.heading, num) * 2f;
			if (!(num2 < 2f) && !(num2 > 254f))
			{
				int num3 = Mathf.RoundToInt(num) % 360;
				bool flag = num3 % 30 == 0;
				page.Rect((int)num2, flag ? 22 : 27, 2, flag ? 12 : 7, GRN);
				if (flag)
				{
					string text = num3 switch
					{
						270 => "W", 
						180 => "S", 
						90 => "E", 
						0 => "N", 
						_ => (num3 / 10).ToString(), 
					};
					page.Text((int)num2 - text.Length * 6 + 1, 1, text, GRN);
				}
			}
		}
		page.Text(122, 36, "▼", AMB);
		page.Text(5, 44, "SPD km/h", DIM);
		page.Text(136, 44, "ALT m", DIM);
		page.Text(5, 62, $"{c.kmh:0}", WHT, 2);
		page.Text(136, 62, $"{c.altitude:0}", WHT, 2);
		page.Text(5, 110, $"M {c.mach:0.00}", GRN);
		float radarAlt = ((Unit)c.aircraft).radarAlt;
		page.Text(136, 110, (radarAlt < 1500f) ? $"RA {radarAlt:0}" : "RA ---", (radarAlt < 100f && (int)c.aircraft.gearState != 2 && radarAlt > 1f) ? RED : GRN);
		page.Text(5, 134, $"Vy {c.vs:+0.0;-0.0}", (c.vs < -40f) ? AMB : GRN);
		page.Text(136, 134, $"n {c.gLoad:+0.0;-0.0}", (c.gLoad > 7f) ? RED : GRN);
		page.Text(5, 158, $"AoA {c.aoa:0.0}°", (c.aoa > 22f) ? AMB : GRN);
		page.Text(136, 158, $"HDG {c.heading:000}°", GRN);
		page.Rect(4, 186, 248, 2, DIM);
		LandingGear.GearState gearState = c.aircraft.gearState;
		string s;
		if ((int)gearState == 2)
		{
			s = "GEAR DN";
		}
		else
		{
			s = (((int)gearState == 1) ? "GEAR UP" : "GEAR ↑↓");
		}
		page.Text(5, 194, s, ((int)gearState == 2) ? GRN : (((int)gearState == 1) ? DIM : AMB));
		ControlInputs inputs = c.aircraft.GetInputs();
		float num4 = inputs?.throttle ?? 0f;
		page.Text(136, 194, $"THR {num4 * 100f:0}%", GRN);
		float fuelQuantity = c.aircraft.GetFuelQuantity();
		page.Text(5, 218, $"FUEL {fuelQuantity:0}kg", (c.aircraft.GetFuelLevel() < 0.15f) ? AMB : GRN);
		if (inputs != null && inputs.brake > 0.1f)
		{
			page.Text(196, 218, "BRK", AMB);
		}
		else if (c.fuelFlow > 1f)
		{
			string text2 = $"{c.fuelFlow:0}/min";
			page.Text(251 - text2.Length * 12, 218, text2, DIM);
		}
	}

	private static string WName(WeaponStation st)
	{
		WeaponInfo val = st?.WeaponInfo;
		if ((Object)(object)val == (Object)null)
		{
			return "---";
		}
		string text = ((!string.IsNullOrEmpty(val.shortName)) ? val.shortName : (val.weaponName ?? "?"));
		if (text.Length <= 13)
		{
			return text;
		}
		return text.Substring(0, 13);
	}

	private static void DrawStores(Su34Cockpit c)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		Page page = stores;
		page.Clear(BG);
		Header(page, "STORES", Clock());
		List<WeaponStation> weaponStations = ((Unit)c.aircraft).weaponStations;
		WeaponStation val = (((Object)(object)c.aircraft.weaponManager != (Object)null) ? c.aircraft.weaponManager.currentWeaponStation : null);
		int num = 28;
		if (weaponStations != null)
		{
			foreach (WeaponStation item in weaponStations.Take(8))
			{
				if (item != null)
				{
					bool flag = item == val;
					if (flag)
					{
						page.Rect(2, num - 1, 252, 21, new Color32((byte)30, (byte)90, (byte)45, byte.MaxValue));
					}
					Color32 val2;
					if (item.Ammo != 0)
					{
						val2 = (flag ? WHT : GRN);
					}
					else
					{
						val2 = DIM;
					}
					page.Text(5, num, WName(item), val2);
					string text = (item.Reloading ? "RLD" : $"{item.Ammo}");
					page.Text(251 - text.Length * 12, num, text, (item.Ammo == 0) ? RED : val2);
					num += 22;
				}
			}
		}
		if (weaponStations == null || weaponStations.Count == 0)
		{
			page.Text(5, 30, "NO STORES", DIM);
		}
		page.Rect(4, 208, 248, 2, DIM);
		List<Unit> list = (((Object)(object)c.aircraft.weaponManager != (Object)null) ? c.aircraft.weaponManager.GetTargetList() : null);
		int num2 = list?.Count ?? 0;
		page.Text(5, 214, $"TGTS {num2}", (num2 > 0) ? AMB : DIM);
		if (num2 > 0 && (Object)(object)list[0] != (Object)null)
		{
			float num3 = Vector3.Distance(((Component)list[0]).transform.position, ((Component)c.aircraft).transform.position) / 1000f;
			page.Text(5, 234, Cut(TName(list[0]), 12), WHT);
			string text2 = $"{num3:0.0}km";
			page.Text(251 - text2.Length * 12, 234, text2, WHT);
		}
	}

	private static string TName(Unit u)
	{
		if ((Object)(object)u == (Object)null)
		{
			return "?";
		}
		UnitDefinition definition = u.definition;
		if (!((Object)(object)definition != (Object)null))
		{
			return u.unitName;
		}
		if (string.IsNullOrEmpty(definition.code))
		{
			return definition.unitName;
		}
		return definition.code;
	}

	private static string Cut(string s, int n)
	{
		if (s != null)
		{
			if (s.Length <= n)
			{
				return s;
			}
			return s.Substring(0, n);
		}
		return "";
	}

	private static void DrawTargets(Su34Cockpit c)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		Page page = targets;
		page.Clear(BG);
		Header(page, "TGT / RWR", camOn ? "EOTS ON" : "SCAN");
		List<Unit> list = (((Object)(object)c.aircraft.weaponManager != (Object)null) ? c.aircraft.weaponManager.GetTargetList() : null);
		if (list == null || list.Count == 0)
		{
			page.Text(5, 40, "NO TARGETS", DIM);
			page.Text(5, 70, "CAMERA:", DIM);
			page.Text(5, 90, "TGT VIEW KEY", DIM);
			return;
		}
		Transform transform = ((Component)c.aircraft).transform;
		int num = 28;
		foreach (Unit item in list.Take(9))
		{
			if (!((Object)(object)item == (Object)null))
			{
				Vector3 val = ((Component)item).transform.position - transform.position;
				float num2 = val.magnitude / 1000f;
				float num3 = Mathf.Repeat(Mathf.Atan2(val.x, val.z) * 57.29578f, 360f);
				page.Text(5, num, Cut(TName(item), 9), item.disabled ? DIM : GRN);
				string text = $"{num3:000}° {num2,5:0.0}";
				page.Text(251 - text.Length * 12, num, text, item.disabled ? DIM : WHT);
				num += 22;
			}
		}
	}

	private static void DrawEngines(Su34Cockpit c)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		Page page = engines;
		page.Clear(BG);
		Header(page, "ENGINES");
		for (int i = 0; i < 2; i++)
		{
			float num = c.Rpm(i);
			int num2 = ((i == 0) ? 14 : 74);
			page.Frame(num2, 30, 40, 122, DIM);
			int num3 = Mathf.Clamp((int)(118f * num / 110f), 0, 118);
			page.Rect(num2 + 2, 150 - num3, 36, num3, (num > 100f) ? AMB : GRN);
			page.Rect(num2 - 4, 43, 48, 1, RED);
			page.Text(num2 + 14, 154, (i == 0) ? "L" : "R", WHT);
			string text = $"{num:0}%";
			page.Text(num2 + 20 - text.Length * 6, 174, text, WHT);
			string text2 = $"{c.Thrust(i):0}";
			page.Text(num2 + 20 - text2.Length * 6, 194, text2, GRN);
		}
		page.Text(22, 213, "THRUST kN", DIM);
		page.Rect(4, 234, 120, 1, DIM);
		float fuelQuantity = c.aircraft.GetFuelQuantity();
		page.Text(5, 236, $"{fuelQuantity:0}kg", (c.aircraft.GetFuelLevel() < 0.15f) ? AMB : WHT);
	}

	private static void DrawSystems(Su34Cockpit c)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		Page page = systems;
		page.Clear(BG);
		Header(page, "SYSTEMS");
		int num = 26;
		for (int i = 0; i < Su34Cockpit.SysLabels.Length; i++)
		{
			UnitPart val = ((c.sysParts != null && i < c.sysParts.Length) ? c.sysParts[i] : null);
			string text;
			Color32 c2;
			if ((Object)(object)val == (Object)null || val.IsDetached())
			{
				text = "---";
				c2 = RED;
			}
			else
			{
				float num2 = Mathf.Clamp(val.hitPoints, 0f, 100f);
				text = $"{num2:0}";
				if (num2 > 70f)
				{
					c2 = GRN;
				}
				else
				{
					c2 = ((num2 > 35f) ? AMB : RED);
				}
			}
			page.Text(4, num, Su34Cockpit.SysLabels[i], WHT);
			page.Text(124 - text.Length * 12, num, text, c2);
			num += 20;
		}
		page.Rect(4, 228, 120, 1, DIM);
		page.Text(4, 232, $"nMAX {c.gMax:0.0}", (c.gMax > 8f) ? AMB : GRN);
	}

	private static void DrawNoMap()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		Page page = nomap;
		page.Clear(BG);
		Header(page, "TACTICAL");
		page.Text(52, 110, "NO SIGNAL", DIM);
	}

	private static void DrawAdi(Su34Cockpit c)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		Page page = adi;
		int w = page.W;
		int h = page.H;
		float num = (float)w * 0.5f;
		float num2 = (float)h * 0.5f;
		float num3 = (float)w * 0.48f;
		float num4 = c.roll * ((float)Math.PI / 180f);
		float num5 = 2.3f;
		float num6 = Mathf.Sin(num4);
		float num7 = Mathf.Cos(num4);
		float num8 = c.pitch * num5;
		Color32 val = new Color32((byte)40, (byte)110, (byte)200, byte.MaxValue);
		Color32 val2 = new Color32((byte)120, (byte)78, (byte)40, byte.MaxValue);
		Color32 val3 = new Color32((byte)0, (byte)0, (byte)0, byte.MaxValue);
		Color32[] px = page.px;
		for (int i = 0; i < h; i++)
		{
			float num9 = (float)(h - 1 - i) - num2;
			int num10 = (h - 1 - i) * w;
			for (int j = 0; j < w; j++)
			{
				float num11 = (float)j - num;
				if (num11 * num11 + num9 * num9 > num3 * num3)
				{
					px[num10 + j] = val3;
					continue;
				}
				float num12 = (0f - num11) * num6 + num9 * num7 + num8;
				px[num10 + j] = ((num12 > 0.8f) ? val : ((num12 < -0.8f) ? val2 : WHT));
			}
		}
		for (int k = -60; k <= 60; k += 5)
		{
			if (k == 0)
			{
				continue;
			}
			float num13 = ((float)k - c.pitch) * num5;
			if (!(Mathf.Abs(num13) > num3 * 0.8f))
			{
				float num14 = ((k % 10 == 0) ? 26f : 12f);
				float num15 = num + (0f - num6) * num13;
				float num16 = num2 + num7 * num13;
				page.LineUp(num15 - num7 * num14, num16 - num6 * num14, num15 + num7 * num14, num16 + num6 * num14, WHT, 2);
				if (k % 10 == 0)
				{
					string text = Mathf.Abs(k).ToString();
					page.TextUp(num15 + num7 * (num14 + 14f) - (float)(6 * text.Length), num16 + num6 * (num14 + 14f) + 10f, text, WHT);
				}
			}
		}
		int[] array = new int[11]
		{
			-60, -45, -30, -20, -10, 0, 10, 20, 30, 45,
			60
		};
		foreach (int num17 in array)
		{
			float num18 = (float)num17 * ((float)Math.PI / 180f);
			float num19 = Mathf.Sin(num18);
			float num20 = Mathf.Cos(num18);
			float num21 = ((num17 % 30 == 0) ? 12f : 7f);
			page.LineUp(num + num19 * (num3 - num21), num2 + num20 * (num3 - num21), num + num19 * num3, num2 + num20 * num3, WHT, 2);
		}
		float num22 = num3 - 16f;
		page.TriUp(num - num6 * num22, num2 + num7 * num22, 0f - num6, num7, 9f, AMB);
		page.LineUp(num - 44f, num2, num - 14f, num2, AMB, 4);
		page.LineUp(num + 14f, num2, num + 44f, num2, AMB, 4);
		page.LineUp(num - 14f, num2, num, num2 - 10f, AMB, 4);
		page.LineUp(num, num2 - 10f, num + 14f, num2, AMB, 4);
		page.Rect((int)num - 2, (int)((float)(h - 1) - num2) - 2, 5, 5, AMB);
		string s = $"{c.heading:000}";
		page.Rect((int)num - 21, h - 30, 42, 22, val3);
		page.Text((int)num - 18, h - 29, s, WHT);
	}

	private static void DrawStrip(Su34Cockpit c)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		Page page = strip;
		page.Clear(BG);
		for (int i = 0; i < 2; i++)
		{
			float num = c.Rpm(i);
			int num2 = ((i == 0) ? 6 : 36);
			page.Frame(num2, 8, 22, 150, DIM);
			int num3 = Mathf.Clamp((int)(146f * num / 110f), 0, 146);
			page.Rect(num2 + 2, 156 - num3, 18, num3, (num > 100f) ? AMB : GRN);
		}
		int num4 = 156 - (int)(146f * Mathf.Clamp01(c.aircraft.GetInputs()?.throttle ?? 0f));
		page.Rect(0, num4 - 1, 64, 3, WHT);
		page.Text(2, 164, $"{(c.Rpm(0) + c.Rpm(1)) * 0.5f:0}", WHT);
	}

	static Displays()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		bright = 2f;
		mapST = new Vector4(0.358f, 0.75f, 0.196f, 0.25f);
		corners = new Vector3[4];
		BG = new Color32((byte)3, (byte)10, (byte)6, byte.MaxValue);
		GRN = new Color32((byte)90, byte.MaxValue, (byte)120, byte.MaxValue);
		DIM = new Color32((byte)40, (byte)120, (byte)60, byte.MaxValue);
		WHT = new Color32((byte)225, (byte)240, (byte)228, byte.MaxValue);
		AMB = new Color32(byte.MaxValue, (byte)190, (byte)40, byte.MaxValue);
		RED = new Color32(byte.MaxValue, (byte)64, (byte)48, byte.MaxValue);
		CYN = new Color32((byte)90, (byte)205, byte.MaxValue, byte.MaxValue);
	}
}
