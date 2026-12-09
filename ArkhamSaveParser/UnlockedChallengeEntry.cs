using System.Buffers.Binary;

namespace ArkhamSaveParser {
	/// <summary>
	/// One character's part of a challenge map entry (RPersistentOptions.UnlockedChallenges).
	/// The entry has 4 header bytes (Id, bNew, Type, Pad) shared by its characters, then per character
	/// four 4 byte values and three single bytes, 19 bytes in the file.
	/// </summary>
	public sealed class UnlockedChallengeEntry {
		public const int Size = 19;

		/// <summary>A map that has no per character data yet (unlocked but not played).</summary>
		public UnlockedChallengeEntry(int index, uint header) {
			Index = index;
			Id = (byte)(header >> 24);
			IsNew = (byte)(header >> 16);
			Type = (byte)(header >> 8);
			Pad = (byte)header;
		}

		public UnlockedChallengeEntry(int index, uint header, byte[] data, int offset) : this(index, header) {
			HasData = true;
			LocalRating = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset));
			Score = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 4));
			CustomLocalRating = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 8));
			CustomScore = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 12));
			Medals = data[offset + 16];
			CustomMedals = data[offset + 17];
			CharacterId = data[offset + 18];
		}

		public int Index { get; }
		public bool HasData { get; }
		public byte Id { get; }
		public byte IsNew { get; }
		public byte Type { get; }
		public byte Pad { get; }
		public int LocalRating { get; }
		public int Score { get; }
		public int CustomLocalRating { get; }
		public int CustomScore { get; }
		public byte Medals { get; }
		public byte CustomMedals { get; }
		public byte CharacterId { get; }
	}
}
