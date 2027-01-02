using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mirage;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Su34.Ordnance;

internal static class Su34OrdnanceRegistry
{
	public enum Archetype
	{
		A2A_ARH,
		A2A_IR,
		A2A_SARH,
		SEAD_ARM,
		AShM,
		CruiseMissile,
		AGM,
		GlideBomb,
		DumbBomb,
		DropTank
	}

	public sealed class WeaponSpec
	{
		public string mountKey;
		public string iconKey;
		public string displayName;
		public string shortName;
		public string description;
		public string weaponPrefabName;
		public string rackPrefabName;
		public int count;
		public float unitMassKg;
		public float rackMassKg;
		public float blastYield;
		public float pierceDamage;
		public float maxSpeedMs;
		public float thrust;
		public float burnTime;
		public float fuelMass;
		public float gLimit;
		public float drag;
		public float ssDrag;
		public float cost;
		public float minRange;
		public float maxRange;
		public float maxAlt;
		public float maxTargetSpeed;
		public float loftAmount;
		public float cruiseAlt;
		public bool lineOfSight;
		public Archetype arch;
	}

	public static readonly Dictionary<string, WeaponMount> Mounts = new Dictionary<string, WeaponMount>(StringComparer.OrdinalIgnoreCase);
	public static readonly Dictionary<string, MissileDefinition> Missiles = new Dictionary<string, MissileDefinition>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<int> UsedHashes = new HashSet<int>();
	private static OrdnancePack _pack;
	private static bool _built;

