using System.Collections.Generic;
using UnityEngine;

namespace Su34.Ordnance;

internal sealed class OrdnanceDeployAnimator : MonoBehaviour
{
	public sealed class Track
	{
		public Transform target;
		public OrdnancePack.AnimFrame[] frames;
	}

	[SerializeField] public string prefabName;
	[SerializeField] public float duration = 0.45f;
	[SerializeField] public float deployDelay = 0.20f;

	private Track[] _tracks;
	private float _t;
	private bool _done;

	private void Start()
	{
		var data = OrdnancePack.Current?.GetData(prefabName);
		if (data == null || data.nodes == null)
		{
			_done = true;
			enabled = false;
			return;
		}

		// Re-bind live spawned clone's child Transforms by node name so Instantiate() never breaks animation tracks
		var byName = new Dictionary<string, Transform>(System.StringComparer.Ordinal);
		foreach (var tr in GetComponentsInChildren<Transform>(true))
		{
			if (tr != null && !byName.ContainsKey(tr.name))
				byName[tr.name] = tr;
		}

		var list = new List<Track>();
		for (int i = 0; i < data.nodes.Length; i++)
		{
			var nd = data.nodes[i];
			if (nd.animFrames == null || nd.animFrames.Length < 2) continue;
			string goName = "su34_" + nd.name;
			if (byName.TryGetValue(goName, out var target) && target != null)
			{
				list.Add(new Track { target = target, frames = nd.animFrames });
			}
		}

		if (list.Count == 0)
		{
			_done = true;
			enabled = false;
			return;
		}

		_tracks = list.ToArray();
		_t = 0f;
		Apply(0f);
	}

	private void Update()
	{
		if (_done || _tracks == null) return;
		_t += Time.deltaTime;
		if (_t < deployDelay) return;

		float u = duration > 0.01f ? Mathf.Clamp01((_t - deployDelay) / duration) : 1f;
		// Smooth ease-out curve for crisp mechanical deployment
		float e = 1f - (1f - u) * (1f - u);
		Apply(e);
		if (u >= 1f)
		{
			_done = true;
			enabled = false;
		}
	}

	private void Apply(float u)
	{
		for (int i = 0; i < _tracks.Length; i++)
		{
			var tr = _tracks[i];
			if (tr == null || tr.target == null || tr.frames == null || tr.frames.Length < 2) continue;
			float fIdx = u * (tr.frames.Length - 1);
			int i0 = Mathf.Clamp(Mathf.FloorToInt(fIdx), 0, tr.frames.Length - 1);
			int i1 = Mathf.Clamp(i0 + 1, 0, tr.frames.Length - 1);
			float frac = fIdx - i0;
			tr.target.localPosition = Vector3.Lerp(tr.frames[i0].pos, tr.frames[i1].pos, frac);
			tr.target.localRotation = Quaternion.Slerp(tr.frames[i0].rot, tr.frames[i1].rot, frac);
		}
	}
}
