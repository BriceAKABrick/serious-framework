namespace Serious;

/// <summary>
/// Server settings. Change them in the server console, for example: serious.starting_cash 1000
/// </summary>
public static class Config
{
	const ConVarFlags Flags = ConVarFlags.Server | ConVarFlags.Replicated | ConVarFlags.Saved;

	[ConVar( "serious.starting_cash", Flags, Help = "Cash a new character starts with." )]
	public static int StartingCash { get; set; } = 500;

	[ConVar( "serious.starting_bank", Flags, Help = "Money in the bank a new character starts with." )]
	public static int StartingBank { get; set; } = 2500;

	[ConVar( "serious.pay_minutes", Flags, Help = "Minutes between salary payments." )]
	public static float PayMinutes { get; set; } = 10;

	[ConVar( "serious.open_jobs", Flags, Help = "Let anyone take whitelisted jobs without applying. For testing." )]
	public static bool OpenJobs { get; set; } = false;

	[ConVar( "serious.min_police", Flags, Help = "Police on duty needed before a store can be robbed or a car stolen." )]
	public static int MinPolice { get; set; } = 0;

	[ConVar( "serious.bleedout_seconds", Flags, Help = "Seconds a downed player waits before they can respawn at the hospital." )]
	public static float BleedoutSeconds { get; set; } = 120;

	[ConVar( "serious.hospital_bill", Flags, Help = "What respawning at the hospital costs." )]
	public static int HospitalBill { get; set; } = 250;

	[ConVar( "serious.max_jail_minutes", Flags, Help = "Longest sentence an officer can give." )]
	public static int MaxJailMinutes { get; set; } = 30;

	[ConVar( "serious.character_slots", Flags, Help = "Characters each player can have alive at once." )]
	public static int CharacterSlots { get; set; } = 3;

	[ConVar( "serious.needs", Flags, Help = "People get hungry and thirsty." )]
	public static bool Needs { get; set; } = true;

	[ConVar( "serious.moving_places", Flags, Help = "Hidden places without a permanent home in the map keep moving around." )]
	public static bool MovingPlaces { get; set; } = false;

	[ConVar( "serious.move_minutes", Flags, Help = "Roughly how long until a hidden place restocks, or moves if it can." )]
	public static float MoveMinutes { get; set; } = 40;

	[ConVar( "serious.shut_minutes", Flags, Help = "How long a hidden place stays shut after the police raid it." )]
	public static float ShutMinutes { get; set; } = 20;

	[ConVar( "serious.heist_police", Flags, Help = "Police on duty needed before the bank vault can be drilled." )]
	public static int HeistPolice { get; set; } = 0;

	[ConVar( "serious.max_weight", Flags, Help = "Kilograms a person can carry." )]
	public static float MaxWeight { get; set; } = 30;

	/// <summary>One mile per hour in units per second.</summary>
	public const float Mph = 17.6f;
}
