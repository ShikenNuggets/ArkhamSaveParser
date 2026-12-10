# Arkham City save layout (from the exe)

Read from the unpacked `BatmanAC.exe` in IDA (imagebase 0x400000), by following `URSaveGameManager::SavePDataBuffer` down to the three object serializers. Member names and types come from the game's own class list (the Cheat Engine ObjectsDump), matched by the object offsets the serializers write, so the names are what the game calls them, not guesses.

* Everything is big endian (the archive swaps bytes). "4 bytes" are an int or a float depending on the member type.
* A string is a 4 byte length followed by the characters (a negative length means 2 byte characters, stored little endian unlike everything else, the length counted without the sign). A name member is written as a string and turned back into a name on load.
* An array is a 4 byte count followed by the items. A byte array is the count followed by that many bytes.
* Every field in the serializers has a minimum (and sometimes maximum) save version. The tables only list what is written for the current version of each object; older or removed fields (read and thrown away) are left out.
* Objects in the file (as the parser finds them): RPersistentOptions, RPersistentShared, RPersistentData.
* Checked against the live game (CompletedSave.sgd loaded, objects read from memory at the member offsets): all 65 Shared members and 183 of 189 Data members match the file exactly. The rest are changed or consumed by the game after loading (PlayerRotation, TotalTimePlayed, FlagNames, CurrentGadgetName and PlayableCharacter, which become names). In Options 43 of 47 match; GeneralOptions and Day/Month/Year differ because the game rewrites them (settings changed since, date stamped on save). The in memory TutInfo is 16 bytes (3 bytes padded to 4, one int that is not saved, then the two saved ints).
* When the game saves it writes its own version first: Options 16 (0x10), Shared 18 (0x12), Data 129 (0x81). The Data object also stores SaveCount, which goes up by 1 every save.

| Object | Serializer | Version written |
|---|---|---|
| RPersistentOptions | 0xE19190 | 16 |
| RPersistentShared | 0xE16340 | 18 |
| RPersistentData | 0xE144B0 | 129 |

## RPersistentOptions (version 16)

