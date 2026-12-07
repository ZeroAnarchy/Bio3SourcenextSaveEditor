# Save Format

How a Sourcenext `.bio3` file is laid out, and how sure we are about each part.

> **Offsets here are the PC-version guide's addresses minus `0x2000`.**
> The original `BU00.SAV` holds 15 slots after a `0x2000`-byte table of contents, and the guide gives addresses for slot 1. A Sourcenext `.bio3` holds **one slot and no table of contents**, so guide address `0x2208` (difficulty) is `0x0208` here. Source: "A guide to Resident Evil 3: Nemesis hex editing" v1.1 by "Shockproof" Jamo Koivisto ([GameFAQs](https://gamefaqs.gamespot.com/pc/431704-resident-evil-3-nemesis/faqs/36465)).

All multi-byte numbers are **little-endian** (low byte first): `E7 03` is `0x03E7` = 999.

## How to read the Sample column

The **Sample** column is what the field holds in the one real Sourcenext save used by the tests (`Library.Tests/TestData/sample.bio3`, 2,312 bytes). A plausible, documented value there means the offset is right for that save. It does **not** mean an *edited* save has been loaded in the game: that is still unconfirmed (see [[Research Notes]]).

## Layout

| Offset | Size | Library property | Meaning | Sample |
| --- | ---: | --- | --- | --- |
| `0x0000`–`0x01FF` | 512 | n/a | Header. Not parsed. The sample starts `53 43 11 01` (ASCII "SC"), which resembles a PlayStation memory-card save header; unconfirmed | `53 43 11 01 …` |
| `0x0200` | 4 | `Time` | Raw elapsed-time counter, `UInt32`. Unit unknown; `0` resets the clock | `0x0007763D` |
| `0x0208` | 1 | `Difficulty` | `01` = easy, `00` = hard | `00` (hard) |
| `0x020E` | 2 | `XCoordinate` | Player X, `Int16` | `-21377` |
| `0x0212` | 2 | `YCoordinate` | Player Y, `Int16` | `-21236` |
| `0x0214` | 2 | `Health` | Player health, `Int16`. Normal maximum is 200 (`0x00C8`). Negative values are treated as dead by the game, so the library rejects them | `0x03E7` (999) |
| `0x0216` | 1 | `EpiloguesUnlocked` | `0`–`8`. `8` unlocks all, but the game must still be finished once | `00` |
| `0x0218` | 1 | `NumOfSaves` | Times saved, `0`–`255` | `14` |
| `0x021A` | 1 | `Poisoned` | `8F` = poisoned, `00` = normal | `00` |
| `0x021B` | 1 | `SaveGameName` | Name shown for the save (warehouse, alley…). Value-to-name mapping unknown | `10` |
| `0x024E` | 1 | `Area` | Play area, see [Play area](#play-area) | `04` |
| `0x0250` | 1 | `Room` | Room/event being loaded. Works together with `Area` and X/Y. `0x00`–`0x20` mostly work; mapping unknown | `01` |
| `0x025E` | 1 | `Character` | Who you play, see [Player character](#player-character) | `01` |
| `0x03FF` | 1 | `UnlockAllMaps()` | Map flags. `FF` = all maps | `20` |
| `0x0403` | 1 | `UnlockAllMaps()` | Map flags. `FF` = all maps | `FE` |
| `0x0404`–`0x0409` | 6 | `UnlockAllFiles()` | Collected files (diaries, notes…). `FF` unlocks all. With Jill's Diary: `0x0408` = `1E`, `0x0409` = `00` | `FF FF FF FF 08 00` |
| `0x040C` | 40 | `JillsInventory` | 10 slots × 4 bytes. Slots 9 and 10 need the sidepack | see [Item slots](#item-slots) |
| `0x0434` | 252 | `JillsItemBox` | 63 slots × 4 bytes | |
| `0x0530` | 4 | n/a | Not an item slot. Looks like `[?, weapon, sidepack, 00]`: in the sample Jill has `01 05 0A 00` (weapon `05`, sidepack `0A`) and Carlos has `00 0F 08 00` (weapon `0F`, sidepack `08`). Observation only | `01 05 0A 00` |
| `0x0535` | 1 | `JillsWeapon` | Equipped weapon, an item ID | `05` (Magnum) |
| `0x0536` | 1 | `JillSidepackEnabled` | `0A` = enabled, `08` = disabled | `0A` |
| `0x054C` | 40 | `CarlosInventory` | 10 slots × 4 bytes. Slots 9 and 10 need the sidepack | |
| `0x0574` | 252 | `CarlosItemBox` | 63 slots × 4 bytes | |
| `0x0675` | 1 | `CarlosWeapon` | Equipped weapon, an item ID | `0F` (M4A1 auto) |
| `0x0676` | 1 | `CarlosSidepackEnabled` | `0A` = enabled, `08` = disabled | `08` |
| `0x08D4` | 1 | `Outfit` | Jill's outfit. Prefer this over `Character` for Jill's appearance | `00` |

The smallest data the library accepts is `0x08D5` (2,261) bytes, enough to contain every field above. Shorter data throws `InvalidDataException`.

> The guide lists the item box as running to `0x2530`, but the last 4 bytes there are the equip block above, not an item. The box is **63 slots** (`0x0434`–`0x052F`).

## Item slots

Every inventory and item-box slot is **4 bytes**:

| Byte | Meaning |
| ---: | --- |
| 0 | Item ID, see [Item IDs](#item-ids) |
| 1 | Ammo or uses remaining, `00`–`FF` |
| 2 | Attribute: how the ammo/uses are displayed, see [Item attributes](#item-attributes) |
| 3 | Always `00`. The library keeps it as-is |

An empty slot is `00 00 00 00`. Example, the first 5 slots of Jill's inventory in the sample (`0x040C`):

```
0x40C  0F FF 17 00   M4A1 (auto), 255, attribute 0x17
0x410  05 06 03 00   Magnum, 6, infinite (green)
0x414  0A 01 03 00   M66 rocket launcher, infinite (green)
0x418  25 01 00 00   green + blue herb mix
0x41C  20 01 00 00   first aid spray
```

According to the guide, **IDs `0x86`–`0xFF` crash the game** when the inventory is opened, so the library refuses to write them.

## Item IDs

Generated from `Library/DataTypes/ItemID.vb`. "Unknown" items are puzzle items that were cut from the final game and have no name in-game.

| ID | Name in code | Description |
| --- | --- | --- |
| `0x00` | `Empty` | Empty Slot |
| `0x01` | `CombatKnife` | Combat Knife |
| `0x02` | `MercsHandgun` | Mercs Handgun (Sigpro SP 2009) |
| `0x03` | `Handgun` | Handgun (Beretta M92F) |
| `0x04` | `Shotgun` | Shotgun (Benelli M3S) |
| `0x05` | `Magnum` | Magnum (Smith & Wesson M629C) |
| `0x06` | `GLauncherBurst` | Grenade Launcher (Hk-p) |
| `0x07` | `GLauncherFlame` | Grenade Launcher (Hk-p) with Flame Rounds |
| `0x08` | `GLauncherAcid` | Grenade Launcher (Hk-p) with Acid Rounds |
| `0x09` | `GLauncherFreeze` | Grenade Launcher (Hk-p) with Freeze Rounds |
| `0x0A` | `RocketLauncher` | Rocket Launcher (M66) |
| `0x0B` | `GatlingGun` | Gatling Gun |
| `0x0C` | `MineThrower` | Mine Thrower |
| `0x0D` | `EagleHandgun` | Eagle Handgun (STI Eagle 6.0) |
| `0x0E` | `AssaultRifleManual` | Assault Rifle (M4A1) Manual |
| `0x0F` | `AssaultRifleAuto` | Assault Rifle (M4A1) Auto |
| `0x10` | `WesternCustomShotgun` | Western Custom Shotgun (M37) |
| `0x11` | `MercsHandgunEnhanced` | Mercs Handgun (Sigpro SP 2009) with enhanced ammo loaded |
| `0x12` | `HandgunEnhanced` | Handgun (Beretta M92F) with enhanced ammo loaded |
| `0x13` | `ShotgunEnhanced` | Shotgun (Benelli M3S) with enhanced ammo loaded |
| `0x14` | `MineThrowerEnhanced` | Mine Thrower with enhanced ammo loaded |
| `0x15` | `HandgunBullets` | Handgun Bullets (9x19 parabellum) |
| `0x16` | `MagnumRounds` | Magnum Rounds (.44-caliber) |
| `0x17` | `ShotgunShells` | Shotgun Shells |
| `0x18` | `GrenadeRounds` | Burst Rounds |
| `0x19` | `FlameRounds` | Flame Rounds |
| `0x1A` | `AcidRounds` | Acid Rounds |
| `0x1B` | `FreezeRounds` | Freeze Rounds |
| `0x1C` | `MineThrowerRounds` | Mine Thrower Ammo |
| `0x1D` | `AssaultRifleClip` | Assault Rifle Clip (5.56 NATO rounds) |
| `0x1E` | `EnhancedHandgunBullets` | Enhanced Handgun Bullets |
| `0x1F` | `EnhancedShotgunShells` | Enhanced Shotgun Shells |
| `0x20` | `FirstAidSpray` | First Aid Spray |
| `0x21` | `GreenHerb` | Green Herb |
| `0x22` | `BlueHerb` | Blue Herb |
| `0x23` | `RedHerb` | Red Herb |
| `0x24` | `MixedHerb_Green2` | Mixed Herb (2x Green) |
| `0x25` | `MixedHerb_GreenBlue` | Mixed Herb (Green + Blue) |
| `0x26` | `MixedHerb_GreenRed` | Mixed Herb (Green + Red) |
| `0x27` | `MixedHerb_Green3` | Mixed Herb (3x Green) |
| `0x28` | `MixedHerb_Green2Blue` | Mixed Herb (2x Green + Blue) |
| `0x29` | `MixedHerb_GreenRedBlue` | Mixed Herb (Green + Red + Blue) |
| `0x2A` | `FirstAidBox` | First Aid Box |
| `0x2B` | `SquareCrank` | Square Crank |
| `0x2C` | `Unknown_RedMedal` | Unknown item (Red Medal) |
| `0x2D` | `Unknown_BlueMedal` | Unknown item (Blue Medal) |
| `0x2E` | `Unknown_GoldenMedal` | Unknown item (Golden Medal) |
| `0x2F` | `STARSCard_Jill` | Jill's S.T.A.R.S Card |
| `0x30` | `Unknown_GigaOil` | Unknown item (Giga Oil) |
| `0x31` | `Battery` | Battery |
| `0x32` | `FireHook` | Fire Hook |
| `0x33` | `PowerCable` | Power Cable |
| `0x34` | `Fuse` | Fuse |
| `0x35` | `Unknown_BrokenFireHose` | Unknown item (Broken Fire Hose) |
| `0x36` | `OilAdditive` | Oil Additive |
| `0x37` | `CardCase_Brad` | Brad Vickers' Card Case |
| `0x38` | `STARSCard_Brad` | Brad Vickers' S.T.A.R.S Card |
| `0x39` | `MachineOil` | Machine Oil |
| `0x3A` | `MixedOil` | Mixed Oil |
| `0x3B` | `Unknown_SteelChain` | Unknown item (Steel Chain) |
| `0x3C` | `Wrench` | Wrench |
| `0x3D` | `IronPipe` | Iron Pipe |
| `0x3E` | `Unknown_Cylinder` | Unknown item (Cylinder) |
| `0x3F` | `FireHose` | Fire Hose |
| `0x40` | `TapeRecorder` | Tape recorder |
| `0x41` | `LighterOil` | Lighter Oil |
| `0x42` | `Lighter_NoOil` | Lighter (lid closed, no oil) |
| `0x43` | `Lighter_WithOil` | Lighter (lid open, has oil) |
| `0x44` | `GreenGem` | Green Gem |
| `0x45` | `BlueGem` | Blue Gem |
| `0x46` | `AmberBall` | Amber ball |
| `0x47` | `ObsidianBall` | Obsidian ball |
| `0x48` | `CrystalBall` | Crystal ball |
| `0x49` | `Unknown_RemoteControlWithoutBatteries` | Unknown item (Remote Control without batteries) |
| `0x4A` | `Unknown_RemoteControlWithBatteries` | Unknown item (Remote Control with batteries) |
| `0x4B` | `Unknown_AA_Batteries` | Unknown item (AA-batteries) |
| `0x4C` | `GoldGear` | Gold Gear |
| `0x4D` | `SilverGear` | Silver Gear |
| `0x4E` | `ChronosGear` | Chronos Gear |
| `0x4F` | `BronzeBook` | Bronze Book |
| `0x50` | `BronzeCompass` | Bronze Compass |
| `0x51` | `VaccineMedium` | Vaccine medium |
| `0x52` | `VaccineBase` | Vaccine base |
| `0x53` | `Unknown_BOTU1` | Unknown item (Sigpro SP 2009 handgun) |
| `0x54` | `Unknown_BOTU2` | Unknown item (Sigpro SP 2009 handgun) |
| `0x55` | `Vaccine` | Vaccine |
| `0x56` | `Unknown_BOTU3` | Unknown item (Sigpro SP 2009 handgun) |
| `0x57` | `Unknown_BOTU4` | Unknown item (Sigpro SP 2009 handgun) |
| `0x58` | `MediumBase` | Medium base |
| `0x59` | `EAGLEPartsA` | EAGLE Handgun Parts (A) |
| `0x5A` | `EAGLEPartsB` | EAGLE Handgun Parts (B) |
| `0x5B` | `M37PartsA` | M37 Shotgun Parts (A) |
| `0x5C` | `M37PartsB` | M37 Shotgun Parts (B) |
| `0x5D` | `Unknown_BOTU5` | Unknown item (Sigpro SP 2009 handgun) |
| `0x5E` | `ChronosChain` | Chronos Chain |
| `0x5F` | `RustedCrank` | Rusted Crank |
| `0x60` | `CardKey` | Card Key |
| `0x61` | `GunPowder_A` | Gun Powder A |
| `0x62` | `GunPowder_B` | Gun Powder B |
| `0x63` | `GunPowder_C` | Gun Powder C |
| `0x64` | `GunPowder_AA` | Gun Powder AA |
| `0x65` | `GunPowder_BB` | Gun Powder BB |
| `0x66` | `GunPowder_AC` | Gun Powder AC |
| `0x67` | `GunPowder_BC` | Gun Powder BC |
| `0x68` | `GunPowder_CC` | Gun Powder CC |
| `0x69` | `GunPowder_AAA` | Gun Powder AAA |
| `0x6A` | `GunPowder_AAB` | Gun Powder AAB |
| `0x6B` | `GunPowder_BBA` | Gun Powder BBA |
| `0x6C` | `GunPowder_BBB` | Gun Powder BBB |
| `0x6D` | `GunPowder_CCC` | Gun Powder CCC |
| `0x6E` | `InfiniteBullets` | Infinite Bullets |
| `0x6F` | `WaterSample` | Water Sample |
| `0x70` | `SystemDisk` | System Disk |
| `0x71` | `Unknown_DummyKey` | Unknown item (Dummy Key) |
| `0x72` | `Lockpick` | Lockpick |
| `0x73` | `WarehouseKey` | Warehouse (Backdoor) Key |
| `0x74` | `SickroomKey` | Sickroom Key (Room 402) |
| `0x75` | `STARSKey` | Emblem (S.T.A.R.S) Key |
| `0x76` | `Unknown_Keyring` | Unknown item (Keyring with 4 unknown keys) |
| `0x77` | `ClockTowerBezelKey` | Clock tower (bezel) key |
| `0x78` | `ClockTowerWinderKey` | Clock tower (winder) key |
| `0x79` | `ChronosKey` | Chronos Key |
| `0x7A` | `Unknown_BOTU6` | Unknown item (Sigpro SP 2009 handgun) |
| `0x7B` | `ParkMainGateKey` | Park Key (main gate) |
| `0x7C` | `ParkGraveyardKey` | Park Key (graveyard) |
| `0x7D` | `ParkRearGateKey` | Park Key (rear gate) |
| `0x7E` | `FacilityKey_NoBarcode` | Facility Key (no barcode) |
| `0x7F` | `FacilityKey_WithBarcode` | Facility Key (with barcode) |
| `0x80` | `BoutiqueKey` | Boutique Key |
| `0x81` | `InkRibbon` | Ink Ribbon |
| `0x82` | `ReloadingTool` | Reloading Tool |
| `0x83` | `GameInstructionsA` | Game Instructions A |
| `0x84` | `GameInstructionsB` | Game Instructions B |
| `0x85` | `Unknown_BOTU7` | Unknown item (Book A) |

## Item attributes

Generated from `Library/DataTypes/ItemAttribute.vb`.

| Value | Name in code | Meaning |
| --- | --- | --- |
| `0x00` | `NoAmmoDisplay` | No Ammo Display |
| `0x01` | `AmmoDisplayGreen` | Ammo remaining display (Green) |
| `0x02` | `AmmoDisplayPercentageGreen` | % (percentage) of ammo remaining display (Green) |
| `0x03` | `AmmoDisplayInfiniteGreen` | Infinite ammo (Green) |
| `0x05` | `AmmoDisplayRed` | Ammo remaining display (Red) |
| `0x06` | `AmmoDisplayPercentageRed` | % (percentage) of ammo remaining display (Red) |
| `0x07` | `AmmoDisplayInfiniteRed` | Infinite ammo (Red) |
| `0x0D` | `AmmoDisplayBlue` | Ammo remaining display (Blue) |
| `0x0E` | `AmmoDisplayPercentageBlue` | % (percentage) of ammo remaining display (Blue) |
| `0x0F` | `AmmoDisplayInfiniteBlue` | Infinite ammo (Blue) |

> **Not in this table:** the M4A1 (`0x0E` manual, `0x0F` auto) appears in the sample with attribute `0x17`, which the guide does not list. Unlisted values are preserved byte for byte when saving. See [[Research Notes]].

## Play area

| Value | Name in code | Meaning |
| --- | --- | --- |
| `0x00` | `Uptown` | Uptown (including the RPD-building) |
| `0x01` | `Downtown` | Downtown (including the Clock Tower and Hospital) |
| `0x02` | `ClockTower_BeforeHospitalExplosion` | Clock tower/park before the hospital explosion |
| `0x03` | `ClockTower_AfterHospitalExplosion` | Clock tower/park after the hospital explosion |
| `0x04` | `DeadFactory` | Dead factory |
| `0x05` | `Weird1` | Shows first the Mercenaries-minigame ending, then the ending video of the main game (the one without Barry Burton, assuming 0x0250 has been set to 00. If not, then it only crashes). |
| `0x06` | `Weird2` | Downtown again. I have no idea what's different here. This may be after the scene where Jill falls trough the parking lot floor. |

## Player character

| Value | Name in code | Meaning |
| --- | --- | --- |
| `0x00` | `Jill_NormalClothes` | Jill Valentine, Normal Outfit |
| `0x01` | `Jill_SidepackClothes` | Jill Valentine, Normal Outfit with sidepack |
| `0x02` | `Jill_Biker` | Jill Valentine, Biker Outfit |
| `0x03` | `Jill_STARS` | Jill Valentine, STARS Outfit |
| `0x04` | `Jill_Disco` | Jill Valentine, Disco Outfit |
| `0x05` | `Jill_Miniskirt` | Jill Valentine, Miniskirt Outfit |
| `0x06` | `Jill_ReginaDinoCrisis` | Jill Valentine, Dino Crisis Outfit |
| `0x07` | `Jill_AnotherNormal` | Jill Valentine, Another Normal Outfit |
| `0x08` | `Carlos` | Carlos Oliveira |
| `0x09` | `Mikhail` | Mikhail Victor |
| `0x0A` | `Nicholai` | Nicholai Ginovaef |
| `0x0B` | `BradVickers` | Brad Vickers |
| `0x0C` | `DarioRosso` | Dario Rosso |
| `0x0F` | `Tofu` | Tofu (From RE2) |

When you play as Carlos, his inventory is used; every other character uses Jill's. The guide notes that Jill's outfit at `0x08D4` seems to override values `0x00`–`0x06` here.

## Jill's outfit

| Value | Name in code | Meaning |
| --- | --- | --- |
| `0x00` | `Normal` | Normal clothes |
| `0x01` | `Biker` | Biker leathers |
| `0x02` | `STARS` | S.T.A.R.S Uniform |
| `0x03` | `Disco` | Disco Inferno |
| `0x04` | `Miniskirt` | Miniskirt Cop |
| `0x05` | `ReginaDinoCrisis` | Jill as Regina from Dino Crisis |
| `0x06` | `BlueMiniskirt` | Blue miniskirt with black top and boots |
| `0x07` | `OfficeWorker` | Office worker outfit |
