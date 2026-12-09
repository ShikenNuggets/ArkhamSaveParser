using System;
using System.Collections.Generic;
using System.Reflection.PortableExecutable;
using System.Text;

namespace ArkhamSaveParser {
	public struct PhysicalChallengeInfo {
		public PhysicalChallengeInfo(){}

		public float currentValue = 0.0f;
		public float bestValue = 0.0f;
		public bool beaten = false;
	}

	public enum PhysicalChallenges {
		None = 0,

		// Batman
		Glide150 = 1,
		Glide250 = 2,
		Dive50 = 3,
		LineLaunchConsecutive = 4,
		Glide30Water = 5,
		Combo20 = 6,
		QuickfireGadgets3 = 7,
		Variation5 = 8,
		AerialAttacks = 9,
		SlideTrip = 10,
		Beatdowns = 11,
		CounterProjectile = 12,
		BatarangExplosive = 13,
		GlideBoostAttack = 14,
		ComboBatarangs = 15,
		BatclawSlams = 16,
		QuickfireRECs = 17,
		QuickfireGels = 18,
		QuickfireFreezeGrenades = 19,
		SmokeFriendlyFire = 20,
		BatarangFinisher = 21,
		RecScare = 22,
		RecFriendlyFire = 23,
		RecArmored = 24,
		FreezeCluster = 25,
		FreezeTakedown = 26,
		FreezeBatarang = 27,
		SmokeTakedown = 28,
		BatclawDisarm = 29,
		GunDisruptor = 30,
		RecJammer = 31,
		GrapnelBoostTakedown = 32,
		ReverseBatarang = 33,
		SonicBatarang = 34,
		LineLaunchKicks = 35,
		LineLaunchTakedown = 36,
		InvertedTakedown = 37,
		KnockoutSmashes = 38,
		RemoteBatarangCatch = 39,
		RemoteBatarangBoostHit = 40,

		// Catwoman
		Cat_Caltrops = 41,
		Cat_SpecialWhipAndTrip = 42,
		Cat_PerfectClawClimb = 43,
		Cat_PounceAttacks = 44,
		Cat_QuickfireWhip = 45
	}

	public class ArkhamCitySave : DecompressedSave {
		public ArkhamCitySave(CompressedSave save) : base(save) {
			ParseSave();
		}

		private ArkhamCitySave(byte[] raw, long position) : base(raw) {
			var reader = new BinaryReader(new MemoryStream(rawData));
			reader.BaseStream.Position = position;
			parseReader = reader;
			segment3Start = position;

			ParseSegment3(reader);
		}

		public long segment3Start = -1; // Offset of this copy of segment 3 in the decompressed data (-1 for the first one: see levelsLoaded)
		private BinaryReader? parseReader;

		public string GetDateString() {
			return year.ToString("D4") + "-" + month.ToString("D2") + "-" + day.ToString("D2");
		}

		public string GetProgressionString() {
			return progression;
		}

		public string GetRiddlesString() {
			return riddles;
		}

		public List<string> GetCollectibles() {
			return collectibles;
		}

		public List<string> GetUpgrades() {
			return upgrades;
		}

		public string GetWorldName() {
			return worldName;
		}

		public string GetRoomName() {
			return roomName;
		}

		public List<string> GetFlagStrings() {
			return flagStrings;
		}

		public List<string> GetRadioFrequencies() {
			return radioFrequencies;
		}

		public string GetLastUsedCharacter() {
			return lastUsedCharacter;
		}

		public float[] GetBatChallengeCurrent() {
			return batChallengeCurrent;
		}

		public float[] GetBatChallengeBest() {
			return batChallengeBest;
		}

		public uint[] GetBatChallengeBeaten() {
			return batChallengeBeaten;
		}

        /// <summary>slot 0 always holds the value 0, 1-40 are the base game challenges, 41-45 are the Catwoman DLC challenges.</summary>
        public bool IsBatChallengeBeaten(int slot) {
			if (slot < 0 || slot >= batChallengeBeaten.Length) {
				return false;
			}

			return batChallengeBeaten[slot] != 0;
		}

		/// <summary>The challenge map entries decoded: one item per character of each entry (a map with no data yet gives one item with HasData false).</summary>
		public List<UnlockedChallengeEntry> GetUnlockedChallengeEntries() {
			var result = new List<UnlockedChallengeEntry>();
			for (var i = 0; i < unlockedChallenges.Count; ++i) {
				var data = unlockedChallenges[i];
				var header = i < unlockedChallengeHeaders.Count ? unlockedChallengeHeaders[i] : 0u;
				if (data == null || data.Length < UnlockedChallengeEntry.Size) {
					result.Add(new UnlockedChallengeEntry(i, header));
					continue;
				}

				for (var offset = 0; offset + UnlockedChallengeEntry.Size <= data.Length; offset += UnlockedChallengeEntry.Size) {
					result.Add(new UnlockedChallengeEntry(i, header, data, offset));
				}
			}

			return result;
		}

		public int GetBeatenBatChallengeCount() {
			var count = 0;
			for (var i = 0; i < batChallengeBeaten.Length; ++i) {
				if (batChallengeBeaten[i] != 0) {
					count++;
				}
			}

			return count;
		}

		public PhysicalChallengeInfo GetPhysicalChallengeInfo(PhysicalChallenges challenge) {
			var challengeIdx = (int)challenge;
			if (challengeIdx > batChallengeCurrent.Length || challengeIdx > batChallengeBest.Length || challengeIdx > batChallengeBeaten.Length) {
				return default; // Probably checking Catwoman challenges on a non-Catwoman save
			}

			PhysicalChallengeInfo info;
			info.currentValue = batChallengeCurrent[challengeIdx];
			info.bestValue = batChallengeBest[challengeIdx];
			info.beaten = batChallengeBeaten[challengeIdx] != 0;

			return info;
		}

		private uint day = 0;
		private uint month = 0;
		private uint year = 0;

		private string progression = string.Empty;
		private string riddles = string.Empty;

		private List<string> collectibles = [];
		private List<string> upgrades = [];

		private string worldName = string.Empty;
		private string roomName = string.Empty;
		private List<string> flagStrings = [];

		private List<string> radioFrequencies = [];

		private string lastUsedCharacter = string.Empty;
		// A save file holds three game objects one after the other (names from the game's own class list, see Docs/ARKHAM_CITY_SAVE_LAYOUT.md):
		//   Segment 1 = RPersistentOptions (options and profile data)
		//   Segment 2 = RPersistentShared (collectibles, upgrades, XP and stats shared by every story)
		//   Segment 3 = RPersistentData (the progress of one story: location, flags, objectives, radio, ...). It repeats once per story slot, so NG+ and DLC saves have 2 or 3 copies.
		public uint optionsVersion; // RPersistentOptions.Version, always 16
		public uint generalOptionsCount; // length of RPersistentOptions.GeneralOptions, always 12

		public uint difficulty; // 0 = Easy, 1 = Normal, 2 = Hard

