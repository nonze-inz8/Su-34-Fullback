using System;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace Su34;

internal static class BootAnim
{
	private static readonly MethodInfo LoadImageMethod = AccessTools.Method(typeof(ImageConversion), "LoadImage", new Type[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
	private static byte[][] frames;
	private static float fps = 8f;
	private static bool loaded;
	private static Texture2D tex;
	private static int curIdx = -1;

	private static Su34Cockpit activeOwner;
	private static bool started;
	private static bool finished;
	private static float startTime;

	internal static bool IsPlaying => started && !finished && frames != null && frames.Length > 0;
	internal static Texture2D CurrentTexture => tex;

	private static void EnsureLoaded()
	{
		if (loaded) return;
		loaded = true;
		try
		{
			Assembly asm = typeof(BootAnim).Assembly;
			using Stream s = asm.GetManifestResourceStream("Su34.res.boot_anim.bin");
			if (s == null) return;
			using BinaryReader br = new BinaryReader(s);
			string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
			if (magic != "BOOT") return;
			int count = br.ReadInt32();
			fps = Mathf.Max(1f, br.ReadSingle());
			frames = new byte[count][];
			for (int i = 0; i < count; i++)
			{
				int len = br.ReadInt32();
				frames[i] = br.ReadBytes(len);
			}
			tex = new Texture2D(4, 4, TextureFormat.RGB24, false)
			{
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Bilinear
			};
		}
		catch (Exception ex)
		{
			Su34Plugin.Log?.LogWarning("Su-34 boot anim load failed: " + ex.Message);
			frames = null;
		}
	}

	internal static void Reset(Su34Cockpit c)
	{
		activeOwner = c;
		started = false;
		finished = false;
		startTime = 0f;
		curIdx = -1;
	}

	internal static bool Update(Su34Cockpit c)
	{
		EnsureLoaded();
		if (frames == null || frames.Length == 0 || tex == null || c == null || c.aircraft == null)
		{
			return false;
		}
		if (activeOwner != c)
		{
			Reset(c);
		}
		if (finished)
		{
			return false;
		}

		// Trigger playback the instant the engine starts after spawn (RPM > 5% or throttle > 5%)
		if (!started)
		{
			bool engineOn = c.Rpm(0) > 5f || c.Rpm(1) > 5f;
			if (!engineOn)
			{
				try
				{
					ControlInputs inp = c.aircraft.GetInputs();
					if (inp != null && inp.throttle > 0.05f) engineOn = true;
				}
				catch { }
			}
			if (engineOn)
			{
				started = true;
				startTime = Time.unscaledTime;
				curIdx = -1;
			}
			else
			{
				return false;
			}
		}

		float elapsed = Time.unscaledTime - startTime;
		int idx = Mathf.FloorToInt(elapsed * fps);
		if (idx >= frames.Length)
		{
			finished = true;
			return false;
		}
		if (idx != curIdx && idx >= 0)
		{
			curIdx = idx;
			LoadImageMethod?.Invoke(null, new object[] { tex, frames[idx], false });
		}
		return true;
	}
}
