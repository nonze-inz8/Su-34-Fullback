using UnityEngine;
using Object = UnityEngine.Object;

namespace Su34;

public class Su34FlameMirror : MonoBehaviour
{
	public Renderer src;

	public Renderer dst;

	private void LateUpdate()
	{
		if (!((Object)(object)src == (Object)null) && !((Object)(object)dst == (Object)null))
		{
			if (dst.enabled != src.enabled)
			{
				dst.enabled = src.enabled;
			}
			if (src.enabled && (Object)(object)dst.sharedMaterial != (Object)(object)src.sharedMaterial)
			{
				dst.sharedMaterial = src.sharedMaterial;
			}
		}
	}
}
