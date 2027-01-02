using System.Collections.Generic;
using NuclearOption.SavedMission;

namespace Su34.Ordnance;

internal static class Su34Loadouts
{
	private static readonly string[] CenterHeavyKeys = new string[]
	{
		"ru_ord_fab3000_umpk",
		"ru_ord_fab1500_umpk",
		"ru_ord_upab1500b",
		"ru_ord_kab1500kr",
		"ru_ord_kh59m",
		"ru_ord_kh69",
		"ru_ord_kh35u",
		"ru_ord_kh31p",
		"ru_ord_kh31a",
		"ru_ord_kh58ushk",
		"ru_ord_grom_e1_2x",
		"ru_ord_grom_e2_2x",
		"ru_ord_kh38ml_2x",
		"ru_ord_fab500_umpk_2x",
		"ru_ord_fab250_umpk_3x",
		"ru_ord_kab500kr_2x",
		"ru_ord_kab250lg_3x",
		"ru_ord_upab500b_2x",
		"ru_ord_fab500m62_2x",
		"ru_ord_ptb3000"
	};

	private static readonly string[] InnerStrikeKeys = new string[]
	{
		"ru_ord_kh38ml_2x",
		"ru_ord_kh38ml",
		"ru_ord_kh29l",
		"ru_ord_kh29t",
		"ru_ord_kh25ml_2x",
		"ru_ord_kh25ml",
		"ru_ord_s25l_2x",
		"ru_ord_s25l",
		"ru_ord_kh31p",
		"ru_ord_kh31a",
		"ru_ord_kh35u",
		"ru_ord_kh58ushk",
		"ru_ord_kh59m",
		"ru_ord_kh69",
		"ru_ord_grom_e1_2x",
		"ru_ord_grom_e1",
		"ru_ord_grom_e2_2x",
		"ru_ord_grom_e2",
		"ru_ord_fab1500_umpk",
		"ru_ord_fab500_umpk_2x",
		"ru_ord_fab500_umpk",
		"ru_ord_fab250_umpk_3x",
		"ru_ord_fab250_umpk_2x",
		"ru_ord_fab250_umpk",
		"ru_ord_kab1500kr",
		"ru_ord_kab500kr_2x",
		"ru_ord_kab500kr",
		"ru_ord_kab250lg_3x",
		"ru_ord_kab250lg",
		"ru_ord_upab1500b",
		"ru_ord_upab500b_2x",
		"ru_ord_upab500b",
		"ru_ord_fab500m62_2x",
		"ru_ord_ofab100_6x",
		"ru_ord_r27er",
		"ru_ord_r27et",
		"ru_ord_r77_1_3x",
		"ru_ord_r77_1_2x",
		"ru_ord_r77_1",
		"ru_ord_r73_2x",
		"ru_ord_ptb3000"
	};

	private static readonly string[] OuterWingKeys = new string[]
	{
		"ru_ord_r77_1_2x",
		"ru_ord_r77_1",
		"ru_ord_r73_2x",
		"ru_ord_r73",
		"ru_ord_r27er",
		"ru_ord_r27et",
		"ru_ord_kh25ml_2x",
		"ru_ord_kh25ml",
		"ru_ord_kh38ml",
		"ru_ord_s25l_2x",
		"ru_ord_s25l",
		"ru_ord_fab500_umpk",
		"ru_ord_fab250_umpk_2x",
		"ru_ord_fab250_umpk",
		"ru_ord_kab500kr",
		"ru_ord_kab250lg_3x",
		"ru_ord_kab250lg",
		"ru_ord_upab500b",
		"ru_ord_ofab100_6x"
	};

	private static readonly string[] TipKeys = new string[]
	{
		"ru_ord_r73",
		"ru_ord_r77_1"
	};

	public static void ApplyWeaponOptions(WeaponManager wm)
	{
		if (wm == null || wm.hardpointSets == null) return;
		int updated = 0;
		for (int i = 0; i < wm.hardpointSets.Length; i++)
		{
			var set = wm.hardpointSets[i];
			if (set == null || set.name == "Internal Cannon" || set.name == "Tail Hook") continue;

			string[] keys = set.name switch
			{
				"Forward Weapon Bay" => CenterHeavyKeys,
				"Rear Weapon Bay" => CenterHeavyKeys,
				"Side Weapon Bays" => InnerStrikeKeys,
				"Inner Wing Pylons" => InnerStrikeKeys,
				"Outer Wing Pylons" => OuterWingKeys,
				"Outer Wing Pylons II" => TipKeys,
				_ => InnerStrikeKeys
			};

			var opts = Su34OrdnanceRegistry.GetMany(keys);
			if (opts.Count > 0)
			{
				set.weaponOptions = opts;
				updated++;
			}
		}
		Builder.R($"Su34Loadouts: assigned custom Russian ordnance on {updated} hardpoint sets");
	}