		public uint subtitles; // 0 = off, 1 = on
		public uint brightness; // 0 to 100
		public uint sfxVolume; // 0 to 100
		public uint musicVolume; // 0 to 100
		public uint dialogueVolume; // 0 to 100

		public uint hints; // 0 = off, 1 = on

		public float combatDDA;

		public List<string> extraProfileStrings = [];

		public string currentChallengeCharacter = string.Empty; // RPersistentOptions.CurrentChallengeCharacter (e.g. NightWing)

		public uint sharedVersion; // RPersistentShared.Version, always 18
		public uint sharedDescriptionLength; // length of the (empty) RPersistentShared.Description string, always 0

		public List<string> levelsLoaded = [];

		public string lastRoomNameUserFacing = string.Empty;
		public string currentObjectiveTag = string.Empty;
		public string lastEquippedGadget = string.Empty;

		// Unknown Values
		public uint generalOption1; // GeneralOptions[1], meaning unknown
		public uint unknown5; // never read: declared but nothing in the parser fills it in, always 0
		public uint unknown6; // never read: declared but nothing in the parser fills it in, always 0
		public uint generalOption7; // GeneralOptions[7], meaning unknown
		public uint generalOption9; // GeneralOptions[9], meaning unknown

		public uint generalOption10; // the last two of the 12 GeneralOptions entries (100 and 1 in a completed save)
		public uint generalOption11;
		public uint[] player1Options = []; // RPersistentOptions.Player1Options, 9 entries, meaning unknown
		public uint[] player2Options = []; // RPersistentOptions.Player2Options, 9 entries, same layout as player 1

		public uint locationID; // RPersistentOptions.LocationID
		public uint ps3CacheUserNameLength; // length of the (empty) PS3CacheUserName string, always 0
		public uint ps3LeaderboardCacheCount; // length of the (empty) PS3LeaderboardCache array, always 0

		private List<uint> unlockedChallengeHeaders = []; // the 4 header bytes (Id, bNew, Type, Pad) of each unlockedChallenges entry
		public List<byte[]> unlockedChallenges = []; // RPersistentOptions.UnlockedChallenges: challenge map entries as raw bytes (19 bytes per sub entry)
		public byte[] challengeAndNewGamePlusBytes = []; // 8 ints: Challenge_Character, Challenge_Index, ArmouredBatmanPlayable, BeatenJoker, NewGamePlusEnabled, NewGamePlusStarted, SkippedWBIDPrompt, IvyStage2Reached
		public byte[] gameOverIndex = []; // RPersistentOptions.GameOverIndex, 19 values
		public uint achievementsDisabled; // RPersistentOptions.AchievementsDisabled
		public uint percentageCompleted; // RPersistentOptions.PercentageCompleted, the save percentage (100 when completed)
		public uint unknown15; // never read: declared but nothing in the parser fills it in, always 0
		public uint newBioUnlocked; // RPersistentOptions.NewBioUnlocked (a byte)
		public uint newTrophyUnlocked; // RPersistentOptions.NewTrophyUnlocked (a byte)
		public uint usingGamepad; // RPersistentOptions.UsingGamepad

		public uint[] ddaAndChallengeValues = []; // 10 ints: DDA_DeathsInRoom, DDA_QuickSavesInRoom, DLCChallenge_Character, DLCChallenge_CombatOrPredator, DLCChallenge_Index, DLC_JokerMessage, DLC_BatmanMessage, DLC_ArmouredBatmanMessage, CurrentChallengeMapPageIndex, CurrentChallengeMapPageItemIndex

		public uint[] challengeModeFlagsAndWbidValues = []; // 6 ints: CurrentChallengeMode, FreezeBackscreenUnlocked, StartedWithoutCW, StatsNew (one byte each, packed in the first int), Got_WBID_Bonus, WBIDPrivacyGUID1-4

		public uint gameplayStatsCount; // length of RPersistentShared.GameplayStats (1)
		public uint gameplayStatsFirstValue; // GameplayStats[0], a float stored as its raw bits
		
		public uint catwomanEpisodesNewCount;
		public byte[] catwomanEpisodesNew = []; // RPersistentShared.CatwomanEpisodes_New (5 bytes)


		public uint catwomanEpisodesUnlockedCount;
		public byte[] catwomanEpisodesUnlocked = []; // RPersistentShared.CatwomanEpisodes_Unlocked (5 bytes)

		public uint characterBiosNewCount;
		public byte[] characterBiosNew = []; // RPersistentShared.CharacterBios_New (32 bytes)

		public uint characterBiosSubIdCount;
		public byte[] characterBiosSubId = []; // RPersistentShared.CharacterBios_SubId (32 bytes)

		public uint characterBiosUnlockedCount;
		public byte[] characterBiosUnlocked = []; // RPersistentShared.CharacterBios_Unlocked (32 bytes)

		public uint characterViewerNewCount;
		public byte[] characterViewerNew = []; // RPersistentShared.CharacterViewer_New (91 bytes)

		public uint characterViewerUnlockedCount;
		public byte[] characterViewerUnlocked = []; // RPersistentShared.CharacterViewer_Unlocked (91 bytes)

		public uint galleryUnlocksNewCount;
		public byte[] galleryUnlocksNew = []; // RPersistentShared.GalleryUnlocks_New (81 bytes)

		public uint galleryUnlocksCount;
		public byte[] galleryUnlocks = []; // RPersistentShared.GalleryUnlocks (81 bytes)

		public uint upgradesNewCount;
		public byte[] upgradesNew = []; // RPersistentShared.Upgrades_New (82 bytes)

		public uint cityStoriesCount; // length of RPersistentShared.CityStories (63 ints, 4 bytes each)
		public byte[] cityStoriesFirstBytes = []; // first 63 bytes of CityStories (the parser reads it as bytes)

		public byte[] cityStoriesRestAndDlcStoryBytes = []; // the other 189 bytes of CityStories, then DLCStory_New (2) and DLCStory_Status (2), each with its own count

		public float[] percentStatsGame = []; // RPersistentShared.PercentStats_Game (51 floats, per-category completion %)

		public float[] percentStatsGamePlus = []; // RPersistentShared.PercentStats_GamePlus (51 floats, same for New Game+)

		public uint playerRangeBonus; // RPersistentShared.Player_RangeBonus, a float stored as its raw bits (-1.0 on a brand new file)
		public uint numUpgrades; // RPersistentShared.NumUpgrades (-1.0 as raw float bits on a brand new file)
		public uint unknown56; // never read: declared but nothing in the parser fills it in, always 0
		public uint unknown57; // never read: declared but nothing in the parser fills it in, always 0
		public uint unknown58; // never read: declared but nothing in the parser fills it in, always 0
		public uint saveCount; // RPersistentData.SaveCount, goes up by 1 every time the game saves
		public uint playerLocationX; // PlayerLocation, a float stored as its raw bits
		public uint playerLocationY;
		public uint playerLocationZ;
		public uint playerRotationPitch; // PlayerRotation (Pitch, Yaw, Roll as ints)
		public uint playerRotationYaw;
		public uint playerRotationRoll;
		public List<string> levelsLoadedNotVisible = []; // Second list of level names, empty early in the game (OW_B1, Steel_B1, ...)

