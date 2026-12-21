using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Su34;

internal class Pack
{
	public class Obj
	{
		public string name;

		public string attach;

		public string surf;

		public string grp;

		public int kind;

		public int flags;

		public int gflags;

		public Vector3[] v;

		public Vector3[] n;

		public Vector2[] uv;

		public int[] mats;

		public int[][] idx;

		public Vector3[] sPos;

		public Quaternion[] sRot;

		public Bounds bounds;
	}

	public class Emp
	{
		public string name;

		public Vector3 pos;

		public Vector3 fwd;

		public Vector3 up;

		public Vector3[] sPos;

		public Quaternion[] sRot;
	}

	public class Gauge
	{
		public string kind;

		public Vector3 o;

		public Vector3 x;

		public Vector3 y;

		public Vector3 z;

		public float r;
	}

	public float[] frames;

	public List<Obj> objs = new List<Obj>();

	public Dictionary<string, Emp> emps = new Dictionary<string, Emp>();

	public Dictionary<string, (Vector3 pivot, Vector3 axis)> hinges = new Dictionary<string, (Vector3, Vector3)>();

	public List<Vector2> belly = new List<Vector2>();

	public List<Gauge> gauges = new List<Gauge>();

	public Dictionary<string, Vector4> rects = new Dictionary<string, Vector4>();

	private static string Str(BinaryReader r)
	{
		return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
	}

	private static Vector3 V3(BinaryReader r)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
	}

	private static Vector3[] V3s(BinaryReader r, int n)
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = r.ReadBytes(n * 12);
		float[] array2 = new float[n * 3];
		Buffer.BlockCopy(array, 0, array2, 0, array.Length);
		Vector3[] array3 = new Vector3[n];
		for (int i = 0; i < n; i++)
		{
			array3[i] = new Vector3(array2[3 * i], array2[3 * i + 1], array2[3 * i + 2]);
		}
		return array3;
	}

	private static Vector2[] V2s(BinaryReader r, int n)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = r.ReadBytes(n * 8);
		float[] array2 = new float[n * 2];
		Buffer.BlockCopy(array, 0, array2, 0, array.Length);
		Vector2[] array3 = new Vector2[n];
		for (int i = 0; i < n; i++)
		{
			array3[i] = new Vector2(array2[2 * i], array2[2 * i + 1]);
		}
		return array3;
	}

	private static Quaternion Rot(Vector3 fwd, Vector3 up)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		if (!(fwd.sqrMagnitude < 1E-08f))
		{
			return Quaternion.LookRotation(fwd, up);
		}
		return Quaternion.identity;
	}

	public static Pack Load(Stream s)
	{
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Unknown result type (might be due to invalid IL or missing references)
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_043f: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0525: Unknown result type (might be due to invalid IL or missing references)
		Pack pack = new Pack();
		using (GZipStream gZipStream = new GZipStream(s, CompressionMode.Decompress))
		{
			using MemoryStream memoryStream = new MemoryStream();
			gZipStream.CopyTo(memoryStream);
			memoryStream.Position = 0L;
			BinaryReader binaryReader = new BinaryReader(memoryStream);
			if (Encoding.ASCII.GetString(binaryReader.ReadBytes(4)) != "S34M")
			{
				throw new Exception("bad mesh pack");
			}
			binaryReader.ReadInt32();
			int num = binaryReader.ReadInt32();
			pack.frames = new float[num];
			for (int i = 0; i < num; i++)
			{
				pack.frames[i] = binaryReader.ReadSingle();
			}
			int num2 = binaryReader.ReadInt32();
			for (int j = 0; j < num2; j++)
			{
				Obj obj = new Obj
				{
					name = Str(binaryReader),
					kind = binaryReader.ReadByte(),
					attach = Str(binaryReader),
					flags = binaryReader.ReadInt32(),
					surf = Str(binaryReader),
					grp = Str(binaryReader),
					gflags = binaryReader.ReadInt32()
				};
				int n = binaryReader.ReadInt32();
				obj.v = V3s(binaryReader, n);
				obj.n = V3s(binaryReader, n);
				obj.uv = V2s(binaryReader, n);
				int num3 = binaryReader.ReadInt32();
				obj.mats = new int[num3];
				obj.idx = new int[num3][];
				for (int k = 0; k < num3; k++)
				{
					obj.mats[k] = binaryReader.ReadInt32();
					int num4 = binaryReader.ReadInt32();
					byte[] array = binaryReader.ReadBytes(num4 * 4);
					obj.idx[k] = new int[num4];
					Buffer.BlockCopy(array, 0, obj.idx[k], 0, array.Length);
				}
				if (obj.kind == 2)
				{
					obj.sPos = new Vector3[num];
					obj.sRot = new Quaternion[num];
					for (int l = 0; l < num; l++)
					{
						obj.sPos[l] = V3(binaryReader);
						Vector3 fwd = V3(binaryReader);
						Vector3 up = V3(binaryReader);
						obj.sRot[l] = Rot(fwd, up);
					}
				}
				Bounds bounds = new Bounds((obj.v.Length != 0) ? obj.v[0] : Vector3.zero, Vector3.zero);
				Vector3[] v = obj.v;
				Vector3[] array2 = v;
				foreach (Vector3 val in array2)
				{
					bounds.Encapsulate(val);
				}
				obj.bounds = bounds;
				pack.objs.Add(obj);
			}
			int num5 = binaryReader.ReadInt32();
			for (int num6 = 0; num6 < num5; num6++)
			{
				Emp emp = new Emp
				{
					name = Str(binaryReader),
					pos = V3(binaryReader),
					fwd = V3(binaryReader),
					up = V3(binaryReader)
				};
				if (binaryReader.ReadInt32() == 1)
				{
					emp.sPos = new Vector3[num];
					emp.sRot = new Quaternion[num];
					for (int num7 = 0; num7 < num; num7++)
					{
						emp.sPos[num7] = V3(binaryReader);
						Vector3 fwd2 = V3(binaryReader);
						Vector3 up2 = V3(binaryReader);
						emp.sRot[num7] = Rot(fwd2, up2);
					}
				}
				pack.emps[emp.name] = emp;
			}
			int num8 = binaryReader.ReadInt32();
			for (int num9 = 0; num9 < num8; num9++)
			{
				string key = Str(binaryReader);
				Vector3 item = V3(binaryReader);
				Vector3 item2 = V3(binaryReader);
				pack.hinges[key] = (item, item2);
			}
			int num10 = binaryReader.ReadInt32();
			for (int num11 = 0; num11 < num10; num11++)
			{
				pack.belly.Add(new Vector2(binaryReader.ReadSingle(), binaryReader.ReadSingle()));
			}
			if (memoryStream.Position < memoryStream.Length)
			{
				int num12 = binaryReader.ReadInt32();
				for (int num13 = 0; num13 < num12; num13++)
				{
					pack.gauges.Add(new Gauge
					{
						kind = Str(binaryReader),
						o = V3(binaryReader),
						x = V3(binaryReader),
						y = V3(binaryReader),
						z = V3(binaryReader),
						r = binaryReader.ReadSingle()
					});
				}
				int num14 = binaryReader.ReadInt32();
				for (int num15 = 0; num15 < num14; num15++)
				{
					string key2 = Str(binaryReader);
					pack.rects[key2] = new Vector4(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
				}
			}
		}
		return pack;
	}

	public Obj Get(string name)
	{
		return objs.FirstOrDefault((Obj o) => o.name == name);
	}
}