| # | In file | Offset | Member | Member type |
|---|---|---|---|---|
| 0 | 4 bytes | 0x2C | Version | Int |
| 1 | array of 4 byte values | 0x30 | GeneralOptions | Array<Int> |
| 2 | array of 4 byte values | 0x3C | Player1Options | Array<Int> |
| 3 | array of 4 byte values | 0x48 | Player2Options | Array<Int> |
| 4 | 4 bytes | 0x110 | Day | Int |
| 5 | 4 bytes | 0x114 | Month | Int |
| 6 | 4 bytes | 0x118 | Year | Int |
| 7 | 4 bytes | 0x11C | LocationID | Int |
| 8 | string | 0x130 | PS3CacheUserName | Str |
| 9 | byte array | 0x13C | PS3LeaderboardCache | Array<Byte> |
| 10 | UnlockedChallenge array | 0x94 | UnlockedChallenges | Array<struct UnlockedChallenge> |
| 11 | 4 bytes | 0xEC | Challenge_Character | Int |
| 12 | 4 bytes | 0xF0 | Challenge_Index | Int |
| 13 | 4 bytes | 0xC4 | ArmouredBatmanPlayable | Int |
| 14 | 4 bytes | 0xC8 | BeatenJoker | Int |
| 15 | 4 bytes | 0xCC | NewGamePlusEnabled | Int |
| 16 | 4 bytes | 0xD0 | NewGamePlusStarted | Int |
| 17 | 4 bytes | 0xD4 | SkippedWBIDPrompt | Int |
| 18 | 4 bytes | 0x120 | IvyStage2Reached | Int |
| 19 | byte array | 0xB8 | GameOverIndex | Array<Byte> |
| 20 | 4 bytes | 0x128 | AchievementsDisabled | Int |
| 21 | 4 bytes | 0x100 | PercentageCompleted | Int |
| 22 | string array | 0x104 | ExtraProfileStrings | Array<Str> |
| 23 | 1 byte | 0x8F | NewBioUnlocked | Byte |
| 24 | 1 byte | 0x90 | NewTrophyUnlocked | Byte |
| 25 | 4 bytes | 0x12C | UsingGamepad | Int |
| 26 | 4 bytes | 0x124 | CombatDDA | Float |
| 27 | 4 bytes | 0x78 | DDA_DeathsInRoom | Int |
| 28 | 4 bytes | 0x7C | DDA_QuickSavesInRoom | Int |
| 29 | 4 bytes | 0xF4 | DLCChallenge_Character | Int |
| 30 | 4 bytes | 0xF8 | DLCChallenge_CombatOrPredator | Int |
| 31 | 4 bytes | 0xFC | DLCChallenge_Index | Int |
| 32 | 4 bytes | 0x80 | DLC_JokerMessage | Int |
| 33 | 4 bytes | 0x84 | DLC_BatmanMessage | Int |
| 34 | 4 bytes | 0x88 | DLC_ArmouredBatmanMessage | Int |
| 35 | 4 bytes | 0x148 | CurrentChallengeMapPageIndex | Int |
| 36 | 4 bytes | 0x14C | CurrentChallengeMapPageItemIndex | Int |
| 37 | string | 0x150 | CurrentChallengeCharacter | Str |
| 38 | 1 byte | 0x91 | CurrentChallengeMode | Byte |
| 39 | 1 byte | 0x8C | FreezeBackscreenUnlocked | Byte |
| 40 | 1 byte | 0x8D | StartedWithoutCW | Byte |
| 41 | 1 byte | 0x8E | StatsNew | Byte |
| 42 | 4 bytes | 0xD8 | Got_WBID_Bonus | Int |
| 43 | 4 bytes | 0xDC | WBIDPrivacyGUID1 | Int |
| 44 | 4 bytes | 0xE0 | WBIDPrivacyGUID2 | Int |
| 45 | 4 bytes | 0xE4 | WBIDPrivacyGUID3 | Int |
| 46 | 4 bytes | 0xE8 | WBIDPrivacyGUID4 | Int |

`UnlockedChallenges` (row 10) is an array of `UnlockedChallenge`: 4 single bytes (`Id`, `bNew`, `Type`, `Pad`), then an array of `UnlockedChallengePerCharacter`. Each of those is four 4 byte values (`LocalRating`, `Score`, `CustomLocalRating`, `CustomScore`) followed by three single bytes (`Medals`, `CustomMedals`, `CharacterId`), 19 bytes in the file.

Confirmed against several saves (decoded the .sgd files and compared them): `Id` is the challenge map id (seen: 11-22, 31-42, 53-56, 64-77; the DLC style ids 53-56 and 72-73 only have one character each). `bNew` is 1 while the map is unlocked but not played, and then the entry has no per character data (sub count 0, the parser returns null for it); it becomes 0 once the map has scores. `Type` and `Pad` were 0 in every save checked. `CharacterId` 0 is Batman (the first challenge played in Save0 has character 0) and 1, 2 and 3 are the other three characters. `Medals` 2 was seen on a played map (silver) and 3 on every map of the all achievements save (gold); 9 (ids 64-71 and 74-77) and 6 (ids 72-73) only appear in the all achievements save on entries with score 0, meaning not known. `LocalRating` equals `Score` on the score maps (ids 11-22). On ids 31-42 `LocalRating` is a large value near 0x7FFFFFFF (looks like an inverted sort key, lower time is a bigger value) and `Score` is a small number (units not known). The viewer shows all of this in the Challenge maps tab.

## RPersistentShared (version 18)

