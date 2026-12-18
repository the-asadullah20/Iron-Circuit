using UnityEngine;

namespace IronCircuit.AI
{
    /// <summary>
    /// Utility scoring for a fighting-game opponent. The tree of combat is small, so a
    /// scored choice with reaction delay and hysteresis is a better fit than a behavior
    /// tree: each option is "how much do I want this right now", then one is picked.
    /// No hidden damage multipliers live here. Difficulty only changes reaction time,
    /// think time, and how often a lower-scoring option is still chosen.
    /// </summary>
    public enum FightIntent
    {
        Approach = 0,
        Retreat = 1,
        Combo = 2,
        Heavy = 3,
        JumpIn = 4,
        Grapple = 5,
        Block = 6,
        Special = 7,
        Projectile = 8
    }

    public struct FightProfile
    {
        public float Aggression;
        public float Patience;
        public float Grappler;
        public float Zoner;
        public float ReactionSeconds;
        public float ThinkSeconds;
        public float Temperature;
    }

    public struct FightFacts
    {
        public float Distance;
        public float AttackRange;
        public float MyHealth01;
        public float TheirHealth01;
        public bool PlayerAttacking;
        public float PlayerAttackAge;
        public bool PlayerWhiffed;
        public bool SpecialReady;
        public bool ProjectileReady;
        public bool RetreatCoolingDown;
    }

    public static class FightUtility
    {
        public const int IntentCount = 9;
        public const float MinimumReaction = 0.12f;

        public static FightProfile ProfileFor(EnemyAIController.BossArchetype boss, int difficulty)
        {
            FightProfile p;
            switch (boss)
            {
                case EnemyAIController.BossArchetype.Calder:
                    p = Make(0.62f, 0.22f, 0.08f, 0.88f, 0.15f, 0.26f);
                    break;
                case EnemyAIController.BossArchetype.Brandt:
                    p = Make(0.58f, 0.62f, 0.92f, 0.28f, 0.22f, 0.40f);
                    break;
                case EnemyAIController.BossArchetype.Sable:
                    p = Make(0.50f, 0.74f, 0.28f, 0.42f, 0.14f, 0.34f);
                    break;
                case EnemyAIController.BossArchetype.Osei:
                    p = Make(0.74f, 0.24f, 0.12f, 0.18f, 0.16f, 0.24f);
                    break;
                case EnemyAIController.BossArchetype.Priya:
                    p = Make(0.48f, 0.70f, 0.36f, 0.16f, 0.17f, 0.36f);
                    break;
                default:
                    p = Make(0.84f, 0.52f, 0.72f, 0.08f, 0.24f, 0.38f);
                    break;
            }

            if (difficulty <= 0)
            {
                p.ReactionSeconds += 0.08f;
                p.ThinkSeconds *= 1.25f;
                p.Temperature = 0.85f;
            }
            else if (difficulty >= 2)
            {
                p.ReactionSeconds = Mathf.Max(MinimumReaction, p.ReactionSeconds - 0.03f);
                p.ThinkSeconds *= 0.85f;
                p.Temperature = 0.22f;
            }
            else
            {
                p.Temperature = 0.45f;
            }

            p.ReactionSeconds = Mathf.Max(MinimumReaction, p.ReactionSeconds);
            return p;
        }

        static FightProfile Make(float aggression, float patience, float grappler, float zoner, float reaction, float think)
        {
            return new FightProfile
            {
                Aggression = aggression,
                Patience = patience,
                Grappler = grappler,
                Zoner = zoner,
                ReactionSeconds = reaction,
                ThinkSeconds = think,
                Temperature = 0.45f
            };
        }