	private static readonly WeaponSpec[] Specs = new WeaponSpec[]
	{
		// Shared canonical Russian weapons (deduplicated with MiG-31KBM when both mods are installed)
		new WeaponSpec {
			mountKey = "ru_ord_r73", iconKey = "r73",
			displayName = "R-73 / R-74M", shortName = "R-73",
			description = "Premier high-off-boresight infrared dogfight missile with thrust-vectoring agility up to 45G. Strong flare rejection and rapid close-in lock make it lethal in turning fights and point-defense intercepts inside 18 km.",
			weaponPrefabName = "RU_R73_R74M", rackPrefabName = "RU_Rack_APU73_1x", count = 1,
			unitMassKg = 105f, rackMassKg = 28f, blastYield = 24f, pierceDamage = 85f,
			maxSpeedMs = 880f, thrust = 18500f, burnTime = 5.0f, fuelMass = 36f, gLimit = 45f,
			drag = 0.028f, ssDrag = 0.16f, cost = 6f,
			minRange = 300f, maxRange = 18000f, maxAlt = 20000f, maxTargetSpeed = 850f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},
		new WeaponSpec {
			mountKey = "ru_ord_r77_1", iconKey = "r77_1",
			displayName = "R-77-1", shortName = "R-77-1",
			description = "Modern medium-range active-radar air-to-air missile (RVV-SD) featuring deployable lattice tail fins for exceptional agility. Fire-and-forget seeker with home-on-jam capability and midcourse datalink, effective against agile fighters out to 65 km at Mach 4.",
			weaponPrefabName = "RU_R77_1", rackPrefabName = "RU_Rack_AKU170_1x", count = 1,
			unitMassKg = 190f, rackMassKg = 42f, blastYield = 38f, pierceDamage = 130f,
			maxSpeedMs = 1360f, thrust = 29000f, burnTime = 8.0f, fuelMass = 72f, gLimit = 38f,
			drag = 0.038f, ssDrag = 0.105f, cost = 12f,
			minRange = 1200f, maxRange = 65000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh31p", iconKey = "kh31p",
			displayName = "Kh-31P", shortName = "Kh-31P",
			description = "Supersonic ramjet-powered anti-radiation missile (SEAD, Mach 3.4) designed to suppress long-range SAM batteries and radar stations. Lofts toward emitting threats at up to 85 km with a 140 kg warhead that easily penetrates radar shelters.",
			weaponPrefabName = "RU_Kh31P", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 600f, rackMassKg = 95f, blastYield = 140f, pierceDamage = 320f,
			maxSpeedMs = 1150f, thrust = 42000f, burnTime = 16f, fuelMass = 210f, gLimit = 20f,
			drag = 0.065f, ssDrag = 0.095f, cost = 20f,
			minRange = 5000f, maxRange = 85000f, maxAlt = 15000f, maxTargetSpeed = 120f, loftAmount = 0.25f,
			arch = Archetype.SEAD_ARM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh31a", iconKey = "kh31a",
			displayName = "Kh-31A", shortName = "Kh-31A",
			description = "Supersonic sea-skimming ramjet anti-ship missile (Mach 3.1) built to defeat modern naval air defenses. Cruises 15 m above the waves before striking corvettes, frigates, and destroyers with a high-velocity 240 kg armor-piercing warhead.",
			weaponPrefabName = "RU_Kh31A", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 610f, rackMassKg = 95f, blastYield = 240f, pierceDamage = 550f,
			maxSpeedMs = 1080f, thrust = 41000f, burnTime = 16f, fuelMass = 210f, gLimit = 18f,
			drag = 0.065f, ssDrag = 0.095f, cost = 22f,
			minRange = 4500f, maxRange = 70000f, maxAlt = 12000f, maxTargetSpeed = 40f, cruiseAlt = 15f,
			arch = Archetype.AShM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh58ushk", iconKey = "kh58ushk",
			displayName = "Kh-58UShK", shortName = "Kh-58U",
			description = "Long-range folding-fin anti-radiation missile (Mach 3.6) for standoff suppression of heavy air defense networks. Carries a potent 210 kg warhead out to 110 km, striking radars well before entering their engagement envelope.",
			weaponPrefabName = "RU_Kh58UShK", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 650f, rackMassKg = 95f, blastYield = 210f, pierceDamage = 420f,
			maxSpeedMs = 1220f, thrust = 46000f, burnTime = 18f, fuelMass = 235f, gLimit = 16f,
			drag = 0.060f, ssDrag = 0.090f, cost = 24f,
			minRange = 6000f, maxRange = 110000f, maxAlt = 16000f, maxTargetSpeed = 100f, loftAmount = 0.30f,
			arch = Archetype.SEAD_ARM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kab1500kr", iconKey = "kab1500kr",
			displayName = "KAB-1500Kr", shortName = "KAB-1500",
			description = "Heavy 1500 kg TV-guided precision bunker-buster bomb on BD4-USK. Features a hardened concrete-penetrating casing with massive blast and armor-piercing damage, ideal for reinforced command bunkers, bridges, and naval vessels.",
			weaponPrefabName = "RU_KAB1500Kr", rackPrefabName = "RU_Rack_BD4_USK_1x", count = 1,
			unitMassKg = 1525f, rackMassKg = 85f, blastYield = 1900f, pierceDamage = 2200f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.075f, ssDrag = 0.28f, cost = 24f,
			minRange = 1000f, maxRange = 16000f, maxAlt = 14000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.GlideBomb
		},

		// Su-34 Fullback Air-to-Air
		new WeaponSpec {
			mountKey = "ru_ord_r27er", iconKey = "r27er",
			displayName = "R-27ER", shortName = "R-27ER",
			description = "Extended-range semi-active radar medium/long-range air-to-air missile (Mach 4.5) on APU-470. Large boost motor and heavy 55 kg fragmentation warhead give excellent energy retention at high altitude out to 75 km.",
			weaponPrefabName = "RU_R27ER", rackPrefabName = "RU_Rack_APU470_1x", count = 1,
			unitMassKg = 350f, rackMassKg = 55f, blastYield = 55f, pierceDamage = 150f,
			maxSpeedMs = 1530f, thrust = 38000f, burnTime = 10f, fuelMass = 145f, gLimit = 24f,
			drag = 0.050f, ssDrag = 0.115f, cost = 14f,
			minRange = 2000f, maxRange = 75000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_SARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r27et", iconKey = "r27et",
			displayName = "R-27ET", shortName = "R-27ET",
			description = "Extended-range passive infrared variant of the R-27 (Mach 4.4) on APU-470. Silent launch with no radar lock warning, lethal for ambushing bombers and fighters at medium-to-long range out to 55 km.",
			weaponPrefabName = "RU_R27ET", rackPrefabName = "RU_Rack_APU470_1x", count = 1,
			unitMassKg = 343f, rackMassKg = 55f, blastYield = 55f, pierceDamage = 150f,
			maxSpeedMs = 1500f, thrust = 37000f, burnTime = 10f, fuelMass = 145f, gLimit = 24f,
			drag = 0.050f, ssDrag = 0.115f, cost = 14f,
			minRange = 1500f, maxRange = 55000f, maxAlt = 24000f, maxTargetSpeed = 950f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},

		// Su-34 Fullback Tactical AGMs & Heavy Rockets
		new WeaponSpec {
			mountKey = "ru_ord_kh25ml", iconKey = "kh25ml",
			displayName = "Kh-25ML", shortName = "Kh-25ML",
			description = "Lightweight precision-guided tactical air-to-ground missile (Mach 2.5) on APU-68. Fast, accurate, and economical against armored vehicles, mobile SAMs, radar trucks, and fortified firing positions inside 18 km.",
			weaponPrefabName = "RU_Kh25ML", rackPrefabName = "RU_Rack_APU68_1x", count = 1,
			unitMassKg = 300f, rackMassKg = 45f, blastYield = 130f, pierceDamage = 320f,
			maxSpeedMs = 860f, thrust = 24000f, burnTime = 8.5f, fuelMass = 85f, gLimit = 20f,
			drag = 0.050f, ssDrag = 0.15f, cost = 10f,
			minRange = 1500f, maxRange = 18000f, maxAlt = 10000f, maxTargetSpeed = 40f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh29l", iconKey = "kh29l",
			displayName = "Kh-29L", shortName = "Kh-29L",
			description = "Heavy tactical air-to-ground missile with a massive 420 kg penetrator warhead on AKU-58. Built to collapse reinforced shelters, bridges, industrial facilities, and small warships in a single direct hit inside 20 km.",
			weaponPrefabName = "RU_Kh29L", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 660f, rackMassKg = 95f, blastYield = 420f, pierceDamage = 680f,
			maxSpeedMs = 720f, thrust = 32000f, burnTime = 6.5f, fuelMass = 140f, gLimit = 14f,
			drag = 0.072f, ssDrag = 0.19f, cost = 16f,
			minRange = 2000f, maxRange = 20000f, maxAlt = 10000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh29t", iconKey = "kh29t",
			displayName = "Kh-29T", shortName = "Kh-29T",
			description = "Fire-and-forget electro-optical TV-guided variant of the heavy Kh-29 tactical missile on AKU-58. Delivers a devastating 420 kg warhead onto bunkers, bridges, and surface ships while letting the Su-34 break away immediately.",
			weaponPrefabName = "RU_Kh29T", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 690f, rackMassKg = 95f, blastYield = 420f, pierceDamage = 680f,
			maxSpeedMs = 720f, thrust = 32000f, burnTime = 6.5f, fuelMass = 140f, gLimit = 14f,
			drag = 0.072f, ssDrag = 0.19f, cost = 18f,
			minRange = 2000f, maxRange = 22000f, maxAlt = 10000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh38ml", iconKey = "kh38ml",
			displayName = "Kh-38ML", shortName = "Kh-38ML",
			description = "Modern folding-fin precision tactical missile (Mach 2.2) replacing the Kh-25/29 family. Extended 40 km standoff range and 320 kg armor-piercing warhead make it ideal against heavy armor, air defenses, and command nodes.",
			weaponPrefabName = "RU_Kh38ML", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 520f, rackMassKg = 95f, blastYield = 320f, pierceDamage = 520f,
			maxSpeedMs = 760f, thrust = 28000f, burnTime = 12f, fuelMass = 135f, gLimit = 22f,
			drag = 0.055f, ssDrag = 0.14f, cost = 18f,
			minRange = 2000f, maxRange = 40000f, maxAlt = 12000f, maxTargetSpeed = 40f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_s25l", iconKey = "s25l",
			displayName = "S-25L", shortName = "S-25L",
			description = "Heavy 340 mm laser-guided tactical assault rocket mounted on APU-68. Combines high-velocity rocket punch with a 260 kg high-explosive fragmentation warhead for close-range precision strikes against convoys and bunkers.",
			weaponPrefabName = "RU_S25L", rackPrefabName = "RU_Rack_APU68_1x", count = 1,
			unitMassKg = 370f, rackMassKg = 45f, blastYield = 260f, pierceDamage = 420f,
			maxSpeedMs = 700f, thrust = 26000f, burnTime = 4.5f, fuelMass = 75f, gLimit = 12f,
			drag = 0.058f, ssDrag = 0.22f, cost = 8f,
			minRange = 1200f, maxRange = 12000f, maxAlt = 8000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.AGM
		},

		// Su-34 Fullback Cruise & Anti-Ship Missiles
		new WeaponSpec {
			mountKey = "ru_ord_kh35u", iconKey = "kh35u",
			displayName = "Kh-35U", shortName = "Kh-35U",
			description = "Subsonic sea-skimming anti-ship cruise missile with folding wings on AKU-58. Hugging the waves at 14 m altitude out to 130 km, it evades ship radar horizons before slamming into hulls with a 320 kg warhead.",
			weaponPrefabName = "RU_Kh35U", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 550f, rackMassKg = 95f, blastYield = 320f, pierceDamage = 700f,
			maxSpeedMs = 300f, thrust = 8500f, burnTime = 95f, fuelMass = 210f, gLimit = 10f,
			drag = 0.055f, ssDrag = 0.18f, cost = 26f,
			minRange = 8000f, maxRange = 130000f, maxAlt = 12000f, maxTargetSpeed = 30f, cruiseAlt = 14f,
			arch = Archetype.AShM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh59m", iconKey = "kh59m",
			displayName = "Kh-59M", shortName = "Kh-59M",
			description = "Long-range turbojet standoff cruise missile (Ovod-M) built for deep surgical strikes against high-value static targets. Cruises at 70 m altitude out to 140 km carrying a heavy 480 kg penetrator warhead.",
			weaponPrefabName = "RU_Kh59M", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 930f, rackMassKg = 95f, blastYield = 480f, pierceDamage = 950f,
			maxSpeedMs = 295f, thrust = 11500f, burnTime = 110f, fuelMass = 320f, gLimit = 8f,
			drag = 0.068f, ssDrag = 0.22f, cost = 36f,
			minRange = 10000f, maxRange = 140000f, maxAlt = 14000f, maxTargetSpeed = 30f, cruiseAlt = 70f,
			arch = Archetype.CruiseMissile
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh69", iconKey = "kh69",
			displayName = "Kh-69", shortName = "Kh-69",
			description = "Modern low-observable square-section cruise missile with folding wings on AKU-58. Designed to slip past dense SAM defenses at 55 m altitude out to 160 km, destroying airbases, hangars, and hardened depots with a 460 kg warhead.",
			weaponPrefabName = "RU_Kh69", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 770f, rackMassKg = 95f, blastYield = 460f, pierceDamage = 900f,
			maxSpeedMs = 310f, thrust = 10500f, burnTime = 125f, fuelMass = 290f, gLimit = 10f,
			drag = 0.048f, ssDrag = 0.16f, cost = 44f,
			minRange = 10000f, maxRange = 160000f, maxAlt = 14000f, maxTargetSpeed = 30f, cruiseAlt = 55f,
			arch = Archetype.CruiseMissile
		},
		new WeaponSpec {
			mountKey = "ru_ord_grom_e1", iconKey = "grom_e1",
			displayName = "Grom-E1", shortName = "Grom-E1",
			description = "Powered folding-wing standoff glide missile combining Kh-38 aerodynamics with a rocket sustainer. Strikes targets up to 90 km away at low altitude with a hard-hitting 420 kg warhead.",
			weaponPrefabName = "RU_Grom_E1", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 594f, rackMassKg = 55f, blastYield = 420f, pierceDamage = 720f,
			maxSpeedMs = 340f, thrust = 9800f, burnTime = 35f, fuelMass = 140f, gLimit = 10f,
			drag = 0.045f, ssDrag = 0.15f, cost = 24f,
			minRange = 6000f, maxRange = 90000f, maxAlt = 14000f, maxTargetSpeed = 35f, cruiseAlt = 65f,
			arch = Archetype.CruiseMissile
		},
		new WeaponSpec {
			mountKey = "ru_ord_grom_e2", iconKey = "grom_e2",
			displayName = "Grom-E2", shortName = "Grom-E2",
			description = "Unpowered folding-wing heavy glide bomb trading the rocket motor for an enlarged 600 kg high-explosive warhead. Releases at high altitude to glide silently up to 45 km onto fortified targets.",
			weaponPrefabName = "RU_Grom_E2", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 598f, rackMassKg = 55f, blastYield = 600f, pierceDamage = 820f,
			maxSpeedMs = 300f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 6f,
			drag = 0.045f, ssDrag = 0.14f, cost = 18f,
			minRange = 3000f, maxRange = 45000f, maxAlt = 14000f, maxTargetSpeed = 30f,
			arch = Archetype.GlideBomb
		},

		// Su-34 Fullback UMPK Glide Bombs
		new WeaponSpec {
			mountKey = "ru_ord_fab250_umpk", iconKey = "fab250_umpk",
			displayName = "FAB-250 UMPK", shortName = "FAB250G",
			description = "250 kg general-purpose bomb fitted with the UMPK folding-wing glide kit and precision guidance. Inexpensive standoff munition effective up to 38 km against vehicles, trenches, SAM launchers, and light structures.",
			weaponPrefabName = "RU_FAB250_UMPK", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 290f, rackMassKg = 55f, blastYield = 280f, pierceDamage = 380f,
			maxSpeedMs = 290f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.048f, ssDrag = 0.16f, cost = 5f,
			minRange = 3000f, maxRange = 38000f, maxAlt = 14000f, maxTargetSpeed = 25f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_fab500_umpk", iconKey = "fab500_umpk",
			displayName = "FAB-500M-62 UMPK", shortName = "FAB500G",
			description = "Workhorse 500 kg bomb equipped with the UMPK deployable glide wing module on BD3-USK. Glides up to 42 km from high altitude, delivering a heavy 620 kg blast capable of leveling armored columns and reinforced positions.",
			weaponPrefabName = "RU_FAB500M62_UMPK", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 570f, rackMassKg = 55f, blastYield = 620f, pierceDamage = 750f,
			maxSpeedMs = 290f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.055f, ssDrag = 0.17f, cost = 8f,
			minRange = 3000f, maxRange = 42000f, maxAlt = 14000f, maxTargetSpeed = 25f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_fab1500_umpk", iconKey = "fab1500_umpk",
			displayName = "FAB-1500M-54 UMPK", shortName = "FAB1500G",
			description = "Heavy 1500 kg high-explosive bomb converted into a standoff precision glide weapon with the UMPK wing kit on BD4-USK. Devastates hardened bunkers, bridges, factories, and airbase aprons from up to 45 km away.",
			weaponPrefabName = "RU_FAB1500M54_UMPK", rackPrefabName = "RU_Rack_BD4_USK_1x", count = 1,
			unitMassKg = 1650f, rackMassKg = 85f, blastYield = 1850f, pierceDamage = 1800f,
			maxSpeedMs = 285f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 4.5f,
			drag = 0.072f, ssDrag = 0.18f, cost = 18f,
			minRange = 4000f, maxRange = 45000f, maxAlt = 14000f, maxTargetSpeed = 25f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_fab3000_umpk", iconKey = "fab3000_umpk",
			displayName = "FAB-3000M-54 UMPK", shortName = "FAB3000G",
			description = "Colossal 3000 kg super-heavy bomb fitted with a reinforced UMPK folding-wing glide kit on the Su-34 centerline. Creates an enormous shockwave capable of obliterating entire fortified compounds, bridges, and depot complexes.",
			weaponPrefabName = "RU_FAB3000M54_UMPK", rackPrefabName = "RU_Rack_BD4_USK_1x", count = 1,
			unitMassKg = 3200f, rackMassKg = 85f, blastYield = 3800f, pierceDamage = 3200f,
			maxSpeedMs = 275f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 3.5f,
			drag = 0.095f, ssDrag = 0.20f, cost = 35f,
			minRange = 5000f, maxRange = 40000f, maxAlt = 14000f, maxTargetSpeed = 20f,
			arch = Archetype.GlideBomb
		},

		// Su-34 Fullback Guided Bombs (KAB & UPAB)
		new WeaponSpec {
			mountKey = "ru_ord_kab250lg", iconKey = "kab250lg",
			displayName = "KAB-250LG", shortName = "KAB-250",
			description = "Compact 250 kg laser-guided precision bomb engineered for surgical accuracy with minimal drag. Ideal for eliminating tanks, SPGs, and air-defense vehicles from medium altitude on BD3-USK.",
			weaponPrefabName = "RU_KAB250LG", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 256f, rackMassKg = 55f, blastYield = 300f, pierceDamage = 420f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 6f,
			drag = 0.045f, ssDrag = 0.24f, cost = 8f,
			minRange = 800f, maxRange = 14000f, maxAlt = 14000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_kab500kr", iconKey = "kab500kr",
			displayName = "KAB-500Kr", shortName = "KAB-500",
			description = "500 kg TV-guided fire-and-forget precision bomb on BD3-USK. Locks visually onto contrasting targets such as bunkers, command posts, bridges, and parked aircraft before dropping with pinpoint accuracy.",
			weaponPrefabName = "RU_KAB500Kr", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 520f, rackMassKg = 55f, blastYield = 650f, pierceDamage = 850f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5.5f,
			drag = 0.055f, ssDrag = 0.26f, cost = 12f,
			minRange = 800f, maxRange = 15000f, maxAlt = 14000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_upab500b", iconKey = "upab500b",
			displayName = "UPAB-500B", shortName = "UPAB-500",
			description = "500 kg long-range streamlined precision glide bomb featuring low-drag cruciform wings on BD3-USK. Achieves 45 km standoff range with a powerful 650 kg blast-piercing warhead.",
			weaponPrefabName = "RU_UPAB500B", rackPrefabName = "RU_Rack_BD3_USK_1x", count = 1,
			unitMassKg = 505f, rackMassKg = 55f, blastYield = 650f, pierceDamage = 850f,
			maxSpeedMs = 300f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5.5f,
			drag = 0.048f, ssDrag = 0.14f, cost = 14f,
			minRange = 3000f, maxRange = 45000f, maxAlt = 14000f, maxTargetSpeed = 30f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_upab1500b", iconKey = "upab1500b",
			displayName = "UPAB-1500B", shortName = "UPAB1500",
			description = "Heavy 1500 kg precision standoff glide bomb designed to destroy deeply buried bunkers, radar domes, and fortified bridges from up to 50 km away without entering short-range air defenses.",
			weaponPrefabName = "RU_UPAB1500B", rackPrefabName = "RU_Rack_BD4_USK_1x", count = 1,
			unitMassKg = 1525f, rackMassKg = 85f, blastYield = 1900f, pierceDamage = 2200f,
			maxSpeedMs = 290f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 4.5f,
			drag = 0.068f, ssDrag = 0.16f, cost = 28f,
			minRange = 4000f, maxRange = 50000f, maxAlt = 14000f, maxTargetSpeed = 30f,
			arch = Archetype.GlideBomb
		},

		// Su-34 Fullback Multi-Rack Free-Fall Bombs & Fuel Tank
		new WeaponSpec {
			mountKey = "ru_ord_fab500m62_2x", iconKey = "fab500m62",
			displayName = "2x FAB-500M-62", shortName = "2xFAB500",
			description = "Twin 500 kg low-drag general-purpose high-explosive bombs on a TwinBeam rack. Reliable, cheap iron ordnance for carpet-bombing convoys, airfields, and infantry positions at close range.",
			weaponPrefabName = "RU_FAB500M62", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 500f, rackMassKg = 75f, blastYield = 580f, pierceDamage = 550f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 0f,
			drag = 0.070f, ssDrag = 0.30f, cost = 6f,
			minRange = 300f, maxRange = 8000f, maxAlt = 12000f, maxTargetSpeed = 25f, lineOfSight = true,
			arch = Archetype.DumbBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_ofab100_6x", iconKey = "ofab100",
			displayName = "6x OFAB-100-120", shortName = "6xOFAB100",
			description = "Six 100 kg high-explosive fragmentation bombs carried on an MBD3-U6-68 multiple ejector rack. Covers a wide area with lethal shrapnel against soft vehicles, supply trucks, and parked aircraft.",
			weaponPrefabName = "RU_OFAB100_120", rackPrefabName = "RU_Rack_MBD3_U6_68_6x", count = 6,
			unitMassKg = 120f, rackMassKg = 95f, blastYield = 145f, pierceDamage = 160f,
			maxSpeedMs = 300f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 0f,
			drag = 0.085f, ssDrag = 0.34f, cost = 4f,
			minRange = 300f, maxRange = 7000f, maxAlt = 10000f, maxTargetSpeed = 25f, lineOfSight = true,
			arch = Archetype.DumbBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_ptb3000", iconKey = "ptb3000",
			displayName = "PTB-3000 Fuel Tank", shortName = "PTB-3000",
			description = "Large 3000 L external jettisonable drop fuel tank for Su-34 Fullback deep interdiction and long-endurance maritime patrol sorties. Jettisonable before combat maneuvering.",
			weaponPrefabName = "RU_PTB3000", rackPrefabName = null, count = 1,
			unitMassKg = 2550f, rackMassKg = 0f, blastYield = 0f, pierceDamage = 0f,
			maxSpeedMs = 0f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 0f,
			drag = 0.048f, ssDrag = 0f, cost = 2f,
			arch = Archetype.DropTank
		},
		// Shared multi-rack A2A mounts (AKD-170 2x & MBD3 3x, deduplicated with MiG-31KBM)
		new WeaponSpec {
			mountKey = "ru_ord_r77_1_2x", iconKey = "r77_1",
			displayName = "2x R-77-1", shortName = "2xR-77-1",
			description = "Twin medium-range active-radar air-to-air missiles (RVV-SD) on an AKD-170 twin launch adapter. Doubles BVR firepower per pylon with fire-and-forget active seekers and lattice fins.",
			weaponPrefabName = "RU_R77_1", rackPrefabName = "RU_Rack_AKD170_2x", count = 2,
			unitMassKg = 190f, rackMassKg = 78f, blastYield = 38f, pierceDamage = 130f,
			maxSpeedMs = 1360f, thrust = 29000f, burnTime = 8.0f, fuelMass = 72f, gLimit = 38f,
			drag = 0.062f, ssDrag = 0.105f, cost = 12f,
			minRange = 1200f, maxRange = 65000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r77_1_3x", iconKey = "r77_1",
			displayName = "3x R-77-1", shortName = "3xR-77-1",
			description = "Triple medium-range active-radar air-to-air missiles (RVV-SD) on a heavy MBD3 triple ejector rack. Massive BVR salvo capacity for inner wing and fuselage stations.",
			weaponPrefabName = "RU_R77_1", rackPrefabName = "RU_Rack_MBD3_3x", count = 3,
			unitMassKg = 190f, rackMassKg = 115f, blastYield = 38f, pierceDamage = 130f,
			maxSpeedMs = 1360f, thrust = 29000f, burnTime = 8.0f, fuelMass = 72f, gLimit = 38f,
			drag = 0.088f, ssDrag = 0.105f, cost = 12f,
			minRange = 1200f, maxRange = 65000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r73_2x", iconKey = "r73",
			displayName = "2x R-73 / R-74M", shortName = "2xR-73",
			description = "Twin high-off-boresight infrared dogfight missiles on an AKD-170 dual adapter. Lethal close-in self-defense pairing with thrust-vectoring 45G agility.",
			weaponPrefabName = "RU_R73_R74M", rackPrefabName = "RU_Rack_AKD170_2x", count = 2,
			unitMassKg = 105f, rackMassKg = 68f, blastYield = 24f, pierceDamage = 85f,
			maxSpeedMs = 880f, thrust = 18500f, burnTime = 5.0f, fuelMass = 36f, gLimit = 45f,
			drag = 0.048f, ssDrag = 0.16f, cost = 6f,
			minRange = 300f, maxRange = 18000f, maxAlt = 20000f, maxTargetSpeed = 850f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},
		// Su-34 Multi-Rack Strike Weapons (TwinBeam 2x & MBD3-U3 3x)
		new WeaponSpec {
			mountKey = "ru_ord_fab250_umpk_2x", iconKey = "fab250_umpk",
			displayName = "2x FAB-250 UMPK", shortName = "2xFAB250G",
			description = "Twin 250 kg UMPK folding-wing glide bombs on a TwinBeam rack. Doubles precision standoff strike capacity against convoys, trenches, and SAM batteries.",
			weaponPrefabName = "RU_FAB250_UMPK", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 290f, rackMassKg = 75f, blastYield = 280f, pierceDamage = 380f,
			maxSpeedMs = 290f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.078f, ssDrag = 0.16f, cost = 5f,
			minRange = 3000f, maxRange = 38000f, maxAlt = 14000f, maxTargetSpeed = 25f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_fab250_umpk_3x", iconKey = "fab250_umpk",
			displayName = "3x FAB-250 UMPK", shortName = "3xFAB250G",
			description = "Triple 250 kg UMPK folding-wing glide bombs on an MBD3-U3 triple ejector rack. Massive standoff carpet-strike capability up to 38 km.",
			weaponPrefabName = "RU_FAB250_UMPK", rackPrefabName = "RU_Rack_MBD3_3x", count = 3,
			unitMassKg = 290f, rackMassKg = 115f, blastYield = 280f, pierceDamage = 380f,
			maxSpeedMs = 290f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.105f, ssDrag = 0.16f, cost = 5f,
			minRange = 3000f, maxRange = 38000f, maxAlt = 14000f, maxTargetSpeed = 25f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_fab500_umpk_2x", iconKey = "fab500_umpk",
			displayName = "2x FAB-500M-62 UMPK", shortName = "2xFAB500G",
			description = "Twin 500 kg UMPK glide bombs carried on a heavy TwinBeam dual rack. Delivers two devastating 620 kg precision blasts from up to 42 km away.",
			weaponPrefabName = "RU_FAB500M62_UMPK", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 570f, rackMassKg = 75f, blastYield = 620f, pierceDamage = 750f,
			maxSpeedMs = 290f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.088f, ssDrag = 0.17f, cost = 8f,
			minRange = 3000f, maxRange = 42000f, maxAlt = 14000f, maxTargetSpeed = 25f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_kab250lg_3x", iconKey = "kab250lg",
			displayName = "3x KAB-250LG", shortName = "3xKAB250",
			description = "Triple 250 kg laser-guided precision bombs on an MBD3-U3 triple ejector rack. High-density surgical anti-armor load for Su-34 strike sorties.",
			weaponPrefabName = "RU_KAB250LG", rackPrefabName = "RU_Rack_MBD3_3x", count = 3,
			unitMassKg = 256f, rackMassKg = 115f, blastYield = 300f, pierceDamage = 420f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 6f,
			drag = 0.098f, ssDrag = 0.24f, cost = 8f,
			minRange = 800f, maxRange = 14000f, maxAlt = 14000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_kab500kr_2x", iconKey = "kab500kr",
			displayName = "2x KAB-500Kr", shortName = "2xKAB500",
			description = "Twin 500 kg TV-guided precision bombs on a TwinBeam rack. Fire-and-forget bunker and command-post killer with doubled station capacity.",
			weaponPrefabName = "RU_KAB500Kr", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 520f, rackMassKg = 75f, blastYield = 650f, pierceDamage = 850f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5.5f,
			drag = 0.088f, ssDrag = 0.26f, cost = 12f,
			minRange = 800f, maxRange = 15000f, maxAlt = 14000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_upab500b_2x", iconKey = "upab500b",
			displayName = "2x UPAB-500B", shortName = "2xUPAB500",
			description = "Twin 500 kg streamlined long-range precision glide bombs on a TwinBeam rack. Carries two 45 km standoff bunker-busters on a single heavy pylon.",
			weaponPrefabName = "RU_UPAB500B", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 505f, rackMassKg = 75f, blastYield = 650f, pierceDamage = 850f,
			maxSpeedMs = 300f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5.5f,
			drag = 0.080f, ssDrag = 0.14f, cost = 14f,
			minRange = 3000f, maxRange = 45000f, maxAlt = 14000f, maxTargetSpeed = 30f,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh25ml_2x", iconKey = "kh25ml",
			displayName = "2x Kh-25ML", shortName = "2xKh-25ML",
			description = "Twin lightweight laser-guided tactical air-to-ground missiles on a TwinBeam rack. Fast and economical anti-armor salvo inside 18 km.",
			weaponPrefabName = "RU_Kh25ML", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 300f, rackMassKg = 75f, blastYield = 130f, pierceDamage = 320f,
			maxSpeedMs = 860f, thrust = 24000f, burnTime = 8.5f, fuelMass = 85f, gLimit = 20f,
			drag = 0.082f, ssDrag = 0.15f, cost = 10f,
			minRange = 1500f, maxRange = 18000f, maxAlt = 10000f, maxTargetSpeed = 40f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh38ml_2x", iconKey = "kh38ml",
			displayName = "2x Kh-38ML", shortName = "2xKh-38ML",
			description = "Twin modern folding-fin precision tactical missiles (40 km range) on a TwinBeam rack. High-density anti-armor and air-defense suppression loadout.",
			weaponPrefabName = "RU_Kh38ML", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 520f, rackMassKg = 75f, blastYield = 320f, pierceDamage = 520f,
			maxSpeedMs = 760f, thrust = 28000f, burnTime = 12f, fuelMass = 135f, gLimit = 22f,
			drag = 0.088f, ssDrag = 0.14f, cost = 18f,
			minRange = 2000f, maxRange = 40000f, maxAlt = 12000f, maxTargetSpeed = 40f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_s25l_2x", iconKey = "s25l",
			displayName = "2x S-25L", shortName = "2xS-25L",
			description = "Twin 340 mm heavy laser-guided tactical assault rockets on a TwinBeam rack. Brutal close-range firepower against convoys and hardened firing points.",
			weaponPrefabName = "RU_S25L", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 370f, rackMassKg = 75f, blastYield = 260f, pierceDamage = 420f,
			maxSpeedMs = 700f, thrust = 26000f, burnTime = 4.5f, fuelMass = 75f, gLimit = 12f,
			drag = 0.092f, ssDrag = 0.22f, cost = 8f,
			minRange = 1200f, maxRange = 12000f, maxAlt = 8000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.AGM
		},
		new WeaponSpec {
			mountKey = "ru_ord_grom_e1_2x", iconKey = "grom_e1",
			displayName = "2x Grom-E1", shortName = "2xGrom-E1",
			description = "Twin powered folding-wing standoff glide missiles on a TwinBeam rack. Doubles 90 km precision strike volume on inner wing and centerline pylons.",
			weaponPrefabName = "RU_Grom_E1", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 594f, rackMassKg = 75f, blastYield = 420f, pierceDamage = 720f,
			maxSpeedMs = 340f, thrust = 9800f, burnTime = 35f, fuelMass = 140f, gLimit = 10f,
			drag = 0.075f, ssDrag = 0.15f, cost = 24f,
			minRange = 6000f, maxRange = 90000f, maxAlt = 14000f, maxTargetSpeed = 35f, cruiseAlt = 65f,
			arch = Archetype.CruiseMissile
		},
		new WeaponSpec {
			mountKey = "ru_ord_grom_e2_2x", iconKey = "grom_e2",
			displayName = "2x Grom-E2", shortName = "2xGrom-E2",
			description = "Twin heavy unpowered folding-wing glide bombs on a TwinBeam rack. Two 600 kg precision warheads gliding silently up to 45 km.",
			weaponPrefabName = "RU_Grom_E2", rackPrefabName = "RU_Rack_TwinBeam_2x", count = 2,
			unitMassKg = 598f, rackMassKg = 75f, blastYield = 600f, pierceDamage = 820f,
			maxSpeedMs = 300f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 6f,
			drag = 0.075f, ssDrag = 0.14f, cost = 18f,
			minRange = 3000f, maxRange = 45000f, maxAlt = 14000f, maxTargetSpeed = 30f,
			arch = Archetype.GlideBomb
		},
	};