		// ---- Segment 2: per-area collection data (area order: unknown) ----
		public byte[] riddlerDataRows = []; // 9 bytes, 0-31, looks like a per-area bit mask
		public uint[] riddlerDataAreasNew = []; // 9 entries
		public uint[] riddlerDataAreasLocked = []; // 9 entries
		public uint[] riddlerDataOverworldA = []; // 60 entries (5 blocks of 12), 0/1/2 in later saves
		public uint[] riddlerDataOverworldB = [];
		public uint[] riddlerDataOverworldC = [];
		public uint[] riddlerDataOverworldD = [];
		public uint[] riddlerDataOverworldE = [];
		public uint[] riddlerDataSteel = [];
		public uint[] riddlerDataMuseum = [];
		public uint[] riddlerDataUnderworld = [];
		public uint[] riddlerDataBatman = [];
		public uint[] pickupsCollectedPerArea = [];         // sums to pickupCount (minus Catwoman pickups)
		public uint[] catwomanPickupsCollectedPerArea = []; // sums to 35 in a fully collected Catwoman save
		public uint[] teethCollectedPerArea = [];           // unsure which slots they are but presumed to be the ones associated with the subway and sewers
		public uint[] characterTapesCollected = [];                  // 11 entries, grows with progress, meaning unknown
		public uint[] tapesCollected = [];                  // 9 entries, all 0 in every save seen so far
		public uint[] balloonsCollectedPerArea = [];        // only industrial and amusment
		public uint[] penguinsCollectedPerArea = [];        // only the Museum slot is used
		public uint[] camerasBrokenPerArea = [];            // sums to numCamerasBroken
		public uint[] riddlesSolvedPerArea = [];
		// ---- Segment 2: possibly experience / statistics (matches some of the format of the Rshared/persistentdata class in game)----
		public uint brokenHarleyHeadTally; // two members before BrokenGrundyHeadTally, 12 in later saves
		public uint brokenDemonSealTally; // RPersistentShared.BrokenDemonSealTally
		public uint brokenGrundyHeadTally;
		public uint pickupCount; // Riddler pickups collected (247 base game, 282 with the 35 Catwoman pickups)
		public uint pickupRevealsLeft;
		public uint interrogatesLeft;
		public uint numCamerasBroken;
		public uint interrogatesPerformed;
		public uint interrogatesWithTutorialPerformed;
		// Physical challenges. 46 slots: slot 0 always holds the value 0, 1-40 are the base game challenges, 41-45 are the Catwoman DLC challenges.
		public float[] batChallengeCurrent = []; // latest attempt / running value
		public float[] batChallengeBest = [];    // best value (distance, count, ...); stays 0 for challenges that are simply booleans.
		public uint[] batChallengeBeaten = [];   // 1 once the challenge is beaten, 0 otherwise

		public float xp;
		public float xpForPrevUpgrade;
		public float xpForNextUpgrade;
		public float xpLevel;
		public uint unlockablesToSpend; // RPersistentShared.UnlockablesToSpend
		public uint upgradesBought;
		public uint cwUpgradesBought;
		public uint playerLevel;
		public uint showLevelUpFlag; // 1 in every save seen so far
		public uint riddlerGridEnabled; // 1 in every save seen so far

		public List<string> seekFreePackagesToLoad = []; // RPersistentData.SeekFreePackagesToLoad, the streamed weapon packages (StreamedWeapon_CombatRifle, ...)