	public static void ApplyPresets(AircraftParameters par, WeaponManager wm)
	{
		if (par == null || wm == null || wm.hardpointSets == null) return;
		int n = wm.hardpointSets.Length;
		int idxGun = FindSet(wm, "Internal Cannon");
		int idxFwd = FindSet(wm, "Forward Weapon Bay");
		int idxRear = FindSet(wm, "Rear Weapon Bay");
		int idxSide = FindSet(wm, "Side Weapon Bays");
		int idxIn = FindSet(wm, "Inner Wing Pylons");
		int idxOut = FindSet(wm, "Outer Wing Pylons");
		int idxTip = FindSet(wm, "Outer Wing Pylons II");

		Loadout Make(Dictionary<int, string> map)
		{
			var list = new List<Loadout.Mount>(n);
			for (int i = 0; i < n; i++) list.Add(new Loadout.Mount());
			// Preserve internal cannon from existing default loadout (or hardpointSet options)
			WeaponMount gunMount = null;
			if (idxGun >= 0 && idxGun < n)
			{
				if (par.DefaultPlayerLoadout != null)
				{
					var dm = par.DefaultPlayerLoadout.mounts;
					if (dm != null && idxGun < dm.Count && dm[idxGun].WeaponMount != null)
						gunMount = dm[idxGun].WeaponMount;
				}
				if (gunMount == null && wm.hardpointSets[idxGun].weaponOptions?.Count > 0)
					gunMount = wm.hardpointSets[idxGun].weaponOptions[0];
				if (gunMount != null)
					list[idxGun] = new Loadout.Mount(gunMount);
			}

			foreach (var kv in map)
			{
				if (kv.Key >= 0 && kv.Key < n && !string.IsNullOrEmpty(kv.Value))
				{
					var m = Su34OrdnanceRegistry.Get(kv.Value);
					if (m != null)
						list[kv.Key] = new Loadout.Mount(m);
				}
			}
			var lo = new Loadout(list);
			lo.DebugCopyRuntimeToInspector();
			return lo;
		}

		var presets = new StandardLoadout[]
		{
			new StandardLoadout
			{
				Name = "UMPK Deep Strike (FAB-1500/500)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxFwd] = "ru_ord_fab1500_umpk",
					[idxRear] = "ru_ord_fab1500_umpk",
					[idxSide] = "ru_ord_fab500_umpk_2x",
					[idxIn] = "ru_ord_fab250_umpk_3x",
					[idxOut] = "ru_ord_r77_1_2x",
					[idxTip] = "ru_ord_r73"
				})
			},
			new StandardLoadout
			{
				Name = "SEAD / Anti-Ship (Kh-31 / Kh-35U)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxFwd] = "ru_ord_kh35u",
					[idxRear] = "ru_ord_kh35u",
					[idxSide] = "ru_ord_kh31p",
					[idxIn] = "ru_ord_kh58ushk",
					[idxOut] = "ru_ord_r77_1",
					[idxTip] = "ru_ord_r73"
				})
			},
			new StandardLoadout
			{
				Name = "Stealth Cruise (Kh-69 / Grom-E1)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxFwd] = "ru_ord_kh69",
					[idxRear] = "ru_ord_kh69",
					[idxSide] = "ru_ord_grom_e1",
					[idxIn] = "ru_ord_ptb3000",
					[idxOut] = "ru_ord_r77_1",
					[idxTip] = "ru_ord_r73"
				})
			},
			new StandardLoadout
			{
				Name = "Heavy Bunker Buster (FAB-3000)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxFwd] = "ru_ord_fab3000_umpk",
					[idxSide] = "ru_ord_kh38ml_2x",
					[idxIn] = "ru_ord_kab500kr_2x",
					[idxOut] = "ru_ord_r77_1_2x",
					[idxTip] = "ru_ord_r73"
				})
			},
			new StandardLoadout
			{
				Name = "Air Superiority (R-77-1 / R-27)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxFwd] = "ru_ord_ptb3000",
					[idxSide] = "ru_ord_r77_1",
					[idxIn] = "ru_ord_r27er",
					[idxOut] = "ru_ord_r27et",
					[idxTip] = "ru_ord_r73"
				})
			},
		};

		par.StandardLoadouts = presets;
		par.DefaultPlayerLoadout = presets[0].loadout;
		Builder.R($"Su34Loadouts: applied {presets.Length} custom Russian presets");
	}

	private static int FindSet(WeaponManager wm, string name)
	{
		for (int i = 0; i < wm.hardpointSets.Length; i++)
		{
			if (wm.hardpointSets[i] != null && wm.hardpointSets[i].name == name) return i;
		}
		return -1;
	}
}