| # | In file | Offset | Member | Member type |
|---|---|---|---|---|
| 0 | 4 bytes | 0x2C | Version | Int |
| 1 | string | 0x30 | Description | Str |
| 2 | string array | 0x3C | SharedFlags | Array<Str> |
| 3 | string array | 0x48 | Upgrades | Array<Str> |
| 4 | array of 4 byte values | 0x100 | GameplayStats | Array<Float> |
| 5 | byte array | 0x58 | CatwomanEpisodes_New | Array<Byte> |
| 6 | byte array | 0x64 | CatwomanEpisodes_Unlocked | Array<Byte> |
| 7 | byte array | 0x70 | CharacterBios_New | Array<Byte> |
| 8 | byte array | 0x7C | CharacterBios_SubId | Array<Byte> |
| 9 | byte array | 0x88 | CharacterBios_Unlocked | Array<Byte> |
| 10 | byte array | 0x94 | CharacterViewer_New | Array<Byte> |
| 11 | byte array | 0xA0 | CharacterViewer_Unlocked | Array<Byte> |
| 12 | byte array | 0xAC | GalleryUnlocks_New | Array<Byte> |
| 13 | byte array | 0xB8 | GalleryUnlocks | Array<Byte> |
| 14 | byte array | 0xC4 | Upgrades_New | Array<Byte> |
| 15 | array of 4 byte values | 0xE8 | CityStories | Array<Int> |
| 16 | byte array | 0xD0 | DLCStory_New | Array<Byte> |
| 17 | byte array | 0xDC | DLCStory_Status | Array<Byte> |
| 18 | array of 4 byte values | 0x10C | PercentStats_Game | Array<Float> |
| 19 | array of 4 byte values | 0x118 | PercentStats_GamePlus | Array<Float> |
| 20 | 4 bytes | 0x124 | Player_RangeBonus | Float |
| 21 | 4 bytes | 0x54 | NumUpgrades | Int |
| 22 | byte array | 0x134 | RiddlerData_Rows | Array<Byte> |
| 23 | array of 4 byte values | 0x140 | RiddlerData_AreasNew | Array<Int> |
| 24 | array of 4 byte values | 0x14C | RiddlerData_AreasLocked | Array<Int> |
| 25 | array of 4 byte values | 0x158 | RiddlerData_OverworldA | Array<Int> |
| 26 | array of 4 byte values | 0x164 | RiddlerData_OverworldB | Array<Int> |
| 27 | array of 4 byte values | 0x170 | RiddlerData_OverworldC | Array<Int> |
| 28 | array of 4 byte values | 0x17C | RiddlerData_OverworldD | Array<Int> |
| 29 | array of 4 byte values | 0x188 | RiddlerData_OverworldE | Array<Int> |
| 30 | array of 4 byte values | 0x194 | RiddlerData_Steel | Array<Int> |
| 31 | array of 4 byte values | 0x1A0 | RiddlerData_Museum | Array<Int> |
| 32 | array of 4 byte values | 0x1AC | RiddlerData_Underworld | Array<Int> |
| 33 | array of 4 byte values | 0x1B8 | RiddlerData_Batman | Array<Int> |
| 34 | array of 4 byte values | 0x1C4 | PickupTallys | Array<Int> |
| 35 | array of 4 byte values | 0x1D0 | CWPickupTallys | Array<Int> |
| 36 | array of 4 byte values | 0x1DC | JokerTeethPickupTallys | Array<Int> |
| 37 | array of 4 byte values | 0x1E8 | CharacterTapesCollected | Array<Int> |
| 38 | array of 4 byte values | 0x200 | TapesCollected | Array<Int> |
| 39 | array of 4 byte values | 0x20C | JokerBalloonTallys | Array<Int> |
| 40 | array of 4 byte values | 0x218 | BrokenPenguinTallys | Array<Int> |
| 41 | array of 4 byte values | 0x224 | BrokenCameraTallys | Array<Int> |
| 42 | array of 4 byte values | 0x230 | RiddleTallys | Array<Int> |
| 43 | 4 bytes | 0x23C | BrokenHarleyHeadTally | Int |
| 44 | 4 bytes | 0x240 | BrokenDemonSealTally | Int |
| 45 | 4 bytes | 0x244 | BrokenGrundyHeadTally | Int |
| 46 | 4 bytes | 0x248 | PickupCount | Int |
| 47 | 4 bytes | 0x24C | PickupRevealsLeft | Int |
| 48 | 4 bytes | 0x250 | InterrogatesLeft | Int |
| 49 | 4 bytes | 0x254 | NumCamerasBroken | Int |
| 50 | 4 bytes | 0x258 | InterrogatesPerformed | Int |
| 51 | 4 bytes | 0x25C | InterrogatesWithTutorialPerformed | Int |
| 52 | array of 4 byte values | 0x260 | BatChallengeCurrent | Array<Float> |
| 53 | array of 4 byte values | 0x26C | BatChallengeBest | Array<Float> |
| 54 | array of 4 byte values | 0x284 | BatChallengeBeaten | Array<Int> |
| 55 | 4 bytes | 0x298 | Xp | Float |
| 56 | 4 bytes | 0x290 | XpForPrevUpgrade | Float |
| 57 | 4 bytes | 0x294 | XpForNextUpgrade | Float |
| 58 | 4 bytes | 0x29C | XpLevel | Float |
| 59 | 4 bytes | 0x2B0 | UnlockablesToSpend | Int |
| 60 | 4 bytes | 0x2A4 | UpgradesBought | Int |
| 61 | 4 bytes | 0x2A8 | CW_UpgradesBought | Int |
| 62 | 4 bytes | 0x2AC | playerLevel | Int |
| 63 | 4 bytes | 0x2B4 | ShowLevelUpFlag | Int |
| 64 | 4 bytes | 0x2B8 | RiddlerGridEnabled | Int |