		public string nextLevel = ""; // Empty early in the game, a level name later (e.g. Steel_B1)
		public List<string> streamingLevels = []; // RPersistentData.StreamingLevels
		public List<string> streamingLevelsLODs = []; // RPersistentData.StreamingLevelsLODs
		public byte[] saveGameInfoBytes = []; // 10 bytes: SaveGameChapter (int), SaveGameIndex (int), IsSaveGameStartPoint (byte), StorySynopsisState (byte)
		public byte[] detectiveModeJammedAndRaceWinsBytes = []; // 2 bytes: DetectiveModeJammed, ARTraining_RaceWins
		public List<string> objectivesIncomplete = []; // Active objectives, empty until the first objective is active (e.g. Frontend.Objectives.CH2_Sub_2_Trail1)
		public uint unknown93; // never read: declared but nothing in the parser fills it in, always 0
		public List<string> objectivesMapObj = [];
		public string sideObjective = string.Empty; // RPersistentData.SideObjective
		public uint playerHealth; // RPersistentData.PlayerHealth
		public float totalTimePlayed; // RPersistentData.TotalTimePlayed in seconds (float)
		public uint numTimesEscapeHelpDisplayed; // help prompt counter
		public uint numTimesGrateHelpDisplayed; // help prompt counter
		public uint numTimesGroundTakedownHelpDisplayed; // help prompt counter
		public uint forensicsFilterTally; // RPersistentData.ForensicsFilterTally (-1 when unused)
		public string lastScannedLocMap = string.Empty; // RPersistentData.LastScannedLocMap
		public byte[] lastScannedLocToHelpPromptBytes = []; // 85 bytes: LastScannedLoc (3 floats), LastAmbientSoundCue, LastRoomMixBin (both empty strings), BruceWayneLegChainsBroken, NumJewelleryFound, StoryPercentage, ButtonBashDDA, ShowRiddlerFlag, ShowBioFlag, then the HelpPromptCount_* ints Strike to GlideOffWall
		public uint unknown104; // never read: declared but nothing in the parser fills it in, always 0
		public uint unknown105; // never read: declared but nothing in the parser fills it in, always 0
		public uint unknown106; // never read: declared but nothing in the parser fills it in, always 0
		public List<string> objectivesNewMapObj = []; // RPersistentData.ObjectivesNewMapObj
		public byte[] upgradesIndexToLastDoorRotationBytes = []; // 21 bytes: UpgradesIndex (int), ChallengeUnlockIndex (byte), LastDoorData (3 floats), LastDoorRotation (int)
		public string lastDoorRoom = string.Empty; // RPersistentData.LastDoorRoom
		public byte[] sixaxisHelpPromptBytes = []; // 3 ints: HelpPromptCount_SixaxisGlide, _SixaxisBatarang, _SixaxisTeeth
		public uint interrogationIndexesCount; // length of RPersistentData.InterrogationIndexes (20)
		public byte[] interrogationIndexesBytes1 = []; // the first 5 of the InterrogationIndexes ints, as raw bytes
		public uint interrogationIndexesValue5; // 6th InterrogationIndexes entry (the parser reads the 20 ints in pieces)
		public byte[] interrogationIndexesBytes2 = []; // the remaining 14 InterrogationIndexes ints, as raw bytes
		public uint unknown115; // never read: declared but nothing in the parser fills it in, always 0
		public byte[] radioStationCurrentSequences = []; // RadioStationCurrentSequences, one byte per station
		public uint unknown117; // never read: declared but nothing in the parser fills it in, always 0
		public byte[] radioStationBitFields = []; // RadioStationBitFields, one byte per station
		public uint[] radioStationTransmissionStrengths = []; // RadioStationTransmissionStrengths
		public float[] radioStationFrequenciesX = []; // RadioStationFrequenciesX, read as floats
		public float[] radioStationFrequenciesY = []; // RadioStationFrequenciesY, read as floats
		public List<string> radioStationDetailsTransmitter = []; // FM, Terrestrial, Shortwave, Microwave
		public List<string> radioStationDetailsEncryptionType = []; // None, PGP, RSA
		public List<string> radioStationDetailsEncryptionStrength = []; // Medium, High, or empty
		public uint objectiveTrackerActive; // RPersistentData.bObjectiveTrackerActive (a byte)
		public float objectiveLocationX; // vObjectiveLocation, 3 floats
		public float objectiveLocationY;
		public float objectiveLocationZ;
		public List<string> radioStationAudioStateBaseParent = []; // RadioStationAudioStateBaseParent
		public List<string> radioStationAudioStateBase = []; // RadioStationAudioStateBase (GothamFM, Police, TYGER, ...)
		public List<string> radioStationAudioStateCurrentSequenceParent = []; // same as the base parent list with _Sequences appended
		public List<string> radioStationAudioStateCurrentSequence = []; // e.g. GothamFM_01, Tyger_Chatter
		public List<string> radioStationOneShotOverride = []; // RadioStationOneShotOverride, mostly empty
		public List<string> progressCharacterLocation = []; // ProgressCharacterLocation, mostly "Unknown"
		public uint[] progressCharacterStatus = []; // ProgressCharacter* lists (12 entries each, one per character in the progress screen)
		public uint[] progressCharacterSynopsisTextId = [];
		public uint[] progressCharacterProgressTextId = [];
		public uint[] progressCharacterPercentage = [];
		public uint[] progressCharacterIdentityUnknown = [];
		public uint[] progressCharacterLocked = [];
		public uint unknown141; // never read: declared but nothing in the parser fills it in, always 0
		public uint unknown142; // never read: declared but nothing in the parser fills it in, always 0
		public byte[] unknownBytes143 = []; // Everything between progressCharacterLocked and facePoisonLevel. Its length varies (85 to 132 bytes), see ParseTail
		public List<string> unknownStrings143 = []; // Strings found inside unknownBytes143 (SS_* side story flags, OW_* main mission names, ...)
		public float facePoisonLevel; // RPersistentData.FacePoisonLevel
		public int zsaszRingingPhoneIndex; // -1 in most saves, but 14, 15 or 0 in some early game saves
		public uint zsaszNumRacesUnlocked; // Zsasz_NumRacesUnlocked
		public uint zsaszRaceCompletedCount; // length of Zsasz_RaceCompleted (8)
		public byte[] zsaszRaceCompletedAndFlagBytes = []; // 10 bytes: Zsasz_RaceCompleted (8 bytes), Zsasz_DoneRace0Taunt, Zsasz_NewRingingPhone
		public uint bullyEncountersActiveCount; // length of BullyEncounters_Active (15)
		public byte[] bullyEncountersActive = []; // BullyEncounters_Active, one byte per encounter
		public uint bullyEncountersCompletedCount; // length of BullyEncounters_Completed (15)
		public byte[] bullyEncountersCompleted = []; // BullyEncounters_Completed, one byte per encounter
		public List<string> evidenceTrailsName = []; // 159A-D are four lists with the same length (0, 1 or 2 so far)
		public List<string> evidenceTrailsMap = [];
		public int[] evidenceTrailsX = [];
		public int[] evidenceTrailsY = [];
		public byte[] dynamicIconsStartBytes = []; // 17 bytes, always 0 so far
		public uint[] unknownUints160 = []; // 9 values, see the comment where they are read
		public float[] musicNames = []; // Music_Names (3 ints, hashed names; the parser reads them as floats)
		public float[] musicStates = []; // Music_States (3 ints; the parser reads them as floats)
		public int ballisticArmour; // RPersistentData.BallisticArmour (-1 early in the game, 100 later)
		public int meleeArmour; // RPersistentData.MeleeArmour (-1 early in the game, 100 later)
		public uint unknown166; // never read: declared but nothing in the parser fills it in, always 0
		public byte zsaszDoneRace1Intro; // Zsasz_DoneRace1Intro (a byte)
		public float[] musicParamNames = []; // Music_ParamNames (ints; the parser reads them as floats)
		public float[] musicParamValues = []; // Music_ParamValues (floats)

		// The fixed size (830 byte) block that ends every copy of segment 3. musicParamNames/169 used to be followed by a
		// byte array here, but the block does not depend on their length. Layout: 89 bytes, six lists of 16 ints, 333 bytes.
		public byte[] footerHeader = []; // 89 bytes: CurrentChapter, CurrentSubChapter, CurrentSideChapter[26] and CurrentSideSubChapter[26] interleaved, then a few help prompt and Bully flags
		public int[][] footerIntLists = []; // informantPriorities__OW_A/C/E and informantMaintainPriority__OW_A/C/E (16 ints each)
		public byte[] footerTail = []; // 333 bytes: lastChapterSeenByInformantManager through TutInfo and the final members of RPersistentData

		// New Game+ and New Game Minus saves (and some others) contain more than one copy of segment 3, one after the other.
		// Each copy is parsed with the same code, so this holds the second copy (which in turn holds the third).
		public List<ArkhamCitySave> additionalSegment3s = [];

