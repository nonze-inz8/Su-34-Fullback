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
using Object = UnityEngine.Object;
using UnityEngine.UI;

namespace Su34;

[BepInPlugin("su34.fullback", "Su-34 Fullback", "3.0.0")]
public class Su34Plugin : BaseUnityPlugin
{
	public const string GUID = "su34.fullback";

	public const string VERSION = "3.0.0";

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
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected Obj, but got Unknown
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected Obj, but got Unknown
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Expected Obj, but got Unknown
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Expected Obj, but got Unknown
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Expected Obj, but got Unknown
		Log = this.Logger;
		PluginDir = Path.GetDirectoryName(this.Info.Location);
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
		Log.LogInfo((object)"Su-34 Fullback 3.0.0 ready");
	}

	private static void EncPostfix(Encyclopedia __instance)
	{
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
				if ((Object)(object)Def != (Object)null)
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
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Expected Obj, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Expected Obj, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Expected Obj, but got Unknown
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Expected Obj, but got Unknown
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)Def == (Object)null || (Object)(object)aircraft == (Object)null || (Object)(object)aircraft.GetAircraftParameters() != (Object)(object)Def.aircraftParameters)
			{
				return;
			}
			Sprite val = Builder.Silhouette();
			if (!((Object)(object)val == (Object)null))
			{
				Image value = Traverse.Create((object)__instance).Field("aircraftBackground").GetValue<Image>();
				if (!((Object)(object)value == (Object)null))
				{
					RectTransform rectTransform = ((Graphic)value).rectTransform;
					value.sprite = val;
					((Graphic)value).color = Color.white;
					value.type = Image.Type.Simple;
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
		if ((Object)(object)Template == (Object)null || (Object)(object)__instance == (Object)null || (Object)(object)((Component)__instance).gameObject != (Object)(object)Template)
		{
			return true;
		}
		float num = 0f;
		UnitPart[] componentsInChildren = ((Component)__instance).GetComponentsInChildren<UnitPart>(true);
		foreach (UnitPart val in componentsInChildren)
		{
			num += val.GetMass();
		}
		__result = num;
		return false;
	}

	private static void HangarPrefix(Airbase __instance, Hangar hangar)
	{
		try
		{
			if ((Object)(object)Def == (Object)null || (Object)(object)Donor == (Object)null || (Object)(object)hangar == (Object)null)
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
			bool flag = array.Any((AircraftDefinition a) => (Object)(object)a != (Object)null && (Object)(object)a.aircraftParameters != (Object)null && a.aircraftParameters.takeoffDistance > 0f);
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