## RPersistentData (version 129)

Rows 157 and 158 are one loop of 26: for each i the game writes `CurrentSideChapter[i]` and then `CurrentSideSubChapter[i]`. The five 3 value structs (`PlayerLocation`, `PlayerRotation`, `LastScannedLoc`, `LastDoorData`, `vObjectiveLocation`) are written as 3 consecutive 4 byte values. `TutInfo` is an array whose entries are 3 single bytes followed by two 4 byte values (11 bytes each in the file).

| # | In file | Offset | Member | Member type |
|---|---|---|---|---|
| 0 | 4 bytes | 0x2C | Version | Int |
| 1 | 4 bytes | 0x30 | SaveCount | Int |
| 2 | 4 bytes | 0x34 | PlayerLocation | struct Vector |
| 3 | 4 bytes | 0x38 | PlayerLocation (+0x4 into the struct) | 4 byte part of struct Vector |
| 4 | 4 bytes | 0x3C | PlayerLocation (+0x8 into the struct) | 4 byte part of struct Vector |
| 5 | 4 bytes | 0x40 | PlayerRotation | struct Rotator |
| 6 | 4 bytes | 0x44 | PlayerRotation (+0x4 into the struct) | 4 byte part of struct Rotator |
| 7 | 4 bytes | 0x48 | PlayerRotation (+0x8 into the struct) | 4 byte part of struct Rotator |
| 8 | string array | 0x68 | LevelsLoaded | Array<Str> |
| 9 | string array | 0x74 | LevelsLoadedNotVisible | Array<Str> |
| 10 | string array | 0x80 | SeekFreePackagesToLoad | Array<Str> |
| 11 | string | 0x8C | PersistentLevel | Str |
| 12 | string | 0x98 | CurrentLevel | Str |
| 13 | string | 0xA4 | NextLevel | Str |
| 14 | string array | 0xB0 | StreamingLevels | Array<Str> |
| 15 | string array | 0xBC | StreamingLevelsLODs | Array<Str> |
| 16 | string array | 0xC8 | FlagNames | Array<Str> |
| 17 | 4 bytes | 0xD8 | SaveGameChapter | Int |
| 18 | 4 bytes | 0xDC | SaveGameIndex | Int |
| 19 | 1 byte | 0xE0 | IsSaveGameStartPoint | Byte |
| 20 | 1 byte | 0xE1 | StorySynopsisState | Byte |
| 21 | string | 0x138 | Description | Str |
| 22 | 1 byte | 0xE2 | DetectiveModeJammed | Byte |
| 23 | 1 byte | 0xE3 | ARTraining_RaceWins | Byte |
| 24 | string | 0x150 | PrimaryObjective | Str |
| 25 | string array | 0x15C | ObjectivesIncomplete | Array<Str> |
| 26 | string array | 0x168 | ObjectivesMapObj | Array<Str> |
| 27 | string | 0x144 | SideObjective | Str |
| 28 | 4 bytes | 0x1C0 | PlayerHealth | Int |
| 29 | 4 bytes | 0x248 | TotalTimePlayed | Float |
| 30 | 4 bytes | 0x23C | NumTimesEscapeHelpDisplayed | Int |
| 31 | 4 bytes | 0x240 | NumTimesGrateHelpDisplayed | Int |
| 32 | 4 bytes | 0x244 | NumTimesGroundTakedownHelpDisplayed | Int |
| 33 | 4 bytes | 0x55C | ForensicsFilterTally | Int |
| 34 | string | 0x188 | CurrentGadgetName (stored as a string, loaded back into a name) | Name |
| 35 | string | 0x190 | LastScannedLocMap | Str |
| 36 | 4 bytes | 0x19C | LastScannedLoc | struct Vector |
| 37 | 4 bytes | 0x1A0 | LastScannedLoc (+0x4 into the struct) | 4 byte part of struct Vector |
| 38 | 4 bytes | 0x1A4 | LastScannedLoc (+0x8 into the struct) | 4 byte part of struct Vector |
| 39 | string | 0x1A8 | LastAmbientSoundCue | Str |
| 40 | string | 0x1B4 | LastRoomMixBin | Str |
| 41 | 1 byte | 0xE4 | BruceWayneLegChainsBroken | Byte |
| 42 | 4 bytes | 0x4E4 | NumJewelleryFound | Int |
| 43 | 4 bytes | 0x24C | StoryPercentage | Int |
| 44 | 4 bytes | 0x1D4 | ButtonBashDDA | Float |
| 45 | 4 bytes | 0x180 | ShowRiddlerFlag | Int |
| 46 | 4 bytes | 0x184 | ShowBioFlag | Int |
| 47 | 4 bytes | 0x1D8 | HelpPromptCount_Strike | Int |
| 48 | 4 bytes | 0x1DC | HelpPromptCount_Counter | Int |
| 49 | 4 bytes | 0x1E0 | HelpPromptCount_Throw | Int |
| 50 | 4 bytes | 0x1E4 | HelpPromptCount_Takedown | Int |
| 51 | 4 bytes | 0x1E8 | HelpPromptCount_GroundTakedown | Int |
| 52 | 4 bytes | 0x1EC | HelpPromptCount_LunaticGroundTakedown | Int |
| 53 | 4 bytes | 0x1F0 | HelpPromptCount_PredatorGroundTakedown | Int |
| 54 | 4 bytes | 0x1F4 | HelpPromptCount_ComboBatarang | Int |
| 55 | 4 bytes | 0x1F8 | HelpPromptCount_LineLauncherDrop | Int |
| 56 | 4 bytes | 0x1FC | HelpPromptCount_HangModeDrop | Int |
| 57 | 4 bytes | 0x204 | HelpPromptCount_GlideOffWall | Int |
| 58 | string array | 0x174 | ObjectivesNewMapObj | Array<Str> |
| 59 | 4 bytes | 0x250 | UpgradesIndex | Int |
| 60 | 1 byte | 0x129 | ChallengeUnlockIndex | Byte |
| 61 | 4 bytes | 0x4C | LastDoorData | struct Vector |
| 62 | 4 bytes | 0x50 | LastDoorData (+0x4 into the struct) | 4 byte part of struct Vector |
| 63 | 4 bytes | 0x54 | LastDoorData (+0x8 into the struct) | 4 byte part of struct Vector |
| 64 | 4 bytes | 0x58 | LastDoorRotation | Int |
| 65 | string | 0x5C | LastDoorRoom | Str |
| 66 | 4 bytes | 0x208 | HelpPromptCount_SixaxisGlide | Int |
| 67 | 4 bytes | 0x20C | HelpPromptCount_SixaxisBatarang | Int |
| 68 | 4 bytes | 0x210 | HelpPromptCount_SixaxisTeeth | Int |
| 69 | array of 4 byte values | 0x254 | InterrogationIndexes | Array<Int> |
| 70 | string array | 0x27C | RadioStationNames | Array<Str> |
| 71 | byte array | 0x288 | RadioStationCurrentSequences | Array<Byte> |
| 72 | byte array | 0x294 | RadioStationBitFields | Array<Byte> |
| 73 | array of 4 byte values | 0x2A0 | RadioStationTransmissionStrengths | Array<Int> |
| 74 | array of 4 byte values | 0x2AC | RadioStationFrequenciesX | Array<Float> |
| 75 | array of 4 byte values | 0x2B8 | RadioStationFrequenciesY | Array<Float> |
| 76 | string array | 0x2C4 | RadioStationDetailsTransmitter | Array<Str> |
| 77 | string array | 0x2D0 | RadioStationDetailsEncryptionType | Array<Str> |
| 78 | string array | 0x2DC | RadioStationDetailsEncryptionStrength | Array<Str> |
| 79 | 1 byte | 0x12A | bObjectiveTrackerActive | Byte |
| 80 | 4 bytes | 0x388 | vObjectiveLocation | struct Vector |
| 81 | 4 bytes | 0x38C | vObjectiveLocation (+0x4 into the struct) | 4 byte part of struct Vector |
| 82 | 4 bytes | 0x390 | vObjectiveLocation (+0x8 into the struct) | 4 byte part of struct Vector |
| 83 | string | 0x3EC | PlayableCharacter (stored as a string, loaded back into a name) | Name |
| 84 | string array | 0x2E8 | RadioStationAudioStateBaseParent | Array<Str> |
| 85 | string array | 0x2F4 | RadioStationAudioStateBase | Array<Str> |
| 86 | string array | 0x300 | RadioStationAudioStateCurrentSequenceParent | Array<Str> |
| 87 | string array | 0x30C | RadioStationAudioStateCurrentSequence | Array<Str> |
| 88 | string array | 0x318 | RadioStationOneShotOverride | Array<Str> |
| 89 | string array | 0x324 | ProgressCharacterLocation | Array<Str> |
| 90 | array of 4 byte values | 0x330 | ProgressCharacterStatus | Array<Int> |
| 91 | array of 4 byte values | 0x33C | ProgressCharacterSynopsisTextId | Array<Int> |
| 92 | array of 4 byte values | 0x348 | ProgressCharacterProgressTextId | Array<Int> |
| 93 | array of 4 byte values | 0x354 | ProgressCharacterPercentage | Array<Int> |
| 94 | array of 4 byte values | 0x360 | ProgressCharacterIdentityUnknown | Array<Int> |
| 95 | array of 4 byte values | 0x36C | ProgressCharacterLocked | Array<Int> |
| 96 | 1 byte | 0x11C | ProgressLastStatusUpdated | Byte |
| 97 | array of 4 byte values | 0x394 | CustomWaypoint | Array<Float> |
| 98 | string | 0x3A0 | CustomWaypointName | Str |
| 99 | string | 0x3AC | CustomWaypointTypeName | Str |
| 100 | string | 0x3B8 | RealWaypointName | Str |
| 101 | 1 byte | 0x12B | CustomWaypoint_Type | Byte |
| 102 | 1 byte | 0x12C | CustomWaypoint_Character | Byte |
| 103 | string | 0x3C4 | CustomWaypoint_VisibleFlag | Str |
| 104 | string | 0x3D0 | CustomWaypoint_DoneFlag | Str |
| 105 | byte array | 0x3DC | CustomWaypoint_StatesVisible | Array<Byte> |
| 106 | 1 byte | 0x12D | CustomWaypoint_NotReached | Byte |
| 107 | 1 byte | 0x11D | Map_CriminalDBIndex | Byte |
| 108 | 1 byte | 0x11E | Bio_LocIndex | Byte |
| 109 | array of 4 byte values | 0x378 | Bio_LocIndexs | Array<Int> |
| 110 | 1 byte | 0x11F | Bio_PageIndex | Byte |
| 111 | 1 byte | 0x120 | Bio_TapeIndex | Byte |
| 112 | 1 byte | 0x121 | Progress_Index | Byte |
| 113 | 1 byte | 0x122 | Upgrade_CategoryIndex | Byte |
| 114 | 1 byte | 0x123 | Upgrade_ItemIndex | Byte |
| 115 | 1 byte | 0x124 | Riddler_LocIndex | Byte |
| 116 | 1 byte | 0x125 | Riddler_IndexX | Byte |
| 117 | 1 byte | 0x126 | Riddler_IndexY | Byte |
| 118 | 1 byte | 0x127 | Enygma_IndexLeft | Byte |
| 119 | 1 byte | 0x128 | Enygma_IndexRight | Byte |
| 120 | 4 bytes | 0x384 | Enygma_CooldownTimer | Float |
| 121 | 1 byte | 0x12E | PoisonLevel | Byte |
| 122 | 4 bytes | 0x3E8 | FacePoisonLevel | Float |
| 123 | 4 bytes | 0x3F4 | Zsasz_RingingPhoneIndex | Int |
| 124 | 4 bytes | 0x3F8 | Zsasz_NumRacesUnlocked | Int |
| 125 | byte array | 0x3FC | Zsasz_RaceCompleted | Array<Byte> |
| 126 | 1 byte | 0x130 | Zsasz_DoneRace0Taunt | Byte |
| 127 | 1 byte | 0x131 | Zsasz_NewRingingPhone | Byte |
| 128 | byte array | 0x408 | BullyEncounters_Active | Array<Byte> |
| 129 | byte array | 0x414 | BullyEncounters_Completed | Array<Byte> |
| 130 | string array | 0x438 | EvidenceTrails_Name | Array<Str> |
| 131 | string array | 0x444 | EvidenceTrails_Map | Array<Str> |
| 132 | array of 4 byte values | 0x450 | EvidenceTrails_X | Array<Int> |
| 133 | array of 4 byte values | 0x45C | EvidenceTrails_Y | Array<Int> |
| 134 | string array | 0x468 | DynamicIcons_Name | Array<Str> |
| 135 | string array | 0x474 | DynamicIcons_Type | Array<Str> |
| 136 | string array | 0x480 | DynamicIcons_Map | Array<Str> |
| 137 | array of 4 byte values | 0x48C | DynamicIcons_X | Array<Int> |
| 138 | array of 4 byte values | 0x498 | DynamicIcons_Y | Array<Int> |
| 139 | 1 byte | 0xE5 | HelpPrompt_GlideTutorialStage | Byte |
| 140 | 4 bytes | 0x214 | HelpPrompt_TimeGliding | Float |
| 141 | 4 bytes | 0x218 | HelpPromptCount_GlideSteerLR | Int |
| 142 | 4 bytes | 0x21C | HelpPromptCount_GlideSteerUD | Int |
| 143 | 4 bytes | 0x220 | HelpPromptCount_PullUpFromDive | Int |
| 144 | 4 bytes | 0x224 | HelpPromptCount_Dive | Int |
| 145 | 4 bytes | 0x228 | HelpPromptCount_GrappleInOW | Int |
| 146 | 4 bytes | 0x238 | HelpPromptTimer_SteathMove | Float |
| 147 | 4 bytes | 0x230 | HelpPromptCount_GrappleBoost | Int |
| 148 | array of 4 byte values | 0x4A4 | Music_Names | Array<Int> |
| 149 | array of 4 byte values | 0x4B0 | Music_States | Array<Int> |
| 150 | 4 bytes | 0x1C4 | BallisticArmour | Int |
| 151 | 4 bytes | 0x1C8 | MeleeArmour | Int |
| 152 | 1 byte | 0x132 | Zsasz_DoneRace1Intro | Byte |
| 153 | array of 4 byte values | 0x4BC | Music_ParamNames | Array<Int> |
| 154 | array of 4 byte values | 0x4C8 | Music_ParamValues | Array<Float> |
| 155 | 1 byte | 0xE6 | CurrentChapter | Byte |
| 156 | 1 byte | 0xE7 | CurrentSubChapter | Byte |
| 157 | 1 byte | 0xE8 + i | CurrentSideChapter[i] (i = 0..25, interleaved with the next row) | Byte x26 |
| 158 | 1 byte | 0x102 + i | CurrentSideSubChapter[i] (i = 0..25) | Byte x26 |
| 159 | 1 byte | 0x12F | CheckForRiddlerUnlocks | Byte |
| 160 | 1 byte | 0x133 | ExplainedBatarangRules | Byte |
| 161 | 4 bytes | 0x200 | HelpPromptCount_DropOffGrapple | Int |
| 162 | 1 byte | 0x134 | bPlayedFreezeBlastHint | Byte |
| 163 | byte array | 0x420 | BullyEncounters_JackRyder_Active | Array<Byte> |
| 164 | byte array | 0x42C | BullyEncounters_JackRyder_Completed | Array<Byte> |
| 165 | 4 bytes | 0x4D4 | RiddlerResonatorAfterCh3Count | Int |
| 166 | 4 bytes | 0x4D8 | RiddlerResonatorBeforeCh3Count | Int |
| 167 | 4 bytes | 0x50C | NumKnockoutSmashInstructions | Int |
| 168 | 4 bytes | 0x510 | NumGrappleBoostFailHints | Int |
| 169 | array of 4 byte values | 0x514 | informantPriorities__OW_A | Array<Int> |
| 170 | array of 4 byte values | 0x520 | informantPriorities__OW_C | Array<Int> |
| 171 | array of 4 byte values | 0x52C | informantPriorities__OW_E | Array<Int> |
| 172 | array of 4 byte values | 0x538 | informantMaintainPriority__OW_A | Array<Int> |
| 173 | array of 4 byte values | 0x544 | informantMaintainPriority__OW_C | Array<Int> |
| 174 | array of 4 byte values | 0x550 | informantMaintainPriority__OW_E | Array<Int> |
| 175 | 4 bytes | 0x560 | lastChapterSeenByInformantManager | Int |
| 176 | 1 byte | 0x135 | GrundyQuickGelHappened | Byte |
| 177 | 1 byte | 0x136 | GrundyQuickDetonateHappened | Byte |
| 178 | 4 bytes | 0x1CC | CWBallisticArmour | Int |
| 179 | 4 bytes | 0x1D0 | CWMeleeArmour | Int |
| 180 | 4 bytes | 0x22C | HelpPromptCount_SlideUnderBarrier | Int |
| 181 | 4 bytes | 0x564 | numMaggotsBataranged | Int |
| 182 | 4 bytes | 0x234 | HelpPromptCount_RaftCancel | Int |
| 183 | 4 bytes | 0x4DC | NumVanillaGlidesAfterDiveTutorial | Int |
| 184 | 1 byte | 0x137 | bFakeZsaszPhoneForMap | Byte |
| 185 | TutInfo array | 0x4F4 | TutInfo | Array<struct TutInfo> |
| 186 | 4 bytes | 0x4E0 | FakeZsaszPhoneForMapIndex | Int |
| 187 | 4 bytes | 0xD4 | StoryDLCImageId | Int |
| 188 | 4 bytes | 0x568 | CWEpisodeReplayState | Int |
