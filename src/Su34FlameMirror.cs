using UnityEngine;

namespace Su34;

public class Su34FlameMirror : MonoBehaviour
{
	public Renderer src;

	public Renderer dst;

	private void LateUpdate()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected Obj, but got Unknown
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected Obj, but got Unknown
		//IL_009d: Expected Obj, but got Unknown
		if (!((Object)src == (Object)null) && !((Object)dst == (Object)null))
		{
			if (dst.enabled != src.enabled)
			{
				dst.enabled = src.enabled;
			}
			if (src.enabled && (Object)dst.sharedMaterial != (Object)src.sharedMaterial)
			{
				dst.sharedMaterial = src.sharedMaterial;
			}
		}
	}
}
