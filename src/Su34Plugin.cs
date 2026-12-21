using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Su34;

[BepInPlugin("su34.fullback", "Su-34 Fullback", "2.0.0")]
public class Su34Plugin : BaseUnityPlugin
{
	public const string GUID = "su34.fullback";

	public const string VERSION = "2.0.0";

	public const string JsonKey = "Su34_Fullback";

	public const string DonorKey = "Multirole1";

	internal static ManualLogSource Log;

	internal static string PluginDir;

	internal const bool GameSkinShader = true;

	internal const bool Navigator = true;

	internal const bool Debris = true;

	internal const float ModelScale = 1.2f;

	internal const float MassScale = 1.45f;

	internal const float Agility = 0.85f;

	internal const float ThrustScale = 1.7f;

	internal const float EngineMaxSpeed = 620f;

	internal const float FuelScale = 1.4f;

	internal const float GearSpeed = 0.5f;

	internal const float DoorCloseDuration = 2.2f;

	internal const float DoorOpenDuration = 1f;

	internal const float RadarSize = 0.35f;

	internal const int RankRequired = 3;

	internal const bool WriteReport = true;

	internal static GameObject Template;

	internal static AircraftDefinition Def;

	internal static AircraftDefinition Donor;

	private static bool built;

	private static readonly AccessTools.FieldRef<Hangar, AircraftDefinition[]> hangarAircraft = AccessTools.FieldRefAccess<Hangar, AircraftDefinition[]>("availableAircraft");

	private static readonly string[] HeavyKeys = new string[2] { "FastBomber1", "Darkreach" };

	private static readonly HashSet<string> loggedHangars = new HashSet<string>();

	private static readonly StringBuilder hangarLog = new StringBuilder();

	private void Awake()
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Expected Obj, but got Unknown
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected Obj, but got Unknown
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected Obj, but got Unknown
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Expected Obj, but got Unknown
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Expected Obj, but got Unknown
		Log = Logger;
		PluginDir = Path.GetDirectoryName(((BaseUnityPlugin)this).Info.Location);
		try
		{
			string path = Path.Combine(Paths.ConfigPath, "su34.fullback.cfg");
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
		Harmony val = new Harmony("su34.fullback");
		MethodInfo methodInfo = AccessTools.Method(typeof(Encyclopedia), "AfterLoad", Type.EmptyTypes, (Type[])null);
		HarmonyMethod val2 = new HarmonyMethod(typeof(Su34Plugin), "EncPostfix", (Type[])null);
		val2.priority = 0;
		val2.after = new string[1] { "com.nikkorap.blueprinter" };
		val.Patch((MethodBase)methodInfo, (HarmonyMethod)null, val2, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(Unit), "GetPrefabMass", (Type[])null, (Type[])null), new HarmonyMethod(typeof(Su34Plugin), "MassPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(Airbase), "AddHangar", (Type[])null, (Type[])null), new HarmonyMethod(typeof(Su34Plugin), "HangarPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(StatusDisplay), "Initialize", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(Su34Plugin), "StatusPostfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		Log.LogInfo((object)"Su-34 Fullback 1.3.0 ready");
	}

	private static void EncPostfix(Encyclopedia __instance)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Expected Obj, but got Unknown
		if (built)
		{
			return;
		}
		built = true;
		try
		{
			DateTime now = DateTime.Now;
			Builder.Build(__instance);
			Log.LogInfo((object)$"Su-34 built in {(DateTime.Now - now).TotalSeconds:F1} s");
		}
		catch (Exception ex)
		{
			Log.LogError((object)("Su-34 build failed: " + ex));
			try
			{
				if ((Object)Def != (Object)null)
				{
					__instance.aircraft.Remove(Def);
					Encyclopedia.Lookup?.Remove("Su34_Fullback");
				}
			}
			catch
			{
			}
			Def = null;
		}
		finally
		{
			Builder.FlushReport();
		}
	}