		private void ParseSave() {
			var reader = new BinaryReader(new MemoryStream(rawData));
			parseReader = reader;

			// ---------- Segment 1: RPersistentOptions ---------- //

			optionsVersion = ParserUtils.ReadUint32_BE(reader);
			if (optionsVersion != 16) {
				throw new ArgumentException("The loaded file was not an Arkham City save, expected " + 16 + " but found " + optionsVersion);
			}

			generalOptionsCount = ParserUtils.ReadUint32_BE(reader);
			if (generalOptionsCount != 12) {
				throw new ArgumentException("The loaded file was not an Arkham City save, expected " + 12 + " but found " + generalOptionsCount);
			}

			difficulty = ParserUtils.ReadUint32_BE(reader);
			generalOption1 = ParserUtils.ReadUint32_BE(reader);
			subtitles = ParserUtils.ReadUint32_BE(reader);
			brightness = ParserUtils.ReadUint32_BE(reader);
			sfxVolume = ParserUtils.ReadUint32_BE(reader);
			dialogueVolume = ParserUtils.ReadUint32_BE(reader);
			musicVolume = ParserUtils.ReadUint32_BE(reader);

			generalOption7 = ParserUtils.ReadUint32_BE(reader); // Options?
			hints = ParserUtils.ReadUint32_BE(reader); // Subtitles? Inverted look?
			generalOption9 = ParserUtils.ReadUint32_BE(reader); // Another slider?

			generalOption10 = ParserUtils.ReadUint32_BE(reader);
			generalOption11 = ParserUtils.ReadUint32_BE(reader);
			player1Options = ParserUtils.ReadUint32Array_BE(reader); // count (9) then the values
			player2Options = ParserUtils.ReadUint32Array_BE(reader);

			day = ParserUtils.ReadUint32_BE(reader);
			month = ParserUtils.ReadUint32_BE(reader);
			year = ParserUtils.ReadUint32_BE(reader);

			locationID = ParserUtils.ReadUint32_BE(reader); // 0 on fresh file, 5 after starting

			// Most likely just padding
			ps3CacheUserNameLength = ParserUtils.ReadUint32_BE(reader);
			ps3LeaderboardCacheCount = ParserUtils.ReadUint32_BE(reader);

			var structCount = ParserUtils.ReadUint32_BE(reader);
			unlockedChallenges = new List<byte[]>();
			unlockedChallengeHeaders = new List<uint>();
			for (var i = 0; i < structCount; ++i) {
				unlockedChallenges.Add(ParseUnlockedChallenge(reader, out var header)); // challenge map entries
				unlockedChallengeHeaders.Add(header);
			}

			challengeAndNewGamePlusBytes = reader.ReadBytes(32); // Exit block

			var byteArraySize = ParserUtils.ReadUint32_BE(reader);
			gameOverIndex = reader.ReadBytes((int)byteArraySize);

			achievementsDisabled = ParserUtils.ReadUint32_BE(reader); // Probably just padding
			percentageCompleted = ParserUtils.ReadUint32_BE(reader);

			extraProfileStrings = ParserUtils.ReadStringArray(reader);
			progression = extraProfileStrings[0];
			riddles = extraProfileStrings[1];

			newBioUnlocked = reader.ReadByte(); // Map grid?
			newTrophyUnlocked = reader.ReadByte();

			usingGamepad = ParserUtils.ReadUint32_BE(reader); // Padding?

			combatDDA = ParserUtils.ReadFloat_BE(reader); // RPersistentOptions.CombatDDA (2.0 in a completed save)

			// Possibly challenge map related, 2 and 4 added after doing a DLC combat matp
			ddaAndChallengeValues = new uint[10];
			for (var i = 0; i < 10; ++i) {
				ddaAndChallengeValues[i] = ParserUtils.ReadUint32_BE(reader);
			}
			
			currentChallengeCharacter = ParserUtils.ReadUE3String(reader); // Character, or something

			challengeModeFlagsAndWbidValues = new uint[6];
			for (var i = 0; i < 6; ++i) {
				challengeModeFlagsAndWbidValues[i] = ParserUtils.ReadUint32_BE(reader); // Some flags, maybe some more padding. 257 added after starting story
			}

			// ------------------------------- //
			// ---------- Segment 2 ---------- //
			// RPersistentShared: collectibles, upgrades, riddler data, tallies, challenges and XP shared by every story
			// ------------------------------- //

			sharedVersion = ParserUtils.ReadUint32_BE(reader);
			sharedDescriptionLength = ParserUtils.ReadUint32_BE(reader);

			collectibles = ParserUtils.ReadStringArray(reader);
			upgrades = ParserUtils.ReadStringArray(reader);

			// Probably just padding/end of string arrays marker
			gameplayStatsCount = ParserUtils.ReadUint32_BE(reader); // 1
			gameplayStatsFirstValue = ParserUtils.ReadUint32_BE(reader); // 0

			catwomanEpisodesNewCount = ParserUtils.ReadUint32_BE(reader); // 5
			catwomanEpisodesNew = reader.ReadBytes((int)catwomanEpisodesNewCount); // Byte flags? 1 added after starting story

			catwomanEpisodesUnlockedCount = ParserUtils.ReadUint32_BE(reader); // 5
			catwomanEpisodesUnlocked = reader.ReadBytes((int)catwomanEpisodesUnlockedCount); // Byte flags? 1 added after starting story

			characterBiosNewCount = ParserUtils.ReadUint32_BE(reader); // 0x20 (32)
			characterBiosNew = reader.ReadBytes((int)characterBiosNewCount); // Byte flags?

			characterBiosSubIdCount = ParserUtils.ReadUint32_BE(reader); // 0x20 (32)
			characterBiosSubId = reader.ReadBytes((int)characterBiosSubIdCount); // Byte flags?

			characterBiosUnlockedCount = ParserUtils.ReadUint32_BE(reader); // 0x20 (32)
			characterBiosUnlocked = reader.ReadBytes((int)characterBiosUnlockedCount); // Byte flags?

			characterViewerNewCount = ParserUtils.ReadUint32_BE(reader); // 0x5B (91)
			characterViewerNew = reader.ReadBytes((int)characterViewerNewCount); // Byte flags?

			characterViewerUnlockedCount = ParserUtils.ReadUint32_BE(reader); // 0x5B (91)
			characterViewerUnlocked = reader.ReadBytes((int)characterViewerUnlockedCount); // Byte flags?

			galleryUnlocksNewCount = ParserUtils.ReadUint32_BE(reader); // 0x51 (81)
			galleryUnlocksNew = reader.ReadBytes((int)galleryUnlocksNewCount); // Byte flags?

			galleryUnlocksCount = ParserUtils.ReadUint32_BE(reader); // 0x51 (81)
			galleryUnlocks = reader.ReadBytes((int)galleryUnlocksCount); // Byte flags?

			upgradesNewCount = ParserUtils.ReadUint32_BE(reader); // 0x52 (82)
			upgradesNew = reader.ReadBytes((int)upgradesNewCount); // Byte flags?

			cityStoriesCount = ParserUtils.ReadUint32_BE(reader); // 0x3F (63)
			cityStoriesFirstBytes = reader.ReadBytes((int)cityStoriesCount); // Byte flags?

			cityStoriesRestAndDlcStoryBytes = reader.ReadBytes(201); // Unclear, it's not padding or bit flags because there's 0s, 1s, and 2s

			var numFloats1 = ParserUtils.ReadUint32_BE(reader); // 0x33 (51)
			percentStatsGame = new float[numFloats1];
			for (var i = 0; i < numFloats1; ++i) {
				percentStatsGame[i] = ParserUtils.ReadFloat_BE(reader); // Some of these are definitely riddle count/progression related
			}

			var numFloats2 = ParserUtils.ReadUint32_BE(reader); // 0x33 (51)
			percentStatsGamePlus = new float[numFloats2];
			for (var i = 0; i < numFloats2; ++i) {
				percentStatsGamePlus[i] = ParserUtils.ReadFloat_BE(reader);
			}

			// These are both 3212836864 on a brand new file, maybe an EOF marker or something?
			playerRangeBonus = ParserUtils.ReadUint32_BE(reader); // Probably padding
			numUpgrades = ParserUtils.ReadUint32_BE(reader); // Probably padding

			if (playerRangeBonus == 3212836864 && numUpgrades == 3212836864) {
				// EOF? Not safe to keep parsing
				return;
			}

			riddlerDataRows = ParserUtils.ReadByteArray(reader);
			riddlerDataAreasNew = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataAreasLocked = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataOverworldA = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataOverworldB = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataOverworldC = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataOverworldD = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataOverworldE = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataSteel = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataMuseum = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataUnderworld = ParserUtils.ReadUint32Array_BE(reader);
			riddlerDataBatman = ParserUtils.ReadUint32Array_BE(reader);
			pickupsCollectedPerArea = ParserUtils.ReadUint32Array_BE(reader);
			catwomanPickupsCollectedPerArea = ParserUtils.ReadUint32Array_BE(reader);
			teethCollectedPerArea = ParserUtils.ReadUint32Array_BE(reader);
			characterTapesCollected = ParserUtils.ReadUint32Array_BE(reader);
			tapesCollected = ParserUtils.ReadUint32Array_BE(reader);
			balloonsCollectedPerArea = ParserUtils.ReadUint32Array_BE(reader);
			penguinsCollectedPerArea = ParserUtils.ReadUint32Array_BE(reader);
			camerasBrokenPerArea = ParserUtils.ReadUint32Array_BE(reader);
			riddlesSolvedPerArea = ParserUtils.ReadUint32Array_BE(reader);

			brokenHarleyHeadTally = ParserUtils.ReadUint32_BE(reader);
			brokenDemonSealTally = ParserUtils.ReadUint32_BE(reader);
			brokenGrundyHeadTally = ParserUtils.ReadUint32_BE(reader);
			pickupCount = ParserUtils.ReadUint32_BE(reader);
			pickupRevealsLeft = ParserUtils.ReadUint32_BE(reader);
			interrogatesLeft = ParserUtils.ReadUint32_BE(reader);
			numCamerasBroken = ParserUtils.ReadUint32_BE(reader);
			interrogatesPerformed = ParserUtils.ReadUint32_BE(reader);
			interrogatesWithTutorialPerformed = ParserUtils.ReadUint32_BE(reader);

			batChallengeCurrent = ParserUtils.ReadFloatArray_BE(reader); // 46 entries
			batChallengeBest = ParserUtils.ReadFloatArray_BE(reader); // 46 entries
			batChallengeBeaten = ParserUtils.ReadUint32Array_BE(reader); // 46 entries, 4-byte integers (0 or 1), NOT floats

			xp = ParserUtils.ReadFloat_BE(reader);
			xpForPrevUpgrade = ParserUtils.ReadFloat_BE(reader);
			xpForNextUpgrade = ParserUtils.ReadFloat_BE(reader);
			xpLevel = ParserUtils.ReadFloat_BE(reader);

			unlockablesToSpend = ParserUtils.ReadUint32_BE(reader);
			upgradesBought = ParserUtils.ReadUint32_BE(reader);
			cwUpgradesBought = ParserUtils.ReadUint32_BE(reader);
			playerLevel = ParserUtils.ReadUint32_BE(reader);
			showLevelUpFlag = ParserUtils.ReadUint32_BE(reader);
			riddlerGridEnabled = ParserUtils.ReadUint32_BE(reader);

			var bytesRemaining = reader.BaseStream.Length - reader.BaseStream.Position;
			if (bytesRemaining == 0) {
				return; // This file has no section 3
			}

			ParseSegment3(reader);
		}