	public static void EnsureRegistered(Encyclopedia enc)
	{
		if (_built || enc == null) return;
		_built = true;

		_pack = OrdnancePack.Load();
		if (_pack == null)
		{
			Builder.R("!! Su34.Ordnance: pack failed to load");
			return;
		}

		foreach (var ni in Resources.FindObjectsOfTypeAll<NetworkIdentity>())
		{
			if (ni != null && ni.PrefabHash != 0) UsedHashes.Add(ni.PrefabHash);
		}
		if (Encyclopedia.WeaponLookup == null) Encyclopedia.WeaponLookup = new Dictionary<string, WeaponMount>();
		if (Encyclopedia.Lookup == null) Encyclopedia.Lookup = new Dictionary<string, UnitDefinition>();
		if (enc.IndexLookup == null) enc.IndexLookup = new List<INetworkDefinition>();

		var donorARH = FindMountBySeeker<ARHSeeker>(enc);
		var donorIR = FindMountBySeeker<IRSeeker>(enc);
		var donorSARH = FindMountBySeeker<SARHSeeker>(enc) ?? donorARH;
		var donorARM = FindMountBySeeker<ARMSeeker>(enc) ?? donorARH;
		var donorCruise = FindMountBySeeker<OpticalSeekerCruiseMissile>(enc) ?? donorARM;
		var donorAGM = FindMountBySeeker<OpticalSeeker>(enc) ?? donorARH;
		var donorGlide = FindMountBySeeker<OpticalSeekerBomb>(enc) ?? FindBombMount(enc, true);
		var donorBomb = FindBombMount(enc, false) ?? donorGlide;
		var donorTank = FindTankMount(enc);

		Transform holder = OrdnancePack.EnsureHolder();
		int ok = 0, reused = 0;

		foreach (var spec in Specs)
		{
			try
			{
				if (Encyclopedia.WeaponLookup.TryGetValue(spec.mountKey, out var existing) && existing != null)
				{
					Mounts[spec.mountKey] = existing;
					reused++;
					ok++;
					continue;
				}
				if (!_pack.HasPrefab(spec.weaponPrefabName))
				{
					Builder.R($"!! Su34.Ordnance missing prefab: {spec.weaponPrefabName}");
					continue;
				}
				WeaponMount donor = spec.arch switch
				{
					Archetype.A2A_ARH => donorARH,
					Archetype.A2A_IR => donorIR,
					Archetype.A2A_SARH => donorSARH,
					Archetype.SEAD_ARM => donorARM,
					Archetype.AShM => donorCruise,
					Archetype.CruiseMissile => donorCruise,
					Archetype.AGM => donorAGM,
					Archetype.GlideBomb => donorGlide,
					Archetype.DumbBomb => donorBomb,
					Archetype.DropTank => donorTank,
					_ => donorARH
				};
				if (donor == null)
				{
					Builder.R($"!! Su34.Ordnance no donor for {spec.mountKey} ({spec.arch})");
					continue;
				}

				WeaponMount created = spec.arch == Archetype.DropTank
					? BuildTankMount(enc, holder, donor, spec)
					: BuildMissileOrBombMount(enc, holder, donor, spec);
				if (created != null)
				{
					Mounts[spec.mountKey] = created;
					ok++;
				}
			}
			catch (Exception ex)
			{
				Builder.R($"!! Su34.Ordnance {spec.mountKey} failed: {ex.Message}");
				Su34Plugin.Log.LogWarning($"Su34.Ordnance {spec.mountKey} failed: {ex}");
			}
		}

		Builder.R($"Su34.Ordnance: registered {ok}/{Specs.Length} ({reused} reused shared) | {_pack.PrefabCount} prefabs | {_pack.MaterialCount} PBR mats | {_pack.IconCount} HUD icons");
	}

