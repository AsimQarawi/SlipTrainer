using System;

namespace SlipTrainer
{
    public enum HitZone { Head, Body, Glove }

    /// <summary>One boxer's health and stamina. Tiredness takes strength out of the punches.</summary>
    public sealed class Fighter
    {
        public const float Full = 100f;
        const float ThrowCost = 4f, PowerCost = 6f, MoveCost = 3f;
        const float Recovery = 9f, RecoveryDelay = 0.6f;
        const float BodyShare = 0.7f, GloveShare = 0.2f, BodyStaminaLoss = 8f;
        const float HealthAfterKnockdown = 40f, RestHealth = 15f;

        float sinceThrow = RecoveryDelay;

        public float Health { get; private set; } = Full;
        public float Stamina { get; private set; } = Full;
        /// <summary>The share of a punch's power that is left: 1 when fresh, 0.4 when exhausted.</summary>
        public float Strength => 0.4f + 0.6f * Stamina / Full;
        public bool Down => Health <= 0f;

        /// <summary>Pays for a punch of 0-1 power and returns the power that is left after tiredness.</summary>
        public float Throw(float power)
        {
            float left = power * Strength;
            Tire(ThrowCost + PowerCost * power);
            sinceThrow = 0f;
            return left;
        }

        public void Moved(float metres) => Tire(MoveCost * metres);

        /// <summary>Returns the health that was really lost.</summary>
        public float Take(HitZone zone, float damage)
        {
            if (Down) return 0f;
            float before = Health;
            Health = Math.Max(0f, Health - damage * (zone == HitZone.Body ? BodyShare : zone == HitZone.Glove ? GloveShare : 1f));
            if (zone == HitZone.Body) Tire(BodyStaminaLoss);
            return before - Health;
        }

        /// <summary>Stamina comes back after a short pause. Guarding slows it: 1 is normal, 0 is not at all.</summary>
        public void Tick(float seconds, float recovery = 1f)
        {
            float before = sinceThrow;
            sinceThrow += seconds;
            float resting = Math.Min(seconds, sinceThrow - Math.Max(before, RecoveryDelay));
            if (resting > 0f) Stamina = Math.Min(Full, Stamina + Recovery * recovery * resting);
        }

        public void GetUp() => Health = HealthAfterKnockdown;

        /// <summary>The break between rounds.</summary>
        public void Rest()
        {
            Health = Math.Min(Full, Health + RestHealth);
            Stamina = Full;
        }

        void Tire(float amount) => Stamina = Math.Max(0f, Stamina - amount);
    }
}
