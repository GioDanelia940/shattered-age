using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Which abilities the player has. With a running <see cref="GameSession"/>, its unlocks count. Without one
    /// (the sandbox, tests), this component's own list counts, so abilities can be tried there.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerAbilities : MonoBehaviour
    {
        [Tooltip("Abilities the player has when no GameSession runs (the sandbox, tests).")]
        [SerializeField] List<AbilityId> withoutSession = new List<AbilityId>();

        public bool Has(AbilityId ability)
        {
            GameSession session = GameSession.Current;
            return session != null ? session.HasAbility(ability) : withoutSession.Contains(ability);
        }

        /// <summary>Set up from code (tests, builders): whether the player has the ability when there's no session.</summary>
        public void SetWithoutSession(AbilityId ability, bool has)
        {
            withoutSession.Remove(ability);
            if (has) withoutSession.Add(ability);
        }
    }
}
