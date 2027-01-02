using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Su34;

public class Su34Runtime : MonoBehaviour
{
	public Aircraft aircraft;

	public Renderer[] skin;

	public UnitPart[] skinParts;

	public Renderer[] internalRenderers;

	public UnitPart[] internalParts;

	public Vector3 gunPortLocal;

	public bool hasGunPort;

	public bool gameShader = true;

	private float[] lastHp;

	private bool[] internalShown;

	private float next;

	private float nextLivery;

	private Texture2D livery;

	private int curSkin = -2;

	private MaterialPropertyBlock mpb;

	private static bool logged;

	private void Start()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		mpb = new MaterialPropertyBlock();
		lastHp = new float[skin?.Length ?? 0];
		for (int i = 0; i < lastHp.Length; i++)
		{
			lastHp[i] = 100f;
		}
		if (internalRenderers != null)
		{
			internalShown = new bool[internalRenderers.Length];
			for (int j = 0; j < internalRenderers.Length; j++)
			{
				if ((Object)(object)internalRenderers[j] != (Object)null)
				{
					internalRenderers[j].enabled = false;
				}
			}
		}
		if (!logged)
		{
			logged = true;
			Su34Plugin.Log.LogInfo((object)$"Su-34 spawned: {skin?.Length} skin renderers, parts {((!((Object)(object)aircraft != (Object)null)) ? ((int?)null) : ((Unit)aircraft).partLookup?.Count)}");
		}
		this.StartCoroutine(HangarGuard());
		if (hasGunPort)
		{
			this.StartCoroutine(RelocateSpawnedGun());
		}
	}

	private IEnumerator RelocateSpawnedGun()
	{
		yield return null;
		yield return null;
		if ((Object)(object)aircraft == (Object)null)
		{
			yield break;
		}
		Vector3 worldPos = aircraft.transform.TransformPoint(gunPortLocal);
		Gun[] guns = aircraft.GetComponentsInChildren<Gun>(true);
		foreach (Gun g in guns)
		{
			Transform[] muzzles = HarmonyLib.Traverse.Create(g).Field("muzzles").GetValue<Transform[]>();
			if (muzzles != null)
			{
				foreach (Transform m in muzzles)
				{
					if ((Object)(object)m != (Object)null)
					{
						m.position = worldPos;
						m.rotation = aircraft.transform.rotation;
					}
				}
			}
			ParticleSystem[] ps = HarmonyLib.Traverse.Create(g).Field("muzzleParticles").GetValue<ParticleSystem[]>();
			if (ps != null)
			{
				foreach (ParticleSystem p in ps)
				{
					if ((Object)(object)p != (Object)null)
					{
						p.transform.position = worldPos;
						p.transform.rotation = aircraft.transform.rotation;
					}
				}
			}
			Transform ej = HarmonyLib.Traverse.Create(g).Field("ejectionTransform").GetValue<Transform>();
			if ((Object)(object)ej != (Object)null)
			{
				ej.position = worldPos + aircraft.transform.TransformDirection(new Vector3(0.08f, -0.15f, -0.5f));
			}
		}
	}

	private IEnumerator HangarGuard()
	{
		float t0 = Time.time;
		Hangar h = null;
		while (Time.time - t0 < 5f)
		{
			try
			{
				h = (((Object)(object)aircraft != (Object)null) ? aircraft.NetworkspawningHangar : null);
			}
			catch
			{
				h = null;
			}
			if ((Object)(object)h != (Object)null)
			{
				break;
			}
			yield return null;
		}
		if ((Object)(object)h == (Object)null || (Object)(object)h.attachedUnit == (Object)null || (Object)(object)aircraft == (Object)null)
		{
			yield break;
		}
		Collider[] mine = (from c in ((Component)aircraft).GetComponentsInChildren<Collider>(true)
			where (Object)(object)c != (Object)null && !c.isTrigger
			select c).ToArray();
		Collider[] theirs = (from c in ((Component)h.attachedUnit).GetComponentsInChildren<Collider>(true)
			where (Object)(object)c != (Object)null && !c.isTrigger
			select c).ToArray();
		Collider[] array = mine;
		foreach (Collider val in array)
		{
			Collider[] array2 = theirs;
			foreach (Collider val2 in array2)
			{
				Physics.IgnoreCollision(val, val2, true);
			}
		}
		Transform ht = ((Component)h).transform;
		while ((Object)(object)aircraft != (Object)null && (Object)(object)ht != (Object)null && Time.time - t0 < 240f)
		{
			Vector3 val3 = ((Component)aircraft).transform.position - ht.position;
			if (!(val3.sqrMagnitude < 6400f))
			{
				break;
			}
			yield return (object)new WaitForSeconds(0.5f);
		}
		array = mine;
		foreach (Collider val4 in array)
		{
			Collider[] array2 = theirs;
			foreach (Collider val5 in array2)
			{
				if ((Object)(object)val4 != (Object)null && (Object)(object)val5 != (Object)null)
				{
					Physics.IgnoreCollision(val4, val5, false);
				}
			}
		}
	}

	private int SkinIndex()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Invalid comparison between Unknown and I4
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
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
		if (skin == null || (Object)(object)aircraft == (Object)null)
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
		for (int i = 0; i < skin.Length; i++)
		{
			Renderer val = skin[i];
			if ((Object)(object)val == (Object)null)
			{
				continue;
			}
			float num = (((Object)(object)skinParts[i] != (Object)null) ? skinParts[i].hitPoints : 100f);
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
			if ((Object)(object)livery != (Object)null)
			{
				if (gameShader)
				{
					mpb.SetTexture("_Livery", (Texture)(object)livery);
					mpb.SetTexture("_Basecolor", (Texture)(object)livery);
				}
				else
				{
					mpb.SetTexture("_BaseMap", (Texture)(object)livery);
				}
			}
			val.SetPropertyBlock(mpb);
		}
		if (internalRenderers != null && internalParts != null && internalShown != null)
		{
			for (int j = 0; j < internalRenderers.Length; j++)
			{
				if (internalShown[j] || (Object)(object)internalRenderers[j] == (Object)null)
				{
					continue;
				}
				UnitPart p = (j < internalParts.Length) ? internalParts[j] : null;
				if ((Object)(object)p != (Object)null && (p.hitPoints < 95f || p.IsDetached()))
				{
					internalShown[j] = true;
					internalRenderers[j].enabled = true;
				}
			}
		}
	}
}