        public static void Score(FightProfile profile, FightFacts facts, float[] scores)
        {
            float range = Mathf.Max(0.5f, facts.AttackRange);
            float close = 1f - Mathf.Clamp01(facts.Distance / (range + 0.15f));
            float far = Mathf.Clamp01((facts.Distance - range) / 4.5f);
            float threatened = facts.PlayerAttacking && facts.PlayerAttackAge >= profile.ReactionSeconds && facts.Distance < range + 0.7f
                ? 1f : 0f;
            float tooSoon = facts.PlayerAttacking && facts.PlayerAttackAge < profile.ReactionSeconds ? 1f : 0f;

            scores[(int)FightIntent.Approach] = far * (0.45f + profile.Aggression * 0.5f) * (1f - threatened * 0.8f);
            scores[(int)FightIntent.Retreat] = (facts.MyHealth01 < 0.38f ? 0.45f : 0.05f) + profile.Zoner * far * 0.35f + threatened * profile.Patience * 0.25f;
            if (facts.RetreatCoolingDown) scores[(int)FightIntent.Retreat] *= 0.15f;

            scores[(int)FightIntent.Combo] = close * (0.35f + profile.Aggression * 0.6f) * (1f - threatened);
            scores[(int)FightIntent.Heavy] = close * (0.2f + (1f - profile.Zoner) * 0.35f) * (1f - threatened * 0.5f);
            scores[(int)FightIntent.JumpIn] = Mathf.Clamp01(1f - Mathf.Abs(facts.Distance - range * 1.15f) / 2.2f) * (0.15f + profile.Zoner * 0.25f + (1f - profile.Grappler) * 0.15f);
            scores[(int)FightIntent.Grapple] = close * profile.Grappler * (0.55f + (1f - facts.MyHealth01) * 0.25f) * (1f - tooSoon);

            float block = 0.02f;
            if (threatened > 0.5f) block = 0.55f + profile.Patience * 0.4f;
            else if (facts.MyHealth01 < 0.3f && close > 0.5f) block = 0.18f + profile.Patience * 0.15f;
            scores[(int)FightIntent.Block] = block;

            float special = facts.SpecialReady ? (0.28f + profile.Aggression * 0.35f) * (close > 0.35f || far > 0.45f ? 1f : 0.4f) : 0f;
            if (threatened > 0.5f) special *= 0.35f;
            scores[(int)FightIntent.Special] = special;

            float projectile = facts.ProjectileReady ? profile.Zoner * (0.25f + far * 0.7f) : 0f;
            if (facts.Distance < range * 0.85f) projectile *= 0.25f;
            scores[(int)FightIntent.Projectile] = projectile;

            if (facts.PlayerWhiffed && facts.Distance < range + 0.45f)
            {
                scores[(int)FightIntent.Combo] += 0.55f;
                scores[(int)FightIntent.Heavy] += 0.28f + profile.Grappler * 0.2f;
                scores[(int)FightIntent.Block] *= 0.4f;
            }

            if (facts.TheirHealth01 < 0.25f)
            {
                scores[(int)FightIntent.Heavy] += 0.12f;
                scores[(int)FightIntent.Special] += facts.SpecialReady ? 0.15f : 0f;
            }
        }

        public static FightIntent Select(float[] scores, FightIntent previous, int repeatCount, float temperature, ref uint rng)
        {
            if (repeatCount >= 2)
            {
                int prev = (int)previous;
                if (prev >= 0 && prev < scores.Length) scores[prev] *= 0.55f;
            }

            int best = 0;
            for (int i = 1; i < scores.Length; i++)
            {
                if (scores[i] > scores[best]) best = i;
            }

            if (repeatCount < 2 && (int)previous >= 0 && (int)previous < scores.Length)
            {
                if (scores[(int)previous] >= scores[best] - 0.08f)
                    return previous;
            }

            float temp = Mathf.Max(0.05f, temperature);
            float weightSum = 0f;
            float cutoff = scores[best] - 0.18f;
            for (int i = 0; i < scores.Length; i++)
            {
                if (scores[i] < cutoff) continue;
                weightSum += Mathf.Exp((scores[i] - scores[best]) / temp);
            }

            float ticket = Next01(ref rng) * weightSum;
            for (int i = 0; i < scores.Length; i++)
            {
                if (scores[i] < cutoff) continue;
                ticket -= Mathf.Exp((scores[i] - scores[best]) / temp);
                if (ticket <= 0f) return (FightIntent)i;
            }

            return (FightIntent)best;
        }

        public static float Next01(ref uint rng)
        {
            rng = rng * 1664525u + 1013904223u;
            return (rng & 0x00FFFFFFu) / 16777215f;
        }

        /// <summary>Returns null when the scorer still obeys the fairness rules.</summary>
        public static string SelfCheck()
        {
            var easy = ProfileFor(EnemyAIController.BossArchetype.Rourke, 0);
            var hard = ProfileFor(EnemyAIController.BossArchetype.Sable, 2);
            if (hard.ReactionSeconds < MinimumReaction) return "Hard reaction dropped below the fair floor.";
            if (easy.ReactionSeconds <= hard.ReactionSeconds) return "Easy difficulty is not slower to react than hard.";

            var scores = new float[IntentCount];
            var early = new FightFacts
            {
                Distance = 1.6f,
                AttackRange = 3.4f,
                MyHealth01 = 1f,
                TheirHealth01 = 1f,
                PlayerAttacking = true,
                PlayerAttackAge = 0.02f
            };
            Score(hard, early, scores);
            if (scores[(int)FightIntent.Block] > scores[(int)FightIntent.Combo])
                return "AI blocks before its reaction window, which is a frame-perfect read.";

            var late = early;
            late.PlayerAttackAge = 0.40f;
            Score(hard, late, scores);
            if (scores[(int)FightIntent.Block] < 0.5f)
                return "AI does not block a committed attack after it has had time to see it.";

            uint rng = 1u;
            var pick = Select(scores, FightIntent.Approach, 0, 0.2f, ref rng);
            if ((int)pick < 0 || (int)pick >= IntentCount) return "Selector returned an unknown intent.";
            return null;
        }
    }
}