	private static WeaponMount BuildMissileOrBombMount(Encyclopedia enc, Transform holder, WeaponMount donor, WeaponSpec spec)
	{
		var donorInfo = donor.info;
		var donorMissileGo = donorInfo?.weaponPrefab;
		var donorMissile = donorMissileGo != null ? donorMissileGo.GetComponent<Missile>() : null;
		if (donorMissile == null) return null;

		var mGo = Object.Instantiate(donorMissileGo, holder);
		mGo.name = spec.mountKey + "_missile";
		mGo.SetActive(true);
		HideAllRenderers(mGo);

		var vis = _pack.InstantiateVisual(spec.weaponPrefabName, mGo.transform, true);
		if (vis != null)
		{
			vis.transform.localPosition = Vector3.zero;
			vis.transform.localRotation = Quaternion.identity;
			vis.transform.localScale = Vector3.one;
		}

		var missile = mGo.GetComponent<Missile>();
		var ni = mGo.GetComponent<NetworkIdentity>();
		if (ni != null) ni.PrefabHash = MakeStableHash("ru_ord:" + spec.mountKey);

		Vector3 exhaust = _pack.FindSocket(spec.weaponPrefabName, "FX_Exhaust_Main", new Vector3(0f, -0.15f, -2.0f));
		var fxTr = Traverse.Create(missile).Field<Transform>("effectsTransform").Value;
		if (fxTr != null)
		{
			fxTr.localPosition = exhaust;
			if (spec.thrust > 0f) EnsureMissileExhaustVfx(mGo, fxTr, exhaust);
		}
		var flightSnd = Traverse.Create(missile).Field<AudioSource>("flightSound").Value;
		if (flightSnd != null) flightSnd.transform.localPosition = _pack.FindSocket(spec.weaponPrefabName, "SFX_Engine", exhaust);

		TuneMissileAndSeeker(missile, spec);

		var donorDef = ((Unit)donorMissile).definition as MissileDefinition;
		var mDef = donorDef != null ? Object.Instantiate(donorDef) : ScriptableObject.CreateInstance<MissileDefinition>();
		mDef.name = spec.mountKey + "_def";
		mDef.jsonKey = spec.mountKey + "_m";
		mDef.unitName = spec.displayName;
		mDef.code = spec.shortName;
		mDef.description = spec.description;
		mDef.unitPrefab = mGo;
		mDef.value = spec.cost;
		mDef.radarSize = (spec.arch == Archetype.CruiseMissile || spec.arch == Archetype.AShM) ? 0.06f : 0.04f;
		mDef.armorTier = 0.5f;
		mDef.mapOrient = true;
		mDef.iconSize = 0.65f;
		mDef.mapIconSize = 0.65f;
		ApplySpectatorCameraSize(mDef, vis, spec.unitMassKg >= 1000f);
		((Unit)missile).definition = mDef;
		mDef.CacheMass();

		enc.missiles.Add(mDef);
		Encyclopedia.Lookup[mDef.jsonKey] = mDef;
		((INetworkDefinition)mDef).LookupIndex = enc.IndexLookup.Count;
		enc.IndexLookup.Add(mDef);
		Missiles[spec.mountKey] = mDef;

		var wInfo = Object.Instantiate(donorInfo);
		wInfo.name = spec.mountKey + "_info";
		wInfo.weaponPrefab = mGo;
		wInfo.weaponName = spec.displayName;
		wInfo.shortName = spec.shortName;
		wInfo.description = spec.description;
		wInfo.massPerRound = spec.unitMassKg;
		wInfo.costPerRound = spec.cost;
		wInfo.blastDamage = spec.blastYield;
		wInfo.pierceDamage = spec.pierceDamage;
		wInfo.maxSpeed = spec.maxSpeedMs;
		bool isBomb = spec.arch == Archetype.GlideBomb || spec.arch == Archetype.DumbBomb;
		wInfo.missile = !isBomb;
		wInfo.bomb = isBomb;
		wInfo.glideBomb = spec.arch == Archetype.GlideBomb;
		wInfo.overHorizon = spec.arch == Archetype.A2A_ARH || spec.arch == Archetype.AShM || spec.arch == Archetype.CruiseMissile || spec.arch == Archetype.SEAD_ARM;
		wInfo.weaponIcon = _pack.GetIcon(spec.iconKey) ?? donorInfo.weaponIcon;
		var trReq = wInfo.targetRequirements;
		if (spec.maxRange > 0f) trReq.maxRange = spec.maxRange;
		if (spec.minRange >= 0f) trReq.minRange = spec.minRange;
		if (spec.maxAlt > 0f) trReq.maxAltitude = spec.maxAlt;
		if (spec.maxTargetSpeed > 0f) trReq.maxSpeed = spec.maxTargetSpeed;
		if (spec.arch == Archetype.A2A_ARH || spec.arch == Archetype.A2A_SARH || spec.arch == Archetype.A2A_IR)
			trReq.minAltitude = Mathf.Max(trReq.minAltitude, 15f);
		trReq.lineOfSight = spec.lineOfSight;
		wInfo.targetRequirements = trReq;

		SetF(missile, "info", wInfo);

		var mountGo = new GameObject(spec.mountKey + "_mount");
		mountGo.transform.SetParent(holder, false);
		mountGo.SetActive(true);

		List<Vector3> sockets = new List<Vector3>();
		if (!string.IsNullOrEmpty(spec.rackPrefabName) && _pack.HasPrefab(spec.rackPrefabName))
		{
			var rVis = _pack.InstantiateVisual(spec.rackPrefabName, mountGo.transform, false);
			if (rVis != null) rVis.transform.localPosition = Vector3.zero;
			sockets = _pack.FindSocketsContaining(spec.rackPrefabName, "Socket_Weapon_");
		}
		if (sockets.Count == 0)
		{
			for (int i = 0; i < spec.count; i++) sockets.Add(new Vector3(0f, -0.10f, 0f));
		}

		var donorMm = donor.prefab != null ? donor.prefab.GetComponentInChildren<MountedMissile>(true) : null;
		int spawnCount = Mathf.Min(spec.count, sockets.Count);
		for (int i = 0; i < spawnCount; i++)
		{
			var slot = new GameObject($"{spec.mountKey}_slot_{i + 1}");
			slot.transform.SetParent(mountGo.transform, false);
			slot.transform.localPosition = sockets[i];
			slot.transform.localRotation = Quaternion.identity;

			var wVis = _pack.InstantiateVisual(spec.weaponPrefabName, slot.transform, false);
			if (wVis != null)
			{
				wVis.transform.localPosition = Vector3.zero;
				wVis.transform.localRotation = Quaternion.identity;
			}

			var mm = slot.AddComponent<MountedMissile>();
			mm.info = wInfo;
			mm.ammo = 1;
			if (donorMm != null)
			{
				SetF(mm, "railLength", Traverse.Create(donorMm).Field("railLength").GetValue());
				SetF(mm, "railSpeed", Traverse.Create(donorMm).Field("railSpeed").GetValue());
				SetF(mm, "railDirection", Traverse.Create(donorMm).Field("railDirection").GetValue());
			}
		}

		var mount = Object.Instantiate(donor);
		mount.name = spec.mountKey;
		mount.jsonKey = spec.mountKey;
		mount.mountName = spec.displayName;
		mount.description = spec.description;
		mount.prefab = mountGo;
		mount.info = wInfo;
		mount.ammo = spawnCount;
		mount.emptyMass = spec.rackMassKg;
		mount.mass = spec.rackMassKg + spec.unitMassKg * spawnCount;
		mount.drag = spec.drag;
		mount.emptyDrag = spec.drag * 0.25f;
		mount.emptyCost = spec.cost * 0.05f;
		mount.dontAutomaticallyAddToEncyclopedia = false;

		RegisterWeaponMount(enc, mount);
		return mount;
	}

