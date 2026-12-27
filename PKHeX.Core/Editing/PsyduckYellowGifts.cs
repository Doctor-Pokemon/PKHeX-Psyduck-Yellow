namespace PKHeX.Core;

/// <summary>
/// The fixed details of the two Pokémon Psyduck Yellow hands out with the owner's data (ROM 0657+): the gift Cubone (Lisa) and the Pokémon Tower Marowak (Cathy)
/// caught with the Catch Trainers' Pokémon code. Both are female, never shiny, have all IVs 31 and an even personality value. Eggs are not touched.
/// </summary>
public static class PsyduckYellowGifts
{
    public static bool IsGift(IEncounterInfo source) => source is EncounterStatic4 { Species: PsyduckYellowExpanded.LisaSpecies or PsyduckYellowExpanded.CathySpecies };

    public static void Apply(PK4 pk, IEncounterInfo source)
    {
        if (!IsGift(source))
            return;
        bool lisa = source.Species == PsyduckYellowExpanded.LisaSpecies;
        var rnd = Util.Rand;
        var nature = !lisa ? Nature.Timid : pk.Nature is Nature.Lonely or Nature.Quirky ? pk.Nature : rnd.Next(2) == 0 ? Nature.Lonely : Nature.Quirky;

        pk.OriginalTrainerName = lisa ? "Cathy" : "Lisa";
        pk.TID16 = lisa ? (ushort)1025 : (ushort)630;
        pk.SID16 = lisa ? (ushort)1958 : (ushort)1979;
        pk.OriginalTrainerGender = 1;
        pk.Nickname = lisa ? "Lisa" : "Cathy";
        pk.IsNicknamed = true;

        uint id = (uint)(pk.TID16 ^ pk.SID16), pid;
        do pid = rnd.Rand32() & ~1u;
        while (pid % 25 != (uint)nature || (pid & 0xFF) >= 127 || ((pid >> 16) ^ (pid & 0xFFFF) ^ id) < 32); // the game calls below 16 shiny, its Shiny Charm step uses 16-31
        pk.PID = pid;
        pk.Gender = 1;
        if (pk.Species == source.Species)
            pk.Ability = lisa ? (int)Ability.BattleArmor : 130; // Cursed Body
        else if (pk.Species < PsyduckYellowExpanded.Personal.Count)
            pk.Ability = PsyduckYellowExpanded.Personal[pk.Species].EngineAbility1;

        pk.IV_HP = pk.IV_ATK = pk.IV_DEF = pk.IV_SPE = pk.IV_SPA = pk.IV_SPD = 31;
        pk.BallDPPt = lisa ? (byte)Ball.Poke : (byte)Ball.Cherish; // Lisa: Love Ball, stored as a Poké Ball for Generation 4 and as HGSS ball 21
        pk.BallHGSS = lisa ? (byte)21 : (byte)0;
        pk.HeldItem = lisa ? 258 : 218; // Thick Club / Soothe Bell
    }
}
