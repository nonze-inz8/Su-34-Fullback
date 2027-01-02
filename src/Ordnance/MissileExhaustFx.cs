using UnityEngine;

namespace Su34.Ordnance;

internal static class MissileExhaustFx
{
	private static Texture2D _softCircleTex;
	private static Material _flameMat;

	private static Texture2D SoftCircleTex()
	{
		if (_softCircleTex != null) return _softCircleTex;
		const int n = 64;
		_softCircleTex = new Texture2D(n, n, TextureFormat.RGBA32, false)
		{
			wrapMode = TextureWrapMode.Clamp
		};
		for (int y = 0; y < n; y++)
		{
			for (int x = 0; x < n; x++)
			{
				float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
				float a = Mathf.Clamp01(1f - d);
				a = a * a * (3f - 2f * a);
				_softCircleTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
			}
		}
		_softCircleTex.Apply();
		return _softCircleTex;
	}

	private static Material FlameMat()
	{
		if (_flameMat != null) return _flameMat;
		Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
			?? Shader.Find("Particles/Standard Unlit")
			?? Shader.Find("Sprites/Default");
		_flameMat = new Material(sh) { name = "RU_Missile_Flame" };
		var tex = SoftCircleTex();
		_flameMat.SetTexture("_BaseMap", tex);
		_flameMat.SetTexture("_MainTex", tex);
		_flameMat.SetColor("_BaseColor", Color.white);
		_flameMat.SetColor("_Color", Color.white);
		_flameMat.SetFloat("_Surface", 1f);
		_flameMat.SetFloat("_Blend", 2f);
		_flameMat.SetInt("_SrcBlend", 5);
		_flameMat.SetInt("_DstBlend", 1);
		_flameMat.SetInt("_ZWrite", 0);
		_flameMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		_flameMat.renderQueue = 3150;
		return _flameMat;
	}

	public static ParticleSystem[] CreateFlamePlume(Transform fxTr, float scale)
	{
		var root = new GameObject("RU_RocketFlame");
		root.transform.SetParent(fxTr, false);
		root.transform.localPosition = Vector3.zero;
		root.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

		// Hot white-yellow core flame
		var coreGo = new GameObject("CoreFlame");
		coreGo.transform.SetParent(root.transform, false);
		var corePs = coreGo.AddComponent<ParticleSystem>();
		var cm = corePs.main;
		cm.loop = true;
		cm.playOnAwake = false;
		cm.simulationSpace = ParticleSystemSimulationSpace.Local;
		cm.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
		cm.startSpeed = new ParticleSystem.MinMaxCurve(38f * scale, 52f * scale);
		cm.startSize = new ParticleSystem.MinMaxCurve(0.32f * scale, 0.52f * scale);
		cm.maxParticles = 240;
		cm.startColor = new Color(1f, 0.96f, 0.78f, 0.95f);
		var ce = corePs.emission;
		ce.rateOverTime = 180f;
		var csh = corePs.shape;
		csh.enabled = true;
		csh.shapeType = ParticleSystemShapeType.Cone;
		csh.angle = 3.5f;
		csh.radius = 0.09f * scale;
		var ccol = corePs.colorOverLifetime;
		ccol.enabled = true;
		var cg = new Gradient();
		cg.colorKeys = new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.98f, 0.85f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.12f), 0.6f), new GradientColorKey(new Color(1f, 0.25f, 0.02f), 1f) };
		cg.alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) };
		ccol.color = cg;
		var csz = corePs.sizeOverLifetime;
		csz.enabled = true;
		csz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));
		var cr = coreGo.GetComponent<ParticleSystemRenderer>();
		cr.sharedMaterial = FlameMat();
		cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		corePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		// Outer orange rocket plume
		var outerGo = new GameObject("OuterFlame");
		outerGo.transform.SetParent(root.transform, false);
		var outerPs = outerGo.AddComponent<ParticleSystem>();
		var om = outerPs.main;
		om.loop = true;
		om.playOnAwake = false;
		om.simulationSpace = ParticleSystemSimulationSpace.Local;
		om.startLifetime = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
		om.startSpeed = new ParticleSystem.MinMaxCurve(42f * scale, 60f * scale);
		om.startSize = new ParticleSystem.MinMaxCurve(0.42f * scale, 0.68f * scale);
		om.maxParticles = 280;
		om.startColor = new Color(1f, 0.52f, 0.08f, 0.88f);
		var oe = outerPs.emission;
		oe.rateOverTime = 180f;
		var osh = outerPs.shape;
		osh.enabled = true;
		osh.shapeType = ParticleSystemShapeType.Cone;
		osh.angle = 6f;
		osh.radius = 0.12f * scale;
		var ocol = outerPs.colorOverLifetime;
		ocol.enabled = true;
		var og = new Gradient();
		og.colorKeys = new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.58f, 0.12f), 0f), new GradientColorKey(new Color(0.95f, 0.22f, 0.02f), 0.55f), new GradientColorKey(new Color(0.5f, 0.05f, 0f), 1f) };
		og.alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.55f, 0.55f), new GradientAlphaKey(0f, 1f) };
		ocol.color = og;
		var osz = outerPs.sizeOverLifetime;
		osz.enabled = true;
		osz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.45f, 1.1f), new Keyframe(1f, 0.25f)));
		var or = outerGo.GetComponent<ParticleSystemRenderer>();
		or.sharedMaterial = FlameMat();
		or.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		outerPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		return new[] { corePs, outerPs };
	}
}