	private static void StatusPostfix(StatusDisplay __instance, Aircraft aircraft)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected Obj, but got Unknown
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected Obj, but got Unknown
		//IL_0041: Expected Obj, but got Unknown
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected Obj, but got Unknown
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Expected Obj, but got Unknown
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)Def == (Object)null || (Object)aircraft == (Object)null || (Object)aircraft.GetAircraftParameters() != (Object)Def.aircraftParameters)
			{
				return;
			}
			Sprite val = Builder.Silhouette();
			if (!((Object)val == (Object)null))
			{
				Image value = Traverse.Create((object)__instance).Field("aircraftBackground").GetValue<Image>();
				if (!((Object)value == (Object)null))
				{
					RectTransform rectTransform = ((Graphic)value).rectTransform;
					ManualLogSource log = Log;
					object[] array = new object[4];
					Sprite sprite = value.sprite;
					array[0] = (((Object)(object)sprite != (Object)null) ? ((Object)sprite).name : null);
					Sprite sprite2 = value.sprite;
					array[1] = (((Object)(object)sprite2 != (Object)null) ? ((object)sprite2.rect) : null);
					array[2] = value.type;
					array[3] = value.preserveAspect;
					string text = string.Format("[sil] sprite={0} rect={1} type={2} preserveAspect={3} ", array);
					string text2 = $"pos={rectTransform.anchoredPosition} size={rectTransform.sizeDelta} pivot={rectTransform.pivot} rot={((Transform)rectTransform).localEulerAngles} scale={((Transform)rectTransform).localScale} ";
					object[] array2 = new object[4] { rectTransform.anchorMin, rectTransform.anchorMax, null, null };
					Transform parent = ((Transform)rectTransform).parent;
					array2[2] = (((Object)(object)parent != (Object)null) ? ((Object)parent).name : null);
					Transform parent2 = ((Transform)rectTransform).parent;
					Transform val2 = ((parent2 is RectTransform) ? parent2 : null);
					array2[3] = (((Object)(object)val2 != (Object)null) ? ((object)val2.localEulerAngles) : null);
					log.LogInfo((object)(text + text2 + string.Format("aMin={0} aMax={1} parent={2} parentRot={3}", array2)));
					value.sprite = val;
					((Graphic)value).color = Color.white;
					value.type = UnityEngine.UI.Image.Type.Simple;
					value.preserveAspect = true;
					rectTransform.pivot = new Vector2(0.5f, 0.5f);
					((Transform)rectTransform).localRotation = Quaternion.identity;
					((Transform)rectTransform).localScale = Vector3.one;
				}
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("silhouette: " + ex.Message));
		}
	}

	private static bool MassPrefix(Unit __instance, ref float __result)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		//IL_003b: Expected Obj, but got Unknown
		if ((Object)Template == (Object)null || (Object)__instance == (Object)null || (Object)((Component)__instance).gameObject != (Object)Template)
		{
			return true;
		}
		float num = 0f;
		UnitPart[] componentsInChildren = ((Component)__instance).GetComponentsInChildren<UnitPart>(true);
		UnitPart[] array = componentsInChildren;
		foreach (UnitPart val in array)
		{
			num += val.GetMass();
		}
		__result = num;
		return false;
	}

	private static void HangarPrefix(Airbase __instance, Hangar hangar)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Expected Obj, but got Unknown
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected Obj, but got Unknown
		try
		{
			if ((Object)Def == (Object)null || (Object)Donor == (Object)null || (Object)hangar == (Object)null)
			{
				return;
			}
			AircraftDefinition[] array = hangarAircraft.Invoke(hangar);
			if (array == null || Array.IndexOf(array, Def) >= 0)
			{
				return;
			}
			Unit attachedUnit = hangar.attachedUnit;
			string text = attachedUnit?.definition?.code ?? "";
			string text2 = attachedUnit?.definition?.jsonKey ?? "";
			string text3 = (((Object)hangar).name ?? "").Split(new string[1] { " (" }, 2, StringSplitOptions.None)[0];
			string text4 = (text2 + " " + text3).ToLowerInvariant();
			bool flag = array.Any((AircraftDefinition a) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Expected Obj, but got Unknown
				//IL_0014: Unknown result type (might be due to invalid IL or missing references)
				//IL_001f: Expected Obj, but got Unknown
				return (Object)a != (Object)null && (Object)a.aircraftParameters != (Object)null && a.aircraftParameters.takeoffDistance > 0f;
			});
			int num;
			switch (text)
			{
			default:
				if (!(attachedUnit is Ship) && !text4.Contains("shelter") && !text4.Contains("revetment") && !text4.Contains("carrier") && !text4.Contains("helipad"))
				{
					num = (text4.Contains("small") ? 1 : 0);
					break;
				}
				goto case "HGR-H";
			case "HGR-H":
			case "REV":
			case "HPAD":
			case "SHP":
				num = 1;
				break;
			}
			bool flag2 = text == "HGR-M" || text4.Contains("hangar_med") || text4.Contains("medium") || text4.Contains("large") || text4.Contains("hangar_big") || text4.Contains("hangar_heavy");
			bool flag3 = ((num == 0) & flag2) && (flag || array.Length == 0);
			string item = text + "|" + text2 + "|" + text3;
			if (loggedHangars.Add(item))
			{
				hangarLog.AppendLine((flag3 ? "SU-34 " : "  no  ") + " code=" + text + " unit=" + text2 + " hangar=" + text3 + " base=" + ((Object)__instance).name + " aircraft=[" + string.Join(",", from a in array.Where((AircraftDefinition a) =>
					{
						//IL_0001: Unknown result type (might be due to invalid IL or missing references)
						//IL_000c: Expected Obj, but got Unknown
						return (Object)a != (Object)null;
					})
					select ((UnitDefinition)a).jsonKey) + "]");
				try
				{
					File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "Su34_hangars.txt"), hangarLog.ToString());
				}
				catch
				{
				}
			}
			if (flag3)
			{
				hangarAircraft.Invoke(hangar) = CollectionExtensions.AddToArray<AircraftDefinition>(array, Def);
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("hangar: " + ex.Message));
		}
	}
}