	private static WeaponMount BuildTankMount(Encyclopedia enc, Transform holder, WeaponMount donor, WeaponSpec spec)
	{
		var mountGo = donor.prefab != null ? Object.Instantiate(donor.prefab, holder) : new GameObject(spec.mountKey + "_mount");
		if (mountGo.transform.parent != holder) mountGo.transform.SetParent(holder, false);
		mountGo.name = spec.mountKey + "_mount";
		mountGo.SetActive(true);
		HideAllRenderers(mountGo);

		_pack.InstantiateVisual(spec.weaponPrefabName, mountGo.transform, false);

		var wInfo = Object.Instantiate(donor.info);
		wInfo.name = spec.mountKey + "_info";
		wInfo.weaponName = spec.displayName;
		wInfo.shortName = spec.shortName;
		wInfo.description = spec.description;
		wInfo.massPerRound = spec.unitMassKg;
		wInfo.costPerRound = spec.cost;
		wInfo.weaponIcon = _pack.GetIcon(spec.iconKey) ?? donor.info.weaponIcon;

		var mount = Object.Instantiate(donor);
		mount.name = spec.mountKey;
		mount.jsonKey = spec.mountKey;
		mount.mountName = spec.displayName;
		mount.description = spec.description;
		mount.prefab = mountGo;
		mount.info = wInfo;
		mount.emptyMass = spec.unitMassKg;
		mount.mass = spec.unitMassKg;
		mount.drag = spec.drag;
		mount.emptyDrag = spec.drag;
		mount.dontAutomaticallyAddToEncyclopedia = false;

		RegisterWeaponMount(enc, mount);
		return mount;
	}

