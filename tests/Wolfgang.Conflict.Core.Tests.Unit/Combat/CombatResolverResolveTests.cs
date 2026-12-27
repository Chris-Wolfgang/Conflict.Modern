using Wolfgang.Conflict.Core.Catalog;
using Wolfgang.Conflict.Core.Combat;

namespace Wolfgang.Conflict.Core.Tests.Unit.Combat;

public class CombatResolverResolveTests
{
    [Fact]
    public void Resolve_consumes_exactly_one_RNG_step()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms());

        var result = CombatResolver.Resolve(attempt, new Random(1)); // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security

        Assert.Equal(1, result.RngStepsConsumed);
    }


    [Fact]
    public void Resolve_returns_the_estimated_hit_chance_unchanged()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms());

        var estimate = CombatResolver.EstimateHitChance(attempt);
        var result = CombatResolver.Resolve(attempt, new Random(1)); // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security

        Assert.Equal(estimate, result.HitChancePercent);
    }


    [Fact]
    public void Resolve_records_the_roll_in_the_inclusive_one_to_one_hundred_range()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms());

        var result = CombatResolver.Resolve(attempt, new Random(12345)); // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security

        Assert.InRange(result.HitRoll, 1, 100);
    }


    [Fact]
    public void Resolve_marks_DidHit_true_when_roll_is_within_hit_chance()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms());

        var result = CombatResolver.Resolve(attempt, new Random(1)); // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security

        Assert.Equal(result.HitRoll <= result.HitChancePercent, result.DidHit);
    }


    [Fact]
    public void Resolve_returns_zero_damage_on_a_miss()
    {
        // Force a near-impossible hit by giving the defender huge evasion.
        var attempt = CombatTestFixture.Attempt
        (
            CombatTestFixture.SmallArms(),
            defenderDexterity: 50
        );

        // Roll 100 is above the 95% ceiling, so it always misses.
        var result = CombatResolver.Resolve(attempt, new FixedRollRandom(100));

        Assert.False(result.DidHit);
        Assert.Equal(0, result.Damage);
    }


    [Fact]
    public void Resolve_deals_raw_damage_minus_armor_on_a_hit_against_a_known_armor_class()
    {
        // Sabot vs HeavyArmor: raw 16, defender armor 6 → 10 damage on hit.
        // Defender Dex=1, Luck=1 → hit chance 60 − 10 = 50.
        var attempt = CombatTestFixture.Attempt
        (
            CombatTestFixture.TankSabot(),
            defenderArmorClass: ArmorClass.HeavyArmor,
            defenderArmor: 6,
            defenderDexterity: 1,
            defenderLuck: 1
        );

        // Roll 1 is at or below the 5% floor, so it always hits.
        var result = CombatResolver.Resolve(attempt, new FixedRollRandom(1));

        Assert.True(result.DidHit);
        Assert.Equal(16 - 6, result.Damage);
    }


    [Fact]
    public void Resolve_deals_zero_damage_when_weapon_has_no_entry_for_defender_armor_class()
    {
        // Small arms vs HeavyArmor: no entry → raw 0 → final 0 even on a hit.
        var attempt = CombatTestFixture.Attempt
        (
            CombatTestFixture.SmallArms(),
            defenderArmorClass: ArmorClass.HeavyArmor,
            defenderArmor: 6,
            defenderDexterity: 1,
            defenderLuck: 1
        );

        // Roll 1 is at or below the 5% floor, so it always hits.
        var result = CombatResolver.Resolve(attempt, new FixedRollRandom(1));

        Assert.True(result.DidHit);
        Assert.Equal(0, result.Damage);
    }


    [Fact]
    public void Resolve_deals_zero_damage_when_armor_exceeds_raw_damage()
    {
        // Small arms vs LightArmor: raw 2, defender armor 5 → max(0, -3) = 0.
        var attempt = CombatTestFixture.Attempt
        (
            CombatTestFixture.SmallArms(),
            defenderArmorClass: ArmorClass.LightArmor,
            defenderArmor: 5,
            defenderDexterity: 1,
            defenderLuck: 1
        );

        // Roll 1 is at or below the 5% floor, so it always hits.
        var result = CombatResolver.Resolve(attempt, new FixedRollRandom(1));

        Assert.True(result.DidHit);
        Assert.Equal(0, result.Damage);
    }


    [Fact]
    public void Resolve_throws_when_attempt_is_out_of_weapon_range()
    {
        // Small arms range is [1,1]; distance 3 is out of range.
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms(), distance: 3);

        Assert.Throws<InvalidOperationException>
        (
            () => CombatResolver.Resolve(attempt, new Random(1)) // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security
        );
    }


    [Fact]
    public void Resolve_throws_when_attacker_has_no_line_of_sight()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms(), hasLineOfSight: false);

        Assert.Throws<InvalidOperationException>
        (
            () => CombatResolver.Resolve(attempt, new Random(1)) // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security
        );
    }


    [Fact]
    public void Resolve_throws_when_attempt_is_null()
    {
        Assert.Throws<ArgumentNullException>
        (
            () => CombatResolver.Resolve(null!, new Random(1)) // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security
        );
    }


    [Fact]
    public void Resolve_throws_when_rng_is_null()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms());

        Assert.Throws<ArgumentNullException>
        (
            () => CombatResolver.Resolve(attempt, null!)
        );
    }


    [Fact]
    public void Resolve_for_air_to_air_engagement_at_long_range_is_legal()
    {
        // AMRAAM range [2,6]; distance 4 is legal.
        var attempt = CombatTestFixture.Attempt
        (
            CombatTestFixture.AirToAirMissile(),
            defenderArmorClass: ArmorClass.Aircraft,
            defenderArmor: 1,
            defenderDexterity: 5,
            defenderLuck: 2,
            distance: 4
        );

        var result = CombatResolver.Resolve(attempt, new Random(1)); // DevSkim: ignore DS148264 - seeded RNG makes the combat roll reproducible; not used for security

        Assert.Equal(1, result.RngStepsConsumed);
    }


    [Fact]
    public void Resolve_throws_when_weapon_is_null()
    {
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.SmallArms()) with { Weapon = null! };

        var ex = Assert.Throws<InvalidOperationException>(() => CombatResolver.Resolve(attempt, new FixedRollRandom(1)));

        Assert.Contains("Weapon must not be null", ex.Message);
    }


    [Fact]
    public void Resolve_throws_when_weapon_damage_table_is_null()
    {
        var weapon = CombatTestFixture.SmallArms() with { DamageByArmor = null! };
        var attempt = CombatTestFixture.Attempt(weapon);

        var ex = Assert.Throws<InvalidOperationException>(() => CombatResolver.Resolve(attempt, new FixedRollRandom(1)));

        Assert.Contains("DamageByArmor must not be null", ex.Message);
    }


    [Theory]
    [InlineData(55, 55, 55, true)]
    [InlineData(55, 55, 56, false)]
    [InlineData(0, 5, 5, true)]
    [InlineData(0, 5, 6, false)]
    [InlineData(100, 95, 95, true)]
    [InlineData(100, 95, 96, false)]
    public void A_roll_equal_to_the_hit_chance_hits_and_one_above_it_misses
    (
        int accuracy,
        int expectedHitChance,
        int roll,
        bool expectedHit
    )
    {
        var attempt = CombatTestFixture.Attempt
        (
            CombatTestFixture.SmallArms() with { Accuracy = accuracy },
            defenderDexterity: 0,
            defenderLuck: 0
        );

        var result = CombatResolver.Resolve(attempt, new FixedRollRandom(roll));

        Assert.Equal(expectedHitChance, result.HitChancePercent);
        Assert.Equal(expectedHit, result.DidHit);
    }


    [Fact]
    public void Resolve_draws_a_single_roll_between_one_and_one_hundred()
    {
        var rng = new FixedRollRandom(50);

        CombatResolver.Resolve(CombatTestFixture.Attempt(CombatTestFixture.SmallArms()), rng);

        // The upper bound of Random.Next is exclusive.
        Assert.Equal([(1, 101)], rng.RequestedBounds);
    }


    [Theory]
    [InlineData(2)]
    [InlineData(6)]
    public void Resolve_accepts_a_distance_equal_to_either_end_of_the_weapon_range(int distance)
    {
        // AMRAAM range is [2,6].
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.AirToAirMissile(), distance: distance);

        var result = CombatResolver.Resolve(attempt, new FixedRollRandom(1));

        Assert.True(result.DidHit);
    }


    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void Resolve_rejects_a_distance_one_step_outside_the_weapon_range(int distance)
    {
        // AMRAAM range is [2,6].
        var attempt = CombatTestFixture.Attempt(CombatTestFixture.AirToAirMissile(), distance: distance);

        var ex = Assert.Throws<InvalidOperationException>(() => CombatResolver.Resolve(attempt, new FixedRollRandom(1)));

        Assert.Contains("outside weapon range [2, 6]", ex.Message);
    }
}