		private void ParseSegment3(BinaryReader reader) {
			// ------------------------------- //
			// ---------- Segment 3 ---------- //
			// RPersistentData: the progress of one story (this is the part that repeats in NG+ and DLC saves)
			// ------------------------------- //

			var segment3Header = ParserUtils.ReadUint32_BE(reader);
			if (segment3Header != 0x81) {
				throw new ArgumentException("The file was parsed incorrectly, expected " + 0x81 + " at section 3 start, got " + segment3Header);
			}

			saveCount = ParserUtils.ReadUint32_BE(reader);
			playerLocationX = ParserUtils.ReadUint32_BE(reader);
			playerLocationY = ParserUtils.ReadUint32_BE(reader);
			playerLocationZ = ParserUtils.ReadUint32_BE(reader);
			playerRotationPitch = ParserUtils.ReadUint32_BE(reader);
			playerRotationYaw = ParserUtils.ReadUint32_BE(reader);
			playerRotationRoll = ParserUtils.ReadUint32_BE(reader); // This one's probably just padding

			levelsLoaded = ParserUtils.ReadStringArray(reader); // Includes world name/room name, which chapters/LODs should be loaded, etc

			// This used to be read as a uint32 "padding" value. It is the count of a string array, and the
			// count is 0 in early saves, which is why it looked like padding.
			levelsLoadedNotVisible = ParserUtils.ReadStringArray(reader);
			seekFreePackagesToLoad = ParserUtils.ReadStringArray(reader); // e.g. StreamedWeapon_CombatRifle, StreamedWeapon_CombatBat

			worldName = ParserUtils.ReadUE3String(reader);
			roomName = ParserUtils.ReadUE3String(reader);

			// Same as above: the 0 was the length of an empty string
			nextLevel = ParserUtils.ReadUE3String(reader);

			streamingLevels = ParserUtils.ReadStringArray(reader); // OW flags?
			streamingLevelsLODs = ParserUtils.ReadStringArray(reader);

			flagStrings = ParserUtils.ReadStringArray(reader); // VERY large array, there are thousands of these

			saveGameInfoBytes = reader.ReadBytes(10); // Not entirely sure what to make of this

			lastRoomNameUserFacing = ParserUtils.ReadUE3String(reader);

			detectiveModeJammedAndRaceWinsBytes = reader.ReadBytes(2); // Padding?

			currentObjectiveTag = ParserUtils.ReadUE3String(reader);

			// Same as above: the 0 was the count of an empty string array
			objectivesIncomplete = ParserUtils.ReadStringArray(reader);
			objectivesMapObj = ParserUtils.ReadStringArray(reader); // Something objective related?
			sideObjective = ParserUtils.ReadUE3String(reader); // Something side mission related?

			playerHealth = ParserUtils.ReadUint32_BE(reader); // 64
			totalTimePlayed = ParserUtils.ReadFloat_BE(reader); // 2032.43981933594
			numTimesEscapeHelpDisplayed = ParserUtils.ReadUint32_BE(reader); // 2
			numTimesGrateHelpDisplayed = ParserUtils.ReadUint32_BE(reader); // Padding? 0
			numTimesGroundTakedownHelpDisplayed = ParserUtils.ReadUint32_BE(reader); // 4
			forensicsFilterTally = ParserUtils.ReadUint32_BE(reader); // uint32 max

			lastEquippedGadget = ParserUtils.ReadUE3String(reader);
			lastScannedLocMap = ParserUtils.ReadUE3String(reader); // Last world, maybe?

			lastScannedLocToHelpPromptBytes = reader.ReadBytes(85); // Not sure how to read these, there's a stray byte in here somewhere

			objectivesNewMapObj = ParserUtils.ReadStringArray(reader); // Objective keys?
			upgradesIndexToLastDoorRotationBytes = reader.ReadBytes(21); // Not sure how to read these, there's a stray byte somewhere in here
			lastDoorRoom = ParserUtils.ReadUE3String(reader); // Last room name?
			sixaxisHelpPromptBytes = reader.ReadBytes(12); // Padding?
			interrogationIndexesCount = ParserUtils.ReadUint32_BE(reader); // 14
			interrogationIndexesBytes1 = reader.ReadBytes(20); // Padding?
			interrogationIndexesValue5 = ParserUtils.ReadUint32_BE(reader); // 0 on TestSave0, 5 on TestSave1 
			interrogationIndexesBytes2 = reader.ReadBytes(56); // Padding?
			radioFrequencies = ParserUtils.ReadStringArray(reader);

			var numFlags115 = ParserUtils.ReadUint32_BE(reader); // 5 on TestSave0, 12 on TestSave1
			radioStationCurrentSequences = reader.ReadBytes((int)numFlags115);

			var numFlags117 = ParserUtils.ReadUint32_BE(reader); // 5 on TestSave0, 12 on TestSave1
			radioStationBitFields = reader.ReadBytes((int)numFlags117);

			var numInts119 = ParserUtils.ReadUint32_BE(reader); // 5 on TestSave0, 12 on TestSave1
			radioStationTransmissionStrengths = new uint[numInts119];
			for (int i = 0; i < numInts119; ++i) {
				radioStationTransmissionStrengths[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numFloats120 = ParserUtils.ReadUint32_BE(reader); // 5 on TestSave0, 12 on TestSave1
			radioStationFrequenciesX = new float[numFloats120];
			for (int i = 0; i < numFloats120; ++i) {
				radioStationFrequenciesX[i] = ParserUtils.ReadFloat_BE(reader);
			}

			var numFloats121 = ParserUtils.ReadUint32_BE(reader); // 5 on TestSave0, 12 on TestSave1
			radioStationFrequenciesY = new float[numFloats121];
			for (int i = 0; i < numFloats121; ++i) {
				radioStationFrequenciesY[i] = ParserUtils.ReadFloat_BE(reader);
			}

			// These all have something to do with the radio frequencies but no idea what they mean
			radioStationDetailsTransmitter = ParserUtils.ReadStringArray(reader); // FM, Terrestrial, Shortwave, Microwave
			radioStationDetailsEncryptionType = ParserUtils.ReadStringArray(reader); // None, PGP, RSA
			radioStationDetailsEncryptionStrength = ParserUtils.ReadStringArray(reader); // Medium, High?

			objectiveTrackerActive = reader.ReadByte(); // Seems to be a single padding byte

			objectiveLocationX = ParserUtils.ReadFloat_BE(reader);
			objectiveLocationY = ParserUtils.ReadFloat_BE(reader);
			objectiveLocationZ = ParserUtils.ReadFloat_BE(reader);

			lastUsedCharacter = ParserUtils.ReadUE3String(reader);

			radioStationAudioStateBaseParent = ParserUtils.ReadStringArray(reader); // Something else radio station related
			radioStationAudioStateBase = ParserUtils.ReadStringArray(reader); // Something else radio station related
			radioStationAudioStateCurrentSequenceParent = ParserUtils.ReadStringArray(reader); // Same entries as the previous one but with _Sequences appended
			radioStationAudioStateCurrentSequence = ParserUtils.ReadStringArray(reader); // Specific frequencies? GothamFM_01, Tyger_Chatter, etc
			radioStationOneShotOverride = ParserUtils.ReadStringArray(reader); // Specific radio dialogue? Play_GothamFM_VickiVale03
			progressCharacterLocation = ParserUtils.ReadStringArray(reader); // Lots of "Unknown"

			var numInts135 = ParserUtils.ReadUint32_BE(reader); // 12
			progressCharacterStatus = new uint[numInts135];
			for (int i = 0; i < numInts135; ++i) {
				progressCharacterStatus[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numInts136 = ParserUtils.ReadUint32_BE(reader); // 12
			progressCharacterSynopsisTextId = new uint[numInts136];
			for (int i = 0; i < numInts136; ++i) {
				progressCharacterSynopsisTextId[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numInts137 = ParserUtils.ReadUint32_BE(reader); // 12
			progressCharacterProgressTextId = new uint[numInts137];
			for (int i = 0; i < numInts137; ++i) {
				progressCharacterProgressTextId[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numInts138 = ParserUtils.ReadUint32_BE(reader); // 12
			progressCharacterPercentage = new uint[numInts138];
			for (int i = 0; i < numInts138; ++i) {
				progressCharacterPercentage[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numInts139 = ParserUtils.ReadUint32_BE(reader); // 12
			progressCharacterIdentityUnknown = new uint[numInts139];
			for (int i = 0; i < numInts139; ++i) {
				progressCharacterIdentityUnknown[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numInts140 = ParserUtils.ReadUint32_BE(reader); // 12
			progressCharacterLocked = new uint[numInts140];
			for (int i = 0; i < numInts140; ++i) {
				progressCharacterLocked[i] = ParserUtils.ReadUint32_BE(reader);
			}

			ParseTail(reader);
		}

		// Everything after the six 12 entry int arrays. The part between progressCharacterLocked and facePoisonLevel has no
		// fixed size: it holds optional strings (side story flags, objectives and area names) and a few small
		// counters. Its end is found by looking ahead for the two 15 entry flag arrays (bullyEncountersActiveCount and
		// bullyEncountersCompletedCount), which every save so far has at a fixed distance after facePoisonLevel.
		private void ParseTail(BinaryReader reader) {
			var start = reader.BaseStream.Position;
			var rest = reader.ReadBytes((int)(reader.BaseStream.Length - start));

			var end = FindTailRegionEnd(rest);
			if (end < 0) {
				reader.BaseStream.Position = start;
				throw new Exception("Could not find the end of the variable block after progressCharacterLocked");
			}

			unknownBytes143 = new byte[end];
			Array.Copy(rest, unknownBytes143, end);
			unknownStrings143 = FindStrings(unknownBytes143, 25);
			reader.BaseStream.Position = start + end;

			facePoisonLevel = ParserUtils.ReadFloat_BE(reader); // 0.6 on TestSave0, 0.5 on TestSave1
			zsaszRingingPhoneIndex = ParserUtils.ReadInt32_BE(reader);
			zsaszNumRacesUnlocked = ParserUtils.ReadUint32_BE(reader); // 4 on TestSave0, 8 on TestSave1
			zsaszRaceCompletedCount = ParserUtils.ReadUint32_BE(reader); // 8

			zsaszRaceCompletedAndFlagBytes = reader.ReadBytes(10);

			bullyEncountersActiveCount = ParserUtils.ReadUint32_BE(reader); // 15
			bullyEncountersActive = reader.ReadBytes((int)bullyEncountersActiveCount);

			bullyEncountersCompletedCount = ParserUtils.ReadUint32_BE(reader); // 15
			bullyEncountersCompleted = reader.ReadBytes((int)bullyEncountersCompletedCount);

			// Four lists of the same length: two string lists (always assassinBlood / Museum so far) and two int lists
			evidenceTrailsName = ParserUtils.ReadStringArray(reader);
			evidenceTrailsMap = ParserUtils.ReadStringArray(reader);
			evidenceTrailsX = ReadIntList(reader);
			evidenceTrailsY = ReadIntList(reader);

			dynamicIconsStartBytes = reader.ReadBytes(17); // 0

			// Always nine 4 byte values. These used to be read as a float array (count 3) followed by an
			// int array (count 4), but the first value is not a count: it is 1 in an early game save
			// (Courthouse) and 3 in later ones, and the fifth is 0 early and 4 later. Reading them as
			// arrays made the parser run off the end of the file on early game saves.
			//   TestSave0:  3, 1106649460 (float 30.77), 11, 11, 4, 3, 0, 0, 8
			//   Courthouse: 1, 1091856018 (float 9.28),  11,  9, 0, 0, 0, 0, 4294967295 (-1)
			//   TestSave1:  3, 0, 0, 0, 4, 4, 3, 0, 650
			unknownUints160 = new uint[9];
			for (var i = 0; i < unknownUints160.Length; ++i) {
				unknownUints160[i] = ParserUtils.ReadUint32_BE(reader);
			}

			var numFloats162 = ParserUtils.ReadUint32_BE(reader); // 3
			musicNames = new float[numFloats162];
			for (int i = 0; i < numFloats162; i++) {
				musicNames[i] = ParserUtils.ReadFloat_BE(reader);
			}

			var numFloats163 = ParserUtils.ReadUint32_BE(reader); // 3
			musicStates = new float[numFloats163];
			for (int i = 0; i < numFloats163; i++) {
				musicStates[i] = ParserUtils.ReadFloat_BE(reader);
			}

			ballisticArmour = ParserUtils.ReadInt32_BE(reader); // -1 on TestSave0, 100 on TestSave1
			meleeArmour = ParserUtils.ReadInt32_BE(reader); // -1 on TestSave0, 100 on TestSave1

			zsaszDoneRace1Intro = reader.ReadByte(); // End of section? 1
			if (zsaszDoneRace1Intro == 255) {
				return; // TODO - Can't parse beyond this in some files
			}

			var numFloats168 = ParserUtils.ReadUint32_BE(reader); // 4 on TestSave0, 8 on TestSave1
			musicParamNames = new float[numFloats168];
			for (int i = 0; i < numFloats168; i++) {
				musicParamNames[i] = ParserUtils.ReadFloat_BE(reader);
			}

			var unknownCount169 = ParserUtils.ReadUint32_BE(reader); // 4 on TestSave0, 8 on TestSave1
			musicParamValues = new float[unknownCount169];
			for (int i = 0; i < unknownCount169; i++) {
				musicParamValues[i] = ParserUtils.ReadFloat_BE(reader);
			}

			footerHeader = reader.ReadBytes(89);
			footerIntLists = new int[6][];
			for (var i = 0; i < footerIntLists.Length; ++i) {
				footerIntLists[i] = ReadIntList(reader);
			}
			footerTail = reader.ReadBytes(333);

			if (reader.BaseStream.Position < reader.BaseStream.Length) {
				// Another copy of segment 3 follows
				var extra = new ArkhamCitySave(rawData, reader.BaseStream.Position);
				additionalSegment3s.Add(extra);
			}
		}

		/// <summary>The 830 byte block that ends this copy of segment 3, as it is stored in the save (header, six counted int lists, tail).</summary>
		public byte[] GetFooterBytes() {
			var bytes = new List<byte>(830);
			bytes.AddRange(footerHeader);
			foreach (var list in footerIntLists) {
				bytes.AddRange(ToBigEndian((uint)list.Length));
				foreach (var value in list) {
					bytes.AddRange(ToBigEndian((uint)value));
				}
			}

			bytes.AddRange(footerTail);
			return bytes.ToArray();
		}

		private static byte[] ToBigEndian(uint value) {
			return new byte[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value };
		}

		private static int[] ReadIntList(BinaryReader reader) {
			var count = ParserUtils.ReadUint32_BE(reader);
			if ((long)count * 4 > reader.BaseStream.Length - reader.BaseStream.Position) {
				throw new Exception("Tried to parse an int array of length " + count.ToString() + " when there were not enough bytes remaining in the file");
			}
			var result = new int[count];
			for (var i = 0; i < count; ++i) {
				result[i] = ParserUtils.ReadInt32_BE(reader);
			}
			return result;
		}

		// Looks for "15, 15 bytes, 15, 15 bytes" (bullyEncountersActiveCount and bullyEncountersCompletedCount) and returns the offset where
		// facePoisonLevel starts, which is 26 bytes before it. Returns -1 if it is not there.
		private static int FindTailRegionEnd(byte[] data) {
			for (var i = 60; i + 38 <= data.Length; ++i) {
				if (IsUint32(data, i, 15) && IsUint32(data, i + 19, 15)) {
					return i - 26;
				}
			}
			return -1;
		}

		private static bool IsUint32(byte[] data, int offset, uint value) {
			return data[offset] == (byte)(value >> 24) && data[offset + 1] == (byte)(value >> 16) && data[offset + 2] == (byte)(value >> 8) && data[offset + 3] == (byte)value;
		}

		// Finds UE3 style strings (length including the null terminator, then plain ASCII) by trying every offset.
		private static List<string> FindStrings(byte[] data, int startOffset) {
			var result = new List<string>();
			var i = startOffset;
			while (i + 4 <= data.Length) {
				var length = (data[i] << 24) | (data[i + 1] << 16) | (data[i + 2] << 8) | data[i + 3];
				if (length >= 4 && length <= 200 && i + 4 + length <= data.Length && data[i + 4 + length - 1] == 0) {
					var printable = true;
					for (var j = i + 4; j < i + 4 + length - 1; ++j) {
						if (data[j] < 32 || data[j] >= 127) {
							printable = false;
							break;
						}
					}
					if (printable) {
						result.Add(Encoding.ASCII.GetString(data, i + 4, length - 1));
						i += 4 + length;
						continue;
					}
				}
				++i;
			}
			return result;
		}

		private byte[] ParseUnlockedChallenge(BinaryReader reader, out uint identifier) {
			identifier = ParserUtils.ReadUint32_BE(reader); // 4 single bytes: Id, bNew, Type, Pad
			var subCount = ParserUtils.ReadUint32_BE(reader);

			if (subCount > 0) {
				return reader.ReadBytes((int)subCount * 19);
			}

			return null;
		}
	}
}