	private static void TuneMissileAndSeeker(Missile missile, WeaponSpec spec)
	{
		float donorMass = Mathf.Max(10f, Traverse.Create(missile).Field<float>("mass").Value);
		float donorFinArea = Traverse.Create(missile).Field<float>("finArea").Value;
		float massRatio = Mathf.Clamp(spec.unitMassKg / donorMass, 0.75f, 14f);
		if (donorFinArea > 0.001f)
			SetF(missile, "finArea", donorFinArea * massRatio * (spec.arch == Archetype.GlideBomb ? 1.45f : 1.10f));

		SetF(missile, "mass", spec.unitMassKg);
		SetF(missile, "blastYield", spec.blastYield);
		SetF(missile, "pierceDamage", spec.pierceDamage);

		// Missile.cs line 1325 uses maxTurnRate in DEGREES/sec!
		float turnDeg = spec.arch switch
		{
			Archetype.A2A_IR => spec.mountKey.Contains("r73") ? 120f : 105f,
			Archetype.A2A_ARH => spec.mountKey.Contains("r77") ? 90f : 80f,
			Archetype.A2A_SARH => 80f,
			Archetype.SEAD_ARM => 55f,
			Archetype.AGM => 55f,
			Archetype.AShM => 42f,
			Archetype.CruiseMissile => 42f,
			Archetype.GlideBomb => 38f,
			_ => 60f
		};
		float torqueVal = spec.arch switch
		{
			Archetype.A2A_IR => 32f,
			Archetype.A2A_ARH => 28f,
			Archetype.A2A_SARH => 28f,
			Archetype.SEAD_ARM => 22f,
			Archetype.AGM => 22f,
			_ => 18f
		};
		float gLim = spec.arch == Archetype.GlideBomb ? Mathf.Max(spec.gLimit, 10f) : Mathf.Max(spec.gLimit, 8f);
		SetF(missile, "gLimit", gLim);
		SetF(missile, "maxTurnRate", turnDeg);
		SetF(missile, "torque", torqueVal);
		if (spec.ssDrag > 0f) SetF(missile, "supersonicDrag", spec.ssDrag);

		var motorsObj = Traverse.Create(missile).Field("motors").GetValue() as Array;
		if (motorsObj != null && motorsObj.Length > 0 && spec.thrust > 0f)
		{
			var mot = motorsObj.GetValue(0);
			if (mot != null)
			{
				SetF(mot, "thrust", spec.thrust);
				SetF(mot, "burnTime", spec.burnTime);
				SetF(mot, "fuelMass", spec.fuelMass > 0f ? spec.fuelMass : spec.unitMassKg * 0.35f);
				SetF(mot, "topSpeed", spec.maxSpeedMs);
				SetF(mot, "IR_intensity", Mathf.Clamp(spec.thrust / 14000f, 0.8f, 5.5f));
			}
		}

		var arh = missile.GetComponentInChildren<ARHSeeker>(true);
		if (arh != null)
		{
			SetF(arh, "loftAmount", spec.loftAmount);
			SetF(arh, "terminalRange", 12000f);
			SetF(arh, "selfDestructAtSpeed", 190f);
			SetF(arh, "maxLead", 5.5f);
			SetF(arh, "homeOnJam", true);
			SetF(arh, "jamTolerance", 0.55f);
		}
		var sarh = missile.GetComponentInChildren<SARHSeeker>(true);
		if (sarh != null)
		{
			SetF(sarh, "loftAmount", spec.loftAmount);
			SetF(sarh, "selfDestructAtSpeed", 190f);
			SetF(sarh, "maxLead", 5.0f);
		}
		var ir = missile.GetComponentInChildren<IRSeeker>(true);
		if (ir != null)
		{
			SetF(ir, "flareRejectionBase", spec.mountKey.Contains("r73") ? 0.55f : 0.40f);
			SetF(ir, "selfDestructAtSpeed", 150f);
			SetF(ir, "maxLead", 4.5f);
		}
		var arm = missile.GetComponentInChildren<ARMSeeker>(true);
		if (arm != null)
		{
			SetF(arm, "loftAmount", spec.loftAmount);
			SetF(arm, "selfDestructAtSpeed", 180f);
			SetF(arm, "maxTargetSpeed", spec.maxTargetSpeed > 0f ? spec.maxTargetSpeed : 100f);
		}
		var cruise = missile.GetComponentInChildren<OpticalSeekerCruiseMissile>(true);
		if (cruise != null)
		{
			SetF(cruise, "altitudeTarget", spec.cruiseAlt > 0f ? spec.cruiseAlt : 55f);
			SetF(cruise, "terminalRange", 2500f);
			SetF(cruise, "maxTargetSpeed", spec.maxTargetSpeed > 0f ? spec.maxTargetSpeed : 35f);
		}
		var bomb = missile.GetComponentInChildren<OpticalSeekerBomb>(true);
		if (bomb != null)
		{
			SetF(bomb, "searchRadius", 160f);
			SetF(bomb, "maxTargetSpeed", spec.maxTargetSpeed > 0f ? spec.maxTargetSpeed : 35f);
		}
	}

