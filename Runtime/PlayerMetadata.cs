using System;
using System.Collections.Generic;
using UnityEngine;

namespace AdGemUnity.Runtime
{
	public class PlayerMetadata
	{
		public enum Gender
		{
			UNKNOWN = -1,
			MALE = 0,
			FEMALE = 1
		}

		/// <summary>
		/// Create a new Player Metadata object.
		/// </summary>
		/// <param name="id">Unique player ID.</param>
		public PlayerMetadata(string id)
		{
			this.id = id;
		}

		/// <summary>
		/// Required: unique player ID. Must not exceed 256 characters.
		/// </summary>
		public string id { get; }

		/// <summary>
		/// Optional gender.
		/// </summary>
		public Gender gender = Gender.UNKNOWN;

		/// <summary>
		/// Optional age. 0-99
		/// </summary>
		public int age = NOT_SET;

		/// <summary>
		/// Optional level. 0-1000000000
		/// </summary>
		public int level = NOT_SET;

		/// <summary>
		/// Optional placement/rank. 0-1000000000
		/// </summary>
		public long placement = NOT_SET;

		/// <summary>
		/// Optional flag indicating if this player is a payer.
		/// </summary>
		public bool isPayer = false;

		/// <summary>
		/// Optional amount of money spent on In-App-Purchases. 0-99999.99
		/// </summary>
		public double iapTotalUsd = NOT_SET;

		/// <summary>
		/// Optional player creation time. Converted to UTC before it is sent.
		/// </summary>
		public DateTime createdAt = DateTime.MinValue;

		/// <summary>
		/// Optional custom fields (up to 5). Other items will be ignored.
		/// Each field's length must not exceed 99 characters.
		/// </summary>
		public List<string> customFields { get; } = new List<string>();

		/// <summary>
		/// Reports every problem with this metadata and says whether it can be sent at all.
		/// </summary>
		/// <returns><c>false</c> when the player ID is unusable.</returns>
		internal bool IsValid()
		{
			if (string.IsNullOrEmpty(id))
			{
				Debug.LogError("[AdGem] Player ID can not be empty.");
				return false;
			}

			if (id.Length > MAX_ID_LENGTH)
			{
				Debug.LogError($"[AdGem] Player ID can not be longer than {MAX_ID_LENGTH} characters.");
				return false;
			}

			if (age > MAX_AGE)
				Debug.LogWarning($"[AdGem] Age must be between 0 and {MAX_AGE}; leaving it unset.");

			if (level > MAX_LEVEL)
				Debug.LogWarning($"[AdGem] Level must be between 0 and {MAX_LEVEL}; leaving it unset.");

			if (placement > MAX_PLACEMENT)
				Debug.LogWarning($"[AdGem] Placement must be between 0 and {MAX_PLACEMENT}; leaving it unset.");

			if (iapTotalUsd > MAX_IAP_TOTAL_USD)
				Debug.LogWarning($"[AdGem] IAP total must be between 0 and {MAX_IAP_TOTAL_USD}; leaving it unset.");

			if (customFields.Count > MAX_CUSTOM_FIELDS)
				Debug.LogWarning($"[AdGem] Only the first {MAX_CUSTOM_FIELDS} custom fields are sent; the rest are ignored.");

			var fieldCount = Math.Min(customFields.Count, MAX_CUSTOM_FIELDS);
			for (var i = 0; i < fieldCount; i++)
			{
				if (!IsValidCustomField(customFields[i]))
					Debug.LogWarning($"[AdGem] Custom field {i + 1} is longer than {MAX_CUSTOM_FIELD_LENGTH} characters; leaving it unset.");
			}

			return true;
		}

		internal bool HasAge => age >= 0 && age <= MAX_AGE;

		internal bool HasLevel => level >= 0 && level <= MAX_LEVEL;

		internal bool HasPlacement => placement >= 0 && placement <= MAX_PLACEMENT;

		internal bool HasIapTotalUsd => iapTotalUsd >= 0 && iapTotalUsd <= MAX_IAP_TOTAL_USD;

		internal bool HasCreatedAt => createdAt > DateTime.MinValue;

		/// <summary>
		/// The custom field at the given index, or an empty string when there is none or it was rejected.
		/// </summary>
		internal string GetCustomField(int index)
		{
			if (index < 0 || index >= Math.Min(customFields.Count, MAX_CUSTOM_FIELDS))
				return string.Empty;

			var field = customFields[index];
			return IsValidCustomField(field) ? field : string.Empty;
		}

		/// <summary>
		/// <see cref="createdAt"/> as milliseconds since the Unix epoch. A
		/// <see cref="DateTimeKind.Unspecified"/> value is treated as local time, which is what
		/// <see cref="DateTime.Now"/> produces.
		/// </summary>
		internal long CreatedAtUnixMilliseconds
		{
			get
			{
				var utc = createdAt.Kind == DateTimeKind.Utc ? createdAt : createdAt.ToUniversalTime();
				return (long)(utc - UNIX_EPOCH).TotalMilliseconds;
			}
		}

		private static bool IsValidCustomField(string field)
		{
			return !string.IsNullOrEmpty(field) && field.Length <= MAX_CUSTOM_FIELD_LENGTH;
		}

		internal const int MAX_CUSTOM_FIELDS = 5;

		private const int NOT_SET = -1;
		private const int MAX_ID_LENGTH = 256;
		private const int MAX_AGE = 99;
		private const int MAX_LEVEL = 1000000000;
		private const long MAX_PLACEMENT = 1000000000;
		private const double MAX_IAP_TOTAL_USD = 99999.99;
		private const int MAX_CUSTOM_FIELD_LENGTH = 99;

		private static readonly DateTime UNIX_EPOCH = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	}
}
