using System.Collections;
using System.Linq;
using UnityEngine;

namespace Su34;

public class Su34Runtime : MonoBehaviour
{
	public Aircraft aircraft;

	public Renderer[] skin;

	public UnitPart[] skinParts;

	public bool gameShader = true;

	private float[] lastHp;

	private float next;

	private float nextLivery;

	private Texture2D livery;

	private int curSkin = -2;

	private MaterialPropertyBlock mpb;

	private static bool logged;

	private void Start()
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected Obj, but got Unknown
		mpb = new MaterialPropertyBlock();
		lastHp = new float[skin?.Length ?? 0];
		for (int i = 0; i < lastHp.Length; i++)
		{
			lastHp[i] = 100f;
		}
		if (!logged)
		{
			logged = true;
			Su34Plugin.Log.LogInfo((object)$"Su-34 spawned: {skin?.Length} skin renderers, parts {(aircraft != null ? aircraft.partLookup?.Count : null)}");
		}
		((MonoBehaviour)this).StartCoroutine(HangarGuard());
	}

	private IEnumerator HangarGuard()
	{
		float t0 = Time.time;
		Hangar h = null;
		while (Time.time - t0 < 5f)
		{
			try
			{
				h = (((Object)aircraft != (Object)null) ? aircraft.NetworkspawningHangar : null);
			}
			catch
			{
				h = null;
			}
			if ((Object)h != (Object)null)
			{
				break;
			}
			yield return null;
		}
		if ((Object)h == (Object)null || (Object)h.attachedUnit == (Object)null || (Object)aircraft == (Object)null)
		{
			yield break;
		}
		Collider[] mine = ((Component)aircraft).GetComponentsInChildren<Collider>(true).Where((Collider c) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)c != (Object)null && !c.isTrigger;
		}).ToArray();
		Collider[] theirs = ((Component)h.attachedUnit).GetComponentsInChildren<Collider>(true).Where((Collider c) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)c != (Object)null && !c.isTrigger;
		}).ToArray();
		Collider[] array = mine;
		Collider[] array2 = array;
		foreach (Collider val in array2)
		{
			Collider[] array3 = theirs;
			Collider[] array4 = array3;
			foreach (Collider val2 in array4)
			{
				Physics.IgnoreCollision(val, val2, true);
			}
		}
		Transform ht = ((Component)h).transform;
		while ((Object)aircraft != (Object)null && (Object)ht != (Object)null && Time.time - t0 < 240f)
		{
			Vector3 val3 = ((Component)aircraft).transform.position - ht.position;
			if (!(val3.sqrMagnitude < 6400f))
			{
				break;
			}
			yield return (object)new WaitForSeconds(0.5f);
		}
		array = mine;
		Collider[] array5 = array;
		foreach (Collider val4 in array5)
		{
			Collider[] array6 = theirs;
			Collider[] array7 = array6;
			foreach (Collider val5 in array7)
			{
				if ((Object)val4 != (Object)null && (Object)val5 != (Object)null)
				{
					Physics.IgnoreCollision(val4, val5, false);
				}
			}
		}
	}

	private int SkinIndex()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Invalid comparison between Unknown and I4
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			LiveryKey networkLiveryKey = aircraft.NetworkLiveryKey;
			if ((int)networkLiveryKey.Type > 0)
			{
				return 0;
			}
			AircraftParameters aircraftParameters = aircraft.GetAircraftParameters();
			if (aircraftParameters?.liveries == null || networkLiveryKey.Index < 0 || networkLiveryKey.Index >= aircraftParameters.liveries.Count)
			{
				return 0;
			}
			string text = aircraftParameters.liveries[networkLiveryKey.Index].name ?? "";
			for (int i = 0; i < Materials.SkinLabels.Length; i++)
			{
				if (text == Materials.SkinLabels[i])
				{
					return i;
				}
			}
			return networkLiveryKey.Index % Materials.SkinNames.Length;
		}
		catch
		{
			return 0;
		}
	}

	private void Update()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		if (skin == null || (Object)aircraft == (Object)null)
		{
			return;
		}
		float time = Time.time;
		if (time >= nextLivery)
		{
			nextLivery = time + 0.5f;
			int num = SkinIndex();
			if (num != curSkin)
			{
				curSkin = num;
				livery = Materials.Skin(num);
				Apply(force: true);
				return;
			}
		}
		if (!(time < next))
		{
			next = time + 0.2f;
			Apply(force: false);
		}
	}

	private void Apply(bool force)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected Obj, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Expected Obj, but got Unknown
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Expected Obj, but got Unknown
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Expected Obj, but got Unknown
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected Obj, but got Unknown
		for (int i = 0; i < skin.Length; i++)
		{
			Renderer val = skin[i];
			if ((Object)val == (Object)null)
			{
				continue;
			}
			float num = (((Object)skinParts[i] != (Object)null) ? skinParts[i].hitPoints : 100f);
			if (!force && Mathf.Abs(num - lastHp[i]) < 0.5f)
			{
				continue;
			}
			lastHp[i] = num;
			val.GetPropertyBlock(mpb);
			if (gameShader)
			{
				mpb.SetFloat("_HitPoints", num);
			}
			if ((Object)livery != (Object)null)
			{
				if (gameShader)
				{
					mpb.SetTexture("_Livery", (Texture)livery);
					mpb.SetTexture("_Basecolor", (Texture)livery);
				}
				else
				{
					mpb.SetTexture("_BaseMap", (Texture)livery);
				}
			}
			val.SetPropertyBlock(mpb);
		}
	}
}