	public static WeaponMount Get(string key) => Mounts.TryGetValue(key, out var m) ? m : null;

	public static List<WeaponMount> GetMany(params string[] keys)
	{
		var list = new List<WeaponMount>();
		foreach (var k in keys)
		{
			if (Mounts.TryGetValue(k, out var m) && m != null) list.Add(m);
		}
		return list;
	}

	private static void RegisterWeaponMount(Encyclopedia enc, WeaponMount mount)
	{
		enc.weaponMounts.Add(mount);
		Encyclopedia.WeaponLookup[mount.jsonKey] = mount;
		((INetworkDefinition)mount).LookupIndex = enc.IndexLookup.Count;
		enc.IndexLookup.Add(mount);
	}

	private static void HideAllRenderers(GameObject go)
	{
		foreach (var r in go.GetComponentsInChildren<Renderer>(true))
		{
			if (r != null && (r is MeshRenderer || r is SkinnedMeshRenderer))
				r.enabled = false;
		}
	}

	private static void ApplySpectatorCameraSize(MissileDefinition mDef, GameObject vis, bool isHeavy)
	{
		float zSpan = 4.0f, ySpan = 1.0f;
		if (vis != null)
		{
			var rends = vis.GetComponentsInChildren<MeshRenderer>(true);
			if (rends.Length > 0)
			{
				var b = rends[0].bounds;
				for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
				zSpan = Mathf.Max(zSpan, b.size.z);
				ySpan = Mathf.Max(ySpan, Mathf.Max(b.size.x, b.size.y));
			}
		}
		mDef.length = isHeavy ? Mathf.Max(8.5f, zSpan * 1.5f) : Mathf.Max(5.5f, zSpan * 1.45f);
		mDef.width = isHeavy ? Mathf.Max(3.6f, ySpan * 2.5f) : Mathf.Max(2.8f, ySpan * 2.5f);
		mDef.height = isHeavy ? Mathf.Max(3.6f, ySpan * 2.5f) : Mathf.Max(2.8f, ySpan * 2.5f);
	}

