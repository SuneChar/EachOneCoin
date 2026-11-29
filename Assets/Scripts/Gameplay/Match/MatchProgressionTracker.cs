using System.Collections.Generic;
using QFramework;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public sealed class MatchProgressionTracker : MonoBehaviour
    {
        private const float StreakWindowSeconds = 5f;
        private const int StreakTargetCoins = 5;

        [SerializeField] private MatchCoordinator match;

        private readonly Queue<float> recentCoinPickupTimes = new Queue<float>(8);
        private bool reported;
        private int dashHits;
        private int eliminations;
        private bool tookDamage;
        private int peakCoins;
        private int lastCoins;
        private bool coinsInitialized;
        private bool achievedFiveCoinsInFiveSeconds;
        private bool subscribed;

        private void Awake()
        {
            if (match == null) match = GetComponent<MatchCoordinator>();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            if (match == null) match = FindObjectOfType<MatchCoordinator>();
            if (match == null || match.IsReplay)
            {
                enabled = false;
                return;
            }
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (reported || match == null) return;
            if (match.IsReplay)
            {
                enabled = false;
                return;
            }

            var model = match.Model;
            if (model == null) return;

            int localSlot = Mathf.Clamp(match.CurrentViewSlot, 0, model.Participants.Count - 1);
            var local = model.Participants[localSlot];
            if (local != null)
            {
                if (!coinsInitialized)
                {
                    coinsInitialized = true;
                    lastCoins = local.Coins;
                }
                else if (local.Coins > lastCoins)
                {
                    int gained = local.Coins - lastCoins;
                    float elapsed = Mathf.Max(0f, match.InitialDurationSeconds - model.RemainingTime);
                    for (int i = 0; i < gained; i++)
                    {
                        recentCoinPickupTimes.Enqueue(elapsed);
                    }
                    while (recentCoinPickupTimes.Count > 0 && (elapsed - recentCoinPickupTimes.Peek()) > StreakWindowSeconds)
                    {
                        recentCoinPickupTimes.Dequeue();
                    }
                    if (recentCoinPickupTimes.Count >= StreakTargetCoins)
                    {
                        achievedFiveCoinsInFiveSeconds = true;
                    }
                }
                lastCoins = local.Coins;

                if (local.Coins > peakCoins) peakCoins = local.Coins;
                if (local.Health < local.MaxHealth) tookDamage = true;
            }

            if (model.Status == MatchStatus.Finished)
            {
                ReportOutcome(model, local);
            }
        }

        private void TrySubscribe()
        {
            if (subscribed || match == null || match.IsReplay) return;
            subscribed = true;
            match.AttackLanded += HandleAttackLanded;
            match.KnockoutBegan += HandleKnockoutBegan;
        }

        private void Unsubscribe()
        {
            if (!subscribed || match == null) return;
            subscribed = false;
            match.AttackLanded -= HandleAttackLanded;
            match.KnockoutBegan -= HandleKnockoutBegan;
        }

        private void HandleAttackLanded(int attacker, int target, float charge)
        {
            if (match == null || match.IsReplay) return;
            if (attacker == match.CurrentViewSlot && target != attacker)
            {
                dashHits++;
            }
        }

        private void HandleKnockoutBegan(int victim, KnockoutReason reason)
        {
            if (match == null || match.IsReplay) return;
            if (victim == match.CurrentViewSlot)
            {
                tookDamage = true;
            }
            else if (reason == KnockoutReason.Swing)
            {
                eliminations++;
            }
        }

        private void ReportOutcome(MatchModel model, ParticipantState local)
        {
            reported = true;
            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            if (progression == null || local == null) return;

            float elapsed = Mathf.Max(0f, match.InitialDurationSeconds - model.RemainingTime);
            bool won = local.Status == ParticipantStatus.Won;

            progression.RecordMatchOutcome(new MatchOutcomeRecord
            {
                IsReplay = match.IsReplay,
                IsLan = match.IsNetworkMovementTest,
                Won = won,
                CoinsCollected = Mathf.Max(peakCoins, local.Coins),
                CoinsStolen = 0,
                DashHits = dashHits,
                Eliminations = eliminations,
                Flawless = won && !tookDamage,
                Comeback = won && tookDamage,
                AchievedFiveCoinsInFiveSeconds = achievedFiveCoinsInFiveSeconds,
                SurvivedSeconds = Mathf.RoundToInt(elapsed),
                MapId = match.MapDefinition != null ? match.MapDefinition.MapId : string.Empty
            });
        }
    }
}
