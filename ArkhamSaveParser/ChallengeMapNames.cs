namespace ArkhamSaveParser;

// Challenge map ids and internal names read from RGameInfo.ChallengeMapList (MapItem Id/Row/Name) in the running game.
// Titles are the in-game names from BmGame/Localization/INT/GFxUI.int ([Challenge] C<id>_Title).
public static class ChallengeMapNames {
	private static readonly Dictionary<int, (string Category, string Name, string Title)> maps = new() {
		[11] = ("Combat", "CombatMuseum", "Survival of the Fittest"),
		[12] = ("Combat", "CombatCourt", "Blind Justice"),
		[13] = ("Combat", "CombatSteel", "Funhouse Brawl"),
		[14] = ("Combat", "CombatUnder", "Hell's Gate"),
		[15] = ("Combat", "CombatOW", "Rooftop Rumble"),
		[16] = ("Combat", "CombatProcess", "Prison Riot"),
		[17] = ("Combat", "CombatMuseumEX", "Survival of the Fittest (Extreme)"),
		[18] = ("Combat", "CombatCourtEX", "Blind Justice (Extreme)"),
		[19] = ("Combat", "CombatSteelEX", "Funhouse Brawl (Extreme)"),
		[20] = ("Combat", "CombatUnderEX", "Hell's Gate (Extreme)"),
		[21] = ("Combat", "CombatOWEX", "Rooftop Rumble (Extreme)"),
		[22] = ("Combat", "CombatProcessEX", "Prison Riot (Extreme)"),
		[31] = ("Predator", "PredatorMuseum", "Natural Selection"),
		[32] = ("Predator", "PredatorUnderworld", "Lost City"),
		[33] = ("Predator", "PredatorSteel", "Meltdown Mayhem"),
		[34] = ("Predator", "PredatorTower", "Top of the World"),
		[35] = ("Predator", "PredatorGCPD", "Police Brutality"),
		[36] = ("Predator", "PredatorTrain", "End of the Line"),
		[37] = ("Predator", "PredatorMuseumEX", "Natural Selection (Extreme)"),
		[38] = ("Predator", "PredatorUnderworldEX", "Lost City (Extreme)"),
		[39] = ("Predator", "PredatorSteelEX", "Meltdown Mayhem (Extreme)"),
		[40] = ("Predator", "PredatorTowerEX", "Top of the World (Extreme)"),
		[41] = ("Predator", "PredatorGCPDEX", "Police Brutality (Extreme)"),
		[42] = ("Predator", "PredatorTrainEX", "End of the Line (Extreme)"),
		[51] = ("Combat", "DLCJoker", "The Joker's Carnival"),
		[52] = ("Combat", "DLCVIP", "Iceberg Lounge VIP Room"),
		[53] = ("Combat", "DLCTrain", "Freight Train"),
		[54] = ("Predator", "DLCMeatPacking", "Black Mask"),
		[55] = ("Combat", "DLCArmoury", "Wayne Manor Armory"),
		[56] = ("Predator", "DLCMainHall", "Wayne Manor Main Hall"),
		[57] = ("Predator", "DLCBatCave", "The Batcave"),
		[64] = ("Campaign", "Campaign1", "Search and Destroy"),
		[65] = ("Campaign", "Campaign2", "Street Justice"),
		[66] = ("Campaign", "Campaign3", "Offensive Maneuvers"),
		[67] = ("Campaign", "Campaign4", "City Invader"),
		[68] = ("Campaign", "Campaign5", "Midnight Assault"),
		[69] = ("Campaign", "Campaign6", "Hostile Takeover"),
		[70] = ("Campaign", "Campaign7", "Double Jeopardy"),
		[71] = ("Campaign", "Campaign8", "Ruthless Vengeance"),
		[72] = ("Campaign", "Campaign9", "Black Mask Campaign"),
		[73] = ("Campaign", "Campaign10", "Wayne Manor Campaign"),
		[74] = ("Campaign", "Campaign11", "Combat Expert"),
		[75] = ("Campaign", "Campaign12", "Predator Expert"),
		[76] = ("Campaign", "Campaign13", "Combat Master"),
		[77] = ("Campaign", "Campaign14", "Predator Master"),
	};

	// Order of EPlayableCharacters as shown in the challenge menu (CharacterId 0 = Batman is confirmed from saves; the rest is the menu order).
	private static readonly string[] characters = ["Batman", "Catwoman", "Robin", "Nightwing"];

	public static string GetMapName(int id) {
		return maps.TryGetValue(id, out var map) ? map.Name : "";
	}

	public static string GetTitle(int id) {
		return maps.TryGetValue(id, out var map) ? map.Title : "";
	}

	public static string GetCategory(int id) {
		return maps.TryGetValue(id, out var map) ? map.Category : "";
	}

	public static string GetCharacterName(int characterId) {
		return characterId >= 0 && characterId < characters.Length ? characters[characterId] : "";
	}
}