	private static void EnsureMissileExhaustVfx(GameObject mGo, Transform fxTr, Vector3 exhaustPos)
	{
		fxTr.localPosition = exhaustPos;
		fxTr.localRotation = Quaternion.identity;

		var psList = new List<ParticleSystem>();
		foreach (var ps in mGo.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps == null) continue;
			string pn = ps.name.ToLowerInvariant();
			if (pn.Contains("explo") || pn.Contains("destr") || pn.Contains("splash") || pn.Contains("hit") || pn.Contains("impact")) continue;
			ps.gameObject.SetActive(true);
			ps.transform.SetParent(fxTr, false);
			ps.transform.localPosition = Vector3.zero;
			ps.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
			psList.Add(ps);
		}
		// Guarantee a crisp rocket flame plume on every powered missile
		psList.AddRange(MissileExhaustFx.CreateFlamePlume(fxTr, 1.0f));
		var teList = new List<TrailEmitter>();
		foreach (var te in mGo.GetComponentsInChildren<TrailEmitter>(true))
		{
			if (te == null) continue;
			te.transform.SetParent(fxTr, false);
			te.transform.localPosition = Vector3.zero;
			te.transform.localRotation = Quaternion.identity;
			teList.Add(te);
		}

		var missile = mGo.GetComponent<Missile>();
		if (missile != null)
		{
			var motorsObj = Traverse.Create(missile).Field("motors").GetValue() as Array;
			if (motorsObj != null && motorsObj.Length > 0)
			{
				var mot = motorsObj.GetValue(0);
				if (mot != null)
				{
					if (psList.Count > 0) SetF(mot, "particleSystems", psList.ToArray());
					if (teList.Count > 0) SetF(mot, "trailEmitters", teList.ToArray());
				}
			}
		}
	}

	private static void SetF(object o, string field, object val)
	{
		if (o == null) return;
		var tr = Traverse.Create(o).Field(field);
		if (tr.FieldExists()) tr.SetValue(val);
	}

	private static int MakeStableHash(string key)
	{
		unchecked
		{
			uint h = 2166136261u;
			for (int i = 0; i < key.Length; i++)
			{
				h ^= key[i];
				h *= 16777619u;
			}
			int res = (int)h;
			if (res == 0) res = 0x34340001;
			while (!UsedHashes.Add(res)) res++;
			return res;
		}
	}

	private static WeaponMount FindMountBySeeker<T>(Encyclopedia enc) where T : MissileSeeker
	{
		return enc.weaponMounts.FirstOrDefault(m =>
			m != null && m.info != null && m.info.weaponPrefab != null &&
			m.info.weaponPrefab.GetComponentInChildren<T>(true) != null &&
			(m.jsonKey == null || !m.jsonKey.StartsWith("ru_ord_", StringComparison.OrdinalIgnoreCase)));
	}

	private static WeaponMount FindBombMount(Encyclopedia enc, bool glide)
	{
		return enc.weaponMounts.FirstOrDefault(m =>
			m != null && m.info != null && m.info.weaponPrefab != null &&
			(m.jsonKey == null || !m.jsonKey.StartsWith("ru_ord_", StringComparison.OrdinalIgnoreCase)) &&
			(glide ? m.info.glideBomb : (m.info.bomb && !m.info.glideBomb)));
	}

	private static WeaponMount FindTankMount(Encyclopedia enc)
	{
		return enc.weaponMounts.FirstOrDefault(m =>
			m != null && m.prefab != null && m.prefab.GetComponentInChildren<FuelTank>(true) != null &&
			(m.jsonKey == null || !m.jsonKey.StartsWith("ru_ord_", StringComparison.OrdinalIgnoreCase)))
			?? enc.weaponMounts.FirstOrDefault(m => m != null && m.jsonKey != null && m.jsonKey.IndexOf("tank", StringComparison.OrdinalIgnoreCase) >= 0);
	}
}
