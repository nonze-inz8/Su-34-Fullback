using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Su34;

internal class Page
{
	public const int CW = 12;

	public const int CH = 20;

	public readonly int W;

	public readonly int H;

	public readonly Color32[] px;

	public readonly Texture2D tex;

	private static byte[] font;

	private static Dictionary<char, int> glyph;

	private const int FW = 192;

	private const int FCOLS = 16;

	public bool alpha;

	public Page(int w, int h)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected Obj, but got Unknown
		W = w;
		H = h;
		px = new Color32[w * h];
		tex = new Texture2D(w, h, (TextureFormat)4, true, false)
		{
			name = "su34_mfd",
			filterMode = (FilterMode)2,
			wrapMode = (TextureWrapMode)1,
			anisoLevel = 4
		};
		if (font != null)
		{
			return;
		}
		font = Builder.ResBytes("font.raw");
		string text;
		using (Stream stream = Builder.Res("font_chars.txt"))
		{
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			text = streamReader.ReadToEnd().TrimEnd('\r', '\n');
		}
		glyph = new Dictionary<char, int>();
		for (int i = 0; i < text.Length; i++)
		{
			glyph[text[i]] = i;
		}
	}

	public void Upload()
	{
		tex.SetPixels32(px);
		tex.Apply(true);
	}

	public void Clear(Color32 c)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < px.Length; i++)
		{
			px[i] = c;
		}
	}

	public void Rect(int x, int y, int w, int h, Color32 c)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Max(0, x);
		int num2 = Math.Min(W, x + w);
		int num3 = Math.Max(0, y);
		int num4 = Math.Min(H, y + h);
		for (int i = num3; i < num4; i++)
		{
			int num5 = (H - 1 - i) * W;
			for (int j = num; j < num2; j++)
			{
				px[num5 + j] = c;
			}
		}
	}

	public void Frame(int x, int y, int w, int h, Color32 c)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		Rect(x, y, w, 1, c);
		Rect(x, y + h - 1, w, 1, c);
		Rect(x, y, 1, h, c);
		Rect(x + w - 1, y, 1, h, c);
	}

	public void Text(int x, int y, string s, Color32 c, int scale = 1)
	{
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(s))
		{
			return;
		}
		for (int i = 0; i < s.Length; i++)
		{
			if (!glyph.TryGetValue(s[i], out var value))
			{
				value = (glyph.TryGetValue('?', out var value2) ? value2 : 0);
			}
			int num = value % 16 * 12;
			int num2 = value / 16 * 20;
			for (int j = 0; j < 20 * scale; j++)
			{
				int num3 = y + j;
				if (num3 < 0 || num3 >= H)
				{
					continue;
				}
				int num4 = (H - 1 - num3) * W;
				int num5 = num2 + j / scale;
				for (int k = 0; k < 12 * scale; k++)
				{
					int num6 = x + i * 12 * scale + k;
					if (num6 < 0 || num6 >= W)
					{
						continue;
					}
					int num7 = font[num5 * 192 + num + k / scale];
					if (num7 >= 8)
					{
						Color32 val = px[num4 + num6];
						if (alpha)
						{
							px[num4 + num6] = new Color32(c.r, c.g, c.b, (byte)Math.Max(val.a, num7));
						}
						else
						{
							px[num4 + num6] = new Color32((byte)(val.r + (c.r - val.r) * num7 / 255), (byte)(val.g + (c.g - val.g) * num7 / 255), (byte)(val.b + (c.b - val.b) * num7 / 255), byte.MaxValue);
						}
					}
				}
			}
		}
	}

	private void Dot(int x, int y, int t, Color32 c)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		for (int i = y - t / 2; i < y - t / 2 + t; i++)
		{
			if (i < 0 || i >= H)
			{
				continue;
			}
			for (int j = x - t / 2; j < x - t / 2 + t; j++)
			{
				if (j >= 0 && j < W)
				{
					px[i * W + j] = c;
				}
			}
		}
	}

	public void LineUp(float x0, float y0, float x1, float y1, Color32 c, int t)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		int num = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1;
		for (int i = 0; i <= num; i++)
		{
			float num2 = (float)i / (float)num;
			Dot(Mathf.RoundToInt(Mathf.Lerp(x0, x1, num2)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, num2)), t, c);
		}
	}

	public void TriUp(float x, float y, float dx, float dy, float s, Color32 c)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		float num = 0f - dy;
		Vector2 val = new Vector2(x + dx * s, y + dy * s);
		Vector2 val2 = new Vector2(x - dx * s * 0.6f + num * s * 0.7f, y - dy * s * 0.6f + dx * s * 0.7f);
		Vector2 val3 = new Vector2(x - dx * s * 0.6f - num * s * 0.7f, y - dy * s * 0.6f - dx * s * 0.7f);
		int val4 = (int)Mathf.Min(val.x, Mathf.Min(val2.x, val3.x));
		int val5 = (int)Mathf.Max(val.x, Mathf.Max(val2.x, val3.x)) + 1;
		int val6 = (int)Mathf.Min(val.y, Mathf.Min(val2.y, val3.y));
		int val7 = (int)Mathf.Max(val.y, Mathf.Max(val2.y, val3.y)) + 1;
		for (int i = Math.Max(0, val6); i <= Math.Min(H - 1, val7); i++)
		{
			for (int j = Math.Max(0, val4); j <= Math.Min(W - 1, val5); j++)
			{
				Vector2 val8 = new Vector2((float)j, (float)i);
				float num2 = Cross(val2 - val, val8 - val);
				float num3 = Cross(val3 - val2, val8 - val2);
				float num4 = Cross(val - val3, val8 - val3);
				if ((num2 >= 0f && num3 >= 0f && num4 >= 0f) || (num2 <= 0f && num3 <= 0f && num4 <= 0f))
				{
					px[i * W + j] = c;
				}
			}
		}
	}

	private static float Cross(Vector2 u, Vector2 v)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		return u.x * v.y - u.y * v.x;
	}

	public void TextUp(float x, float yUp, string s, Color32 c)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		Text(Mathf.RoundToInt(x), Mathf.RoundToInt((float)(H - 1) - yUp), s, c);
	}
}
